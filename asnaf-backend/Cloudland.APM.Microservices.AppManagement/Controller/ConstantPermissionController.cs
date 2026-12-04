using System.Net;
using System.Security.Claims;
using Asp.Versioning;
using AutoMapper;
using MassTransit;
using Cloudland.APM.DataBaseContext;
using Cloudland.APM.DTO;
using Cloudland.APM.Microservices.AppManagement.Controller.Base;
using Cloudland.APM.Microservices.AppManagement.CQRS.Commands;
using Cloudland.APM.Microservices.AppManagement.CQRS.Queries;
using Cloudland.APM.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Elastic.Clients.Elasticsearch;

namespace Cloudland.APM.Microservices.AppManagement.Controller;

[ApiVersion("1.0")]
[Route("api/v1/[controller]")]
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Authorize]
public class ConstantPermissionController(
    IMediator mediator,
    IMapper mapper,
    IDistributedCache distributedCache,
    ElasticsearchClient elasticClient,
    IPublishEndpoint publishEndpoint,
    APMDBContext dbContext) :
    BaseController<ConstantDTO, Guid>(mediator, mapper, distributedCache, elasticClient, publishEndpoint)
{
    public static readonly Guid RoleAdmin = Guid.Parse("729c887f-5051-4f97-b546-00bc3197b9c2");
    public static readonly Guid RoleRoom = Guid.Parse("52d26eb0-0dcf-4f85-be29-79f960fefba0");
    public static readonly Guid RoleUnion = Guid.Parse("fb92b9b5-df70-49f7-8d51-6545c028423b");
    public static readonly Guid RoleInspector = Guid.Parse("e7935a06-b956-4403-85e8-fe34ce42bd4f");

    private Guid GetCurrentUserId()
    {
        var val = User.FindFirst("userId")?.Value
               ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
               ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(val, out var parsed) ? parsed : Guid.Empty;
    }

    [HttpGet("GetConstantWithPermissionForRole/{rootId:guid}/{applicationId:guid}/{roleId:guid}")]
    [ProducesResponseType(typeof(ConstantRecursiveDTO), (int)HttpStatusCode.OK)]
    public async Task<ActionResult> GetConstantWithPermissionForRole(Guid rootId, Guid applicationId, Guid? roleId)
    {
        var constant = await _mediator.Send(new GetConstantPermissionRecursive(
            rootId,
            applicationId,
            null,
            roleId,
            null));
        return Ok(constant);
    }

    [HttpGet("GetConstantWithPermissionForUser/{rootId:guid}/{applicationId:guid}/{userId:guid}")]
    [ProducesResponseType(typeof(ConstantRecursiveDTO), (int)HttpStatusCode.OK)]
    public async Task<ActionResult> GetConstantWithPermissionForUser(Guid rootId, Guid applicationId, Guid? userId)
    {
        var constant = await _mediator.Send(new GetConstantPermissionRecursive(
            rootId,
            applicationId,
            userId,
            null,
            null));
        return Ok(constant);
    }

    [HttpGet("GetConstantWithPermissionForGroup/{rootId:guid}/{applicationId:guid}/{groupId:guid}")]
    [ProducesResponseType(typeof(ConstantRecursiveDTO), (int)HttpStatusCode.OK)]
    public async Task<ActionResult> GetConstantWithPermissionForGroup(Guid rootId, Guid applicationId, Guid? groupId)
    {
        var constant = await _mediator.Send(new GetConstantPermissionRecursive(
            rootId,
            applicationId,
            null,
            null,
            groupId));
        return Ok(constant);
    }

    [HttpPost("UpdateConstantPermission")]
    [ProducesResponseType(typeof(List<UserConstantPermissionDTO>), (int)HttpStatusCode.OK)]
    [ProducesResponseType(typeof(int), (int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> UpdateConstantPermission([FromQuery] Guid? userId, Guid? roleId, Guid? groupId,
        [FromBody] Guid[] constants)
    {
        var updatePermissions =
            await _mediator.Send(new UpdateConstantPermissionCommand(userId, roleId, groupId, constants));
        return Ok(updatePermissions);
    }

    [HttpGet("GetMatrixTree")]
    [ProducesResponseType(typeof(List<MatrixNodeDTO>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetMatrixTree()
    {
        await EnsureSystemMenusSyncedAsync();

        var allConstants = await dbContext.Constants
            .AsNoTracking()
            .Where(c => !c.Disabled)
            .OrderBy(c => c.Priority)
            .ThenBy(c => c.title)
            .ToListAsync();

        var menuRoot = allConstants.FirstOrDefault(c => c.ConstantValue == "SYSTEM_MENU_ROOT");
        if (menuRoot == null)
        {
            await EnsureSystemMenusSyncedAsync();
            allConstants = await dbContext.Constants
                .AsNoTracking()
                .Where(c => !c.Disabled)
                .OrderBy(c => c.Priority)
                .ThenBy(c => c.title)
                .ToListAsync();
            menuRoot = allConstants.FirstOrDefault(c => c.ConstantValue == "SYSTEM_MENU_ROOT");
        }

        var permissions = await dbContext.UserConstantPermissions
            .AsNoTracking()
            .Where(p => p.HasPermission && !p.Disabled && p.ConstantId != null)
            .ToListAsync();

        var permsByConstant = permissions
            .GroupBy(p => p.ConstantId!.Value)
            .ToDictionary(
                g => g.Key,
                g => new MatrixRolePermissionsDTO
                {
                    Admin = true,
                    Room = g.Any(x => x.RoleId == RoleRoom),
                    Union = g.Any(x => x.RoleId == RoleUnion),
                    Inspector = g.Any(x => x.RoleId == RoleInspector)
                });

        MatrixNodeDTO BuildNode(Constant c, string type)
        {
            var p = permsByConstant.TryGetValue(c.Id, out var existingPerms)
                ? existingPerms
                : new MatrixRolePermissionsDTO { Admin = true, Room = false, Union = false, Inspector = false };

            var children = allConstants
                .Where(x => x.ParentId == c.Id)
                .Select(child => BuildNode(child, type))
                .ToList();

            return new MatrixNodeDTO
            {
                Id = c.Id,
                ParentId = c.ParentId,
                Code = c.ConstantValue ?? string.Empty,
                Title = c.title ?? string.Empty,
                Icon = c.Icon,
                Type = type,
                Priority = c.Priority ?? 0,
                Permissions = p,
                Children = children
            };
        }

        var result = new List<MatrixNodeDTO>();

        // 1. Branch: System Menus
        if (menuRoot != null)
        {
            var menuBranch = BuildNode(menuRoot, "menu");
            menuBranch.Title = "منوهای سامانه و صفحات";
            result.Add(menuBranch);
        }

        // 2. Branch: System Constants & Definitions
        var otherRoots = allConstants
            .Where(c => c.ParentId == null && c.ConstantValue != "SYSTEM_MENU_ROOT")
            .ToList();

        var constantsVirtualRoot = new MatrixNodeDTO
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
            ParentId = null,
            Code = "CONSTANTS_SYSTEM_ROOT",
            Title = "ثوابت و تعاریف پایه",
            Icon = "Database",
            Type = "constant",
            Priority = 2,
            Permissions = new MatrixRolePermissionsDTO { Admin = true, Room = true, Union = false, Inspector = false },
            Children = otherRoots.Select(r => BuildNode(r, "constant")).ToList()
        };

        result.Add(constantsVirtualRoot);

        return Ok(result);
    }

    [HttpPost("BatchUpdateMatrix")]
    [ProducesResponseType(typeof(object), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> BatchUpdateMatrix([FromBody] BatchMatrixUpdateDTO request)
    {
        var currentUserId = GetCurrentUserId();
        var now = DateTime.UtcNow;

        var allConstants = await dbContext.Constants
            .AsNoTracking()
            .ToListAsync();

        var validConstantsMap = allConstants.ToDictionary(c => c.Id, c => c);

        async Task UpdateRolePermissions(Guid roleId, List<Guid>? desiredIds)
        {
            if (desiredIds == null) return;

            var existing = await dbContext.UserConstantPermissions
                .Where(p => p.RoleId == roleId)
                .ToListAsync();

            var existingMap = existing.ToDictionary(e => e.ConstantId ?? Guid.Empty, e => e);
            var desiredSet = desiredIds
                .Where(id => id != Guid.Empty && validConstantsMap.ContainsKey(id))
                .ToHashSet();

            var toRemove = existing.Where(e => !desiredSet.Contains(e.ConstantId ?? Guid.Empty)).ToList();
            if (toRemove.Count > 0)
            {
                dbContext.UserConstantPermissions.RemoveRange(toRemove);
            }

            var toAddIds = desiredSet.Where(id => !existingMap.ContainsKey(id)).ToList();
            foreach (var id in toAddIds)
            {
                var constantTitle = validConstantsMap.TryGetValue(id, out var constEntity) && !string.IsNullOrWhiteSpace(constEntity.title)
                    ? constEntity.title
                    : "مجوز دسترسی";

                dbContext.UserConstantPermissions.Add(new UserConstantPermission
                {
                    Id = Guid.NewGuid(),
                    RoleId = roleId,
                    ConstantId = id,
                    HasPermission = true,
                    CreateAt = now,
                    LastModifiedAt = now,
                    UserCreated = currentUserId,
                    LastModifiedUser = currentUserId,
                    CustomerId = Guid.NewGuid(),
                    title = constantTitle,
                    Disabled = false,
                    hidden = false,
                    AllowDelete = true,
                    AllowUpdate = true,
                    Version = Guid.NewGuid()
                });
            }
        }

        await UpdateRolePermissions(RoleRoom, request.RoomConstantIds);
        await UpdateRolePermissions(RoleUnion, request.UnionConstantIds);
        await UpdateRolePermissions(RoleInspector, request.InspectorConstantIds);

        await dbContext.SaveChangesAsync();
        return Ok(new { success = true, message = "ماتریس سطوح دسترسی نقش‌ها با موفقیت ذخیره شد." });
    }

    [HttpGet("GetMyPermissions")]
    [ProducesResponseType(typeof(List<string>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetMyPermissions()
    {
        var roles = User.Claims
            .Where(c => c.Type == ClaimTypes.Role || c.Type.Equals("role", StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Value.Trim())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (roles.Contains("admin"))
        {
            return Ok(new List<string> { "*" });
        }

        Guid? targetRoleId = null;
        if (roles.Contains("bossroom") || roles.Contains("room") || roles.Contains("general"))
        {
            targetRoleId = RoleRoom;
        }
        else if (roles.Contains("union"))
        {
            targetRoleId = RoleUnion;
        }
        else if (roles.Contains("roominspector") || roles.Contains("inspectorroom") || roles.Contains("inspector"))
        {
            targetRoleId = RoleInspector;
        }

        if (targetRoleId == null)
        {
            return Ok(new List<string>());
        }

        var allowedCodes = await (from p in dbContext.UserConstantPermissions
                                  join c in dbContext.Constants on p.ConstantId equals c.Id
                                  where p.RoleId == targetRoleId && p.HasPermission && !c.Disabled
                                  select c.ConstantValue)
                                  .Where(val => !string.IsNullOrEmpty(val))
                                  .Distinct()
                                  .ToListAsync();

        var isPureHonoraryInspector = roles.Contains("inspector")
            && !roles.Contains("admin")
            && !roles.Contains("bossroom")
            && !roles.Contains("room")
            && !roles.Contains("general")
            && !roles.Contains("roominspector")
            && !roles.Contains("inspectorroom");

        if (isPureHonoraryInspector)
        {
            allowedCodes = allowedCodes
                .Where(code =>
                    !string.Equals(code, "menu_inspections_warnings", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(code, "menu_inspections_seal", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(code, "menu_inspections_unseal", StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return Ok(allowedCodes);
    }

    [HttpPost("SyncSystemMenus")]
    [ProducesResponseType(typeof(object), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> SyncSystemMenus([FromBody] List<SystemMenuItemDefinition>? customMenus)
    {
        await EnsureSystemMenusSyncedAsync(customMenus);
        return Ok(new { success = true, message = "منوهای سامانه با موفقیت در جدول ثوابت همگام‌سازی شدند." });
    }

    private async Task EnsureSystemMenusSyncedAsync(List<SystemMenuItemDefinition>? items = null)
    {
        var menuItems = items ?? GetDefaultSystemMenus();
        var currentUserId = GetCurrentUserId();
        var now = DateTime.UtcNow;

        var menuRoot = await dbContext.Constants.FirstOrDefaultAsync(c => c.ConstantValue == "SYSTEM_MENU_ROOT");
        if (menuRoot == null)
        {
            menuRoot = new Constant
            {
                Id = Guid.NewGuid(),
                ConstantValue = "SYSTEM_MENU_ROOT",
                title = "منوهای سامانه و صفحات",
                Icon = "LayoutGrid",
                ParentId = null,
                Priority = 1,
                CreateAt = now,
                LastModifiedAt = now,
                Disabled = false,
                hidden = false,
                AllowDelete = false,
                AllowUpdate = true,
                CustomerId = Guid.NewGuid(),
                Version = Guid.NewGuid(),
                UserCreated = currentUserId,
                LastModifiedUser = currentUserId
            };
            dbContext.Constants.Add(menuRoot);
            await dbContext.SaveChangesAsync();
        }

        var existingConstants = await dbContext.Constants.ToListAsync();
        var existingByCode = existingConstants
            .Where(c => !string.IsNullOrEmpty(c.ConstantValue))
            .GroupBy(c => c.ConstantValue!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var newlyAddedConstants = new List<Constant>();

        async Task SyncItemsRecursive(List<SystemMenuItemDefinition> list, Guid parentId)
        {
            foreach (var item in list)
            {
                if (!existingByCode.TryGetValue(item.Code, out var c))
                {
                    c = new Constant
                    {
                        Id = Guid.NewGuid(),
                        ConstantValue = item.Code,
                        title = item.Title,
                        Icon = item.Icon,
                        ParentId = parentId,
                        Priority = item.Priority,
                        CreateAt = now,
                        LastModifiedAt = now,
                        Disabled = false,
                        hidden = false,
                        AllowDelete = false,
                        AllowUpdate = true,
                        CustomerId = Guid.NewGuid(),
                        Version = Guid.NewGuid(),
                        UserCreated = currentUserId,
                        LastModifiedUser = currentUserId
                    };
                    dbContext.Constants.Add(c);
                    existingByCode[item.Code] = c;
                    newlyAddedConstants.Add(c);
                }
                else
                {
                    c.title = item.Title;
                    c.Icon = item.Icon;
                    c.Priority = item.Priority;
                    c.ParentId = parentId;
                    c.LastModifiedAt = now;
                }

                if (item.Children is { Count: > 0 })
                {
                    await SyncItemsRecursive(item.Children, c.Id);
                }
            }
        }

        await SyncItemsRecursive(menuItems, menuRoot.Id);
        await dbContext.SaveChangesAsync();

        // Seed initial permissions for newly added constants
        if (newlyAddedConstants.Count > 0)
        {
            var defaultRoomCodes = new HashSet<string>
            {
                "menu_dashboard", "menu_missions", "menu_missions_gis",
                "menu_missions_assignments", "menu_assignments_regional", "menu_assignments_followup",
                "menu_missions_inspections", "menu_inspections_new", "menu_inspections_warnings",
                "menu_inspections_seal", "menu_inspections_unseal", "menu_unions", "menu_warnings",
                "menu_bread", "menu_specialized", "menu_risk", "menu_reports", "menu_settings",
                "menu_settings_chamber_users", "menu_settings_union_users", "menu_settings_matrix", "menu_settings_constants",
                "menu_profile"
            };

            var defaultUnionCodes = new HashSet<string>
            {
                "menu_dashboard", "menu_missions", "menu_missions_gis",
                "menu_missions_inspections", "menu_unions", "menu_warnings", "menu_bread",
                "menu_reports", "menu_settings", "menu_settings_union_users",
                "menu_profile"
            };

            var defaultInspectorCodes = new HashSet<string>
            {
                "menu_dashboard", "menu_missions",
                "menu_missions_inspections", "menu_inspections_new",
                "menu_profile"
            };

            foreach (var node in newlyAddedConstants)
            {
                var code = node.ConstantValue ?? string.Empty;

                // Admin
                dbContext.UserConstantPermissions.Add(new UserConstantPermission
                {
                    Id = Guid.NewGuid(),
                    RoleId = RoleAdmin,
                    ConstantId = node.Id,
                    HasPermission = true,
                    CreateAt = now,
                    LastModifiedAt = now,
                    UserCreated = currentUserId,
                    LastModifiedUser = currentUserId,
                    CustomerId = Guid.NewGuid(),
                    title = string.Empty,
                    Disabled = false,
                    hidden = false,
                    AllowDelete = true,
                    AllowUpdate = true,
                    Version = Guid.NewGuid()
                });

                if (defaultRoomCodes.Contains(code))
                {
                    dbContext.UserConstantPermissions.Add(new UserConstantPermission
                    {
                        Id = Guid.NewGuid(),
                        RoleId = RoleRoom,
                        ConstantId = node.Id,
                        HasPermission = true,
                        CreateAt = now,
                        LastModifiedAt = now,
                        UserCreated = currentUserId,
                        LastModifiedUser = currentUserId,
                        CustomerId = Guid.NewGuid(),
                        title = string.Empty,
                        Disabled = false,
                        hidden = false,
                        AllowDelete = true,
                        AllowUpdate = true,
                        Version = Guid.NewGuid()
                    });
                }

                if (defaultUnionCodes.Contains(code))
                {
                    dbContext.UserConstantPermissions.Add(new UserConstantPermission
                    {
                        Id = Guid.NewGuid(),
                        RoleId = RoleUnion,
                        ConstantId = node.Id,
                        HasPermission = true,
                        CreateAt = now,
                        LastModifiedAt = now,
                        UserCreated = currentUserId,
                        LastModifiedUser = currentUserId,
                        CustomerId = Guid.NewGuid(),
                        title = string.Empty,
                        Disabled = false,
                        hidden = false,
                        AllowDelete = true,
                        AllowUpdate = true,
                        Version = Guid.NewGuid()
                    });
                }

                if (defaultInspectorCodes.Contains(code))
                {
                    dbContext.UserConstantPermissions.Add(new UserConstantPermission
                    {
                        Id = Guid.NewGuid(),
                        RoleId = RoleInspector,
                        ConstantId = node.Id,
                        HasPermission = true,
                        CreateAt = now,
                        LastModifiedAt = now,
                        UserCreated = currentUserId,
                        LastModifiedUser = currentUserId,
                        CustomerId = Guid.NewGuid(),
                        title = string.Empty,
                        Disabled = false,
                        hidden = false,
                        AllowDelete = true,
                        AllowUpdate = true,
                        Version = Guid.NewGuid()
                    });
                }
            }

            await dbContext.SaveChangesAsync();
        }
    }

    private static List<SystemMenuItemDefinition> GetDefaultSystemMenus() =>
    [
        new() { Code = "menu_dashboard", Title = "داشبورد مرکزی", Icon = "LayoutDashboard", Priority = 1 },
        new()
        {
            Code = "menu_missions",
            Title = "ماموریت‌های نظارت و بازرسی",
            Icon = "Briefcase",
            Priority = 2,
            Children =
            [
                new() { Code = "menu_missions_gis", Title = "مانیتورینگ ماموران و ماموریت‌ها", Icon = "MapPin", Priority = 1 },
                new()
                {
                    Code = "menu_missions_assignments",
                    Title = "تخصیص ماموریت بازرسی",
                    Icon = "UserCheck",
                    Priority = 2,
                    Children =
                    [
                        new() { Code = "menu_assignments_regional", Title = "سرکشی میدانی و منطقه‌ای", Icon = "Navigation", Priority = 1 },
                        new() { Code = "menu_assignments_followup", Title = "پیگیری اخطارها و پلمپ", Icon = "ShieldAlert", Priority = 2 }
                    ]
                },
                new()
                {
                    Code = "menu_missions_inspections",
                    Title = "پایش و بازرسی واحدهای صنفی",
                    Icon = "ClipboardCheck",
                    Priority = 3,
                    Children =
                    [
                        new() { Code = "menu_inspections_new", Title = "ثبت سرکشی میدانی جدید", Icon = "PlusCircle", Priority = 1 },
                        new() { Code = "menu_inspections_warnings", Title = "صدور و پیگیری اخطار ۷۲ ساعته", Icon = "ClockAlert", Priority = 2 },
                        new() { Code = "menu_inspections_seal", Title = "اجرای حکم پلمپ اماکن", Icon = "Lock", Priority = 3 },
                        new() { Code = "menu_inspections_unseal", Title = "فک پلمپ و رفع توقیف", Icon = "Unlock", Priority = 4 }
                    ]
                }
            ]
        },
        new() { Code = "menu_unions", Title = "مدیریت اتحادیه‌های صنفی", Icon = "Building2", Priority = 3 },
        new() { Code = "menu_warnings", Title = "اخطارها و مهلت‌های قانونی", Icon = "AlertTriangle", Priority = 4 },
        new() { Code = "menu_bread", Title = "پایش هوشمند نانوایی‌ها", Icon = "Wheat", Priority = 5 },
        new() { Code = "menu_specialized", Title = "ماژول‌های بازرسی تخصصی", Icon = "Layers", Priority = 6 },
        new() { Code = "menu_risk", Title = "تحلیل ریسک و شاخص‌های صنفی", Icon = "ShieldAlert", Priority = 7 },
        new() { Code = "menu_reports", Title = "سامانه گزارشات و تحلیل آماری", Icon = "BarChart3", Priority = 8 },
        new() { Code = "menu_audit", Title = "لاگ‌های امنیتی و ممیزی سامانه", Icon = "FileText", Priority = 9 },
        new()
        {
            Code = "menu_settings",
            Title = "تنظیمات و پیکربندی سیستم",
            Icon = "Settings",
            Priority = 10,
            Children =
            [
                new() { Code = "menu_settings_chamber_users", Title = "مدیریت کاربران ستادی و اتاق اصناف", Icon = "Users", Priority = 1 },
                new() { Code = "menu_settings_union_users", Title = "مدیریت کاربران اتحادیه‌های صنفی", Icon = "UserPlus", Priority = 2 },
                new() { Code = "menu_settings_matrix", Title = "ماتریس نقش‌ها و سطوح دسترسی", Icon = "ShieldCheck", Priority = 3 },
                new() { Code = "menu_settings_constants", Title = "مدیریت ثوابت و تعاریف پایه", Icon = "Database", Priority = 4 }
            ]
        },
        new()
        {
            Code = "menu_profile",
            Title = "پروفایل و تنظیمات کاربری",
            Icon = "UserCheck",
            Priority = 11
        }
    ];
}