using System.IO.Compression;
using System.Reflection;
using Asp.Versioning;
using Cloudland.APM.DataBaseContext;
using Cloudland.APM.Models.Configuration;
using Cloudland.APM.Models.JWT;
using Cloudland.APM.Repository;
using Cloudland.Asnaf.Mapper.Profiles;
using Cloudland.Asnaf.Microservice.ActionFilters;
using Cloudland.Asnaf.Microservice.CQRS.Behaviours;
using Cloudland.Asnaf.Microservice.Extensions;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository;
using EntityFrameworkCore.Repository.Extensions;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Extensions;
using Exceptionless;
using FluentValidation;
using io.fusionauth;
using MediatR;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Newtonsoft.Json;
using Scalar.AspNetCore;
using HealthChecks.UI.Client;

EnvLoader.Load();
var builder = WebApplication.CreateBuilder(args);

var configuredUrls = Environment.GetEnvironmentVariable("Urls__Asnaf")
    ?? builder.Configuration.GetValue<string>("Urls:Asnaf")
    ?? builder.Configuration.GetValue<string>("Urls__Asnaf");
if (string.IsNullOrWhiteSpace(configuredUrls))
{
    throw new InvalidOperationException("Configuration 'Urls__Asnaf' is required in .env for Cloudland.Asnaf.Microservice.");
}
builder.WebHost.UseUrls(configuredUrls);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var configuration = builder.Configuration;

// Fail-fast configuration validation from .env
var fusionOptions = configuration.GetSection(FusionAuthOptions.SectionName).Get<FusionAuthOptions>();
if (fusionOptions == null ||
    string.IsNullOrWhiteSpace(fusionOptions.APIKEY) ||
    string.IsNullOrWhiteSpace(fusionOptions.AuthURL) ||
    string.IsNullOrWhiteSpace(fusionOptions.AsnafApplicationId))
{
    throw new InvalidOperationException("FusionAuth configuration (APIKEY, AuthURL, AsnafApplicationId) is required in .env.");
}

var lookupOptions = configuration.GetSection(AsnafLookupOptions.SectionName).Get<AsnafLookupOptions>();
if (lookupOptions == null ||
    string.IsNullOrWhiteSpace(lookupOptions.UnionCategoryRootCode) ||
    string.IsNullOrWhiteSpace(lookupOptions.UnionUserRoleRootCode))
{
    throw new InvalidOperationException("AsnafLookups configuration (UnionCategoryRootCode, UnionUserRoleRootCode) is required in .env.");
}

builder.Services.Configure<FusionAuthOptions>(configuration.GetSection(FusionAuthOptions.SectionName));
builder.Services.Configure<AsnafLookupOptions>(configuration.GetSection(AsnafLookupOptions.SectionName));
builder.Services.Configure<NeshanOptions>(configuration.GetSection(NeshanOptions.SectionName));
builder.Services.Configure<JwtSettings>(configuration.GetSection("JwtSettings"));

var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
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

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(@"DataProtectionKeys/"))
    .SetApplicationName("ASNAF")
    .SetDefaultKeyLifetime(TimeSpan.FromDays(14));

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

builder.Services.AddJwtAuthentication(configuration);
builder.Services.AddAutoMapper(config =>
{
    config.AddProfile<AsnafProfiles>();
});
var redisConnection =
    Environment.GetEnvironmentVariable("Redis__ConnectionString")
    ?? configuration["Redis:ConnectionString"]
    ?? configuration["Redis:Configuration"];
var redisHost =
    Environment.GetEnvironmentVariable("Redis__Host")
    ?? configuration["Redis:Host"];

if (!string.IsNullOrWhiteSpace(redisConnection))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
        options.InstanceName = "ASNAF-MICROSERVICE:";
    });
}
else if (!string.IsNullOrWhiteSpace(redisHost))
{
    var redisPort = int.TryParse(
        Environment.GetEnvironmentVariable("Redis__Port") ?? configuration["Redis:Port"],
        out var parsedPort)
        ? parsedPort
        : 6379;
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.ConfigurationOptions = new StackExchange.Redis.ConfigurationOptions
        {
            ClientName = "ASNAF-MICROSERVICE",
            AbortOnConnectFail = false,
            EndPoints = { { redisHost.Trim(), redisPort } }
        };
    });
}
else
{
    builder.Services.AddDistributedMemoryCache();
}
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
builder.Services.AddAssemblyValidators(Assembly.GetExecutingAssembly());

builder.Services.AddDbContext<APMDBContext>();
builder.Services.AddScoped<DbContext, APMDBContext>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddUnitOfWork();

builder.Services.AddRepository<IRepository<Union>, Repository<Union>>();
builder.Services.AddRepository<IRepository<UserUnion>, Repository<UserUnion>>();
builder.Services.AddRepository<IRepository<UserInspector>, Repository<UserInspector>>();
builder.Services.AddRepository<IRepository<BaseProfile>, Repository<BaseProfile>>();
builder.Services.AddRepository<IRepository<Shop>, Repository<Shop>>();
builder.Services.AddRepository<IRepository<Mission>, Repository<Mission>>();
builder.Services.AddRepository<IRepository<MissionAllowedNeighborhood>, Repository<MissionAllowedNeighborhood>>();
builder.Services.AddRepository<IRepository<Trace>, Repository<Trace>>();
builder.Services.AddRepository<IRepository<Transaction>, Repository<Transaction>>();
builder.Services.AddRepository<IRepository<Cloudland.APM.Models.Constant>, Repository<Cloudland.APM.Models.Constant>>();
builder.Services.AddRepository<IRepository<UserRoom>, Repository<UserRoom>>();
builder.Services.AddRepository<IRepository<UserAdmin>, Repository<UserAdmin>>();

builder.Services.AddTransient<IFusionAuthAsyncClient>(_ =>
    new FusionAuthClient(
        fusionOptions.APIKEY,
        fusionOptions.AuthURL,
        fusionOptions.TenantId));

builder.Services.AddScoped<IUnionIdentityService, UnionIdentityService>();
builder.Services.AddScoped<IUnionAccessGuard, UnionAccessGuard>();
builder.Services.AddScoped<IUnionUserRoleResolver, UnionUserRoleResolver>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<IAsnafLookupService, AsnafLookupService>();
builder.Services.AddHttpClient<INeshanProxyService, NeshanProxyService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHttpClient<IMelipayamakSmsService, MelipayamakSmsService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddScoped<IFuzzyRiskConfigProvider, FuzzyRiskConfigProvider>();
builder.Services.AddScoped<IFuzzyRiskEngineService, FuzzyRiskEngineService>();
builder.Services.AddAsnafElasticsearch(configuration);
builder.Services.AddScoped<IMissionSearchService, MissionSearchService>();
builder.Services.AddSingleton<IInspectorLocationHistoryService, InspectorLocationHistoryService>();

builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
foreach (var result in AssemblyScanner.FindValidatorsInAssembly(typeof(Program).Assembly))
{
    builder.Services.AddScoped(result.InterfaceType, result.ValidatorType);
}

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
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();
builder.Services.AddOutputCache(options =>
{
    options.AddBasePolicy(policy => policy.Expire(TimeSpan.FromMinutes(10)));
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

builder.Services.AddControllers(options =>
    {
        options.Filters.Add<LogRequestResponseFilter>();
    })
    .AddNewtonsoftJson(x =>
        x.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();
app.UseForwardedHeaders();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(opt => { opt.RouteTemplate = "openapi/{documentName}.json"; });
    app.MapScalarApiReference(opt =>
    {
        opt.Title = "Cloudland Asnaf Domain Microservice API";
        opt.Theme = ScalarTheme.Mars;
        opt.DefaultHttpClient = new KeyValuePair<ScalarTarget, ScalarClient>(ScalarTarget.Http, ScalarClient.Http11);
    });
}

app.UseCors();
app.UseResponseCompression();
app.UseResponseCaching();
app.UseExceptionless();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/api/health", new HealthCheckOptions
{
    Predicate = _ => true,
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
app.MapOpenApi()
    .RequireAuthorization("ApiTesterPolicy")
    .CacheOutput();
app.MapControllers();
await InspectionReasonsSeeder.EnsureSyncedAsync(app.Services, app.Logger);
app.Run();
