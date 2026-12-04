using Cloudland.Asnaf.Microservice.Extensions;
using io.fusionauth;
using io.fusionauth.domain;
using io.fusionauth.domain.api;
using io.fusionauth.domain.api.user;
using io.fusionauth.domain.search;
using Microsoft.Extensions.Options;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class UnionIdentityService(
    IFusionAuthAsyncClient fusionAuthClient,
    IOptions<FusionAuthOptions> fusionOptions,
    ILogger<UnionIdentityService> logger) : IUnionIdentityService
{
    private Guid GetAsnafAppId()
    {
        if (!Guid.TryParse(fusionOptions.Value.AsnafApplicationId, out var appId) || appId == Guid.Empty)
        {
            throw new InvalidOperationException("Configuration 'FusionAuth:AsnafApplicationId' is missing or invalid in .env.");
        }
        return appId;
    }

    private static string NormalizeRoleName(string roleName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roleName);
        return roleName.Trim().ToLowerInvariant();
    }

    public static string? ResolvePrimaryRole(IEnumerable<string>? roles)
    {
        if (roles == null) return null;
        var list = roles.Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim()).ToList();
        if (list.Any(r => string.Equals(r, "bossRoom", StringComparison.OrdinalIgnoreCase))) return "bossRoom";
        if (list.Any(r => string.Equals(r, "admin", StringComparison.OrdinalIgnoreCase))) return "admin";
        if (list.Any(r => string.Equals(r, "roomInspector", StringComparison.OrdinalIgnoreCase) || string.Equals(r, "inspectorRoom", StringComparison.OrdinalIgnoreCase))) return "roomInspector";
        if (list.Any(r => string.Equals(r, "room", StringComparison.OrdinalIgnoreCase))) return "room";
        if (list.Any(r => string.Equals(r, "union", StringComparison.OrdinalIgnoreCase))) return "union";
        if (list.Any(r => string.Equals(r, "inspector", StringComparison.OrdinalIgnoreCase))) return "inspector";
        return list.FirstOrDefault();
    }

    public static string ResolvePersianRoleTitle(string? roleKey)
    {
        return roleKey?.Trim().ToLowerInvariant() switch
        {
            "admin" => "مدیر سامانه",
            "bossroom" => "مدیر اتاق اصناف",
            "room" or "general" => "کاربر اتاق اصناف",
            "roominspector" or "inspectorroom" => "بازرس اتاق اصناف",
            "union" => "کاربر اتحادیه",
            "inspector" => "بازرسان افتخاری",
            _ => "کاربر سامانه"
        };
    }

    public async Task<Dictionary<Guid, FusionUserInfo>> GetAllFusionUsersAsync()
    {
        var map = new Dictionary<Guid, FusionUserInfo>();
        try
        {
            var appId = GetAsnafAppId();
            var resp = await fusionAuthClient.SearchUsersByQueryAsync(new SearchRequest
            {
                search = new UserSearchCriteria
                {
                    queryString = "*",
                    startRow = 0,
                    numberOfResults = 2000
                }
            });

            if (resp.WasSuccessful() && resp.successResponse?.users != null)
            {
                foreach (var fu in resp.successResponse.users)
                {
                    if (fu.id.HasValue)
                    {
                        var username = fu.username ?? fu.uniqueUsername ?? string.Empty;
                        var reg = fu.registrations?.FirstOrDefault(r => r.applicationId == appId);
                        var role = ResolvePrimaryRole(reg?.roles);
                        map[fu.id.Value] = new FusionUserInfo(username, role);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to retrieve users from FusionAuth; falling back to empty values.");
        }

        return map;
    }

    public async Task<Dictionary<Guid, string>> GetAllFusionUsernamesAsync()
    {
        var users = await GetAllFusionUsersAsync();
        return users.ToDictionary(k => k.Key, v => v.Value.Username);
    }

    public async Task<Guid> CreateOrRegisterUnionUserAsync(
        string username,
        string firstName,
        string lastName,
        string phoneNumber,
        string password,
        string roleName,
        bool isActive)
    {
        var appId = GetAsnafAppId();
        var normalizedRole = NormalizeRoleName(roleName);
        var fullName = $"{firstName} {lastName}".Trim();

        var existingLookup = await fusionAuthClient.RetrieveUserByLoginIdAsync(username);
        if (existingLookup.WasSuccessful() && existingLookup.successResponse?.user?.id.HasValue == true)
        {
            throw new InvalidOperationException($"نام کاربری «{username}» قبلاً در سامانه احراز هویت ثبت شده است.");
        }

        var fuUser = new User
        {
            username = username,
            mobilePhone = phoneNumber,
            firstName = firstName,
            lastName = lastName,
            fullName = fullName,
            password = password,
            active = isActive,
            registrations =
            [
                new UserRegistration
                {
                    applicationId = appId,
                    roles = [normalizedRole],
                    username = username
                }
            ]
        };

        var createResp = await fusionAuthClient.CreateUserAsync(null, new UserRequest { user = fuUser });
        if (!createResp.WasSuccessful() || createResp.successResponse?.user?.id is not { } createdId)
        {
            var errorText = createResp.errorResponse?.ToString() ?? $"FusionAuth HTTP {createResp.statusCode}";
            logger.LogError("FusionAuth CreateUserAsync failed for {Username}: {Error}", username, errorText);
            throw new InvalidOperationException("خطا در ایجاد حساب کاربری در سرویس احراز هویت (FusionAuth). ممکن است رمز عبور ضعیف باشد یا نام کاربری تکراری باشد.");
        }

        var regResp = await fusionAuthClient.RegisterAsync(createdId, new RegistrationRequest
        {
            registration = new UserRegistration
            {
                applicationId = appId,
                roles = [normalizedRole],
                username = username
            }
        });

        if (!regResp.WasSuccessful())
        {
            logger.LogWarning("FusionAuth RegisterAsync returned {Status} for user {UserId}", regResp.statusCode, createdId);
        }

        if (!isActive)
        {
            await fusionAuthClient.DeactivateUserAsync(createdId);
        }

        return createdId;
    }

    public async Task UpdateUnionUserAsync(
        Guid fusionUserId,
        string username,
        string firstName,
        string lastName,
        string phoneNumber,
        string? newPassword,
        string roleName,
        bool isActive)
    {
        if (fusionUserId == Guid.Empty) return;

        var appId = GetAsnafAppId();
        var normalizedRole = NormalizeRoleName(roleName);

        var existingResp = await fusionAuthClient.RetrieveUserAsync(fusionUserId);
        if (!existingResp.WasSuccessful() || existingResp.successResponse?.user == null)
        {
            logger.LogWarning("FusionAuth user {FusionUserId} not found during update.", fusionUserId);
            return;
        }

        var user = existingResp.successResponse.user;
        user.username = username;
        user.firstName = firstName;
        user.lastName = lastName;
        user.fullName = $"{firstName} {lastName}".Trim();
        user.mobilePhone = phoneNumber;
        user.active = isActive;

        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            user.password = newPassword;
        }

        var updateResp = await fusionAuthClient.UpdateUserAsync(fusionUserId, new UserRequest { user = user });
        if (!updateResp.WasSuccessful())
        {
            logger.LogError("FusionAuth UpdateUserAsync failed for {FusionUserId}: {Status}", fusionUserId, updateResp.statusCode);
            throw new InvalidOperationException("خطا در بروزرسانی اطلاعات کاربر در سرویس احراز هویت.");
        }

        var registrationReq = new RegistrationRequest
        {
            registration = new UserRegistration
            {
                applicationId = appId,
                roles = [normalizedRole],
                username = username
            }
        };

        var regLookup = await fusionAuthClient.RetrieveRegistrationAsync(fusionUserId, appId);
        if (regLookup.WasSuccessful() && regLookup.successResponse?.registration != null)
        {
            var regUpdateResp = await fusionAuthClient.UpdateRegistrationAsync(fusionUserId, registrationReq);
            if (!regUpdateResp.WasSuccessful())
            {
                logger.LogWarning("FusionAuth UpdateRegistrationAsync returned {Status} for {FusionUserId}", regUpdateResp.statusCode, fusionUserId);
            }
        }
        else
        {
            await fusionAuthClient.RegisterAsync(fusionUserId, registrationReq);
        }

        await SetUserActiveStateAsync(fusionUserId, isActive);
    }

    public async Task SetUserActiveStateAsync(Guid fusionUserId, bool isActive)
    {
        if (fusionUserId == Guid.Empty) return;

        try
        {
            if (isActive)
                await fusionAuthClient.ReactivateUserAsync(fusionUserId);
            else
                await fusionAuthClient.DeactivateUserAsync(fusionUserId);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to update active state in FusionAuth for {FusionUserId}", fusionUserId);
        }
    }

    public async Task DeleteOrUnregisterUnionUserAsync(Guid fusionUserId, bool deleteWholeAccount)
    {
        if (fusionUserId == Guid.Empty) return;

        var appId = GetAsnafAppId();
        try
        {
            if (deleteWholeAccount)
            {
                var delResp = await fusionAuthClient.DeleteUserAsync(fusionUserId);
                if (!delResp.WasSuccessful())
                {
                    logger.LogWarning("FusionAuth DeleteUserAsync returned {Status} for {FusionUserId}", delResp.statusCode, fusionUserId);
                }
            }
            else
            {
                await fusionAuthClient.DeleteRegistrationWithRequestAsync(fusionUserId, appId, null);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to delete/unregister FusionAuth user {FusionUserId}", fusionUserId);
        }
    }
}
