using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using MyFirstApi.Dtos;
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
        // 1. 對應 HTTP 狀態碼與 errorCode
        var (statusCode, errorCode) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, ErrorCodes.ValidationFailed),
            BusinessException bEx => (bEx.StatusCode, bEx.ErrorCode),
            ArgumentException => (StatusCodes.Status400BadRequest, ErrorCodes.InvalidParameter),
            KeyNotFoundException => (StatusCodes.Status404NotFound, ErrorCodes.ProductNotFound),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, ErrorCodes.Unauthorized),
            _ => (StatusCodes.Status500InternalServerError, ErrorCodes.InternalServerError)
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

        // 3. 決定回傳訊息
        var message = exception switch
        {
            ValidationException => "輸入的資料未通過驗證，請檢查 errors 欄位。",
            _ when statusCode >= 500 && !_env.IsDevelopment() => "系統發生未預期錯誤，請稍後再試。",
            _ => exception.Message
        };

        // 4. 若為 FluentValidation 錯誤，整理欄位錯誤清單
        object? errors = null;
        if (exception is ValidationException validationEx)
        {
            errors = validationEx.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray()
                );
        }

        // 5. 使用統一的 ApiResponse 格式回傳
        var response = ApiResponse<object>.Fail(message, errorCode, errors);

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);

        return true;
    }
}