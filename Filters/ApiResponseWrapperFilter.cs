using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MyFirstApi.Dtos;

namespace MyFirstApi.Filters;

public class ApiResponseWrapperFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        // 只處理 ObjectResult（包含 Ok(data)、CreatedAtAction(...) 等）
        if (context.Result is ObjectResult objectResult)
        {
            var statusCode = objectResult.StatusCode ?? StatusCodes.Status200OK;

            // 1. 排除錯誤狀態碼（400 以上交由 ProblemDetails 處理）
            if (statusCode >= 400) return;

            // 2. 排除已經是 ProblemDetails 或已經手動包裝成 ApiResponse<> 的結果
            if (objectResult.Value is ProblemDetails) return;
            if (objectResult.Value != null &&
                objectResult.Value.GetType().IsGenericType &&
                objectResult.Value.GetType().GetGenericTypeDefinition() == typeof(ApiResponse<>))
            {
                return;
            }

            // 3. 自動包裝為 ApiResponse<object>
            objectResult.Value = ApiResponse<object>.Ok(objectResult.Value);
        }
        // 若是單純呼叫 return Ok();（沒有帶資料）
        else if (context.Result is OkResult)
        {
            context.Result = new OkObjectResult(ApiResponse<object>.Ok(null));
        }
        // 注意：204 NoContentResult 依 HTTP 規範不可包含 Body，因此不進行包裝
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}