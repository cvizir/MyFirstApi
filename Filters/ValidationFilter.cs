using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MyFirstApi.Filters;

public class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        // 1. 逐一檢查進入 Controller 的所有參數（例如 CreateProductRequest）
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            // 2. 動態組合對應的 IValidator<參數型別> 並從 DI 容器取得實例
            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is IValidator validator)
            {
                // 3. 執行非同步驗證
                var validationContext = new ValidationContext<object>(argument);
                var result = await validator.ValidateAsync(
                    validationContext,
                    context.HttpContext.RequestAborted);

                // 4. 驗證失敗直接拋出例外，交由 GlobalExceptionHandler 統一回傳 400 與 errorCode
                if (!result.IsValid)
                {
                    throw new ValidationException(result.Errors);
                }
            }
        }

        // 5. 所有參數皆通過驗證，繼續執行 Controller 方法
        await next();
    }
}