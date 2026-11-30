using FluentValidation; // 引入 FluentValidation
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MyFirstApi.Exceptions;

namespace MyFirstApi.Middlewares;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // 1. 依據例外類型，決定 HTTP 狀態碼、標題與專屬 errorCode
        var (statusCode, title, errorCode) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "欄位驗證失敗", ErrorCodes.ValidationFailed),
            BusinessException bEx => (bEx.StatusCode, "商業邏輯驗證失敗", bEx.ErrorCode),
            ArgumentException => (StatusCodes.Status400BadRequest, "請求參數錯誤", ErrorCodes.InvalidParameter),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "找不到指定的資源", ErrorCodes.ProductNotFound),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "未授權的存取", ErrorCodes.Unauthorized),
            _ => (StatusCodes.Status500InternalServerError, "伺服器內部錯誤", ErrorCodes.InternalServerError)
        };

        // 2. 分級記錄日誌
        if (statusCode >= 500)
        {
            _logger.LogError(exception, "發生未預期的伺服器錯誤 [{ErrorCode}]：{Message}", errorCode, exception.Message);
        }
        else
        {
            _logger.LogWarning("請求或驗證錯誤 ({StatusCode}) [{ErrorCode}]：{Message}", statusCode, errorCode, exception.Message);
        }

        // 3. 決定 detail 內容（ValidationException 預設的 Message 太冗長，改用簡短提示）
        var detail = exception switch
        {
            ValidationException => "輸入的資料未通過驗證，請檢查 errors 欄位。",
            _ when statusCode >= 500 && !_env.IsDevelopment() => "系統發生未預期錯誤，請稍後再試。",
            _ => exception.Message
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        // 統一附上 errorCode
        problemDetails.Extensions["errorCode"] = errorCode;

        // 4. 若為 FluentValidation 錯誤，將各欄位的錯誤分組後放進 errors 屬性
        if (exception is ValidationException validationEx)
        {
            var errors = validationEx.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray()
                );

            problemDetails.Extensions["errors"] = errors;
        }

        // 5. 回傳 JSON
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}