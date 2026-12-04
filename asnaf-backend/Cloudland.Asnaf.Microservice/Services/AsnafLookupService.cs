using AutoMapper;
using Cloudland.APM.Models;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class AsnafLookupService(
    IRepository<Cloudland.APM.Models.Constant> constantRepository,
    IRepository<BaseProfile> baseProfileRepository,
    IRepository<UserInspector> inspectorRepository,
    IRepository<UserRoom> userRoomRepository,
    IRepository<Trace> traceRepository,
    IFuzzyRiskEngineService fuzzyRiskEngine,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor) : IAsnafLookupService
{
    private const string RegionsRootCode = "REGIONS";
    private const string PrioritiesRootCode = "PRIORITY_LEVELS";
    private const string DefaultPriorityCode = "PRIORITY_NORMAL";
    private const string MissionStatusesRootCode = "MISSION_STATUSES";

    public async Task<Guid> ResolveRegionIdAsync(Guid? providedId, CancellationToken ct)
    {
        if (providedId.HasValue && providedId.Value != Guid.Empty)
        {
            return providedId.Value;
        }

        var rootQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => c.ConstantValue == RegionsRootCode && !c.hidden);
        var root = await constantRepository.SingleOrDefaultAsync(rootQuery, ct);

        if (root == null) return Guid.Empty;

        var childQuery = constantRepository.MultipleResultQuery()
            .AndFilter(c => c.ParentId == root.Id && !c.hidden && !c.Disabled)
            .OrderBy(c => c.Priority);
        var children = await constantRepository.SearchAsync(childQuery, ct);

        return children.FirstOrDefault()?.Id ?? Guid.Empty;
    }

    public async Task<Guid> ResolvePriorityByCodeAsync(string priorityCode, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(priorityCode)) return Guid.Empty;

        var rootQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => c.ConstantValue == PrioritiesRootCode && !c.hidden);
        var root = await constantRepository.SingleOrDefaultAsync(rootQuery, ct);

        if (root == null) return Guid.Empty;

        var childQuery = constantRepository.MultipleResultQuery()
            .AndFilter(c => c.ParentId == root.Id && !c.hidden && !c.Disabled)
            .OrderBy(c => c.Priority);
        var children = await constantRepository.SearchAsync(childQuery, ct);

        var match = children.FirstOrDefault(c =>
            string.Equals(c.ConstantValue, priorityCode, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(c.title, priorityCode, StringComparison.OrdinalIgnoreCase));

        return match?.Id ?? Guid.Empty;
    }

    public async Task<Guid> ResolvePriorityIdAsync(Guid? providedId, CancellationToken ct)
    {
        if (providedId.HasValue && providedId.Value != Guid.Empty)
        {
            return providedId.Value;
        }

        var rootQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => c.ConstantValue == PrioritiesRootCode && !c.hidden);
        var root = await constantRepository.SingleOrDefaultAsync(rootQuery, ct);

        if (root == null) return Guid.Empty;

        var childQuery = constantRepository.MultipleResultQuery()
            .AndFilter(c => c.ParentId == root.Id && !c.hidden && !c.Disabled)
            .OrderByDescending(c => c.ConstantValue == DefaultPriorityCode)
            .OrderBy(c => c.Priority);
        var children = await constantRepository.SearchAsync(childQuery, ct);

        return children.FirstOrDefault()?.Id ?? Guid.Empty;
    }

    public async Task<Guid> ResolveMissionStatusConstantIdAsync(string statusKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(statusKey)) return Guid.Empty;

        var rootQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => c.ConstantValue == MissionStatusesRootCode && !c.hidden);
        var root = await constantRepository.SingleOrDefaultAsync(rootQuery, ct);

        if (root == null) return Guid.Empty;

        var childQuery = constantRepository.MultipleResultQuery()
            .AndFilter(c => c.ParentId == root.Id && !c.hidden && !c.Disabled);
        var children = await constantRepository.SearchAsync(childQuery, ct);

        var match = children.FirstOrDefault(c =>
            string.Equals(c.ConstantValue, statusKey, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(c.title, statusKey, StringComparison.OrdinalIgnoreCase));

        return match?.Id ?? Guid.Empty;
    }

    public async Task<Guid?> ResolveCurrentBaseProfileIdAsync(CancellationToken ct)
    {
        var fusionUserId = httpContextAccessor.HttpContext?.User.GetUserId();
        if (!fusionUserId.HasValue || fusionUserId.Value == Guid.Empty)
        {
            return null;
        }

        var profileQuery = baseProfileRepository.SingleResultQuery()
            .AndFilter(p => !p.hidden && p.FusionUserId == fusionUserId.Value);
        var profile = await baseProfileRepository.SingleOrDefaultAsync(profileQuery, ct);

        return profile?.Id;
    }

    public async Task<Guid?> ResolveBaseProfileIdAsync(Guid providedId, CancellationToken ct)
    {
        if (providedId == Guid.Empty) return null;

        var profileQuery = baseProfileRepository.SingleResultQuery()
            .AndFilter(p => !p.hidden && (p.Id == providedId || p.FusionUserId == providedId));
        var profile = await baseProfileRepository.SingleOrDefaultAsync(profileQuery, ct);
        if (profile != null) return profile.Id;

        var insQuery = inspectorRepository.SingleResultQuery()
            .AndFilter(ui => !ui.hidden && (ui.Id == providedId || ui.BaseProfileId == providedId));
        var ins = await inspectorRepository.SingleOrDefaultAsync(insQuery, ct);
        if (ins != null) return ins.BaseProfileId;

        var roomQuery = userRoomRepository.SingleResultQuery()
            .AndFilter(ur => !ur.hidden && (ur.Id == providedId || ur.BaseProfileId == providedId));
        var room = await userRoomRepository.SingleOrDefaultAsync(roomQuery, ct);
        return room?.BaseProfileId;
    }

    public async Task<List<ShopDTO>> EnrichShopsAsync(List<Shop> shops, CancellationToken ct)
    {
        if (shops.Count == 0) return [];

        var constantIds = shops
            .SelectMany(s => new[] { s.NeighborhoodConstantId, s.MunicipalDistrictConstantId, s.InspectionReasonConstantId })
            .Where(id => id.HasValue && id.Value != Guid.Empty)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var constantsMap = await LoadConstantsMapAsync(constantIds, ct);
        var riskSettings = await fuzzyRiskEngine.GetSettingsAsync(ct);

        var missionIds = shops
            .Where(s => s.MissionId.HasValue && s.MissionId.Value != Guid.Empty)
            .Select(s => s.MissionId!.Value)
            .Distinct()
            .ToList();

        var tracesByMission = new Dictionary<Guid, List<Trace>>();
        if (missionIds.Count > 0)
        {
            var traceQuery = traceRepository.MultipleResultQuery()
                .AndFilter(t => !t.hidden && missionIds.Contains(t.MissionId));
            var traces = await traceRepository.SearchAsync(traceQuery, ct);
            tracesByMission = traces.GroupBy(t => t.MissionId).ToDictionary(g => g.Key, g => g.ToList());
        }

        // Load inspector profiles for missions without loaded BaseProfile and UserCreated fallback
        var profileLookupIds = shops
            .SelectMany(s => new[]
            {
                s.Mission?.BaseProfile == null ? s.Mission?.BaseProfileId : null,
                s.UserCreated != Guid.Empty ? (Guid?)s.UserCreated : null
            })
            .Where(id => id.HasValue && id.Value != Guid.Empty)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var profileByKey = new Dictionary<Guid, BaseProfile>();
        if (profileLookupIds.Count > 0)
        {
            var pQuery = baseProfileRepository.MultipleResultQuery()
                .AndFilter(p => !p.hidden && (profileLookupIds.Contains(p.Id) || profileLookupIds.Contains(p.FusionUserId)));
            var profiles = await baseProfileRepository.SearchAsync(pQuery, ct);
            foreach (var p in profiles)
            {
                profileByKey[p.Id] = p;
                if (p.FusionUserId != Guid.Empty)
                {
                    profileByKey[p.FusionUserId] = p;
                }
            }
        }

        var result = new List<ShopDTO>(shops.Count);
        foreach (var shop in shops)
        {
            var dto = mapper.Map<ShopDTO>(shop);
            dto.LicenseNumber = shop.LicenseNumber;
            dto.LicenseFileUrl = shop.LicenseFileUrl;
            dto.GraceEndDate = shop.GraceEndDate;

            var isRegionalChildOverride =
                shop.Mission?.ParentMissionId.HasValue == true &&
                string.Equals(shop.CurrentStatus, "regional_assigned", StringComparison.OrdinalIgnoreCase);

            BaseProfile? inspectorProfile = null;
            if (isRegionalChildOverride && shop.UserCreated != Guid.Empty)
            {
                profileByKey.TryGetValue(shop.UserCreated, out inspectorProfile);
            }
            inspectorProfile ??= shop.Mission?.BaseProfile;
            if (inspectorProfile == null && shop.Mission?.BaseProfileId is { } mBpId && mBpId != Guid.Empty)
            {
                profileByKey.TryGetValue(mBpId, out inspectorProfile);
            }
            if (inspectorProfile == null && shop.UserCreated != Guid.Empty)
            {
                profileByKey.TryGetValue(shop.UserCreated, out inspectorProfile);
            }

            if (inspectorProfile != null)
            {
                dto.InspectorBaseProfileId = inspectorProfile.Id;
                var fullName = $"{inspectorProfile.FirstName} {inspectorProfile.LastName}".Trim();
                if (!string.IsNullOrWhiteSpace(fullName))
                {
                    dto.InspectorFullName = fullName;
                }
            }
            else if (shop.Mission?.BaseProfileId is { } bpId && bpId != Guid.Empty)
            {
                dto.InspectorBaseProfileId = bpId;
            }
            if (shop.GraceEndDate.HasValue)
            {
                dto.GraceEndDatePersian = Cloudland.APM.Utils.Calendar.JalaliDateHelper.ToJalaliDateString(shop.GraceEndDate.Value);
                if (string.Equals(dto.CurrentStatus, "dismissed", StringComparison.OrdinalIgnoreCase) &&
                    shop.GraceEndDate.Value < DateTime.UtcNow)
                {
                    dto.CurrentStatus = "warning_72h";
                }
            }
            if (shop.NeighborhoodConstantId is { } nId && constantsMap.TryGetValue(nId, out var nTitle))
                dto.NeighborhoodName = nTitle;
            if (shop.MunicipalDistrictConstantId is { } dId && constantsMap.TryGetValue(dId, out var dTitle))
                dto.MunicipalDistrictName = dTitle;
            if (shop.InspectionReasonConstantId is { } rId && constantsMap.TryGetValue(rId, out var rTitle))
                dto.InspectionReasonTitle = rTitle;

            var shopTraces = shop.MissionId.HasValue && tracesByMission.TryGetValue(shop.MissionId.Value, out var tList)
                ? tList
                : null;
            var eval = fuzzyRiskEngine.EvaluateShop(shop, riskSettings, shopTraces);

            ApplyEvaluationToShopDto(dto, shop, eval);

            if (string.IsNullOrWhiteSpace(dto.InspectorFullName) && shop.Mission?.BaseProfile != null)
            {
                dto.InspectorBaseProfileId = shop.Mission.BaseProfileId;
                dto.InspectorFullName = $"{shop.Mission.BaseProfile.FirstName} {shop.Mission.BaseProfile.LastName}".Trim();
            }

            result.Add(dto);
        }
        return result;
    }

    public async Task<List<MissionDTO>> EnrichMissionsAsync(List<Mission> missions, CancellationToken ct, bool includeTraces = true)
    {
        if (missions.Count == 0) return [];

        var constantIds = missions
            .SelectMany(m => new[] { m.NeighborhoodConstantId, m.MunicipalDistrictConstantId, m.PriorityConstantId }
                .Concat(m.AllowedNeighborhoods.Select(an => an.NeighborhoodConstantId))
                .Concat(includeTraces
                    ? m.Traces.Where(t => t.MissionStatusConstantId.HasValue).Select(t => t.MissionStatusConstantId!.Value)
                    : []))
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        var constantsMap = await LoadConstantsMapAsync(constantIds, ct);
        var riskSettings = await fuzzyRiskEngine.GetSettingsAsync(ct);

        var profileNamesMap = includeTraces
            ? await LoadProfileNamesMapAsync(
                missions
                    .SelectMany(m => m.Traces)
                    .Select(t => t.UserCreated)
                    .Where(id => id != Guid.Empty)
                    .Distinct()
                    .ToList(),
                ct)
            : new Dictionary<Guid, string>();

        var result = new List<MissionDTO>(missions.Count);
        foreach (var mission in missions)
        {
            var dto = mapper.Map<MissionDTO>(mission);
            if (constantsMap.TryGetValue(mission.NeighborhoodConstantId, out var nTitle))
                dto.NeighborhoodName = nTitle;
            if (constantsMap.TryGetValue(mission.MunicipalDistrictConstantId, out var dTitle))
                dto.MunicipalDistrictName = dTitle;
            if (constantsMap.TryGetValue(mission.PriorityConstantId, out var pTitle))
                dto.PriorityTitle = pTitle;

            if (mission.MissionDate.HasValue)
            {
                dto.MissionDate = mission.MissionDate.Value;
                dto.MissionDatePersian = Cloudland.APM.Utils.Calendar.JalaliDateHelper.ToJalaliDateString(mission.MissionDate.Value);
                var tehranTime = Cloudland.APM.Utils.Calendar.JalaliDateHelper.ToTimeString(mission.MissionDate.Value);
                if (tehranTime == "00:00" && mission.CreateAt != default)
                {
                    tehranTime = Cloudland.APM.Utils.Calendar.JalaliDateHelper.ToTimeString(mission.CreateAt);
                }
                dto.MissionTime = tehranTime;
            }
            else if (mission.CreateAt != default)
            {
                dto.MissionTime = Cloudland.APM.Utils.Calendar.JalaliDateHelper.ToTimeString(mission.CreateAt);
            }

            if (mission.MissionEndDate.HasValue)
            {
                dto.MissionEndDate = mission.MissionEndDate.Value;
                dto.MissionEndDatePersian = Cloudland.APM.Utils.Calendar.JalaliDateHelper.ToJalaliDateString(mission.MissionEndDate.Value);
            }

            string? extractedEndDate = dto.MissionEndDatePersian;
            if (!string.IsNullOrWhiteSpace(mission.desc))
            {
                var match = System.Text.RegularExpressions.Regex.Match(
                    mission.desc,
                    @"(?:بازه|تا)\s*[:\s]*(\d{4}[/-]\d{1,2}[/-]\d{1,2})\s*تا\s*(\d{4}[/-]\d{1,2}[/-]\d{1,2})");
                if (match.Success)
                {
                    dto.MissionDatePersian ??= match.Groups[1].Value.Replace('-', '/');
                    extractedEndDate = match.Groups[2].Value.Replace('-', '/');
                }
            }

            dto.MissionEndDatePersian = extractedEndDate ?? dto.MissionDatePersian;

            if (dto.AllowedNeighborhoodIds is { Count: > 0 })
            {
                dto.AllowedNeighborhoodNames = dto.AllowedNeighborhoodIds
                    .Select(id => constantsMap.TryGetValue(id, out var name) ? name : string.Empty)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .ToList();
            }

            var orderedTraces = mission.Traces
                .Where(t => !t.hidden)
                .OrderByDescending(t => t.CreateAt)
                .ToList();

            dto.Traces = includeTraces
                ? orderedTraces.Select(t =>
                {
                    var tDto = mapper.Map<TraceDTO>(t);
                    if (t.MissionStatusConstantId.HasValue && constantsMap.TryGetValue(t.MissionStatusConstantId.Value, out var sTitle))
                        tDto.MissionStatusTitle = sTitle;
                    if (t.UserCreated != Guid.Empty && profileNamesMap.TryGetValue(t.UserCreated, out var userName))
                        tDto.UserCreatedName = userName;
                    return tDto;
                }).ToList()
                : [];

            dto.TraceCount = orderedTraces.Count;
            dto.LatestStatus = orderedTraces.FirstOrDefault()?.MissionStatus ?? mission.Shops.FirstOrDefault()?.CurrentStatus;

            var activeShops = mission.Shops.Where(s => !s.hidden).ToList();
            if (activeShops.Count > 0)
            {
                var shopEvals = new List<(Shop Shop, FuzzyRiskEvaluationDTO Eval)>(activeShops.Count);
                foreach (var shopEntity in activeShops)
                {
                    var eval = fuzzyRiskEngine.EvaluateShop(shopEntity, riskSettings, mission.Traces);
                    shopEvals.Add((shopEntity, eval));

                    var shopDto = dto.Shops.FirstOrDefault(sd => sd.Id == shopEntity.Id);
                    if (shopDto != null)
                    {
                        ApplyEvaluationToShopDto(shopDto, shopEntity, eval);
                    }
                }

                var top = shopEvals.OrderByDescending(x => x.Eval.Score).First();
                dto.RiskScore = top.Eval.Score;
                dto.RiskLevel = top.Eval.Level;
                dto.RiskActionRecommendation = top.Eval.RecommendedAction;
                dto.HasNonCooperation = activeShops.Any(s => s.HasNonCooperation);
                dto.SimbaTrackingCode = activeShops
                    .Where(s => !string.IsNullOrWhiteSpace(s.SimbaTrackingCode))
                    .Select(s => s.SimbaTrackingCode)
                    .FirstOrDefault();
            }

            result.Add(dto);
        }
        return result;
    }

    private static void ApplyEvaluationToShopDto(ShopDTO dto, Shop shop, FuzzyRiskEvaluationDTO eval)
    {
        var cleanName = (shop.BusinessUnitName ?? string.Empty).CleanPersianText();
        var cleanDesc = (shop.desc ?? string.Empty).CleanPersianText();
        if (!dto.HasNoSignboard &&
            (cleanName.Contains("تابلو ندارد", StringComparison.OrdinalIgnoreCase) ||
             cleanName.Contains("فاقد تابلو", StringComparison.OrdinalIgnoreCase) ||
             cleanName.Contains("بدون تابلو", StringComparison.OrdinalIgnoreCase) ||
             cleanDesc.Contains("تابلو ندارد", StringComparison.OrdinalIgnoreCase) ||
             cleanDesc.Contains("فاقد تابلو", StringComparison.OrdinalIgnoreCase) ||
             cleanDesc.Contains("بدون تابلو", StringComparison.OrdinalIgnoreCase)))
        {
            dto.HasNoSignboard = true;
        }

        dto.IsWarningExpired = eval.EffectiveWarningExpiryDegree >= 1.0;
        dto.RiskScore = eval.Score;
        dto.RiskLevel = eval.Level;
        dto.RiskLevelTitlePersian = eval.LevelTitlePersian;
        dto.RiskTriggeredRules = eval.TriggeredRules;
        dto.RiskActionRecommendation = eval.RecommendedAction;
    }

    private async Task<Dictionary<Guid, string>> LoadConstantsMapAsync(List<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return new Dictionary<Guid, string>();

        var query = constantRepository.MultipleResultQuery()
            .AndFilter(c => ids.Contains(c.Id));
        var list = await constantRepository.SearchAsync(query, ct);

        return list.ToDictionary(c => c.Id, c => c.title ?? string.Empty);
    }

    private async Task<Dictionary<Guid, string>> LoadProfileNamesMapAsync(List<Guid> userIds, CancellationToken ct)
    {
        if (userIds.Count == 0) return new Dictionary<Guid, string>();

        var query = baseProfileRepository.MultipleResultQuery()
            .AndFilter(p => userIds.Contains(p.FusionUserId) || userIds.Contains(p.Id));
        var profiles = await baseProfileRepository.SearchAsync(query, ct);

        var map = new Dictionary<Guid, string>();
        foreach (var p in profiles)
        {
            var fullName = $"{p.FirstName} {p.LastName}".Trim();
            map[p.Id] = fullName;
            if (p.FusionUserId != Guid.Empty)
                map[p.FusionUserId] = fullName;
        }
        return map;
    }
}
