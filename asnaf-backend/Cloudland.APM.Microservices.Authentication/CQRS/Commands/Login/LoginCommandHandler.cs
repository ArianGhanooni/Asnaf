using System.Net;
using Cloudland.APM.DTO.Auth;
using Cloudland.APM.Microservices.Authentication.Services;
using Cloudland.APM.Models.Auth;
using Cloudland.APM.ShareObjects.Common;
using DNTCaptcha.Core;
using io.fusionauth;
using io.fusionauth.domain.api;
using MediatR;
using Microsoft.Extensions.Configuration;

namespace Cloudland.APM.Microservices.Authentication.CQRS.Commands.Login;

public class LoginCommandHandler(
    ICaptchaCryptoProvider captchaCryptoProvider,
    IFusionAuthAsyncClient fusionClient,
    IJwtService jwtService,
    IConfiguration configuration,
    ILogger<LoginCommandHandler> logger) : IRequestHandler<LoginCommand, LoginResult>
{
    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Model;

        // 1. اعتبارسنجی کپچا
        if (string.IsNullOrWhiteSpace(dto.CaptchaToken) || string.IsNullOrWhiteSpace(dto.CaptchaInput))
        {
            logger.LogWarning("Login failed: Captcha token or input is empty for user {User}", dto.UserName);
            return LoginResult.Fail(HttpStatusCode.BadRequest, "کد امنیتی را وارد نمایید.");
        }

        string? decryptedCaptcha;
        try
        {
            decryptedCaptcha = captchaCryptoProvider.Decrypt(dto.CaptchaToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Login failed: Captcha decryption error for user {User}", dto.UserName);
            return LoginResult.Fail(HttpStatusCode.BadRequest, "توکن امنیتی نامعتبر است.");
        }

        var normalizedInput = dto.CaptchaInput.Trim().NormalizeDigits();
        if (string.IsNullOrEmpty(decryptedCaptcha) ||
            !string.Equals(normalizedInput, decryptedCaptcha, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Login failed: Captcha mismatch for user {User}. Expected {Expected}, received {Received}", dto.UserName, decryptedCaptcha, normalizedInput);
            return LoginResult.Fail(HttpStatusCode.BadRequest, "کد امنیتی اشتباه است یا منقضی شده است.");
        }

        // 2. اعتبارسنجی Application_ID و Tenant_ID
        Guid appId;
        if (string.IsNullOrWhiteSpace(dto.ApplicationId) || !Guid.TryParse(dto.ApplicationId, out appId))
        {
            var defaultAppIdStr = configuration["FusionAuth:AsnafApplicationId"];
            if (!Guid.TryParse(defaultAppIdStr, out appId))
            {
                logger.LogWarning("Login failed: Invalid ApplicationId {AppId} for user {User}", dto.ApplicationId, dto.UserName);
                return LoginResult.Fail(HttpStatusCode.BadRequest, "Application ID ارسالی معتبر نمی‌باشد.");
            }
        }

        var expectedTenantIdStr = configuration["FusionAuth:TenantId"];
        if (Guid.TryParse(expectedTenantIdStr, out var expectedTenantId))
        {
            var appResponse = await fusionClient.RetrieveApplicationAsync(appId);
            if (!appResponse.WasSuccessful() || appResponse.successResponse?.application == null)
            {
                logger.LogWarning("Login failed: Application {AppId} not found in FusionAuth (Status {Status})", appId, appResponse.statusCode);
                return LoginResult.Fail(HttpStatusCode.BadRequest, "برنامه (Application) مورد نظر یافت نشد.");
            }

            var app = appResponse.successResponse.application;
            if (app.tenantId != expectedTenantId)
            {
                logger.LogWarning("Login failed: Application {AppId} tenant {Tenant} does not match expected {ExpectedTenant}", appId, app.tenantId, expectedTenantId);
                return LoginResult.Fail(HttpStatusCode.BadRequest, "برنامه (Application ID) مشخص شده متعلق به این سازمان (Tenant) نمی‌باشد.");
            }

            if (app.active != true)
            {
                logger.LogWarning("Login failed: Application {AppId} is inactive", appId);
                return LoginResult.Fail(HttpStatusCode.BadRequest, "برنامه (Application) مورد نظر غیرفعال است.");
            }
        }

        // 3. احراز هویت در FusionAuth
        var clientResponse = await fusionClient.LoginAsync(new LoginRequest
        {
            loginId = dto.UserName,
            password = dto.Password,
            applicationId = appId,
            noJWT = false,
            ipAddress = request.IpAddress
        });

        if (clientResponse == null || !clientResponse.WasSuccessful() || clientResponse.successResponse?.user == null)
        {
            if (clientResponse?.statusCode == 404)
            {
                logger.LogWarning("Login blocked: User {User} not found or deactivated in FusionAuth (404)", dto.UserName);
                return LoginResult.Fail(HttpStatusCode.Unauthorized, "نام کاربری و یا کلمه عبور اشتباه می‌باشد.");
            }
            logger.LogWarning("Login failed: FusionAuth invalid credentials for user {User} (status: {Status})", dto.UserName, clientResponse?.statusCode);
            return LoginResult.Fail(HttpStatusCode.Unauthorized, "نام کاربری و یا کلمه عبور اشتباه می‌باشد.");
        }

        // 4. بررسی وضعیت فعال بودن حساب کاربری و انطباق با نام کاربری اختصاص‌یافته
        var user = clientResponse.successResponse.user;
        if (!string.Equals(user.username, dto.UserName.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Login blocked: Login attempt with non-username identifier '{Input}' for user '{ActualUsername}'", dto.UserName, user.username);
            return LoginResult.Fail(HttpStatusCode.Unauthorized, "نام کاربری و یا کلمه عبور اشتباه می‌باشد.");
        }

        if (user.active != true)
        {
            logger.LogWarning("Login blocked: User {User} is deactivated in FusionAuth (active = false)", dto.UserName);
            return LoginResult.Fail(HttpStatusCode.Forbidden, "حساب کاربری شما غیرفعال شده است. لطفاً با مدیر سیستم تماس بگیرید.");
        }

        // 5. اعتبارسنجی نقش انتخاب‌شده (SelectedRole)
        var registration = user.registrations?.FirstOrDefault(q => q.applicationId == appId);
        var userRoles = registration?.roles?.ToArray() ?? [];
        var matchedRole = dto.SelectedRole?.Trim().ToLowerInvariant() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(dto.SelectedRole))
        {
            var selectedButton = dto.SelectedRole.Trim().ToLowerInvariant();

            var configRoles = configuration.GetSection($"Auth:RoleButtonMappings:{selectedButton}").Get<string[]>();
            var allowedRoles = (configRoles != null && configRoles.Length > 0)
                ? configRoles
                : selectedButton switch
                {
                    "admin" => ["admin"],
                    "room" => ["bossRoom", "room"],
                    "union" => ["union"],
                    "inspector" => ["roomInspector", "inspector"],
                    _ => [selectedButton]
                };

            var matchingUserRole = allowedRoles
                .Select(a => userRoles.FirstOrDefault(r => string.Equals(r, a, StringComparison.OrdinalIgnoreCase)))
                .FirstOrDefault(r => !string.IsNullOrEmpty(r));

            if (string.IsNullOrEmpty(matchingUserRole))
            {
                logger.LogWarning("Login failed: User {User} does not have any role allowed for button '{Button}'. User roles: {Roles}",
                    dto.UserName, selectedButton, string.Join(",", userRoles));
                return LoginResult.Fail(HttpStatusCode.Forbidden, "دسترسی غیرمجاز");
            }

            matchedRole = matchingUserRole;
        }
        else if (userRoles.Length > 0)
        {
            matchedRole = userRoles[0];
        }

        // 6. صدور توکن امنیتی JWT
        var loginModel = new LoginModel
        {
            applicationId = dto.ApplicationId,
            userName = dto.UserName,
            password = dto.Password,
            roles = userRoles
        };
        var accessToken = jwtService.GenerateSecurityToken(loginModel, user);
        var fullName = $"{user.firstName} {user.lastName}".Trim();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            fullName = user.fullName ?? dto.UserName;
        }

        var responseData = new LoginResponseDTO
        {
            Token = accessToken,
            UserName = dto.UserName.ToLower(),
            FullName = fullName,
            Role = matchedRole,
            UserId = user.id ?? Guid.Empty,
            Roles = userRoles
        };

        return LoginResult.Success(responseData);
    }
}
