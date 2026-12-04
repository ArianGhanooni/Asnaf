using System.Text.RegularExpressions;
using Cloudland.APM.Models;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.APM.Utils.Calendar;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Dashboard.Queries;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Dashboard.Handlers.Query;

public sealed class GetPagedAuditReportsQueryHandler(
    IRepository<Mission> missionRepository,
    IRepository<Trace> traceRepository,
    IRepository<Constant> constantRepository,
    IRepository<BaseProfile> baseProfileRepository,
    IHttpContextAccessor httpContextAccessor,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService,
    IMissionSearchService missionSearchService)
    : IRequestHandler<GetPagedAuditReportsQuery, PagedAuditReportsDTO>
{
    private const string NeighborhoodsRootCode = "NEIGHBORHOODS";

    public async Task<PagedAuditReportsDTO> Handle(GetPagedAuditReportsQuery request, CancellationToken cancellationToken)
    {
        var voidedPage = Math.Max(1, request.VoidedPage);
        var voidedPageSize = Math.Clamp(request.VoidedPageSize, 1, 100);
        var tracesPage = Math.Max(1, request.TracesPage);
        var tracesPageSize = Math.Clamp(request.TracesPageSize, 1, 100);

        Guid? effectiveUnionId = request.UnionId;
        var user = httpContextAccessor.HttpContext?.User;
        var hasAdminPrivilege = accessGuard.HasChamberOrAdminPrivilege();
        Guid? scopedInspectorProfileId = null;

        if (user != null && !hasAdminPrivilege && user.HasRole("union"))
        {
            var scopedUnionId = await accessGuard.ResolveScopedUnionIdAsync(cancellationToken);
            if (!scopedUnionId.HasValue || scopedUnionId.Value == Guid.Empty)
            {
                return new PagedAuditReportsDTO();
            }
            effectiveUnionId = scopedUnionId.Value;
        }
        else if (user != null && !hasAdminPrivilege && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector")))
        {
            scopedInspectorProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!scopedInspectorProfileId.HasValue || scopedInspectorProfileId.Value == Guid.Empty)
            {
                return new PagedAuditReportsDTO();
            }
        }

        var fromUtc = JalaliDateHelper.ParsePersianDateToUtcStart(request.FromDatePersian);
        var toUtc = JalaliDateHelper.ParsePersianDateToUtcEnd(request.ToDatePersian);
        var search = request.Search.CleanPersianText().NormalizeDigits();

        // 1. Voided Missions Query + Elasticsearch FullTextSearch
        var voidedQuery = missionRepository.MultipleResultQuery()
            .AndFilter(m => m.hidden && m.desc != null && m.desc.Contains("ابطال"))
            .Include(q => q.Include(m => m.Union))
            .Include(q => q.Include(m => m.BaseProfile))
            .Include(q => q.Include(m => m.Shops));

        if (effectiveUnionId.HasValue && effectiveUnionId.Value != Guid.Empty)
            voidedQuery.AndFilter(m => m.UnionId == effectiveUnionId.Value);
        if (scopedInspectorProfileId.HasValue && scopedInspectorProfileId.Value != Guid.Empty)
            voidedQuery.AndFilter(m => m.BaseProfileId == scopedInspectorProfileId.Value);
        if (fromUtc.HasValue)
            voidedQuery.AndFilter(m => m.LastModifiedAt >= fromUtc.Value);
        if (toUtc.HasValue)
            voidedQuery.AndFilter(m => m.LastModifiedAt <= toUtc.Value);

        var voidedUsedEs = false;
        List<Mission> voidedList;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var (matchedVoidedIds, usedEs) = await missionSearchService.SearchVoidedMissionIdsAsync(search, cancellationToken);
            voidedUsedEs = usedEs;
            if (usedEs)
            {
                if (matchedVoidedIds.Count == 0)
                {
                    voidedList = [];
                }
                else
                {
                    voidedQuery.AndFilter(m => matchedVoidedIds.Contains(m.Id));
                    voidedList = (await missionRepository.SearchAsync(voidedQuery, cancellationToken)).ToList();
                }
            }
            else
            {
                voidedQuery.AndFilter(m =>
                    (m.title != null && m.title.Contains(search)) ||
                    (m.desc != null && m.desc.Contains(search)) ||
                    m.Shops.Any(s =>
                        s.BusinessUnitName.Contains(search) ||
                        s.OperatorFirstName.Contains(search) ||
                        s.OperatorLastName.Contains(search)) ||
                    (m.Union != null && m.Union.OfficialName.Contains(search)));
                voidedList = (await missionRepository.SearchAsync(voidedQuery, cancellationToken)).ToList();
            }
        }
        else
        {
            voidedList = (await missionRepository.SearchAsync(voidedQuery, cancellationToken)).ToList();
        }

        // Load neighborhood names map (both NEIGHBORHOODS root and REG_* regions)
        var rootsAndRegions = (await constantRepository.SearchAsync(
            constantRepository.MultipleResultQuery().AndFilter(c =>
                !c.hidden &&
                (c.ConstantValue == NeighborhoodsRootCode ||
                 (c.ConstantValue != null && c.ConstantValue.StartsWith("REG_")))),
            cancellationToken)).ToList();
        var parentIds = rootsAndRegions.Select(c => c.Id).ToList();
        var neighborhoodsMap = new Dictionary<Guid, string>();
        if (parentIds.Count > 0)
        {
            var neighs = await constantRepository.SearchAsync(
                constantRepository.MultipleResultQuery().AndFilter(c => !c.hidden && c.ParentId.HasValue && parentIds.Contains(c.ParentId.Value)),
                cancellationToken);
            foreach (var n in neighs)
            {
                if (!string.IsNullOrWhiteSpace(n.title))
                {
                    neighborhoodsMap[n.Id] = n.title;
                }
            }
        }

        var voidedDtos = voidedList
            .OrderByDescending(x => x.LastModifiedAt)
            .Select(m => MapVoidedMission(m, neighborhoodsMap))
            .Where(v => MatchesOptionalFilters(v.UnionName, v.InspectorName, request.UnionName, request.InspectorName))
            .ToList();

        var voidedTotal = voidedDtos.Count;
        var voidedTotalPages = voidedTotal == 0 ? 1 : (int)Math.Ceiling(voidedTotal / (double)voidedPageSize);
        if (voidedPage > voidedTotalPages) voidedPage = voidedTotalPages;

        var pagedVoided = new PagedVoidedMissionsDTO
        {
            Items = voidedDtos.Skip((voidedPage - 1) * voidedPageSize).Take(voidedPageSize).ToList(),
            TotalCount = voidedTotal,
            Page = voidedPage,
            PageSize = voidedPageSize,
            TotalPages = voidedTotalPages,
            SearchEngineUsed = voidedUsedEs
        };

        // 2. Audit Traces Query + Elasticsearch FullTextSearch
        var tracesQuery = traceRepository.MultipleResultQuery()
            .AndFilter(t => !t.hidden && t.Mission != null && !t.Mission.hidden && !t.Mission.Disabled)
            .Include(q => q.Include(t => t.Mission).ThenInclude(m => m!.Union))
            .Include(q => q.Include(t => t.Mission).ThenInclude(m => m!.BaseProfile))
            .Include(q => q.Include(t => t.Mission).ThenInclude(m => m!.Shops));

        if (effectiveUnionId.HasValue && effectiveUnionId.Value != Guid.Empty)
            tracesQuery.AndFilter(t => t.Mission!.UnionId == effectiveUnionId.Value);
        if (scopedInspectorProfileId.HasValue && scopedInspectorProfileId.Value != Guid.Empty)
            tracesQuery.AndFilter(t => t.Mission!.BaseProfileId == scopedInspectorProfileId.Value);
        if (fromUtc.HasValue)
            tracesQuery.AndFilter(t => t.CreateAt >= fromUtc.Value);
        if (toUtc.HasValue)
            tracesQuery.AndFilter(t => t.CreateAt <= toUtc.Value);

        var tracesUsedEs = false;
        List<Trace> tracesList;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var (matchedTraceIds, usedEs) = await missionSearchService.SearchAuditTraceIdsAsync(search, cancellationToken);
            tracesUsedEs = usedEs;
            if (usedEs)
            {
                if (matchedTraceIds.Count == 0)
                {
                    tracesList = [];
                }
                else
                {
                    tracesQuery.AndFilter(t => matchedTraceIds.Contains(t.Id));
                    tracesList = (await traceRepository.SearchAsync(tracesQuery, cancellationToken)).ToList();
                }
            }
            else
            {
                tracesQuery.AndFilter(t =>
                    (t.title != null && t.title.Contains(search)) ||
                    (t.desc != null && t.desc.Contains(search)) ||
                    t.MissionStatus.Contains(search) ||
                    (t.Mission != null && (
                        t.Mission.Shops.Any(s => s.BusinessUnitName.Contains(search)) ||
                        (t.Mission.Union != null && t.Mission.Union.OfficialName.Contains(search)) ||
                        (t.Mission.BaseProfile != null && (
                            t.Mission.BaseProfile.FirstName.Contains(search) ||
                            t.Mission.BaseProfile.LastName.Contains(search))))));
                tracesList = (await traceRepository.SearchAsync(tracesQuery, cancellationToken)).ToList();
            }
        }
        else
        {
            tracesList = (await traceRepository.SearchAsync(tracesQuery, cancellationToken)).ToList();
        }

        var filteredTraces = tracesList
            .OrderByDescending(t => t.CreateAt)
            .Select(t =>
            {
                var m = t.Mission!;
                var shopName = m.Shops.FirstOrDefault(s => !s.hidden)?.BusinessUnitName ?? m.title ?? "ماموریت میدانی";
                var unionName = m.Union?.OfficialName ?? m.Union?.title ?? "—";
                var inspectorName = m.BaseProfile != null
                    ? $"{m.BaseProfile.FirstName} {m.BaseProfile.LastName}".Trim()
                    : "نامشخص";
                return (Trace: t, ShopName: shopName, UnionName: unionName, InspectorName: string.IsNullOrWhiteSpace(inspectorName) ? "نامشخص" : inspectorName);
            })
            .Where(x => MatchesOptionalFilters(x.UnionName, x.InspectorName, request.UnionName, request.InspectorName))
            .ToList();

        var tracesTotal = filteredTraces.Count;
        var tracesTotalPages = tracesTotal == 0 ? 1 : (int)Math.Ceiling(tracesTotal / (double)tracesPageSize);
        if (tracesPage > tracesTotalPages) tracesPage = tracesTotalPages;

        var pageTraces = filteredTraces
            .Skip((tracesPage - 1) * tracesPageSize)
            .Take(tracesPageSize)
            .ToList();

        var userIds = pageTraces.Select(x => x.Trace.UserCreated).Where(id => id != Guid.Empty).Distinct().ToList();
        var profileNamesMap = new Dictionary<Guid, string>();
        if (userIds.Count > 0)
        {
            var profiles = await baseProfileRepository.SearchAsync(
                baseProfileRepository.MultipleResultQuery()
                    .AndFilter(p => !p.hidden && (userIds.Contains(p.FusionUserId) || userIds.Contains(p.Id))),
                cancellationToken);
            foreach (var p in profiles)
            {
                var fullName = $"{p.FirstName} {p.LastName}".Trim();
                if (string.IsNullOrWhiteSpace(fullName)) fullName = p.title ?? "کاربر سامانه";
                if (p.FusionUserId != Guid.Empty) profileNamesMap[p.FusionUserId] = fullName;
                profileNamesMap[p.Id] = fullName;
            }
        }

        var traceDtos = pageTraces.Select(x => new AuditTraceReportItemDTO
        {
            TraceId = x.Trace.Id,
            MissionId = x.Trace.MissionId,
            ShopName = x.ShopName,
            UnionName = x.UnionName,
            InspectorName = x.InspectorName,
            MissionStatus = x.Trace.MissionStatus,
            Title = x.Trace.title ?? string.Empty,
            Description = x.Trace.desc ?? string.Empty,
            UserCreatedName = x.Trace.UserCreated != Guid.Empty
                ? profileNamesMap.GetValueOrDefault(x.Trace.UserCreated, "کاربر سامانه")
                : "کاربر سامانه",
            CreatedAtPersian = $"{JalaliDateHelper.ToJalaliDateString(x.Trace.CreateAt)} {JalaliDateHelper.ToTimeString(x.Trace.CreateAt)}",
            CreatedAtUtc = x.Trace.CreateAt
        }).ToList();

        var pagedTraces = new PagedAuditTracesDTO
        {
            Items = traceDtos,
            TotalCount = tracesTotal,
            Page = tracesPage,
            PageSize = tracesPageSize,
            TotalPages = tracesTotalPages,
            SearchEngineUsed = tracesUsedEs
        };

        return new PagedAuditReportsDTO
        {
            VoidedMissions = pagedVoided,
            AuditTraces = pagedTraces
        };
    }

    private static bool MatchesOptionalFilters(
        string unionName,
        string inspectorName,
        string? filterUnionName,
        string? filterInspectorName)
    {
        if (!string.IsNullOrWhiteSpace(filterUnionName) &&
            !string.Equals(unionName.Trim(), filterUnionName.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        if (!string.IsNullOrWhiteSpace(filterInspectorName) &&
            !string.Equals(inspectorName.Trim(), filterInspectorName.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        return true;
    }

    private static VoidedMissionReportItemDTO MapVoidedMission(Mission m, Dictionary<Guid, string> neighborhoodsMap)
    {
        var firstShop = m.Shops.FirstOrDefault();
        var inspectorName = m.BaseProfile != null
            ? $"{m.BaseProfile.FirstName} {m.BaseProfile.LastName}".Trim()
            : "نامشخص";

        var voidReason = string.Empty;
        var voidedBy = string.Empty;
        if (!string.IsNullOrWhiteSpace(m.desc))
        {
            var match = Regex.Match(m.desc, @"\[خطای انسانی / ابطال:\s*(?<reason>[^|\]]+)(?:\|\s*توسط کاربر:\s*(?<user>[^\]]+))?\]");
            if (match.Success)
            {
                voidReason = match.Groups["reason"].Value.Trim();
                voidedBy = match.Groups["user"].Value.Trim();
            }
        }

        if (string.IsNullOrWhiteSpace(voidReason))
            voidReason = "ثبت اشتباه / ابطال سیستمی";

        return new VoidedMissionReportItemDTO
        {
            MissionId = m.Id,
            ShopName = firstShop?.BusinessUnitName ?? m.title ?? "ماموریت میدانی",
            OperatorFullName = firstShop != null
                ? $"{firstShop.OperatorFirstName} {firstShop.OperatorLastName}".Trim()
                : "—",
            UnionName = m.Union?.OfficialName ?? m.Union?.title ?? "—",
            InspectorName = string.IsNullOrWhiteSpace(inspectorName) ? "نامشخص" : inspectorName,
            NeighborhoodName = neighborhoodsMap.GetValueOrDefault(m.NeighborhoodConstantId, "—"),
            VoidReason = voidReason,
            VoidedByInfo = string.IsNullOrWhiteSpace(voidedBy) ? "کاربر سامانه" : voidedBy,
            CreatedAtPersian = JalaliDateHelper.ToJalaliDateString(m.CreateAt),
            VoidedAtPersian = $"{JalaliDateHelper.ToJalaliDateString(m.LastModifiedAt)} {JalaliDateHelper.ToTimeString(m.LastModifiedAt)}",
            VoidedAtUtc = m.LastModifiedAt
        };
    }
}
