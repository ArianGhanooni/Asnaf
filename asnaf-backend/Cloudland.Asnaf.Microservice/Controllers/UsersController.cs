using System.Net;
using Asp.Versioning;
using Cloudland.APM.DTO;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using io.fusionauth;
using io.fusionauth.domain;
using io.fusionauth.domain.api;
using io.fusionauth.domain.api.user;
using io.fusionauth.domain.search;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.Controllers;

[ApiVersion("1.0")]
[Route("api/v1/[controller]")]
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
public class UsersController(
    IUnitOfWork unitOfWork,
    IRepository<BaseProfile> baseProfileRepository,
    IRepository<UserAdmin> userAdminRepository,
    IRepository<UserRoom> userRoomRepository,
    IRepository<UserUnion> userUnionRepository,
    IRepository<UserInspector> userInspectorRepository,
    IRepository<Union> unionRepository,
    IFusionAuthAsyncClient fusionAuthClient,
    IConfiguration configuration,
    ILogger<UsersController> logger) : ControllerBase
{
    private Guid GetAsnafAppId()
    {
        var confId = configuration["FusionAuth:AsnafApplicationId"];
        if (Guid.TryParse(confId, out var parsed))
            return parsed;
        throw new InvalidOperationException("FusionAuth:AsnafApplicationId در فایل .env تعریف نشده است.");
    }

    private static string GetPersianRoleTitle(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return "کاربر سامانه";
        return role.Trim().ToLowerInvariant() switch
        {
            "admin" => "مدیر سامانه",
            "bossroom" => "مدیر اتاق اصناف",
            "room" => "کاربر اتاق اصناف",
            "roominspector" or "inspectorroom" => "بازرس اتاق اصناف",
            "union" => "کاربر اتحادیه",
            "inspector" => "بازرسان افتخاری",
            _ => role
        };
    }

    private bool CallerIsAdmin() =>
        User.HasRole("admin") ||
        User.IsInRole("admin") ||
        User.FindAll(System.Security.Claims.ClaimTypes.Role).Any(c => c.Value.Equals("admin", StringComparison.OrdinalIgnoreCase)) ||
        User.FindAll("role").Any(c => c.Value.Equals("admin", StringComparison.OrdinalIgnoreCase));

    private bool CallerIsBossRoom() =>
        User.HasRole("bossRoom") || User.HasRole("bossroom") ||
        User.IsInRole("bossRoom") || User.IsInRole("bossroom") ||
        User.FindAll(System.Security.Claims.ClaimTypes.Role).Any(c => c.Value.Equals("bossRoom", StringComparison.OrdinalIgnoreCase) || c.Value.Equals("bossroom", StringComparison.OrdinalIgnoreCase)) ||
        User.FindAll("role").Any(c => c.Value.Equals("bossRoom", StringComparison.OrdinalIgnoreCase) || c.Value.Equals("bossroom", StringComparison.OrdinalIgnoreCase));

    private bool CallerIsRoom() =>
        (User.HasRole("room") || User.IsInRole("room") ||
         User.FindAll(System.Security.Claims.ClaimTypes.Role).Any(c => c.Value.Equals("room", StringComparison.OrdinalIgnoreCase)) ||
         User.FindAll("role").Any(c => c.Value.Equals("room", StringComparison.OrdinalIgnoreCase))) &&
        !CallerIsAdmin() && !CallerIsBossRoom();

    private async Task<Dictionary<string, string>> GetDynamicRolesMapAsync()
    {
        var appId = GetAsnafAppId();
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var appResponse = await fusionAuthClient.RetrieveApplicationAsync(appId);
            if (appResponse.WasSuccessful() && appResponse.successResponse?.application?.roles != null)
            {
                foreach (var r in appResponse.successResponse.application.roles)
                {
                    if (!string.IsNullOrEmpty(r.name))
                    {
                        map[r.name] = !string.IsNullOrEmpty(r.description) ? r.description : r.name;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning("Failed to fetch dynamic roles from FusionAuth: {Message}", ex.Message);
        }
        return map;
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(List<UnifiedUserDTO>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetAllUsers()
    {
        try
        {
            var fusionUsersMap = new Dictionary<Guid, io.fusionauth.domain.User>();
            try
            {
                var searchResp = await fusionAuthClient.SearchUsersByQueryAsync(new SearchRequest
                {
                    search = new UserSearchCriteria
                    {
                        queryString = "*",
                        startRow = 0,
                        numberOfResults = 1000
                    }
                });
                if (searchResp.WasSuccessful() && searchResp.successResponse?.users != null)
                {
                    foreach (var u in searchResp.successResponse.users)
                    {
                        if (u.id.HasValue) fusionUsersMap[u.id.Value] = u;
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning("FusionAuth search failed: {Message}", ex.Message);
            }

            var rolesMap = await GetDynamicRolesMapAsync();

            var profilesQuery = baseProfileRepository.MultipleResultQuery().AndFilter(p => !p.hidden);
            var profiles = (await baseProfileRepository.SearchAsync(profilesQuery)).ToList();

            var adminsQuery = userAdminRepository.MultipleResultQuery().AndFilter(a => !a.hidden);
            var admins = (await userAdminRepository.SearchAsync(adminsQuery)).ToList();
            var adminProfileIds = new HashSet<Guid>(admins.Select(a => a.BaseProfileId));

            var roomsQuery = userRoomRepository.MultipleResultQuery().AndFilter(r => !r.hidden);
            var rooms = (await userRoomRepository.SearchAsync(roomsQuery)).ToList();
            var roomMap = rooms.ToDictionary(r => r.BaseProfileId);

            var userUnionsQuery = userUnionRepository.MultipleResultQuery().AndFilter(u => !u.hidden).Include(q => q.Include(u => u.Union));
            var userUnions = (await userUnionRepository.SearchAsync(userUnionsQuery)).ToList();
            var unionMap = userUnions.ToDictionary(u => u.BaseProfileId);

            var activeUnions = (await unionRepository.SearchAsync(unionRepository.MultipleResultQuery().AndFilter(u => !u.hidden && !u.Disabled))).ToList();
            var totalActiveUnionsCount = activeUnions.Count;

            var inspectorsQuery = userInspectorRepository.MultipleResultQuery().AndFilter(i => !i.hidden).Include(q => q.Include(i => i.Union));
            var inspectors = (await userInspectorRepository.SearchAsync(inspectorsQuery)).ToList();
            var inspectorGroups = inspectors.GroupBy(i => i.BaseProfileId).ToDictionary(g => g.Key, g => g.ToList());

            var asnafAppId = GetAsnafAppId();
            var callerIsAdmin = CallerIsAdmin();

            var result = new List<UnifiedUserDTO>();
            foreach (var p in profiles)
            {
                fusionUsersMap.TryGetValue(p.FusionUserId, out var fu);
                var asnafReg = fu?.registrations?.FirstOrDefault(r => r.applicationId == asnafAppId)
                    ?? fu?.registrations?.FirstOrDefault();

                var fullName = $"{p.FirstName} {p.LastName}".Trim();
                if (string.IsNullOrWhiteSpace(fullName))
                    fullName = fu?.fullName ?? p.title ?? "";

                var username = fu?.username ?? p.NationalCode ?? p.PhoneNumber ?? "";

                var dto = new UnifiedUserDTO
                {
                    Id = p.Id,
                    FusionUserId = p.FusionUserId,
                    FullName = fullName,
                    FirstName = p.FirstName ?? "",
                    LastName = p.LastName ?? "",
                    Username = username,
                    NationalId = p.NationalCode ?? "",
                    Mobile = p.PhoneNumber ?? "",
                    AvatarUrl = p.AvatarUrl,
                    IsActive = !p.Disabled && (fu?.active ?? true),
                    CreatedAt = p.CreateAt
                };

                if (adminProfileIds.Contains(p.Id))
                {
                    dto.Role = "admin";
                    dto.RoleTitle = GetPersianRoleTitle("admin");
                    dto.Type = "chamber";
                    dto.Org = "مدیریت ارشد فناوری سامانه";
                    dto.PermissionsSummary = "مدیریت سامانه";
                }
                else if (roomMap.TryGetValue(p.Id, out var roomEntity))
                {
                    var primaryRole = ResolvePrimaryRole(asnafReg?.roles, roomEntity.desc ?? "room");
                    dto.Role = primaryRole;
                    dto.RoleTitle = GetPersianRoleTitle(primaryRole);
                    dto.Type = "chamber";
                    dto.Org = "اتاق اصناف شهرستان اهواز";
                    dto.PermissionsSummary = dto.RoleTitle;
                }
                else if (unionMap.TryGetValue(p.Id, out var uu))
                {
                    dto.Role = "union";
                    dto.RoleTitle = GetPersianRoleTitle("union");
                    dto.Type = "union";
                    dto.UnionId = uu.UnionId;
                    dto.Org = uu.Union?.OfficialName ?? uu.Union?.title ?? "";
                    dto.PermissionsSummary = $"کاربر اتحادیه {dto.Org}".Trim();
                }
                else if (inspectorGroups.TryGetValue(p.Id, out var userInspectors))
                {
                    var resolvedFromFu = ResolvePrimaryRole(asnafReg?.roles, "inspector");
                    if (resolvedFromFu.Equals("roomInspector", StringComparison.OrdinalIgnoreCase))
                    {
                        dto.Role = "roomInspector";
                        dto.RoleTitle = GetPersianRoleTitle("roomInspector");
                        dto.Type = "chamber";
                        dto.Org = "اتاق اصناف شهرستان اهواز";
                        dto.PermissionsSummary = dto.RoleTitle;
                    }
                    else
                    {
                        dto.Role = "inspector";
                        dto.RoleTitle = GetPersianRoleTitle("inspector");
                        dto.Type = "inspector";
                        dto.UnionIds = userInspectors.Select(i => i.UnionId).Distinct().ToList();
                        dto.UnionId = dto.UnionIds.FirstOrDefault();
                        dto.IsAllUnions = userInspectors.Any(i => i.desc == "ALL_UNIONS") || (totalActiveUnionsCount > 0 && dto.UnionIds.Count >= totalActiveUnionsCount);

                        if (dto.IsAllUnions)
                        {
                            dto.Org = "کلیه اتحادیه‌ها";
                            dto.PermissionsSummary = "بازرس کلیه اتحادیه‌ها";
                        }
                        else if (userInspectors.Count > 1)
                        {
                            var unionNames = userInspectors.Select(i => i.Union?.OfficialName ?? i.Union?.title).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().ToList();
                            dto.Org = $"چند اتحادیه ({string.Join("، ", unionNames)})";
                            dto.PermissionsSummary = $"بازرس {dto.Org}";
                        }
                        else
                        {
                            dto.Org = userInspectors.FirstOrDefault()?.Union?.OfficialName ?? userInspectors.FirstOrDefault()?.Union?.title ?? "اتاق اصناف شهرستان اهواز";
                            dto.PermissionsSummary = $"بازرس اتحادیه {dto.Org}".Trim();
                        }
                    }
                }
                else
                {
                    var primaryRole = ResolvePrimaryRole(asnafReg?.roles, "room");
                    dto.Role = primaryRole;
                    dto.RoleTitle = GetPersianRoleTitle(primaryRole);
                    dto.Type = (primaryRole.Equals("admin", StringComparison.OrdinalIgnoreCase) ||
                                primaryRole.Equals("room", StringComparison.OrdinalIgnoreCase) ||
                                primaryRole.Equals("bossRoom", StringComparison.OrdinalIgnoreCase) ||
                                primaryRole.Equals("bossroom", StringComparison.OrdinalIgnoreCase) ||
                                primaryRole.Equals("roomInspector", StringComparison.OrdinalIgnoreCase) ||
                                primaryRole.Equals("inspectorroom", StringComparison.OrdinalIgnoreCase)) ? "chamber" : primaryRole;
                    dto.Org = dto.Type == "chamber" ? "اتاق اصناف شهرستان اهواز" : "";
                    dto.PermissionsSummary = dto.RoleTitle;
                }

                // Isolation: if caller is not admin, completely exclude admin user records
                if (!callerIsAdmin && dto.Role.Equals("admin", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                result.Add(dto);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "GetAllUsers failed");
            return StatusCode(500, new { message = "خطای غیرمنتظره در واکشی کاربران", detail = ex.Message });
        }
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(UnifiedUserDTO), (int)HttpStatusCode.Created)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUnifiedUserDTO request)
    {
        if (request == null)
            return BadRequest(new { message = "درخواست نامعتبر است." });

        var rawRole = (request.Role ?? "room").Trim();
        var canonicalRole = rawRole switch
        {
            var r when r.Equals("admin", StringComparison.OrdinalIgnoreCase) => "admin",
            var r when r.Equals("bossRoom", StringComparison.OrdinalIgnoreCase) || r.Equals("bossroom", StringComparison.OrdinalIgnoreCase) => "bossRoom",
            var r when r.Equals("room", StringComparison.OrdinalIgnoreCase) => "room",
            var r when r.Equals("roomInspector", StringComparison.OrdinalIgnoreCase) || r.Equals("inspectorroom", StringComparison.OrdinalIgnoreCase) => "roomInspector",
            var r when r.Equals("inspector", StringComparison.OrdinalIgnoreCase) => "inspector",
            var r when r.Equals("union", StringComparison.OrdinalIgnoreCase) => "union",
            _ => rawRole
        };

        if (canonicalRole == "admin")
        {
            var callerIsAdmin = User.IsInRole("admin") ||
                                User.FindAll(System.Security.Claims.ClaimTypes.Role).Any(c => c.Value.Equals("admin", StringComparison.OrdinalIgnoreCase));
            if (!callerIsAdmin)
                return StatusCode(403, new { message = "فقط مدیر ارشد مجاز به ایجاد کاربر مدیر ارشد است." });
        }

        var cleanNationalCode = (request.NationalId ?? "").Trim().NormalizeDigits().PadLeft(10, '0');
        var cleanPhone = (request.Mobile ?? "").Trim().NormalizeIranianMobile();
        var cleanFirstName = (request.FirstName ?? "").CleanPersianText().NormalizeDigits();
        var cleanLastName = (request.LastName ?? "").CleanPersianText().NormalizeDigits();
        var cleanUsername = !string.IsNullOrWhiteSpace(request.Username) ? request.Username.Trim() : cleanNationalCode;

        var existingProfileQuery = baseProfileRepository.SingleResultQuery()
            .AndFilter(p => !p.hidden && (p.NationalCode == cleanNationalCode || p.PhoneNumber == cleanPhone));
        var existingProfile = await baseProfileRepository.SingleOrDefaultAsync(existingProfileQuery);
        if (existingProfile != null)
        {
            return BadRequest(new { message = "کاربری با این کدملی یا شماره تلفن قبلاً ثبت شده است." });
        }

        var asnafAppId = GetAsnafAppId();
        var fusionUserId = Guid.NewGuid();

        var rolesToAssign = canonicalRole switch
        {
            "bossRoom" => new List<string> { "bossRoom", "room" },
            "roomInspector" => new List<string> { "roomInspector" },
            _ => new List<string> { canonicalRole }
        };

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            var userReq = new UserRequest
            {
                user = new io.fusionauth.domain.User
                {
                    id = fusionUserId,
                    username = cleanUsername,
                    mobilePhone = cleanPhone,
                    firstName = cleanFirstName,
                    lastName = cleanLastName,
                    fullName = $"{cleanFirstName} {cleanLastName}".Trim(),
                    password = request.Password,
                    data = new Dictionary<string, object>
                    {
                        { "nationalCode", cleanNationalCode }
                    },
                    registrations =
                    [
                        new UserRegistration
                        {
                            applicationId = asnafAppId,
                            roles = rolesToAssign
                        }
                    ]
                }
            };
            var createResp = await fusionAuthClient.CreateUserAsync(fusionUserId, userReq);
            if (!createResp.WasSuccessful())
            {
                var errJson = createResp.errorResponse != null ? System.Text.Json.JsonSerializer.Serialize(createResp.errorResponse) : createResp.statusCode.ToString();
                return BadRequest(new { message = "خطا در ایجاد کاربر در سرویس هویت", detail = errJson });
            }

            // ثبت‌نام صریح کاربر در برنامه اصناف و تخصیص نقش در FusionAuth
            var regReq = new RegistrationRequest
            {
                registration = new UserRegistration
                {
                    applicationId = asnafAppId,
                    roles = rolesToAssign,
                    username = cleanUsername
                }
            };
            var regResp = await fusionAuthClient.RegisterAsync(fusionUserId, regReq);
            if (!regResp.WasSuccessful())
            {
                logger.LogWarning("FusionAuth RegisterAsync returned {Status} for user {UserId}", regResp.statusCode, fusionUserId);
            }
        }

        var now = DateTime.UtcNow;
        var callerUserId = User.GetUserId() ?? Guid.Empty;

        var profile = new BaseProfile
        {
            Id = Guid.NewGuid(),
            FusionUserId = fusionUserId,
            FirstName = cleanFirstName,
            LastName = cleanLastName,
            NationalCode = cleanNationalCode,
            PhoneNumber = cleanPhone,
            AvatarUrl = null,
            Disabled = false,
            hidden = false,
            CreateAt = now,
            LastModifiedAt = now,
            UserCreated = callerUserId,
            LastModifiedUser = callerUserId,
            CustomerId = Guid.NewGuid(),
            AllowDelete = true,
            AllowUpdate = true,
            Version = Guid.NewGuid(),
            title = $"{cleanFirstName} {cleanLastName}".Trim()
        };

        await baseProfileRepository.AddAsync(profile);

        var createdUnionIds = new List<Guid>();

        if (canonicalRole == "admin")
        {
            await userAdminRepository.AddAsync(new UserAdmin
            {
                Id = Guid.NewGuid(),
                BaseProfileId = profile.Id,
                CreateAt = now,
                LastModifiedAt = now,
                UserCreated = callerUserId,
                LastModifiedUser = callerUserId,
                CustomerId = Guid.NewGuid(),
                AllowDelete = true,
                AllowUpdate = true,
                Disabled = false,
                hidden = false,
                Version = Guid.NewGuid(),
                title = profile.title,
                desc = canonicalRole
            });
        }
        else if (canonicalRole == "union")
        {
            if (!request.UnionId.HasValue || request.UnionId == Guid.Empty)
                return BadRequest(new { message = "برای نقش اتحادیه، انتخاب اتحادیه الزامی است." });

            await userUnionRepository.AddAsync(new UserUnion
            {
                Id = Guid.NewGuid(),
                BaseProfileId = profile.Id,
                UnionId = request.UnionId.Value,
                CreateAt = now,
                LastModifiedAt = now,
                UserCreated = callerUserId,
                LastModifiedUser = callerUserId,
                CustomerId = Guid.NewGuid(),
                AllowDelete = true,
                AllowUpdate = true,
                Disabled = false,
                hidden = false,
                Version = Guid.NewGuid(),
                title = profile.title,
                desc = canonicalRole
            });
            createdUnionIds.Add(request.UnionId.Value);
        }
        else if (canonicalRole == "inspector")
        {
            var firstUnion = (await unionRepository.SearchAsync(unionRepository.MultipleResultQuery().AndFilter(u => !u.hidden && !u.Disabled))).FirstOrDefault();
            var defaultUnionId = firstUnion?.Id ?? Guid.Empty;

            if (request.IsAllUnions)
            {
                await userInspectorRepository.AddAsync(new UserInspector
                {
                    Id = Guid.NewGuid(),
                    BaseProfileId = profile.Id,
                    UnionId = defaultUnionId,
                    Score = 0,
                    CreateAt = now,
                    LastModifiedAt = now,
                    UserCreated = callerUserId,
                    LastModifiedUser = callerUserId,
                    CustomerId = Guid.NewGuid(),
                    AllowDelete = true,
                    AllowUpdate = true,
                    Disabled = false,
                    hidden = false,
                    Version = Guid.NewGuid(),
                    title = profile.title,
                    desc = "ALL_UNIONS"
                });
                createdUnionIds.Add(defaultUnionId);
            }
            else
            {
                var targetUnionId = request.UnionId ?? request.UnionIds?.FirstOrDefault() ?? defaultUnionId;
                if (targetUnionId == Guid.Empty)
                    return BadRequest(new { message = "برای نقش بازرس، انتخاب حداقل یک اتحادیه الزامی است." });

                await userInspectorRepository.AddAsync(new UserInspector
                {
                    Id = Guid.NewGuid(),
                    BaseProfileId = profile.Id,
                    UnionId = targetUnionId,
                    Score = 0,
                    CreateAt = now,
                    LastModifiedAt = now,
                    UserCreated = callerUserId,
                    LastModifiedUser = callerUserId,
                    CustomerId = Guid.NewGuid(),
                    AllowDelete = true,
                    AllowUpdate = true,
                    Disabled = false,
                    hidden = false,
                    Version = Guid.NewGuid(),
                    title = profile.title,
                    desc = canonicalRole
                });
                createdUnionIds.Add(targetUnionId);
            }
        }
        else
        {
            await userRoomRepository.AddAsync(new UserRoom
            {
                Id = Guid.NewGuid(),
                BaseProfileId = profile.Id,
                CreateAt = now,
                LastModifiedAt = now,
                UserCreated = callerUserId,
                LastModifiedUser = callerUserId,
                CustomerId = Guid.NewGuid(),
                AllowDelete = true,
                AllowUpdate = true,
                Disabled = false,
                hidden = false,
                Version = Guid.NewGuid(),
                title = profile.title,
                desc = canonicalRole
            });
        }

        await unitOfWork.SaveChangesAsync();

        return StatusCode(201, new UnifiedUserDTO
        {
            Id = profile.Id,
            FusionUserId = profile.FusionUserId,
            FullName = $"{profile.FirstName} {profile.LastName}".Trim(),
            FirstName = profile.FirstName ?? "",
            LastName = profile.LastName ?? "",
            Username = cleanUsername,
            NationalId = profile.NationalCode ?? "",
            Mobile = profile.PhoneNumber ?? "",
            AvatarUrl = profile.AvatarUrl,
            IsActive = true,
            CreatedAt = profile.CreateAt,
            Role = canonicalRole,
            RoleTitle = GetPersianRoleTitle(canonicalRole),
            Type = (canonicalRole.Equals("admin", StringComparison.OrdinalIgnoreCase) || canonicalRole.Equals("room", StringComparison.OrdinalIgnoreCase) || canonicalRole.Equals("bossRoom", StringComparison.OrdinalIgnoreCase) || canonicalRole.Equals("roomInspector", StringComparison.OrdinalIgnoreCase)) ? "chamber" : canonicalRole,
            UnionId = createdUnionIds.FirstOrDefault(),
            UnionIds = createdUnionIds,
            IsAllUnions = canonicalRole == "inspector" && request.IsAllUnions,
            PermissionsSummary = GetPersianRoleTitle(canonicalRole)
        });
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(UnifiedUserDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUnifiedUserDTO request)
    {
        var profileQuery = baseProfileRepository.SingleResultQuery().AndFilter(p => !p.hidden && (p.Id == id || p.FusionUserId == id));
        var profile = await baseProfileRepository.SingleOrDefaultAsync(profileQuery);
        if (profile == null)
            return NotFound(new { message = "پروفایل کاربر یافت نشد." });

        // Security check: room user cannot edit bossRoom or admin records
        if (CallerIsRoom())
        {
            var isTargetAdmin = (await userAdminRepository.SearchAsync(userAdminRepository.MultipleResultQuery().AndFilter(a => !a.hidden && a.BaseProfileId == profile.Id))).Any();
            if (isTargetAdmin)
                return StatusCode(403, new { message = "کاربر اتاق اصناف مجاز به ویرایش حساب مدیر سامانه نمی‌باشد." });

            if (profile.FusionUserId != Guid.Empty)
            {
                var fuResp = await fusionAuthClient.RetrieveUserAsync(profile.FusionUserId);
                if (fuResp.WasSuccessful() && fuResp.successResponse?.user != null)
                {
                    var existingTargetRoles = fuResp.successResponse.user.registrations?.FirstOrDefault()?.roles ?? [];
                    if (existingTargetRoles.Any(r => r.Equals("bossRoom", StringComparison.OrdinalIgnoreCase) || r.Equals("bossroom", StringComparison.OrdinalIgnoreCase)))
                    {
                        return StatusCode(403, new { message = "کاربر اتاق اصناف مجاز به ویرایش حساب مدیر اتاق اصناف نمی‌باشد." });
                    }
                }
            }
        }

        // Only admin can update FirstName and LastName
        var callerIsAdmin = CallerIsAdmin();
        if (callerIsAdmin)
        {
            if (!string.IsNullOrWhiteSpace(request.FirstName))
                profile.FirstName = request.FirstName.CleanPersianText().NormalizeDigits();
            if (!string.IsNullOrWhiteSpace(request.LastName))
                profile.LastName = request.LastName.CleanPersianText().NormalizeDigits();
        }

        if (!string.IsNullOrWhiteSpace(request.NationalId))
            profile.NationalCode = request.NationalId.NormalizeDigits().Trim().PadLeft(10, '0');
        if (!string.IsNullOrWhiteSpace(request.Mobile))
            profile.PhoneNumber = request.Mobile.NormalizeIranianMobile();

        profile.title = $"{profile.FirstName} {profile.LastName}".Trim();
        profile.LastModifiedAt = DateTime.UtcNow;
        profile.LastModifiedUser = User.GetUserId() ?? Guid.Empty;

        baseProfileRepository.Update(profile);

        var rawRole = (request.Role ?? "room").Trim();
        var canonicalRole = rawRole switch
        {
            var r when r.Equals("admin", StringComparison.OrdinalIgnoreCase) => "admin",
            var r when r.Equals("bossRoom", StringComparison.OrdinalIgnoreCase) || r.Equals("bossroom", StringComparison.OrdinalIgnoreCase) => "bossRoom",
            var r when r.Equals("room", StringComparison.OrdinalIgnoreCase) => "room",
            var r when r.Equals("roomInspector", StringComparison.OrdinalIgnoreCase) || r.Equals("inspectorroom", StringComparison.OrdinalIgnoreCase) => "roomInspector",
            var r when r.Equals("inspector", StringComparison.OrdinalIgnoreCase) => "inspector",
            var r when r.Equals("union", StringComparison.OrdinalIgnoreCase) => "union",
            _ => rawRole
        };

        var updatedUnionIds = new List<Guid>();
        var actorUserId = User.GetUserId() ?? Guid.Empty;
        var utcNow = DateTime.UtcNow;

        async Task RemoveFromOtherRoleTablesAsync(string keepTable)
        {
            if (keepTable != "admin")
            {
                var staleAdmins = (await userAdminRepository.SearchAsync(userAdminRepository.MultipleResultQuery().AndFilter(a => a.BaseProfileId == profile.Id))).ToList();
                foreach (var a in staleAdmins) userAdminRepository.Remove(a);
            }
            if (keepTable != "room")
            {
                var staleRooms = (await userRoomRepository.SearchAsync(userRoomRepository.MultipleResultQuery().AndFilter(r => r.BaseProfileId == profile.Id))).ToList();
                foreach (var r in staleRooms) userRoomRepository.Remove(r);
            }
            if (keepTable != "inspector")
            {
                var staleInspectors = (await userInspectorRepository.SearchAsync(userInspectorRepository.MultipleResultQuery().AndFilter(i => i.BaseProfileId == profile.Id))).ToList();
                foreach (var i in staleInspectors) userInspectorRepository.Remove(i);
            }
            if (keepTable != "union")
            {
                var staleUnions = (await userUnionRepository.SearchAsync(userUnionRepository.MultipleResultQuery().AndFilter(u => u.BaseProfileId == profile.Id))).ToList();
                foreach (var u in staleUnions) userUnionRepository.Remove(u);
            }
        }

        if (canonicalRole == "admin")
        {
            await RemoveFromOtherRoleTablesAsync("admin");
            var existingAdmins = (await userAdminRepository.SearchAsync(userAdminRepository.MultipleResultQuery().AndFilter(a => a.BaseProfileId == profile.Id))).ToList();
            if (existingAdmins.Any())
            {
                var primary = existingAdmins.First();
                primary.title = profile.title;
                primary.desc = canonicalRole;
                primary.hidden = false;
                primary.Disabled = false;
                primary.LastModifiedAt = utcNow;
                primary.LastModifiedUser = actorUserId;
                userAdminRepository.Update(primary);
            }
            else
            {
                await userAdminRepository.AddAsync(new UserAdmin
                {
                    Id = Guid.NewGuid(),
                    BaseProfileId = profile.Id,
                    CreateAt = utcNow,
                    LastModifiedAt = utcNow,
                    UserCreated = actorUserId,
                    LastModifiedUser = actorUserId,
                    CustomerId = Guid.NewGuid(),
                    AllowDelete = true,
                    AllowUpdate = true,
                    Disabled = false,
                    hidden = false,
                    Version = Guid.NewGuid(),
                    title = profile.title,
                    desc = canonicalRole
                });
            }
        }
        else if (canonicalRole == "inspector")
        {
            await RemoveFromOtherRoleTablesAsync("inspector");
            var existingInspectors = (await userInspectorRepository.SearchAsync(userInspectorRepository.MultipleResultQuery().AndFilter(i => i.BaseProfileId == profile.Id))).ToList();
            var firstUnion = (await unionRepository.SearchAsync(unionRepository.MultipleResultQuery().AndFilter(u => !u.hidden && !u.Disabled))).FirstOrDefault();
            var defaultUnionId = firstUnion?.Id ?? Guid.Empty;

            var targetUnionId = request.IsAllUnions
                ? defaultUnionId
                : (request.UnionId ?? request.UnionIds?.FirstOrDefault() ?? defaultUnionId);

            var descVal = request.IsAllUnions ? "ALL_UNIONS" : canonicalRole;

            if (existingInspectors.Any())
            {
                var primary = existingInspectors.First();
                primary.UnionId = targetUnionId;
                primary.title = profile.title;
                primary.desc = descVal;
                primary.hidden = false;
                primary.Disabled = false;
                primary.LastModifiedAt = utcNow;
                primary.LastModifiedUser = actorUserId;
                userInspectorRepository.Update(primary);
            }
            else
            {
                await userInspectorRepository.AddAsync(new UserInspector
                {
                    Id = Guid.NewGuid(),
                    BaseProfileId = profile.Id,
                    UnionId = targetUnionId,
                    Score = 0,
                    CreateAt = utcNow,
                    LastModifiedAt = utcNow,
                    UserCreated = actorUserId,
                    LastModifiedUser = actorUserId,
                    CustomerId = Guid.NewGuid(),
                    AllowDelete = true,
                    AllowUpdate = true,
                    Disabled = false,
                    hidden = false,
                    Version = Guid.NewGuid(),
                    title = profile.title,
                    desc = descVal
                });
            }
            updatedUnionIds.Add(targetUnionId);
        }
        else if (canonicalRole == "union")
        {
            if (request.UnionId.HasValue && request.UnionId.Value != Guid.Empty)
            {
                await RemoveFromOtherRoleTablesAsync("union");
                var existingUnions = (await userUnionRepository.SearchAsync(userUnionRepository.MultipleResultQuery().AndFilter(u => u.BaseProfileId == profile.Id))).ToList();
                if (existingUnions.Any())
                {
                    foreach (var eu in existingUnions)
                    {
                        eu.UnionId = request.UnionId.Value;
                        eu.title = profile.title;
                        eu.desc = canonicalRole;
                        eu.hidden = false;
                        eu.Disabled = false;
                        eu.LastModifiedAt = utcNow;
                        eu.LastModifiedUser = actorUserId;
                        userUnionRepository.Update(eu);
                    }
                }
                else
                {
                    await userUnionRepository.AddAsync(new UserUnion
                    {
                        Id = Guid.NewGuid(),
                        BaseProfileId = profile.Id,
                        UnionId = request.UnionId.Value,
                        CreateAt = utcNow,
                        LastModifiedAt = utcNow,
                        UserCreated = actorUserId,
                        LastModifiedUser = actorUserId,
                        CustomerId = Guid.NewGuid(),
                        AllowDelete = true,
                        AllowUpdate = true,
                        Disabled = false,
                        hidden = false,
                        Version = Guid.NewGuid(),
                        title = profile.title,
                        desc = canonicalRole
                    });
                }
                updatedUnionIds.Add(request.UnionId.Value);
            }
        }
        else
        {
            await RemoveFromOtherRoleTablesAsync("room");
            var existingRooms = (await userRoomRepository.SearchAsync(userRoomRepository.MultipleResultQuery().AndFilter(r => r.BaseProfileId == profile.Id))).ToList();
            if (existingRooms.Any())
            {
                var primary = existingRooms.First();
                primary.title = profile.title;
                primary.desc = canonicalRole;
                primary.hidden = false;
                primary.Disabled = false;
                primary.LastModifiedAt = utcNow;
                primary.LastModifiedUser = actorUserId;
                userRoomRepository.Update(primary);
            }
            else
            {
                await userRoomRepository.AddAsync(new UserRoom
                {
                    Id = Guid.NewGuid(),
                    BaseProfileId = profile.Id,
                    Score = 0,
                    CreateAt = utcNow,
                    LastModifiedAt = utcNow,
                    UserCreated = actorUserId,
                    LastModifiedUser = actorUserId,
                    CustomerId = Guid.NewGuid(),
                    AllowDelete = true,
                    AllowUpdate = true,
                    Disabled = false,
                    hidden = false,
                    Version = Guid.NewGuid(),
                    title = profile.title,
                    desc = canonicalRole
                });
            }
        }

        // همگام‌سازی نقش و مشخصات کاربر در FusionAuth
        if (profile.FusionUserId != Guid.Empty)
        {
            try
            {
                var asnafAppId = GetAsnafAppId();
                var rolesToAssign = canonicalRole switch
                {
                    "bossRoom" => new List<string> { "bossRoom", "room" },
                    "roomInspector" => new List<string> { "roomInspector" },
                    _ => new List<string> { canonicalRole }
                };

                var registrationReq = new RegistrationRequest
                {
                    registration = new UserRegistration
                    {
                        applicationId = asnafAppId,
                        roles = rolesToAssign
                    }
                };

                var regLookup = await fusionAuthClient.RetrieveRegistrationAsync(profile.FusionUserId, asnafAppId);
                if (regLookup.WasSuccessful() && regLookup.successResponse?.registration != null)
                {
                    await fusionAuthClient.UpdateRegistrationAsync(profile.FusionUserId, registrationReq);
                }
                else
                {
                    await fusionAuthClient.RegisterAsync(profile.FusionUserId, registrationReq);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning("Failed to update registration in FusionAuth for {UserId}: {Message}", profile.FusionUserId, ex.Message);
            }
        }

        if (!string.IsNullOrWhiteSpace(request.Password) && profile.FusionUserId != Guid.Empty)
        {
            try
            {
                await fusionAuthClient.PatchUserAsync(profile.FusionUserId, new Dictionary<string, object>
                {
                    { "user", new Dictionary<string, object> { { "password", request.Password } } }
                });
            }
            catch (Exception ex)
            {
                logger.LogWarning("Failed to update password in FusionAuth: {Message}", ex.Message);
            }
        }

        await unitOfWork.SaveChangesAsync();

        return Ok(new UnifiedUserDTO
        {
            Id = profile.Id,
            FusionUserId = profile.FusionUserId,
            FullName = $"{profile.FirstName} {profile.LastName}".Trim(),
            FirstName = profile.FirstName ?? "",
            LastName = profile.LastName ?? "",
            Username = profile.NationalCode ?? profile.PhoneNumber ?? "",
            NationalId = profile.NationalCode ?? "",
            Mobile = profile.PhoneNumber ?? "",
            AvatarUrl = profile.AvatarUrl,
            IsActive = !profile.Disabled,
            CreatedAt = profile.CreateAt,
            Role = canonicalRole,
            RoleTitle = GetPersianRoleTitle(canonicalRole),
            Type = (canonicalRole.Equals("admin", StringComparison.OrdinalIgnoreCase) || canonicalRole.Equals("room", StringComparison.OrdinalIgnoreCase) || canonicalRole.Equals("bossRoom", StringComparison.OrdinalIgnoreCase) || canonicalRole.Equals("roomInspector", StringComparison.OrdinalIgnoreCase)) ? "chamber" : canonicalRole,
            UnionId = updatedUnionIds.Any() ? updatedUnionIds.First() : request.UnionId,
            UnionIds = updatedUnionIds,
            IsAllUnions = canonicalRole == "inspector" && request.IsAllUnions,
            PermissionsSummary = GetPersianRoleTitle(canonicalRole)
        });
    }

    [HttpPost("ToggleStatus/{id:guid}")]
    [Authorize]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> ToggleUserStatus(Guid id)
    {
        var profileQuery = baseProfileRepository.SingleResultQuery().AndFilter(p => !p.hidden && (p.Id == id || p.FusionUserId == id));
        var profile = await baseProfileRepository.SingleOrDefaultAsync(profileQuery);
        if (profile == null)
            return NotFound(new { message = "کاربر یافت نشد." });

        // Security check: room user cannot toggle bossRoom or admin status
        if (CallerIsRoom())
        {
            var isTargetAdmin = (await userAdminRepository.SearchAsync(userAdminRepository.MultipleResultQuery().AndFilter(a => !a.hidden && a.BaseProfileId == profile.Id))).Any();
            if (isTargetAdmin)
                return StatusCode(403, new { message = "کاربر اتاق اصناف مجاز به تغییر وضعیت حساب مدیر سامانه نمی‌باشد." });

            if (profile.FusionUserId != Guid.Empty)
            {
                var fuResp = await fusionAuthClient.RetrieveUserAsync(profile.FusionUserId);
                if (fuResp.WasSuccessful() && fuResp.successResponse?.user != null)
                {
                    var targetRoles = fuResp.successResponse.user.registrations?.FirstOrDefault()?.roles ?? [];
                    if (targetRoles.Any(r => r.Equals("bossRoom", StringComparison.OrdinalIgnoreCase) || r.Equals("bossroom", StringComparison.OrdinalIgnoreCase)))
                    {
                        return StatusCode(403, new { message = "کاربر اتاق اصناف مجاز به تغییر وضعیت حساب مدیر اتاق اصناف نمی‌باشد." });
                    }
                }
            }
        }

        profile.Disabled = !profile.Disabled;
        profile.LastModifiedAt = DateTime.UtcNow;
        profile.LastModifiedUser = User.GetUserId() ?? Guid.Empty;

        baseProfileRepository.Update(profile);
        await unitOfWork.SaveChangesAsync();

        try
        {
            if (profile.FusionUserId != Guid.Empty)
            {
                if (profile.Disabled)
                {
                    await fusionAuthClient.DeactivateUserAsync(profile.FusionUserId);
                }
                else
                {
                    await fusionAuthClient.ReactivateUserAsync(profile.FusionUserId);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning("Failed to toggle FusionAuth status: {Message}", ex.Message);
        }

        return Ok(new { id = profile.Id, isActive = !profile.Disabled });
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        // Deletion is strictly restricted to admin and bossRoom
        var canDelete = CallerIsAdmin() || CallerIsBossRoom();
        if (!canDelete)
            return StatusCode(403, new { message = "تنها مدیر سامانه و مدیر اتاق اصناف مجاز به حذف کاربران می‌باشند." });

        var profileQuery = baseProfileRepository.SingleResultQuery().AndFilter(p => p.Id == id || p.FusionUserId == id);
        var profile = await baseProfileRepository.SingleOrDefaultAsync(profileQuery);
        if (profile == null)
            return NotFound(new { message = "کاربر یافت نشد." });

        // bossRoom cannot delete admin
        if (!CallerIsAdmin())
        {
            var isTargetAdmin = (await userAdminRepository.SearchAsync(userAdminRepository.MultipleResultQuery().AndFilter(a => a.BaseProfileId == profile.Id))).Any();
            if (isTargetAdmin)
                return StatusCode(403, new { message = "مدیر اتاق اصناف مجاز به حذف حساب مدیر سامانه نمی‌باشد." });
        }

        // 1. Delete dependent records
        var admins = (await userAdminRepository.SearchAsync(userAdminRepository.MultipleResultQuery().AndFilter(a => a.BaseProfileId == profile.Id))).ToList();
        foreach (var a in admins) userAdminRepository.Remove(a);

        var rooms = (await userRoomRepository.SearchAsync(userRoomRepository.MultipleResultQuery().AndFilter(r => r.BaseProfileId == profile.Id))).ToList();
        foreach (var r in rooms) userRoomRepository.Remove(r);

        var inspectors = (await userInspectorRepository.SearchAsync(userInspectorRepository.MultipleResultQuery().AndFilter(i => i.BaseProfileId == profile.Id))).ToList();
        foreach (var i in inspectors) userInspectorRepository.Remove(i);

        var unions = (await userUnionRepository.SearchAsync(userUnionRepository.MultipleResultQuery().AndFilter(u => u.BaseProfileId == profile.Id))).ToList();
        foreach (var u in unions) userUnionRepository.Remove(u);

        // 2. Permanently delete base profile
        baseProfileRepository.Remove(profile);
        await unitOfWork.SaveChangesAsync();

        // 3. Hard delete from FusionAuth
        try
        {
            if (profile.FusionUserId != Guid.Empty)
            {
                await fusionAuthClient.DeleteUserAsync(profile.FusionUserId);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning("Failed to hard delete FusionAuth user: {Message}", ex.Message);
        }

        return Ok(new { message = "کاربر با موفقیت و به صورت قطعی حذف گردید." });
    }

    private static string ResolvePrimaryRole(IEnumerable<string>? roles, string? fallback)
    {
        var rList = roles?.ToList() ?? [];
        if (rList.Any(r => r.Equals("admin", StringComparison.OrdinalIgnoreCase))) return "admin";
        if (rList.Any(r => r.Equals("bossRoom", StringComparison.OrdinalIgnoreCase) || r.Equals("bossroom", StringComparison.OrdinalIgnoreCase))) return "bossRoom";
        if (rList.Any(r => r.Equals("roomInspector", StringComparison.OrdinalIgnoreCase) || r.Equals("inspectorroom", StringComparison.OrdinalIgnoreCase))) return "roomInspector";
        if (rList.Any(r => r.Equals("room", StringComparison.OrdinalIgnoreCase))) return "room";
        if (rList.Any(r => r.Equals("union", StringComparison.OrdinalIgnoreCase))) return "union";
        if (rList.Any(r => r.Equals("inspector", StringComparison.OrdinalIgnoreCase))) return "inspector";
        return fallback ?? "room";
    }
}
