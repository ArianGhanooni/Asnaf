using AutoMapper;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.Extensions;
using Cloudland.Asnaf.Models;
using io.fusionauth;
using io.fusionauth.domain;
using io.fusionauth.domain.api;
using Microsoft.Extensions.Options;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class UserProfileService(
    IFusionAuthAsyncClient fusionAuthClient,
    IOptions<FusionAuthOptions> fusionOptions,
    IMapper mapper,
    ILogger<UserProfileService> logger) : IUserProfileService
{
    public async Task<UserProfileDTO> BuildUserProfileDtoAsync(
        BaseProfile profile,
        IEnumerable<string> tokenRoles,
        string? fallbackUsername,
        CancellationToken cancellationToken)
    {
        var fuUser = await TryGetFusionUserAsync(profile.FusionUserId);
        var dto = mapper.Map<UserProfileDTO>(profile);

        dto.Username = fuUser?.username
            ?? fuUser?.uniqueUsername
            ?? fallbackUsername
            ?? string.Empty;
        dto.Email = fuUser?.email ?? string.Empty;
        dto.IsActive = !profile.Disabled && (fuUser?.active ?? true);

        if (string.IsNullOrWhiteSpace(dto.PhoneNumber) && !string.IsNullOrWhiteSpace(fuUser?.mobilePhone))
        {
            dto.PhoneNumber = fuUser.mobilePhone;
        }

        if (string.IsNullOrWhiteSpace(dto.FullName))
        {
            dto.FullName = !string.IsNullOrWhiteSpace(profile.title)
                ? profile.title.Trim()
                : (fuUser?.fullName ?? dto.Username);
        }

        var (roleKey, roleTitle, orgName, unionId) = ResolveRoleMetadata(profile, tokenRoles, fuUser);
        dto.RoleKey = roleKey;
        dto.RoleTitle = roleTitle;
        dto.OrganizationName = orgName;
        dto.UnionId = unionId;

        return dto;
    }

    public async Task UpdateFusionUserProfileAsync(
        Guid fusionUserId,
        string firstName,
        string lastName,
        string phoneNumber,
        CancellationToken cancellationToken)
    {
        if (fusionUserId == Guid.Empty) return;

        var existingResp = await fusionAuthClient.RetrieveUserAsync(fusionUserId);
        if (!existingResp.WasSuccessful() || existingResp.successResponse?.user == null)
        {
            logger.LogWarning("FusionAuth user {FusionUserId} not found during profile update.", fusionUserId);
            return;
        }

        var fuUser = existingResp.successResponse.user;
        fuUser.firstName = firstName;
        fuUser.lastName = lastName;
        fuUser.fullName = $"{firstName} {lastName}".Trim();
        fuUser.mobilePhone = phoneNumber;

        var updateResp = await fusionAuthClient.UpdateUserAsync(fusionUserId, new UserRequest { user = fuUser });
        if (!updateResp.WasSuccessful())
        {
            logger.LogError("FusionAuth UpdateUserAsync failed for profile {FusionUserId}: {Status}", fusionUserId, updateResp.statusCode);
            throw new InvalidOperationException("خطا در بروزرسانی اطلاعات کاربر در سرویس احراز هویت.");
        }
    }

    private async Task<User?> TryGetFusionUserAsync(Guid fusionUserId)
    {
        if (fusionUserId == Guid.Empty) return null;

        try
        {
            var resp = await fusionAuthClient.RetrieveUserAsync(fusionUserId);
            return resp.WasSuccessful() ? resp.successResponse?.user : null;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to retrieve FusionAuth user {FusionUserId}; falling back to database profile.", fusionUserId);
            return null;
        }
    }

    private (string RoleKey, string RoleTitle, string OrgName, Guid? UnionId) ResolveRoleMetadata(
        BaseProfile profile,
        IEnumerable<string> tokenRoles,
        User? fuUser)
    {
        // 1. First priority: Read roles from FusionAuth registrations
        List<string> candidateRoles = [];
        if (fuUser?.registrations != null && fuUser.registrations.Count > 0)
        {
            Guid.TryParse(fusionOptions.Value.AsnafApplicationId, out var appId);
            var reg = (appId != Guid.Empty
                ? fuUser.registrations.FirstOrDefault(r => r.applicationId == appId)
                : null) ?? fuUser.registrations.FirstOrDefault();
            if (reg?.roles != null && reg.roles.Count > 0)
            {
                candidateRoles.AddRange(reg.roles);
            }
        }

        // 2. Second priority: Roles present in the authenticated JWT token (which also came from FusionAuth)
        if (tokenRoles != null)
        {
            candidateRoles.AddRange(tokenRoles);
        }

        // 3. Resolve primary role key from FusionAuth candidate roles
        var resolvedRole = UnionIdentityService.ResolvePrimaryRole(candidateRoles);

        // 4. Fallback to database entity relationship if FusionAuth had no explicit role assigned
        if (string.IsNullOrWhiteSpace(resolvedRole))
        {
            if (profile.UserAdmin is { hidden: false })
            {
                resolvedRole = "admin";
            }
            else if (profile.UserRoom is { hidden: false })
            {
                var isBossRoom = string.Equals(profile.UserRoom.desc, "bossRoom", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(profile.UserRoom.desc, "bossroom", StringComparison.OrdinalIgnoreCase);
                var isRoomInspector = string.Equals(profile.UserRoom.desc, "roomInspector", StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(profile.UserRoom.desc, "inspectorroom", StringComparison.OrdinalIgnoreCase);

                resolvedRole = isBossRoom ? "bossRoom" : (isRoomInspector ? "roomInspector" : "room");
            }
            else if (profile.UserUnion is { hidden: false })
            {
                resolvedRole = "union";
            }
            else if (profile.UserInspector is { hidden: false })
            {
                resolvedRole = "inspector";
            }
            else
            {
                resolvedRole = "room";
            }
        }

        // 5. Always map role to standard official Persian title
        var roleTitle = UnionIdentityService.ResolvePersianRoleTitle(resolvedRole);

        // 6. Resolve Organization & UnionId
        var normalizedKey = resolvedRole.Trim().ToLowerInvariant();
        string orgName;
        Guid? unionId = null;

        if (normalizedKey == "union")
        {
            orgName = profile.UserUnion?.Union?.OfficialName ?? "اتحادیه صنفی اهواز";
            unionId = profile.UserUnion?.UnionId;
        }
        else if (normalizedKey == "inspector")
        {
            orgName = profile.UserInspector?.Union?.OfficialName ?? "واحد بازرسی و نظارت اتاق اصناف";
            unionId = profile.UserInspector?.UnionId;
        }
        else if (normalizedKey == "admin")
        {
            orgName = "مرکز نظارت و اتاق اصناف اهواز";
        }
        else
        {
            orgName = "اتاق اصناف شهرستان اهواز";
        }

        return (resolvedRole, roleTitle, orgName, unionId);
    }
}

