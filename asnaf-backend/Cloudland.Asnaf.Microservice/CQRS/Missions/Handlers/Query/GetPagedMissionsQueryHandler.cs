using AutoMapper;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.APM.Utils.Calendar;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Missions.Queries;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Handlers.Query;

public sealed class GetPagedMissionsQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<UserInspector> inspectorRepository,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService,
    IMissionSearchService missionSearchService)
    : AsnafBaseHandler<Mission, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetPagedMissionsQuery, PagedMissionsDTO>
{
    public async Task<PagedMissionsDTO> Handle(GetPagedMissionsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var multiQuery = _repository.MultipleResultQuery()
            .AndFilter(m => !m.hidden)
            .Include(q => q.Include(m => m.BaseProfile))
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.AllowedNeighborhoods))
            .Include(q => q.Include(m => m.Union))
            .Include(q => q.Include(m => m.Traces));

        var user = _httpContextAccessor.HttpContext?.User;
        var hasAdminPrivilege = accessGuard.HasChamberOrAdminPrivilege();

        if (user != null && !hasAdminPrivilege && user.HasRole("union"))
        {
            var scopedUnionId = await accessGuard.ResolveScopedUnionIdAsync(cancellationToken);
            if (!scopedUnionId.HasValue || scopedUnionId.Value == Guid.Empty)
            {
                return EmptyResult(page, pageSize, false);
            }
            multiQuery.AndFilter(m => m.UnionId == scopedUnionId.Value);
        }
        else if (request.UnionId.HasValue && request.UnionId.Value != Guid.Empty)
        {
            multiQuery.AndFilter(m => m.UnionId == request.UnionId.Value);
        }

        if (request.OnlyMine == true || (user != null && !hasAdminPrivilege && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector"))))
        {
            var currentBaseProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!currentBaseProfileId.HasValue || currentBaseProfileId.Value == Guid.Empty)
            {
                return EmptyResult(page, pageSize, false);
            }
            multiQuery.AndFilter(m => m.BaseProfileId == currentBaseProfileId.Value);
        }
        else if (request.InspectorId.HasValue && request.InspectorId.Value != Guid.Empty)
        {
            var targetId = request.InspectorId.Value;
            var insQuery = inspectorRepository.SingleResultQuery()
                .AndFilter(ui => ui.Id == targetId || ui.BaseProfileId == targetId);
            var ins = await inspectorRepository.SingleOrDefaultAsync(insQuery, cancellationToken);
            var profileIdToMatch = ins?.BaseProfileId ?? targetId;
            multiQuery.AndFilter(m => m.BaseProfileId == profileIdToMatch);
        }

        if (request.NeighborhoodId.HasValue && request.NeighborhoodId.Value != Guid.Empty)
        {
            multiQuery.AndFilter(m => m.NeighborhoodConstantId == request.NeighborhoodId.Value);
        }

        var fromUtc = JalaliDateHelper.ParsePersianDateToUtcStart(request.FromDatePersian);
        var toUtc = JalaliDateHelper.ParsePersianDateToUtcEnd(request.ToDatePersian);

        if (fromUtc.HasValue && toUtc.HasValue)
        {
            multiQuery.AndFilter(m =>
                (m.MissionDate != null && m.MissionDate >= fromUtc.Value && m.MissionDate <= toUtc.Value) ||
                (m.CreateAt >= fromUtc.Value && m.CreateAt <= toUtc.Value) ||
                m.Traces.Any(t => !t.hidden && t.CreateAt >= fromUtc.Value && t.CreateAt <= toUtc.Value));
        }
        else if (fromUtc.HasValue)
        {
            multiQuery.AndFilter(m =>
                (m.MissionDate != null && m.MissionDate >= fromUtc.Value) ||
                m.CreateAt >= fromUtc.Value ||
                m.Traces.Any(t => !t.hidden && t.CreateAt >= fromUtc.Value));
        }
        else if (toUtc.HasValue)
        {
            multiQuery.AndFilter(m =>
                (m.MissionDate != null && m.MissionDate <= toUtc.Value) ||
                m.CreateAt <= toUtc.Value ||
                m.Traces.Any(t => !t.hidden && t.CreateAt <= toUtc.Value));
        }

        var search = request.Search.CleanPersianText().NormalizeDigits();
        var usedElasticsearch = false;
        Dictionary<Guid, int>? elasticRank = null;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var (matchedIds, usedEs) = await missionSearchService.SearchMissionIdsAsync(search, cancellationToken);
            usedElasticsearch = usedEs;

            if (usedEs)
            {
                if (matchedIds.Count == 0)
                {
                    return EmptyResult(page, pageSize, true);
                }

                elasticRank = matchedIds
                    .Select((id, idx) => (id, idx))
                    .ToDictionary(x => x.id, x => x.idx);

                multiQuery.AndFilter(m => matchedIds.Contains(m.Id));
            }
            else
            {
                multiQuery.AndFilter(m =>
                    (m.title != null && m.title.Contains(search)) ||
                    (m.desc != null && m.desc.Contains(search)) ||
                    m.Shops.Any(s =>
                        s.BusinessUnitName.Contains(search) ||
                        s.OperatorFirstName.Contains(search) ||
                        s.OperatorLastName.Contains(search) ||
                        (s.OperatorNationalCode != null && s.OperatorNationalCode.Contains(search)) ||
                        (s.BusinessUnitAddress != null && s.BusinessUnitAddress.Contains(search))) ||
                    (m.BaseProfile != null && (
                        m.BaseProfile.FirstName.Contains(search) ||
                        m.BaseProfile.LastName.Contains(search))) ||
                    (m.Union != null && m.Union.OfficialName.Contains(search)));
            }
        }

        multiQuery.OrderByDescending(m => m.LastModifiedAt)
                  .OrderByDescending(m => m.CreateAt);

        var missions = (await _repository.SearchAsync(multiQuery, cancellationToken)).ToList();
        var enriched = await lookupService.EnrichMissionsAsync(missions, cancellationToken, includeTraces: false);

        var availableUnions = enriched
            .Select(m => m.UnionName)
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(u => u!)
            .Distinct()
            .OrderBy(u => u)
            .ToList();

        var availableInspectors = enriched
            .Select(m => m.InspectorFullName)
            .Where(i => !string.IsNullOrWhiteSpace(i))
            .Select(i => i!)
            .Distinct()
            .OrderBy(i => i)
            .ToList();

        var availableRegions = enriched
            .Select(m => !string.IsNullOrWhiteSpace(m.MunicipalDistrictName)
                ? m.MunicipalDistrictName
                : (!string.IsNullOrWhiteSpace(m.NeighborhoodName) ? m.NeighborhoodName : "منطقه نامشخص"))
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r!)
            .Distinct()
            .OrderBy(r => r)
            .ToList();

        if (!string.IsNullOrWhiteSpace(request.UnionName))
        {
            var unionFilter = request.UnionName.Trim();
            enriched = enriched
                .Where(m => string.Equals(m.UnionName?.Trim(), unionFilter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(request.InspectorName))
        {
            var inspectorFilter = request.InspectorName.Trim();
            enriched = enriched
                .Where(m => string.Equals(m.InspectorFullName?.Trim(), inspectorFilter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(request.RegionName))
        {
            var regionFilter = request.RegionName.Trim();
            enriched = enriched
                .Where(m =>
                {
                    var regionVal = !string.IsNullOrWhiteSpace(m.MunicipalDistrictName)
                        ? m.MunicipalDistrictName
                        : (!string.IsNullOrWhiteSpace(m.NeighborhoodName) ? m.NeighborhoodName : "منطقه نامشخص");
                    return string.Equals(regionVal.Trim(), regionFilter, StringComparison.OrdinalIgnoreCase);
                })
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var statuses = request.Status
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            enriched = enriched
                .Where(m => !string.IsNullOrWhiteSpace(m.LatestStatus) && statuses.Contains(m.LatestStatus))
                .ToList();
        }

        if (request.MinRiskScore.HasValue)
        {
            enriched = enriched.Where(m => m.RiskScore >= request.MinRiskScore.Value).ToList();
        }

        if (!string.IsNullOrWhiteSpace(request.RiskLevel))
        {
            var levels = request.RiskLevel
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            enriched = enriched
                .Where(m => !string.IsNullOrWhiteSpace(m.RiskLevel) && levels.Contains(m.RiskLevel))
                .ToList();
        }

        if (string.Equals(request.SortBy, "risk_desc", StringComparison.OrdinalIgnoreCase))
        {
            enriched = enriched
                .OrderByDescending(m => m.RiskScore)
                .ThenByDescending(m => m.LastModifiedAt)
                .ToList();
        }
        else if (string.Equals(request.SortBy, "risk_asc", StringComparison.OrdinalIgnoreCase))
        {
            enriched = enriched
                .OrderBy(m => m.RiskScore)
                .ThenByDescending(m => m.LastModifiedAt)
                .ToList();
        }
        else if (elasticRank != null)
        {
            enriched = enriched
                .OrderBy(m => elasticRank.TryGetValue(m.Id, out var rank) ? rank : int.MaxValue)
                .ThenByDescending(m => m.LastModifiedAt)
                .ToList();
        }

        static bool IsSealExecutionMission(MissionDTO m)
        {
            var st = (m.LatestStatus ?? string.Empty).Trim().ToLowerInvariant();
            var title = m.Title ?? string.Empty;
            return st is "seal_ordered" or "seal_requested" or "readyseal" ||
                   title.Contains("پلمپ", StringComparison.OrdinalIgnoreCase);
        }

        static bool IsWarning72hMission(MissionDTO m)
        {
            if (IsSealExecutionMission(m)) return false;
            var st = (m.LatestStatus ?? string.Empty).Trim().ToLowerInvariant();
            var title = m.Title ?? string.Empty;
            return st is "warning_72h" or "warning_1" or "warning" ||
                   title.Contains("اخطار ۷۲", StringComparison.OrdinalIgnoreCase) ||
                   title.Contains("اخطار 72", StringComparison.OrdinalIgnoreCase);
        }

        static bool IsRegionalPatrolMission(MissionDTO m)
        {
            if (IsSealExecutionMission(m) || IsWarning72hMission(m)) return false;
            var title = m.Title ?? string.Empty;
            return !m.ParentMissionId.HasValue &&
                   ((m.AllowedNeighborhoodIds?.Count ?? 0) > 0 ||
                    title.Contains("منطقه", StringComparison.OrdinalIgnoreCase) ||
                    title.Contains("گشت", StringComparison.OrdinalIgnoreCase));
        }

        var regionalCount = enriched.Count(IsRegionalPatrolMission);
        var warning72hCount = enriched.Count(IsWarning72hMission);
        var sealExecutionCount = enriched.Count(IsSealExecutionMission);

        var stats = new MissionKpiStatsDTO
        {
            Total = regionalCount + warning72hCount + sealExecutionCount,
            Warnings = enriched.Count(m => m.LatestStatus is "warning_72h" or "warning_1" or "amaken_secondary" or "warning_2"),
            Seal = enriched.Count(m => m.LatestStatus is "seal_requested" or "seal_ordered" or "sealed"),
            Resolved = enriched.Count(m => m.LatestStatus is "dismissed" or "unsealed" or "completed"),
            RegionalCount = regionalCount,
            Warning72hCount = warning72hCount,
            SealExecutionCount = sealExecutionCount
        };

        if (!string.IsNullOrWhiteSpace(request.MissionKind))
        {
            var kind = request.MissionKind.Trim().ToLowerInvariant();
            static bool IsUnitInspection(MissionDTO m) =>
                (m.ShopId.HasValue && m.ShopId.Value != Guid.Empty) ||
                (!string.IsNullOrWhiteSpace(m.ShopName) &&
                 m.ShopName != "واحد صنفی" &&
                 !m.ShopName.Contains("گشت"));

            if (kind == "all_missions")
            {
                enriched = enriched.Where(m => IsRegionalPatrolMission(m) || IsWarning72hMission(m) || IsSealExecutionMission(m)).ToList();
            }
            else if (kind == "regional")
            {
                enriched = enriched.Where(IsRegionalPatrolMission).ToList();
            }
            else if (kind == "warning_72h")
            {
                enriched = enriched.Where(IsWarning72hMission).ToList();
            }
            else if (kind == "seal_execution")
            {
                enriched = enriched.Where(IsSealExecutionMission).ToList();
            }
            else if (kind == "units")
            {
                enriched = enriched.Where(IsUnitInspection).ToList();
            }
        }

        var totalCount = enriched.Count;
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (page > totalPages)
        {
            page = totalPages;
        }

        var items = enriched
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedMissionsDTO
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            Stats = stats,
            AvailableUnions = availableUnions,
            AvailableInspectors = availableInspectors,
            AvailableRegions = availableRegions,
            SearchEngineUsed = usedElasticsearch
        };
    }

    private static PagedMissionsDTO EmptyResult(int page, int pageSize, bool searchEngineUsed) => new()
    {
        Items = [],
        TotalCount = 0,
        Page = page,
        PageSize = pageSize,
        TotalPages = 1,
        Stats = new MissionKpiStatsDTO(),
        SearchEngineUsed = searchEngineUsed
    };
}
