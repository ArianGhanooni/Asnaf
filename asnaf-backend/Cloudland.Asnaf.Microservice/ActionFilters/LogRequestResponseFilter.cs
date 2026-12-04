using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Cloudland.Asnaf.Microservice.ActionFilters;

public sealed class LogRequestResponseFilter(ILogger<LogRequestResponseFilter> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var stopwatch = Stopwatch.StartNew();
        var ipAddress = context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "N/A";
        var controllerName = (context.ActionDescriptor as ControllerActionDescriptor)?.ControllerName;
        var actionName = (context.ActionDescriptor as ControllerActionDescriptor)?.ActionName;

        logger.LogInformation(
            "Incoming Request: IP={IpAddress} to {ControllerName}.{ActionName} at {Timestamp}",
            ipAddress,
            controllerName,
            actionName,
            DateTime.UtcNow);

        await next();

        stopwatch.Stop();
        logger.LogInformation(
            "Outgoing Response: IP={IpAddress} from {ControllerName}.{ActionName} | Duration: {Duration}ms at {Timestamp}",
            ipAddress,
            controllerName,
            actionName,
            stopwatch.ElapsedMilliseconds,
            DateTime.UtcNow);
    }
}

