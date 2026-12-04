using System.Text;
using Cloudland.APM.DataBaseContext;
using Cloudland.APM.Models.JWT;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Cloudland.APM.Microservices.AppManagement.Extensions;

public static class JwtExtensions
{
    public static void AddJwtAuthentication(this IServiceCollection services, IConfiguration config)
    {
        var jwtSettings = config.GetSection("JwtSettings").Get<JwtSettings>();
        var secretKey = Encoding.UTF8.GetBytes(jwtSettings!.SecretKey!);

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        });
        services.AddAuthentication().AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(secretKey)
            };
            
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Headers["Authorization"].FirstOrDefault();
                    if (!string.IsNullOrEmpty(accessToken) && accessToken.StartsWith("Bearer "))
                    {
                        context.Token = accessToken["Bearer ".Length..].Trim();
                    }
                    else if (context.Request.Cookies.ContainsKey("jwt_token")) 
                    {
                        context.Token = context.Request.Cookies["jwt_token"];
                    }
                    return Task.CompletedTask;
                },
                OnTokenValidated = async context =>
                {
                    var db = context.HttpContext.RequestServices.GetService<APMDBContext>();
                    if (db != null)
                    {
                        var sidClaim = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.Sid)?.Value
                                      ?? context.Principal?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value;

                        if (Guid.TryParse(sidClaim, out var fusionUserId))
                        {
                            var profile = await db.BaseProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.FusionUserId == fusionUserId);
                            if (profile != null && profile.Disabled)
                            {
                                context.Fail("حساب کاربری شما غیرفعال شده است.");
                            }
                        }
                    }
                }
            };
        });
        services.AddAuthorization(o => { o.AddPolicy("ApiTesterPolicy", b => b.RequireRole("admin")); });
    }
}