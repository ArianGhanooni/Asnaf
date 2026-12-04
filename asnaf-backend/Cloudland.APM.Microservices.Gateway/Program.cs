using System.IO.Compression;
using Asp.Versioning;
using AspNetCoreRateLimit;
using Exceptionless;
using Cloudland.APM.Microservices.Gateway.ActionFilters;
using Cloudland.APM.Microservices.Gateway.Extensions;
using Cloudland.APM.Models.JWT;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.OpenApi;
using Ocelot.DependencyInjection;
using Cloudland.APM.Models.Configuration;
using Ocelot.Middleware;
using Ocelot.Provider.Polly;
using Scalar.AspNetCore;

EnvLoader.Load();
var builder = WebApplication.CreateBuilder(args);
var configuredUrls = Environment.GetEnvironmentVariable("Urls__Gateway")
    ?? builder.Configuration.GetValue<string>("Urls:Gateway")
    ?? builder.Configuration.GetValue<string>("Urls__Gateway");
if (string.IsNullOrWhiteSpace(configuredUrls))
{
    throw new InvalidOperationException("Urls__Gateway is required in .env file.");
}
builder.WebHost.UseUrls(configuredUrls);

// Dynamic In-Memory substitution for ocelot.json from .env
var authHost = builder.Configuration.GetValue<string>("Services:Authentication:Host") ?? "localhost";
var authPort = builder.Configuration.GetValue<string>("Services:Authentication:Port");
var appMgmtHost = builder.Configuration.GetValue<string>("Services:AppManagement:Host") ?? "localhost";
var appMgmtPort = builder.Configuration.GetValue<string>("Services:AppManagement:Port");
var asnafHost = builder.Configuration.GetValue<string>("Services:Asnaf:Host") ?? "localhost";
var asnafPort = builder.Configuration.GetValue<string>("Services:Asnaf:Port");
var storageHost = builder.Configuration.GetValue<string>("Services:Storage:Host") ?? "localhost";
var storagePort = builder.Configuration.GetValue<string>("Services:Storage:Port") ?? "20002";

if (string.IsNullOrWhiteSpace(authPort) || string.IsNullOrWhiteSpace(appMgmtPort) || string.IsNullOrWhiteSpace(asnafPort))
{
    throw new InvalidOperationException("Services:Authentication:Port, Services:AppManagement:Port, and Services:Asnaf:Port are required in .env for Gateway routing.");
}

var ocelotTemplate = File.ReadAllText("ocelot.json");
var renderedOcelot = ocelotTemplate
    .Replace("${AUTH_SERVICE_HOST}", authHost)
    .Replace("${AUTH_SERVICE_PORT}", authPort)
    .Replace("${APPMGMT_SERVICE_HOST}", appMgmtHost)
    .Replace("${APPMGMT_SERVICE_PORT}", appMgmtPort)
    .Replace("${ASNAF_SERVICE_HOST}", asnafHost)
    .Replace("${ASNAF_SERVICE_PORT}", asnafPort)
    .Replace("${STORAGE_SERVICE_HOST}", storageHost)
    .Replace("${STORAGE_SERVICE_PORT}", storagePort);

var ocelotStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(renderedOcelot));
builder.Configuration.AddJsonStream(ocelotStream);
var configuration = builder.Configuration;

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
Console.WriteLine($"[CORS] Gateway Configured Allowed Origins: {(allowedOrigins != null && allowedOrigins.Length > 0 ? string.Join(", ", allowedOrigins) : "NONE / AllowAnyOrigin")}");

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .AllowAnyHeader()
            .AllowAnyMethod();
        if (allowedOrigins != null && allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins).AllowCredentials();
        }
        else
        {
            policy.AllowAnyOrigin();
        }
    });
});

builder.AddSerilog();


builder.Services.AddMemoryCache();

builder.Services.AddInMemoryRateLimiting();

builder.Services.AddResponseCaching();
builder.Services.Configure<GzipCompressionProviderOptions>(options => { options.Level = CompressionLevel.Optimal; });
builder.Services.Configure<BrotliCompressionProviderOptions>(options => { options.Level = CompressionLevel.Optimal; });
builder.Services.AddResponseCompression(action =>
{
    action.Providers.Add<BrotliCompressionProvider>();
    action.Providers.Add<GzipCompressionProvider>();
});

builder.Services.AddSwaggerGen(opt =>
{
    opt.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        BearerFormat = "JWT",
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer"
    });
    opt.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference("Bearer", document),
            []
        }
    });
});
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = ApiVersionReader.Combine(
        new QueryStringApiVersionReader("version"),
        new UrlSegmentApiVersionReader(),
        new HeaderApiVersionReader("X-API-Version"),
        new MediaTypeApiVersionReader("version")
    );
});
builder.Services.AddJwtAuthentication(configuration);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOcelot(configuration).AddPolly();
builder.Services.AddHealthChecks();
builder.Services.AddExceptionless(options =>
{
    var apiKey = configuration["Exceptionless:ApiKey"];
    options.ApiKey = string.IsNullOrWhiteSpace(apiKey)
        ? "oPeBhIG9Ce3j78AAhZziBUrWkDNBxrXMq6uFhSsf"
        : apiKey;
    var serverUrl = configuration["Exceptionless:ServerUrl"];
    options.ServerUrl = string.IsNullOrWhiteSpace(serverUrl)
        ? "https://log.ailand.ai"
        : serverUrl;
});

builder.Services.AddOpenApi();
builder.Services.AddOutputCache(options =>
{
    options.AddBasePolicy(policy => policy.Expire(TimeSpan.FromMinutes(10)));
});


builder.Services.Configure<KestrelServerOptions>(options => { options.Limits.MaxRequestBodySize = int.MaxValue; });

builder.Services.Configure<FormOptions>(x =>
{
    x.ValueLengthLimit = int.MaxValue;
    x.MultipartBodyLengthLimit = int.MaxValue;
    x.MultipartHeadersLengthLimit = int.MaxValue;
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

builder.Services.AddHttpClient<IpApiClient>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();
builder.Services.AddControllers(options =>
{
    options.Filters.Add<LogRequestResponseFilter>();
});


var app = builder.Build();
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(opt => { opt.RouteTemplate = "openapi/{documentName}.json"; });
    app.MapScalarApiReference(opt =>
    {
        opt.Title = "SEEN Platform Gateway API";
        opt.Theme = ScalarTheme.Mars;
        opt.DefaultHttpClient = new KeyValuePair<ScalarTarget, ScalarClient>(ScalarTarget.Http, ScalarClient.Http11);
    });
}

app.UseCors();
app.UseExceptionless();
app.UseWebSockets();

app.UseRouting();
app.MapHealthChecks("/gateway-service-status", new HealthCheckOptions());
app.UseAuthentication();
app.UseAuthorization();
app.MapOpenApi()
    .RequireAuthorization("ApiTesterPolicy")
    .CacheOutput();
app.MapControllers();
await app.UseOcelot();
await app.RunAsync();