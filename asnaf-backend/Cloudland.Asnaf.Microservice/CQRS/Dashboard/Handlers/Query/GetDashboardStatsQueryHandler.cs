using Cloudland.APM.Models;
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

public sealed class GetDashboardStatsQueryHandler(
    IRepository<Shop> shopRepository,
    IRepository<Mission> missionRepository,
    IRepository<Constant> constantRepository,
    IHttpContextAccessor httpContextAccessor,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService)
    : IRequestHandler<GetDashboardStatsQuery, DashboardOverviewDTO>
{
    private const string NeighborhoodsRootCode = "NEIGHBORHOODS";
    private static readonly HashSet<string> ClosedStatuses = ["dismissed", "completed", "unsealed"];
    private static readonly HashSet<string> Warning72hStatuses = ["warning_72h", "warning_1", "warning"];
    private static readonly HashSet<string> SealOrderStatuses = ["seal_ordered", "seal_requested", "readySeal"];
    private static readonly HashSet<string> DismissedOrUnsealedStatuses = ["dismissed", "unsealed"];

    public async Task<DashboardOverviewDTO> Handle(GetDashboardStatsQuery request, CancellationToken cancellationToken)
    {
        Guid? effectiveUnionId = request.UnionId;

        var user = httpContextAccessor.HttpContext?.User;
        var hasAdminPrivilege = accessGuard.HasChamberOrAdminPrivilege();
        Guid? scopedInspectorProfileId = null;
        if (user != null && !hasAdminPrivilege && user.HasRole("union"))
        {
            var scopedUnionId = await accessGuard.ResolveScopedUnionIdAsync(cancellationToken);
            if (!scopedUnionId.HasValue || scopedUnionId.Value == Guid.Empty)
            {
                return new DashboardOverviewDTO();
            }
            effectiveUnionId = scopedUnionId.Value;
        }
        else if (user != null && !hasAdminPrivilege && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector")))
        {
            scopedInspectorProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!scopedInspectorProfileId.HasValue || scopedInspectorProfileId.Value == Guid.Empty)
            {
                return new DashboardOverviewDTO();
            }
        }

        var shopsMultiQuery = shopRepository.MultipleResultQuery()
            .AndFilter(s => !s.hidden && !s.Disabled)
            .Include(q => q.Include(s => s.Union))
            .Include(q => q.Include(s => s.Mission));

        var missionsMultiQuery = missionRepository.MultipleResultQuery()
            .AndFilter(m => !m.hidden && !m.Disabled)
            .Include(q => q.Include(m => m.Union))
            .Include(q => q.Include(m => m.Traces));

        if (effectiveUnionId.HasValue && effectiveUnionId.Value != Guid.Empty)
        {
            shopsMultiQuery.AndFilter(s => s.UnionId == effectiveUnionId.Value);
            missionsMultiQuery.AndFilter(m => m.UnionId == effectiveUnionId.Value);
        }

        if (scopedInspectorProfileId.HasValue && scopedInspectorProfileId.Value != Guid.Empty)
        {
            shopsMultiQuery.AndFilter(s => s.Mission != null && s.Mission.BaseProfileId == scopedInspectorProfileId.Value);
            missionsMultiQuery.AndFilter(m => m.BaseProfileId == scopedInspectorProfileId.Value);
        }

        var fromUtc = JalaliDateHelper.ParsePersianDateToUtcStart(request.FromDatePersian);
        var toUtc = JalaliDateHelper.ParsePersianDateToUtcEnd(request.ToDatePersian);

        if (fromUtc.HasValue)
            missionsMultiQuery.AndFilter(m => m.CreateAt >= fromUtc.Value);
        if (toUtc.HasValue)
            missionsMultiQuery.AndFilter(m => m.CreateAt <= toUtc.Value);

        var shops = (await shopRepository.SearchAsync(shopsMultiQuery, cancellationToken)).ToList();
        var missions = (await missionRepository.SearchAsync(missionsMultiQuery, cancellationToken)).ToList();

        var rootQuery = constantRepository.MultipleResultQuery().AndFilter(c =>
            !c.hidden &&
            (c.ConstantValue == NeighborhoodsRootCode ||
             (c.ConstantValue != null && c.ConstantValue.StartsWith("REG_"))));
        var rootAndRegions = (await constantRepository.SearchAsync(rootQuery, cancellationToken)).ToList();
        var parentIds = rootAndRegions.Select(c => c.Id).ToList();

        var neighborhoodNamesMap = new Dictionary<Guid, string>();
        if (parentIds.Count > 0)
        {
            var neighQuery = constantRepository.MultipleResultQuery().AndFilter(c => c.ParentId.HasValue && parentIds.Contains(c.ParentId.Value) && !c.hidden && !c.Disabled);
            var neighConstants = await constantRepository.SearchAsync(neighQuery, cancellationToken);
            foreach (var c in neighConstants)
            {
                if (!string.IsNullOrWhiteSpace(c.title))
                {
                    neighborhoodNamesMap[c.Id] = c.title;
                }
            }
        }

        var result = new DashboardOverviewDTO
        {
            TotalShops = shops.Count,
            Warnings72hCount = shops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && Warning72hStatuses.Contains(s.CurrentStatus)),
            SealOrderedCount = shops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && SealOrderStatuses.Contains(s.CurrentStatus)),
            SealedCount = shops.Count(s => string.Equals(s.CurrentStatus, "sealed", StringComparison.OrdinalIgnoreCase)),
            DismissedOrUnsealedCount = shops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && DismissedOrUnsealedStatuses.Contains(s.CurrentStatus))
        };

        foreach (var name in neighborhoodNamesMap.Values)
        {
            if (!string.IsNullOrWhiteSpace(name) && !result.NeighborhoodHeatCounts.ContainsKey(name))
            {
                result.NeighborhoodHeatCounts[name] = 0;
            }
        }

        var monthlyBuckets = new Dictionary<string, (int Missions, int Seals)>();

        foreach (var mission in missions)
        {
            var latestStatus = mission.Traces
                .Where(t => !t.hidden)
                .OrderByDescending(t => t.CreateAt)
                .Select(t => t.MissionStatus)
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(latestStatus) || !ClosedStatuses.Contains(latestStatus))
            {
                result.ActiveMissions++;
            }

            if (neighborhoodNamesMap.TryGetValue(mission.NeighborhoodConstantId, out var nName) &&
                !string.IsNullOrWhiteSpace(nName))
            {
                result.NeighborhoodHeatCounts[nName] = result.NeighborhoodHeatCounts.GetValueOrDefault(nName) + 1;
            }

            var jalaliDate = JalaliDateHelper.ToJalaliDateString(mission.CreateAt);
            var monthKey = jalaliDate.Length >= 7 ? jalaliDate[..7] : jalaliDate;
            var current = monthlyBuckets.GetValueOrDefault(monthKey);
            var isSealed = string.Equals(latestStatus, "sealed", StringComparison.OrdinalIgnoreCase);
            monthlyBuckets[monthKey] = (current.Missions + 1, current.Seals + (isSealed ? 1 : 0));
        }

        foreach (var shop in shops)
        {
            var unionName = shop.Union?.OfficialName;
            if (!string.IsNullOrWhiteSpace(unionName))
            {
                result.UnionBreakdown[unionName] = result.UnionBreakdown.GetValueOrDefault(unionName) + 1;
            }
        }

        result.MonthlyTrends = monthlyBuckets
            .OrderBy(kvp => kvp.Key)
            .Select(kvp => new MonthlyTrendItemDTO
            {
                Month = kvp.Key,
                MissionCount = kvp.Value.Missions,
                SealCount = kvp.Value.Seals
            })
            .ToList();

        return result;
    }
}
