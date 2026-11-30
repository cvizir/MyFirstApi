using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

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
        // 1. 依據例外類型，對應不同的 HTTP 狀態碼與標題
        var (statusCode, title) = exception switch
        {
            InvalidOperationException => (StatusCodes.Status400BadRequest, "商業邏輯驗證失敗"),
            ArgumentException => (StatusCodes.Status400BadRequest, "請求參數錯誤"),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "找不到指定的資源"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "未授權的存取"),
            _ => (StatusCodes.Status500InternalServerError, "伺服器內部錯誤")
        };

        // 2. 分級記錄日誌：500 記錄 Error（含堆疊追蹤），4xx 僅記錄 Warning
        if (statusCode >= 500)
        {
            _logger.LogError(exception, "發生未預期的伺服器錯誤：{Message}", exception.Message);
        }
        else
        {
            _logger.LogWarning("商業邏輯或請求錯誤 ({StatusCode})：{Message}", statusCode, exception.Message);
        }

        // 3. 組合回傳的 ProblemDetails
        // 4xx 屬於明確的商業提示，正式環境也應回傳給前端；500 則在正式環境隱藏細節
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

        // 4. 寫入回應狀態碼與 JSON
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}