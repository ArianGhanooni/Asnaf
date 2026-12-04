using System.Text.Json;
using System.Text.RegularExpressions;
using Cloudland.APM.Models;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.APM.Utils.Calendar;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Dashboard.Queries;
using Cloudland.Asnaf.Microservice.Extensions;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace Cloudland.Asnaf.Microservice.CQRS.Dashboard.Handlers.Query;

public sealed class GetAdminReportsQueryHandler(
    IRepository<Shop> shopRepository,
    IRepository<Mission> missionRepository,
    IRepository<Transaction> transactionRepository,
    IRepository<Union> unionRepository,
    IRepository<UserInspector> userInspectorRepository,
    IRepository<Constant> constantRepository,
    IRepository<BaseProfile> baseProfileRepository,
    IOptions<AsnafLookupOptions> lookupOptions,
    IHttpContextAccessor httpContextAccessor,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService,
    IFuzzyRiskEngineService fuzzyRiskEngine,
    IDistributedCache distributedCache)
    : IRequestHandler<GetAdminReportsQuery, AdminReportsOverviewDTO>
{
    private const string NeighborhoodsRootCode = "NEIGHBORHOODS";
    private const string RegionsRootCode = "REGIONS";

    private static readonly HashSet<string> ClosedSlaStatuses =
        ["dismissed", "completed", "unsealed", "licensed", "sealed"];

    private static readonly HashSet<string> Warning72hStatuses =
        ["warning_72h", "warning_1", "warning"];

    private static readonly HashSet<string> AmakenStatuses =
        ["amaken_secondary", "warning_2"];

    private static readonly HashSet<string> SealOrderStatuses =
        ["seal_requested", "seal_ordered", "readySeal", "collect"];

    private static readonly HashSet<string> ResolvedStatuses =
        ["dismissed", "unsealed", "completed"];

    public async Task<AdminReportsOverviewDTO> Handle(GetAdminReportsQuery request, CancellationToken cancellationToken)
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
                return new AdminReportsOverviewDTO();
            }
            effectiveUnionId = scopedUnionId.Value;
        }
        else if (user != null && !hasAdminPrivilege && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector")))
        {
            scopedInspectorProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!scopedInspectorProfileId.HasValue || scopedInspectorProfileId.Value == Guid.Empty)
            {
                return new AdminReportsOverviewDTO();
            }
        }

        var cacheKey = $"admin-reports:{effectiveUnionId}:{scopedInspectorProfileId}:{request.FromDatePersian}:{request.ToDatePersian}";
        try
        {
            var cachedJson = await distributedCache.GetStringAsync(cacheKey, cancellationToken);
            if (!string.IsNullOrWhiteSpace(cachedJson))
            {
                var cached = JsonSerializer.Deserialize<AdminReportsOverviewDTO>(cachedJson);
                if (cached != null) return cached;
            }
        }
        catch
        {
            // Ignore distributed cache errors and compute report directly from DB
        }

        var fromUtc = JalaliDateHelper.ParsePersianDateToUtcStart(request.FromDatePersian);
        var toUtc = JalaliDateHelper.ParsePersianDateToUtcEnd(request.ToDatePersian);

        var shopsQuery = shopRepository.MultipleResultQuery()
            .AndFilter(s => !s.hidden && !s.Disabled)
            .Include(q => q.Include(s => s.Union))
            .Include(q => q.Include(s => s.Mission).ThenInclude(m => m!.BaseProfile))
            .Include(q => q.Include(s => s.Mission).ThenInclude(m => m!.Traces));

        var missionsQuery = missionRepository.MultipleResultQuery()
            .AndFilter(m => !m.hidden && !m.Disabled)
            .Include(q => q.Include(m => m.Union))
            .Include(q => q.Include(m => m.BaseProfile))
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.AllowedNeighborhoods))
            .Include(q => q.Include(m => m.Traces));

        var voidedMissionsQuery = missionRepository.MultipleResultQuery()
            .AndFilter(m => m.hidden && m.desc != null && m.desc.Contains("ابطال"))
            .Include(q => q.Include(m => m.Union))
            .Include(q => q.Include(m => m.BaseProfile))
            .Include(q => q.Include(m => m.Shops));

        if (effectiveUnionId.HasValue && effectiveUnionId.Value != Guid.Empty)
        {
            shopsQuery.AndFilter(s => s.UnionId == effectiveUnionId.Value);
            missionsQuery.AndFilter(m => m.UnionId == effectiveUnionId.Value);
            voidedMissionsQuery.AndFilter(m => m.UnionId == effectiveUnionId.Value);
        }

        if (scopedInspectorProfileId.HasValue && scopedInspectorProfileId.Value != Guid.Empty)
        {
            shopsQuery.AndFilter(s => s.Mission != null && s.Mission.BaseProfileId == scopedInspectorProfileId.Value);
            missionsQuery.AndFilter(m => m.BaseProfileId == scopedInspectorProfileId.Value);
            voidedMissionsQuery.AndFilter(m => m.BaseProfileId == scopedInspectorProfileId.Value);
        }

        if (fromUtc.HasValue)
        {
            missionsQuery.AndFilter(m => m.CreateAt >= fromUtc.Value || m.Traces.Any(t => !t.hidden && t.CreateAt >= fromUtc.Value));
            voidedMissionsQuery.AndFilter(m => m.LastModifiedAt >= fromUtc.Value);
        }
        if (toUtc.HasValue)
        {
            missionsQuery.AndFilter(m => m.CreateAt <= toUtc.Value || m.Traces.Any(t => !t.hidden && t.CreateAt <= toUtc.Value));
            voidedMissionsQuery.AndFilter(m => m.LastModifiedAt <= toUtc.Value);
        }

        var shops = (await shopRepository.SearchAsync(shopsQuery, cancellationToken)).ToList();
        var missions = (await missionRepository.SearchAsync(missionsQuery, cancellationToken)).ToList();
        var voidedMissions = (await missionRepository.SearchAsync(voidedMissionsQuery, cancellationToken)).ToList();

        var filteredShops = shops.Where(s =>
            (!fromUtc.HasValue || s.CreateAt >= fromUtc.Value || s.LastModifiedAt >= fromUtc.Value) &&
            (!toUtc.HasValue || s.CreateAt <= toUtc.Value)).ToList();

        var transactions = (await transactionRepository.SearchAsync(
            transactionRepository.MultipleResultQuery().AndFilter(t => !t.hidden),
            cancellationToken)).ToList();
        var transactionsByMission = transactions
            .GroupBy(t => t.MissionId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreateAt).ToList());

        var unionsQuery = unionRepository.MultipleResultQuery()
            .AndFilter(u => !u.hidden)
            .Include(q => q.Include(u => u.UserInspectors))
            .Include(q => q.Include(u => u.UserUnions));
        if (effectiveUnionId.HasValue && effectiveUnionId.Value != Guid.Empty)
        {
            unionsQuery.AndFilter(u => u.Id == effectiveUnionId.Value);
        }
        var unions = (await unionRepository.SearchAsync(unionsQuery, cancellationToken)).ToList();

        var allUnionsInspectorsCount = (await userInspectorRepository.SearchAsync(
            userInspectorRepository.MultipleResultQuery()
                .AndFilter(ui => !ui.hidden && !ui.Disabled && ui.desc == "ALL_UNIONS"),
            cancellationToken))
            .Select(ui => ui.BaseProfileId)
            .Distinct()
            .Count();

        var (neighborhoodsMap, districtsMap, categoriesMap, neighborhoodDistrictsMap, customZones) = await LoadConstantMapsAsync(cancellationToken);

        var traceUserIds = missions
            .SelectMany(m => m.Traces)
            .Select(t => t.UserCreated)
            .Concat(filteredShops.Select(s => s.UserCreated))
            .Concat(filteredShops.Where(s => s.Mission != null && s.Mission.BaseProfileId != Guid.Empty).Select(s => s.Mission!.BaseProfileId))
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();
        var profileNamesMap = await LoadProfileNamesMapAsync(traceUserIds, cancellationToken);

        var riskSettings = await fuzzyRiskEngine.GetSettingsAsync(cancellationToken);

        var result = new AdminReportsOverviewDTO
        {
            FinancialResolutions = BuildFinancialResolutions(missions, transactionsByMission, neighborhoodsMap, districtsMap, profileNamesMap, fromUtc, toUtc),
            VoidedMissions = BuildVoidedMissions(voidedMissions, neighborhoodsMap),
            NeighborhoodCoverages = BuildNeighborhoodCoverages(missions, filteredShops, neighborhoodsMap, districtsMap, neighborhoodDistrictsMap, customZones),
            UnionPerformances = BuildUnionPerformances(unions, filteredShops, missions, categoriesMap, allUnionsInspectorsCount),
            SlaAgingItems = BuildSlaAgingItems(filteredShops, neighborhoodsMap, profileNamesMap),
            RepeatOffenders = BuildRepeatOffenders(filteredShops, neighborhoodsMap),
            FunnelStages = BuildFunnelStages(missions, filteredShops),
            RecentAuditTraces = BuildRecentAuditTraces(missions, profileNamesMap, fromUtc, toUtc),
            MonthlyTrends = BuildMonthlyTrends(missions),
            RiskSummary = BuildRiskDistributionSummary(filteredShops, missions, unions, neighborhoodsMap, fuzzyRiskEngine, riskSettings)
        };

        try
        {
            await distributedCache.SetStringAsync(
                cacheKey,
                JsonSerializer.Serialize(result),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30) },
                cancellationToken);
        }
        catch
        {
            // Ignore distributed cache write errors
        }
        return result;
    }

    private sealed record CustomZoneDefinition(
        string Id,
        string Name,
        string Region,
        List<(double Lat, double Lng)> Polygon);

    private async Task<(
        Dictionary<Guid, string> Neighborhoods,
        Dictionary<Guid, string> Districts,
        Dictionary<Guid, string> Categories,
        Dictionary<Guid, string> NeighborhoodDistricts,
        List<CustomZoneDefinition> CustomZones)>
        LoadConstantMapsAsync(CancellationToken ct)
    {
        var categoryRootCode = lookupOptions.Value.UnionCategoryRootCode;
        var roots = (await constantRepository.SearchAsync(
            constantRepository.MultipleResultQuery().AndFilter(c =>
                !c.hidden &&
                (c.ConstantValue == NeighborhoodsRootCode ||
                 c.ConstantValue == RegionsRootCode ||
                 c.ConstantValue == categoryRootCode ||
                 (c.ConstantValue != null && c.ConstantValue.StartsWith("REG_")))),
            ct)).ToList();

        var neighRoot = roots.FirstOrDefault(c => c.ConstantValue == NeighborhoodsRootCode);
        var regionRoot = roots.FirstOrDefault(c => c.ConstantValue == RegionsRootCode);
        var categoryRoot = roots.FirstOrDefault(c => !string.IsNullOrWhiteSpace(categoryRootCode) && c.ConstantValue == categoryRootCode);

        var parentIds = new List<Guid>();
        if (neighRoot != null) parentIds.Add(neighRoot.Id);
        if (regionRoot != null) parentIds.Add(regionRoot.Id);
        if (categoryRoot != null) parentIds.Add(categoryRoot.Id);

        var neighborhoods = new Dictionary<Guid, string>();
        var districts = new Dictionary<Guid, string>();
        var categories = new Dictionary<Guid, string>();
        var neighborhoodDistricts = new Dictionary<Guid, string>();
        var customZones = ParseCustomZonesGeoJson(regionRoot?.JsonData);

        foreach (var reg in roots.Where(c => c.ConstantValue != null && c.ConstantValue.StartsWith("REG_") && !c.Disabled))
        {
            districts[reg.Id] = reg.title ?? string.Empty;
        }

        if (parentIds.Count > 0)
        {
            var children = (await constantRepository.SearchAsync(
                constantRepository.MultipleResultQuery()
                    .AndFilter(c => !c.hidden && !c.Disabled && c.ParentId.HasValue && parentIds.Contains(c.ParentId.Value)),
                ct)).ToList();

            foreach (var child in children)
            {
                if (neighRoot != null && child.ParentId == neighRoot.Id)
                    neighborhoods[child.Id] = child.title ?? string.Empty;
                else if (regionRoot != null && child.ParentId == regionRoot.Id)
                    districts[child.Id] = child.title ?? string.Empty;
                else if (categoryRoot != null && child.ParentId == categoryRoot.Id)
                    categories[child.Id] = child.title ?? string.Empty;
            }
        }

        var regionIds = districts.Keys.ToList();
        if (regionIds.Count > 0)
        {
            var regionNeighborhoods = (await constantRepository.SearchAsync(
                constantRepository.MultipleResultQuery()
                    .AndFilter(c => !c.hidden && !c.Disabled && c.ParentId.HasValue && regionIds.Contains(c.ParentId.Value)),
                ct)).ToList();

            foreach (var rn in regionNeighborhoods)
            {
                var title = rn.title ?? string.Empty;
                if (string.IsNullOrWhiteSpace(title)) continue;
                neighborhoods[rn.Id] = title;
                if (rn.ParentId.HasValue && districts.TryGetValue(rn.ParentId.Value, out var dTitle) && !string.IsNullOrWhiteSpace(dTitle))
                {
                    neighborhoodDistricts[rn.Id] = dTitle;
                }
            }
        }

        return (neighborhoods, districts, categories, neighborhoodDistricts, customZones);
    }

    private static List<CustomZoneDefinition> ParseCustomZonesGeoJson(string? rawJsonData)
    {
        var list = new List<CustomZoneDefinition>();
        if (string.IsNullOrWhiteSpace(rawJsonData)) return list;

        try
        {
            using var outerDoc = JsonDocument.Parse(rawJsonData);
            var rootElem = outerDoc.RootElement;

            if (rootElem.ValueKind == JsonValueKind.String)
            {
                var innerJson = rootElem.GetString();
                if (string.IsNullOrWhiteSpace(innerJson)) return list;
                using var innerDoc = JsonDocument.Parse(innerJson);
                ExtractCustomZonesFromArray(innerDoc.RootElement, list);
            }
            else if (rootElem.ValueKind == JsonValueKind.Array)
            {
                ExtractCustomZonesFromArray(rootElem, list);
            }
        }
        catch
        {
            // Ignore malformed custom zone JSON
        }

        return list;
    }

    private static void ExtractCustomZonesFromArray(JsonElement arrayElem, List<CustomZoneDefinition> list)
    {
        if (arrayElem.ValueKind != JsonValueKind.Array) return;

        foreach (var item in arrayElem.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var id = item.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.String
                ? (idProp.GetString()?.Trim() ?? string.Empty)
                : string.Empty;
            var name = item.TryGetProperty("name", out var nameProp) && nameProp.ValueKind == JsonValueKind.String
                ? (nameProp.GetString()?.Trim() ?? string.Empty)
                : string.Empty;
            var region = item.TryGetProperty("region", out var regProp) && regProp.ValueKind == JsonValueKind.String
                ? (regProp.GetString()?.Trim() ?? "اهواز")
                : "اهواز";

            if (string.IsNullOrWhiteSpace(name)) continue;

            var polygon = new List<(double Lat, double Lng)>();
            if (item.TryGetProperty("polygon", out var polyProp) && polyProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var pt in polyProp.EnumerateArray())
                {
                    if (pt.ValueKind == JsonValueKind.Array && pt.GetArrayLength() >= 2 &&
                        pt[0].TryGetDouble(out var lat) && pt[1].TryGetDouble(out var lng))
                    {
                        polygon.Add((lat, lng));
                    }
                }
            }

            if (polygon.Count >= 3)
            {
                list.Add(new CustomZoneDefinition(
                    string.IsNullOrWhiteSpace(id) ? name : id,
                    name,
                    string.IsNullOrWhiteSpace(region) ? "اهواز" : region,
                    polygon));
            }
        }
    }

    private async Task<Dictionary<Guid, string>> LoadProfileNamesMapAsync(List<Guid> userIds, CancellationToken ct)
    {
        if (userIds.Count == 0) return new Dictionary<Guid, string>();

        var profiles = await baseProfileRepository.SearchAsync(
            baseProfileRepository.MultipleResultQuery()
                .AndFilter(p => userIds.Contains(p.FusionUserId) || userIds.Contains(p.Id)),
            ct);

        var map = new Dictionary<Guid, string>();
        foreach (var p in profiles)
        {
            var fullName = $"{p.FirstName} {p.LastName}".Trim();
            if (string.IsNullOrWhiteSpace(fullName)) continue;
            map[p.Id] = fullName;
            if (p.FusionUserId != Guid.Empty) map[p.FusionUserId] = fullName;
        }
        return map;
    }

    private static List<FinancialResolutionReportItemDTO> BuildFinancialResolutions(
        List<Mission> missions,
        Dictionary<Guid, List<Transaction>> transactionsByMission,
        Dictionary<Guid, string> neighborhoodsMap,
        Dictionary<Guid, string> districtsMap,
        Dictionary<Guid, string> profileNamesMap,
        DateTime? fromUtc,
        DateTime? toUtc)
    {
        var items = new List<FinancialResolutionReportItemDTO>();

        foreach (var mission in missions)
        {
            var resolutionTraces = mission.Traces
                .Where(t => !t.hidden &&
                    (string.Equals(t.MissionStatus, "dismissed", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(t.MissionStatus, "unsealed", StringComparison.OrdinalIgnoreCase)))
                .Where(t => (!fromUtc.HasValue || t.CreateAt >= fromUtc.Value) && (!toUtc.HasValue || t.CreateAt <= toUtc.Value))
                .OrderByDescending(t => t.CreateAt)
                .ToList();

            var firstShop = mission.Shops.FirstOrDefault(s => !s.hidden);
            var unionName = mission.Union?.OfficialName ?? mission.Union?.title ?? "اتحادیه نامشخص";
            var neighName = neighborhoodsMap.GetValueOrDefault(mission.NeighborhoodConstantId, string.Empty);
            var districtName = districtsMap.GetValueOrDefault(mission.MunicipalDistrictConstantId, "اهواز");

            foreach (var trace in resolutionTraces)
            {
                var isDismissal = string.Equals(trace.MissionStatus, "dismissed", StringComparison.OrdinalIgnoreCase);
                var paymentCode = ExtractSegment(trace.desc, "شناسه فیش واریزی:");
                if (string.IsNullOrWhiteSpace(paymentCode) &&
                    transactionsByMission.TryGetValue(mission.Id, out var missionTx))
                {
                    paymentCode = missionTx.FirstOrDefault()?.PaymentCode ?? string.Empty;
                }

                var letterNo = ExtractSegment(trace.desc, "شماره نامه:");
                var graceEndDate = ExtractSegment(trace.desc, "مهلت مقرر تا:");
                var notes = ExtractSegment(trace.desc, "توضیحات:");
                var resolvedBy = trace.UserCreated != Guid.Empty
                    ? profileNamesMap.GetValueOrDefault(trace.UserCreated, "کاربر سامانه")
                    : "کاربر سامانه";

                items.Add(new FinancialResolutionReportItemDTO
                {
                    MissionId = mission.Id,
                    ShopId = firstShop?.Id,
                    ShopName = firstShop?.BusinessUnitName ?? mission.title ?? "واحد صنفی",
                    OperatorFullName = firstShop != null
                        ? $"{firstShop.OperatorFirstName} {firstShop.OperatorLastName}".Trim()
                        : "—",
                    OperatorNationalCode = firstShop?.OperatorNationalCode ?? string.Empty,
                    UnionName = unionName,
                    NeighborhoodName = neighName,
                    DistrictName = districtName,
                    ResolutionType = isDismissal ? "dismissed" : "unsealed",
                    ResolutionTitle = isDismissal ? "منع پیگیری (مصالحه)" : "فک پلمپ اداری",
                    PaymentCode = paymentCode,
                    LetterNo = letterNo,
                    GraceEndDate = graceEndDate,
                    Notes = notes,
                    ResolvedByUserName = resolvedBy,
                    ResolvedAtPersian = $"{JalaliDateHelper.ToJalaliDateString(trace.CreateAt)} {JalaliDateHelper.ToTimeString(trace.CreateAt)}",
                    ResolvedAtUtc = trace.CreateAt
                });
            }
        }

        return items.OrderByDescending(i => i.ResolvedAtUtc).ToList();
    }

    private static List<VoidedMissionReportItemDTO> BuildVoidedMissions(
        List<Mission> voidedMissions,
        Dictionary<Guid, string> neighborhoodsMap)
    {
        var items = new List<VoidedMissionReportItemDTO>(voidedMissions.Count);

        foreach (var m in voidedMissions.OrderByDescending(x => x.LastModifiedAt))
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

            items.Add(new VoidedMissionReportItemDTO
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
            });
        }

        return items;
    }

    private static List<NeighborhoodCoverageReportItemDTO> BuildNeighborhoodCoverages(
        List<Mission> missions,
        List<Shop> shops,
        Dictionary<Guid, string> neighborhoodsMap,
        Dictionary<Guid, string> districtsMap,
        Dictionary<Guid, string> neighborhoodDistrictsMap,
        List<CustomZoneDefinition> customZones)
    {
        var items = new List<NeighborhoodCoverageReportItemDTO>(neighborhoodsMap.Count + customZones.Count);

        var customZonesByName = new Dictionary<string, CustomZoneDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var cz in customZones)
        {
            var norm = NormalizePersianName(cz.Name);
            if (!string.IsNullOrWhiteSpace(norm) && !customZonesByName.ContainsKey(norm))
            {
                customZonesByName[norm] = cz;
            }
        }

        var matchedCustomZoneNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (neighId, neighName) in neighborhoodsMap)
        {
            if (string.IsNullOrWhiteSpace(neighName)) continue;

            var normNeighName = NormalizePersianName(neighName);
            CustomZoneDefinition? matchedZone = null;
            if (!string.IsNullOrWhiteSpace(normNeighName) && customZonesByName.TryGetValue(normNeighName, out var exactZone))
            {
                matchedZone = exactZone;
                matchedCustomZoneNames.Add(normNeighName);
            }

            var neighMissions = missions.Where(m =>
                m.NeighborhoodConstantId == neighId ||
                m.AllowedNeighborhoods.Any(an => !an.hidden && an.NeighborhoodConstantId == neighId) ||
                (matchedZone != null && IsMissionInCustomZone(m, matchedZone)) ||
                IsMissionMatchingNeighborhoodText(m, normNeighName)).ToList();

            var neighShops = shops.Where(s =>
                s.NeighborhoodConstantId == neighId ||
                (matchedZone != null && IsShopInCustomZone(s, matchedZone)) ||
                IsShopMatchingNeighborhoodText(s, normNeighName)).ToList();

            var districtName = neighborhoodDistrictsMap.TryGetValue(neighId, out var explicitDistrict) && !string.IsNullOrWhiteSpace(explicitDistrict)
                ? explicitDistrict
                : string.Empty;

            if (string.IsNullOrWhiteSpace(districtName) && matchedZone != null && !string.IsNullOrWhiteSpace(matchedZone.Region))
            {
                districtName = matchedZone.Region;
            }

            if (string.IsNullOrWhiteSpace(districtName))
            {
                var districtId = neighShops.Select(s => s.MunicipalDistrictConstantId).FirstOrDefault(d => d.HasValue && d.Value != Guid.Empty)
                    ?? neighMissions.Select(m => m.MunicipalDistrictConstantId).FirstOrDefault(d => d != Guid.Empty);

                districtName = districtId != Guid.Empty && districtsMap.TryGetValue(districtId, out var dName) && !string.IsNullOrWhiteSpace(dName)
                    ? dName
                    : "اهواز";
            }

            var latestDate = neighMissions
                .Select(m => m.CreateAt)
                .Concat(neighShops.Select(s => s.CreateAt))
                .DefaultIfEmpty()
                .Max();

            var assignedInspectors = neighMissions
                .Select(m => m.BaseProfileId)
                .Where(id => id != Guid.Empty)
                .Distinct()
                .Count();

            items.Add(new NeighborhoodCoverageReportItemDTO
            {
                NeighborhoodId = neighId,
                NeighborhoodName = neighName,
                DistrictName = districtName,
                TotalMissions = neighMissions.Count,
                TotalShops = neighShops.Count,
                WarningsCount = neighShops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && Warning72hStatuses.Contains(s.CurrentStatus)),
                SealedCount = neighShops.Count(s => string.Equals(s.CurrentStatus, "sealed", StringComparison.OrdinalIgnoreCase)),
                DismissedOrUnsealedCount = neighShops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && ResolvedStatuses.Contains(s.CurrentStatus)),
                AssignedInspectorsCount = assignedInspectors,
                LastInspectionDatePersian = latestDate == default ? "بدون سابقه" : JalaliDateHelper.ToJalaliDateString(latestDate),
                IsCovered = neighMissions.Count > 0 || neighShops.Count > 0
            });
        }

        // Also include custom drawn geographic zones that are not already in tblConstant neighborhoods
        foreach (var cz in customZones)
        {
            var normZoneName = NormalizePersianName(cz.Name);
            if (string.IsNullOrWhiteSpace(normZoneName) || matchedCustomZoneNames.Contains(normZoneName))
            {
                continue;
            }
            matchedCustomZoneNames.Add(normZoneName);

            var zoneMissions = missions.Where(m =>
                IsMissionInCustomZone(m, cz) ||
                IsMissionMatchingNeighborhoodText(m, normZoneName)).ToList();

            var zoneShops = shops.Where(s =>
                IsShopInCustomZone(s, cz) ||
                IsShopMatchingNeighborhoodText(s, normZoneName)).ToList();

            var latestDate = zoneMissions
                .Select(m => m.CreateAt)
                .Concat(zoneShops.Select(s => s.CreateAt))
                .DefaultIfEmpty()
                .Max();

            var assignedInspectors = zoneMissions
                .Select(m => m.BaseProfileId)
                .Where(id => id != Guid.Empty)
                .Distinct()
                .Count();

            items.Add(new NeighborhoodCoverageReportItemDTO
            {
                NeighborhoodId = ToDeterministicGuid(cz.Id),
                NeighborhoodName = cz.Name,
                DistrictName = string.IsNullOrWhiteSpace(cz.Region) ? "اهواز" : cz.Region,
                TotalMissions = zoneMissions.Count,
                TotalShops = zoneShops.Count,
                WarningsCount = zoneShops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && Warning72hStatuses.Contains(s.CurrentStatus)),
                SealedCount = zoneShops.Count(s => string.Equals(s.CurrentStatus, "sealed", StringComparison.OrdinalIgnoreCase)),
                DismissedOrUnsealedCount = zoneShops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && ResolvedStatuses.Contains(s.CurrentStatus)),
                AssignedInspectorsCount = assignedInspectors,
                LastInspectionDatePersian = latestDate == default ? "بدون سابقه" : JalaliDateHelper.ToJalaliDateString(latestDate),
                IsCovered = zoneMissions.Count > 0 || zoneShops.Count > 0
            });
        }

        return items
            .OrderByDescending(i => i.TotalMissions + i.TotalShops)
            .ThenBy(i => i.NeighborhoodName)
            .ToList();
    }

    private static bool IsShopInCustomZone(Shop shop, CustomZoneDefinition zone)
    {
        return GeoCoordinateValidator.IsValidCoordinate(shop.Latitude, shop.Longitude) &&
               IsPointInPolygon(shop.Latitude, shop.Longitude, zone.Polygon);
    }

    private static bool IsMissionInCustomZone(Mission mission, CustomZoneDefinition zone)
    {
        return mission.Shops.Any(s => !s.hidden && IsShopInCustomZone(s, zone));
    }

    private static bool IsShopMatchingNeighborhoodText(Shop shop, string normalizedNeighName)
    {
        if (string.IsNullOrWhiteSpace(normalizedNeighName) || normalizedNeighName.Length < 3) return false;
        var addr = NormalizePersianName(shop.BusinessUnitAddress);
        return !string.IsNullOrWhiteSpace(addr) && addr.Contains(normalizedNeighName, StringComparison.Ordinal);
    }

    private static bool IsMissionMatchingNeighborhoodText(Mission mission, string normalizedNeighName)
    {
        if (string.IsNullOrWhiteSpace(normalizedNeighName) || normalizedNeighName.Length < 3) return false;
        var title = NormalizePersianName(mission.title);
        if (!string.IsNullOrWhiteSpace(title) && title.Contains(normalizedNeighName, StringComparison.Ordinal))
            return true;
        var desc = NormalizePersianName(mission.desc);
        if (!string.IsNullOrWhiteSpace(desc) && desc.Contains(normalizedNeighName, StringComparison.Ordinal))
            return true;
        return mission.Shops.Any(s => !s.hidden && IsShopMatchingNeighborhoodText(s, normalizedNeighName));
    }

    private static bool IsPointInPolygon(double lat, double lng, List<(double Lat, double Lng)> polygon)
    {
        if (polygon.Count < 3) return false;
        var inside = false;
        for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
        {
            var (xi, yi) = polygon[i];
            var (xj, yj) = polygon[j];
            var intersect = ((yi > lng) != (yj > lng)) &&
                            (lat < (xj - xi) * (lng - yi) / (yj - yi) + xi);
            if (intersect) inside = !inside;
        }
        return inside;
    }

    private static string NormalizePersianName(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        return input
            .CleanPersianText()
            .NormalizeDigits()
            .Replace("\u200c", string.Empty)
            .Replace("\u200b", string.Empty)
            .Replace(" ", string.Empty)
            .Trim();
    }

    private static Guid ToDeterministicGuid(string key)
    {
        if (Guid.TryParse(key, out var parsed)) return parsed;
        var bytes = System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(key ?? "custom_zone"));
        return new Guid(bytes);
    }

    private static List<UnionPerformanceReportItemDTO> BuildUnionPerformances(
        List<Union> unions,
        List<Shop> shops,
        List<Mission> missions,
        Dictionary<Guid, string> categoriesMap,
        int allUnionsInspectorsCount)
    {
        var items = new List<UnionPerformanceReportItemDTO>(unions.Count);

        foreach (var u in unions)
        {
            var uShops = shops.Where(s => s.UnionId == u.Id).ToList();
            var uMissions = missions.Where(m => m.UnionId == u.Id).ToList();

            var specificInspectors = u.UserInspectors
                .Where(ui => !ui.hidden && !ui.Disabled && ui.desc != "ALL_UNIONS")
                .Select(ui => ui.BaseProfileId)
                .Distinct()
                .Count();

            var unionUsers = u.UserUnions
                .Where(uu => !uu.hidden && !uu.Disabled)
                .Select(uu => uu.BaseProfileId)
                .Distinct()
                .Count();

            var warnings = uShops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && Warning72hStatuses.Contains(s.CurrentStatus));
            var amaken = uShops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && AmakenStatuses.Contains(s.CurrentStatus));
            var sealedCount = uShops.Count(s => string.Equals(s.CurrentStatus, "sealed", StringComparison.OrdinalIgnoreCase));
            var unsealed = uShops.Count(s => string.Equals(s.CurrentStatus, "unsealed", StringComparison.OrdinalIgnoreCase));
            var dismissed = uShops.Count(s => string.Equals(s.CurrentStatus, "dismissed", StringComparison.OrdinalIgnoreCase));

            var totalShops = uShops.Count;
            var resolutionRate = totalShops > 0
                ? Math.Round(((double)(unsealed + dismissed) / totalShops) * 100.0, 1)
                : 0.0;

            var catTitle = u.UnionCategoryConstantId.HasValue && categoriesMap.TryGetValue(u.UnionCategoryConstantId.Value, out var ct)
                ? ct
                : "سایر اتحادیه‌ها";

            items.Add(new UnionPerformanceReportItemDTO
            {
                UnionId = u.Id,
                UnionName = string.IsNullOrWhiteSpace(u.OfficialName) ? (u.title ?? "اتحادیه") : u.OfficialName,
                CategoryTitle = catTitle,
                PresidentName = u.PresidentName ?? "—",
                ActiveInspectorsCount = specificInspectors + allUnionsInspectorsCount,
                UnionUsersCount = unionUsers,
                TotalShopsCount = totalShops,
                TotalMissionsCount = uMissions.Count,
                Warnings72hCount = warnings,
                AmakenCount = amaken,
                SealedCount = sealedCount,
                UnsealedCount = unsealed,
                DismissedCount = dismissed,
                ResolutionRatePercent = resolutionRate
            });
        }

        return items
            .OrderByDescending(i => i.TotalShopsCount + i.TotalMissionsCount)
            .ThenBy(i => i.UnionName)
            .ToList();
    }

    private static List<CaseSlaAgingReportItemDTO> BuildSlaAgingItems(
        List<Shop> shops,
        Dictionary<Guid, string> neighborhoodsMap,
        Dictionary<Guid, string> profileNamesMap)
    {
        var now = DateTime.UtcNow;
        var items = new List<CaseSlaAgingReportItemDTO>();

        foreach (var s in shops)
        {
            var status = string.IsNullOrWhiteSpace(s.CurrentStatus) ? "field_inspection" : s.CurrentStatus.Trim();
            if (ClosedSlaStatuses.Contains(status)) continue;

            var thresholdHours = Warning72hStatuses.Contains(status) || status == "field_inspection" || status == "regional_assigned"
                ? 72
                : AmakenStatuses.Contains(status)
                    ? 240
                    : 120;

            var matchingTrace = s.Mission?.Traces
                .Where(t => !t.hidden && string.Equals(t.MissionStatus, status, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.CreateAt)
                .FirstOrDefault();

            var enteredAtUtc = matchingTrace?.CreateAt ?? (s.LastModifiedAt != default ? s.LastModifiedAt : s.CreateAt);
            var hours = Math.Max(0, (int)(now - enteredAtUtc).TotalHours);
            var days = hours / 24;
            var isBreached = hours > thresholdHours;

            var severity = hours >= (int)(thresholdHours * 1.5)
                ? "critical"
                : (isBreached || hours >= (int)(thresholdHours * 0.75))
                    ? "warning"
                    : "normal";

            var isRegionalChildOverride =
                s.Mission?.ParentMissionId.HasValue == true &&
                string.Equals(status, "regional_assigned", StringComparison.OrdinalIgnoreCase);

            var inspectorName = isRegionalChildOverride &&
                                s.UserCreated != Guid.Empty &&
                                profileNamesMap.TryGetValue(s.UserCreated, out var creatorOverrideName) &&
                                !string.IsNullOrWhiteSpace(creatorOverrideName)
                ? creatorOverrideName
                : (s.Mission?.BaseProfile != null
                    ? $"{s.Mission.BaseProfile.FirstName} {s.Mission.BaseProfile.LastName}".Trim()
                    : (s.Mission != null && profileNamesMap.TryGetValue(s.Mission.BaseProfileId, out var mName) && !string.IsNullOrWhiteSpace(mName)
                        ? mName
                        : (s.UserCreated != Guid.Empty && profileNamesMap.TryGetValue(s.UserCreated, out var uName) && !string.IsNullOrWhiteSpace(uName)
                            ? uName
                            : "بازرس میدانی")));

            items.Add(new CaseSlaAgingReportItemDTO
            {
                ShopId = s.Id,
                MissionId = s.MissionId,
                ShopName = s.BusinessUnitName,
                OperatorName = $"{s.OperatorFirstName} {s.OperatorLastName}".Trim(),
                UnionName = s.Union?.OfficialName ?? s.Union?.title ?? "—",
                InspectorName = string.IsNullOrWhiteSpace(inspectorName) ? "بازرس میدانی" : inspectorName,
                NeighborhoodName = s.NeighborhoodConstantId.HasValue
                    ? neighborhoodsMap.GetValueOrDefault(s.NeighborhoodConstantId.Value, "—")
                    : "—",
                CurrentStatus = status,
                StageEnteredAtPersian = JalaliDateHelper.ToJalaliDateString(enteredAtUtc),
                DaysInCurrentStage = days,
                HoursInCurrentStage = hours,
                SlaThresholdHours = thresholdHours,
                IsBreached = isBreached,
                Severity = severity
            });
        }

        return items
            .OrderByDescending(i => i.IsBreached)
            .ThenByDescending(i => i.HoursInCurrentStage)
            .ToList();
    }

    private static List<RepeatOffenderReportItemDTO> BuildRepeatOffenders(
        List<Shop> shops,
        Dictionary<Guid, string> neighborhoodsMap)
    {
        var grouped = shops
            .GroupBy(s =>
            {
                var nat = s.OperatorNationalCode?.Trim();
                if (!string.IsNullOrWhiteSpace(nat)) return $"NAT:{nat}";
                var phone = s.OperatorPhoneNumber?.Trim();
                if (!string.IsNullOrWhiteSpace(phone)) return $"PHN:{phone}";
                return $"NAM:{s.BusinessUnitName.Trim()}|{s.UnionId}";
            });

        var items = new List<RepeatOffenderReportItemDTO>();

        foreach (var g in grouped)
        {
            var records = g.OrderByDescending(x => x.CreateAt).ToList();
            var latest = records[0];
            var warningTraceEvents = records
                .Where(r => r.Mission != null)
                .SelectMany(r => r.Mission!.Traces.Where(t => !t.hidden &&
                    (Warning72hStatuses.Contains(t.MissionStatus) || AmakenStatuses.Contains(t.MissionStatus) || t.MissionStatus == "sealed")))
                .Count();

            if (records.Count < 2 && warningTraceEvents < 2) continue;

            items.Add(new RepeatOffenderReportItemDTO
            {
                IdentifierKey = g.Key,
                ShopName = latest.BusinessUnitName,
                OperatorFullName = $"{latest.OperatorFirstName} {latest.OperatorLastName}".Trim(),
                OperatorNationalCode = latest.OperatorNationalCode ?? string.Empty,
                OperatorPhoneNumber = latest.OperatorPhoneNumber ?? string.Empty,
                UnionName = latest.Union?.OfficialName ?? latest.Union?.title ?? "—",
                NeighborhoodName = latest.NeighborhoodConstantId.HasValue
                    ? neighborhoodsMap.GetValueOrDefault(latest.NeighborhoodConstantId.Value, "—")
                    : "—",
                TotalCasesCount = Math.Max(records.Count, warningTraceEvents),
                WarningsCount = records.Count(r => !string.IsNullOrWhiteSpace(r.CurrentStatus) && (Warning72hStatuses.Contains(r.CurrentStatus) || AmakenStatuses.Contains(r.CurrentStatus))),
                SealedCount = records.Count(r => string.Equals(r.CurrentStatus, "sealed", StringComparison.OrdinalIgnoreCase)),
                DismissedOrUnsealedCount = records.Count(r => !string.IsNullOrWhiteSpace(r.CurrentStatus) && ResolvedStatuses.Contains(r.CurrentStatus)),
                LatestStatus = latest.CurrentStatus ?? "field_inspection",
                LastIncidentDatePersian = JalaliDateHelper.ToJalaliDateString(latest.CreateAt)
            });
        }

        return items
            .OrderByDescending(i => i.TotalCasesCount)
            .ThenByDescending(i => i.SealedCount)
            .ToList();
    }

    private static List<LifecycleFunnelStageDTO> BuildFunnelStages(List<Mission> missions, List<Shop> shops)
    {
        var totalBase = Math.Max(shops.Count, missions.Count);
        if (totalBase == 0) totalBase = 1;

        bool HasMissionReached(Mission m, HashSet<string> targets) =>
            m.Traces.Any(t => !t.hidden && targets.Contains(t.MissionStatus)) ||
            m.Shops.Any(s => !s.hidden && !string.IsNullOrWhiteSpace(s.CurrentStatus) && targets.Contains(s.CurrentStatus));

        var stageDefinitions = new (string Key, string Title, HashSet<string> Statuses, int FallbackCount)[]
        {
            ("field_inspection", "ثبت سرکشی / پرونده", ["field_inspection", "regional_assigned", "warning_72h", "warning_1", "warning", "amaken_secondary", "warning_2", "seal_requested", "seal_ordered", "readySeal", "sealed", "dismissed", "unsealed", "completed"], shops.Count),
            ("warning_72h", "اخطار بدوی (۷۲ ساعته)", ["warning_72h", "warning_1", "warning", "amaken_secondary", "warning_2", "seal_requested", "seal_ordered", "readySeal", "sealed", "dismissed", "unsealed"], shops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && Warning72hStatuses.Contains(s.CurrentStatus))),
            ("amaken_secondary", "اخطار ثانویه اماکن (۱۰ روزه)", ["amaken_secondary", "warning_2", "seal_requested", "seal_ordered", "readySeal", "sealed", "unsealed"], shops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && AmakenStatuses.Contains(s.CurrentStatus))),
            ("seal_ordered", "درخواست / دستور پلمپ", ["seal_requested", "seal_ordered", "readySeal", "sealed", "unsealed"], shops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && SealOrderStatuses.Contains(s.CurrentStatus))),
            ("sealed", "پلمپ اجرا شده", ["sealed", "unsealed"], shops.Count(s => string.Equals(s.CurrentStatus, "sealed", StringComparison.OrdinalIgnoreCase))),
            ("resolved", "رفع تخلف (منع پیگیری / فک پلمپ)", ["dismissed", "unsealed", "completed"], shops.Count(s => !string.IsNullOrWhiteSpace(s.CurrentStatus) && ResolvedStatuses.Contains(s.CurrentStatus)))
        };

        var result = new List<LifecycleFunnelStageDTO>(stageDefinitions.Length);

        foreach (var def in stageDefinitions)
        {
            var countFromMissions = missions.Count(m => HasMissionReached(m, def.Statuses));
            var count = Math.Max(countFromMissions, def.FallbackCount);
            if (def.Key == "field_inspection") count = Math.Max(count, shops.Count);

            var avgHours = ComputeAverageStageTransitionHours(missions, def.Statuses);

            result.Add(new LifecycleFunnelStageDTO
            {
                StageKey = def.Key,
                StageTitle = def.Title,
                CasesCount = count,
                ConversionPercent = Math.Round(((double)count / totalBase) * 100.0, 1),
                AvgDurationHours = avgHours
            });
        }

        return result;
    }

    private static int ComputeAverageStageTransitionHours(List<Mission> missions, HashSet<string> targetStatuses)
    {
        var durations = new List<double>();
        foreach (var m in missions)
        {
            var matchedTrace = m.Traces
                .Where(t => !t.hidden && targetStatuses.Contains(t.MissionStatus))
                .OrderBy(t => t.CreateAt)
                .FirstOrDefault();

            if (matchedTrace != null && matchedTrace.CreateAt >= m.CreateAt)
            {
                durations.Add((matchedTrace.CreateAt - m.CreateAt).TotalHours);
            }
        }

        return durations.Count > 0 ? (int)Math.Round(durations.Average()) : 0;
    }

    private static List<AuditTraceReportItemDTO> BuildRecentAuditTraces(
        List<Mission> missions,
        Dictionary<Guid, string> profileNamesMap,
        DateTime? fromUtc,
        DateTime? toUtc)
    {
        var items = new List<AuditTraceReportItemDTO>();

        foreach (var m in missions)
        {
            var shopName = m.Shops.FirstOrDefault(s => !s.hidden)?.BusinessUnitName ?? m.title ?? "ماموریت میدانی";
            var unionName = m.Union?.OfficialName ?? m.Union?.title ?? "—";
            var inspectorName = m.BaseProfile != null
                ? $"{m.BaseProfile.FirstName} {m.BaseProfile.LastName}".Trim()
                : "نامشخص";

            foreach (var t in m.Traces.Where(x => !x.hidden))
            {
                if (fromUtc.HasValue && t.CreateAt < fromUtc.Value) continue;
                if (toUtc.HasValue && t.CreateAt > toUtc.Value) continue;

                items.Add(new AuditTraceReportItemDTO
                {
                    TraceId = t.Id,
                    MissionId = m.Id,
                    ShopName = shopName,
                    UnionName = unionName,
                    InspectorName = string.IsNullOrWhiteSpace(inspectorName) ? "نامشخص" : inspectorName,
                    MissionStatus = t.MissionStatus,
                    Title = t.title ?? string.Empty,
                    Description = t.desc ?? string.Empty,
                    UserCreatedName = t.UserCreated != Guid.Empty
                        ? profileNamesMap.GetValueOrDefault(t.UserCreated, "کاربر سامانه")
                        : "کاربر سامانه",
                    CreatedAtPersian = $"{JalaliDateHelper.ToJalaliDateString(t.CreateAt)} {JalaliDateHelper.ToTimeString(t.CreateAt)}",
                    CreatedAtUtc = t.CreateAt
                });
            }
        }

        return items
            .OrderByDescending(i => i.CreatedAtUtc)
            .Take(200)
            .ToList();
    }

    private static List<MonthlyTrendItemDTO> BuildMonthlyTrends(List<Mission> missions)
    {
        var buckets = new Dictionary<string, (int Missions, int Seals)>();

        foreach (var mission in missions)
        {
            var latestStatus = mission.Traces
                .Where(t => !t.hidden)
                .OrderByDescending(t => t.CreateAt)
                .Select(t => t.MissionStatus)
                .FirstOrDefault();

            var jalaliDate = JalaliDateHelper.ToJalaliDateString(mission.CreateAt);
            var monthKey = jalaliDate.Length >= 7 ? jalaliDate[..7] : jalaliDate;
            var current = buckets.GetValueOrDefault(monthKey);
            var isSealed = string.Equals(latestStatus, "sealed", StringComparison.OrdinalIgnoreCase) ||
                           mission.Shops.Any(s => !s.hidden && string.Equals(s.CurrentStatus, "sealed", StringComparison.OrdinalIgnoreCase));
            buckets[monthKey] = (current.Missions + 1, current.Seals + (isSealed ? 1 : 0));
        }

        return buckets
            .OrderBy(kvp => kvp.Key)
            .Select(kvp => new MonthlyTrendItemDTO
            {
                Month = kvp.Key,
                MissionCount = kvp.Value.Missions,
                SealCount = kvp.Value.Seals
            })
            .ToList();
    }

    private static string ExtractSegment(string? text, string prefix)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var parts = text.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            if (part.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return part[prefix.Length..].Trim();
            }
        }

        return string.Empty;
    }

    private static RiskDistributionSummaryDTO BuildRiskDistributionSummary(
        List<Shop> shops,
        List<Mission> missions,
        List<Union> unions,
        Dictionary<Guid, string> neighborhoodsMap,
        IFuzzyRiskEngineService fuzzyRiskEngine,
        FuzzyRiskSettingsDTO riskSettings)
    {
        var summary = new RiskDistributionSummaryDTO();
        if (shops.Count == 0)
        {
            return summary;
        }

        var tracesByMission = missions
            .Where(m => !m.hidden)
            .ToDictionary(m => m.Id, m => m.Traces);
        var unionNames = unions
            .Where(u => !u.hidden)
            .ToDictionary(u => u.Id, u => u.OfficialName ?? u.title ?? "اتحادیه نامشخص");

        var evaluated = new List<(Shop Shop, FuzzyRiskEvaluationDTO Eval)>(shops.Count);
        foreach (var shop in shops)
        {
            var traces = shop.MissionId.HasValue && tracesByMission.TryGetValue(shop.MissionId.Value, out var t)
                ? t
                : null;
            var eval = fuzzyRiskEngine.EvaluateShop(shop, riskSettings, traces);
            evaluated.Add((shop, eval));
        }

        summary.TotalEvaluatedShops = evaluated.Count;
        summary.CriticalCount = evaluated.Count(x => string.Equals(x.Eval.Level, "critical", StringComparison.OrdinalIgnoreCase));
        summary.HighCount = evaluated.Count(x => string.Equals(x.Eval.Level, "high", StringComparison.OrdinalIgnoreCase));
        summary.MediumCount = evaluated.Count(x => string.Equals(x.Eval.Level, "medium", StringComparison.OrdinalIgnoreCase));
        summary.LowCount = evaluated.Count(x => string.Equals(x.Eval.Level, "low", StringComparison.OrdinalIgnoreCase));
        summary.AverageRiskScore = Math.Round(evaluated.Average(x => x.Eval.Score), 1);

        summary.ByUnion = BuildGroupedRiskItems(
            evaluated,
            x => x.Shop.Union?.OfficialName ?? unionNames.GetValueOrDefault(x.Shop.UnionId, "اتحادیه نامشخص"));

        summary.ByNeighborhood = BuildGroupedRiskItems(
            evaluated,
            x => x.Shop.NeighborhoodConstantId.HasValue
                ? neighborhoodsMap.GetValueOrDefault(x.Shop.NeighborhoodConstantId.Value, "سایر محلات")
                : "ثبت‌نشده");

        return summary;
    }

    private static List<RiskDistributionItemDTO> BuildGroupedRiskItems(
        List<(Shop Shop, FuzzyRiskEvaluationDTO Eval)> items,
        Func<(Shop Shop, FuzzyRiskEvaluationDTO Eval), string> groupKeySelector)
    {
        return items
            .GroupBy(groupKeySelector)
            .Select(g => new RiskDistributionItemDTO
            {
                GroupName = g.Key,
                TotalCount = g.Count(),
                CriticalCount = g.Count(x => string.Equals(x.Eval.Level, "critical", StringComparison.OrdinalIgnoreCase)),
                HighCount = g.Count(x => string.Equals(x.Eval.Level, "high", StringComparison.OrdinalIgnoreCase)),
                MediumCount = g.Count(x => string.Equals(x.Eval.Level, "medium", StringComparison.OrdinalIgnoreCase)),
                LowCount = g.Count(x => string.Equals(x.Eval.Level, "low", StringComparison.OrdinalIgnoreCase)),
                AverageRiskScore = Math.Round(g.Average(x => x.Eval.Score), 1)
            })
            .OrderByDescending(i => i.CriticalCount)
            .ThenByDescending(i => i.HighCount)
            .ThenByDescending(i => i.AverageRiskScore)
            .ToList();
    }
}
