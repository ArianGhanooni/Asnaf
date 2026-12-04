using System.Reflection;
using Serilog;
using Serilog.Debugging;

namespace Cloudland.Asnaf.Microservice.Extensions;

public static class SerilogExtensions
{
    public static void AddSerilog(this WebApplicationBuilder builder)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var configuration = builder.Configuration;
        var appName = Assembly.GetExecutingAssembly().GetName().Name?.ToLower().Replace(".", "-") ?? "cloudland-asnaf-microservice";

        SelfLog.Enable(Console.Error);

        Log.Logger = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithProperty("Environment", environment)
            .Enrich.WithProperty("Application", appName)
            .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
            .ReadFrom.Configuration(configuration)
            .CreateLogger();

        builder.Host.UseSerilog();
    }
}

