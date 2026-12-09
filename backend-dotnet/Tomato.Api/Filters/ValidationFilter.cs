using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Api.Filters;

public sealed class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var arg in context.ActionArguments.Values)
        {
            if (arg is null)
            {
                continue;
            }
            var validatorType = typeof(IValidator<>).MakeGenericType(arg.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is IValidator validator)
            {
                var validationContext = new ValidationContext<object>(arg);
                var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);
                if (!result.IsValid)
                {
                    var message = string.Join("; ", result.Errors.Select(e => e.ErrorMessage).Distinct());
                    var errorResponse = new ApiErrorResponse
                    {
                        Success = false,
                        Status = "fail",
                        Message = message
                    };
                    context.Result = new BadRequestObjectResult(errorResponse);
                    return;
                }
            }
        }

        await next();
    }
}
