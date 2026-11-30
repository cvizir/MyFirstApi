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
            _logger.LogWarning("商業邏輯或請求錯誤 ({StatusCode}) [{ErrorCode}]：{Message}", statusCode, errorCode, exception.Message);
        }

        // 3. 組合 ProblemDetails 並透過 Extensions 加入自訂欄位
        var detail = (statusCode >= 500 && !_env.IsDevelopment())
            ? "系統發生未預期錯誤，請稍後再試。"
            : exception.Message;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        // Extensions 裡的鍵值會直接攤平在 JSON 最外層
        problemDetails.Extensions["errorCode"] = errorCode;

        // 4. 回傳 JSON
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}