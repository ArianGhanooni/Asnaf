using Exceptionless;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Cloudland.Asnaf.Microservice.Extensions;

internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Unhandled exception in Asnaf microservice: {Message}", exception.Message);

        var (statusCode, title, detail) = exception switch
        {
            ValidationException vex => (
                StatusCodes.Status400BadRequest,
                "خطای اعتبارسنجی داده‌ها",
                string.Join(" | ", vex.Errors.Select(e => e.ErrorMessage).Distinct())
            ),
            ArgumentException argEx => (
                StatusCodes.Status400BadRequest,
                "درخواست نامعتبر",
                argEx.Message
            ),
            InvalidOperationException invEx => (
                StatusCodes.Status400BadRequest,
                "خطای منطق عملیات",
                invEx.Message
            ),
            KeyNotFoundException notFoundEx => (
                StatusCodes.Status404NotFound,
                "مورد درخواستی یافت نشد",
                notFoundEx.Message
            ),
            UnauthorizedAccessException unauthEx => (
                StatusCodes.Status403Forbidden,
                "عدم دسترسی مجاز",
                unauthEx.Message
            ),
            _ => (
                StatusCodes.Status500InternalServerError,
                "خطای داخلی سرور",
                exception.Message
            )
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail
        };

        httpContext.Response.StatusCode = statusCode;
        var eventBuilder = exception.ToExceptionless()
            .SetProperty("StatusCode", statusCode)
            .SetProperty("RequestPath", httpContext.Request.Path.Value ?? string.Empty)
            .SetProperty("RequestMethod", httpContext.Request.Method)
            .SetProperty("ErrorDetail", detail);

        if (statusCode < 500)
        {
            eventBuilder.AddTags("handled-4xx");
        }

        eventBuilder.Submit();

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }
}

