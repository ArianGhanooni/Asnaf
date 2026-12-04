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

public sealed class GetMissionsQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<UserInspector> inspectorRepository,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService)
    : AsnafBaseHandler<Mission, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetMissionsQuery, List<MissionDTO>>
{
    public async Task<List<MissionDTO>> Handle(GetMissionsQuery request, CancellationToken cancellationToken)
    {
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
                return [];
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
                return [];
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
        if (!string.IsNullOrWhiteSpace(search))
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

        multiQuery.OrderByDescending(m => m.LastModifiedAt)
                  .OrderByDescending(m => m.CreateAt);

        var missions = (await _repository.SearchAsync(multiQuery, cancellationToken)).ToList();
        var enriched = await lookupService.EnrichMissionsAsync(missions, cancellationToken);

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

        return enriched;
    }
}
