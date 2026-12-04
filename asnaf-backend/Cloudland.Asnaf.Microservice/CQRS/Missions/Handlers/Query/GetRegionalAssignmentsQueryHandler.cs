using AutoMapper;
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

public sealed class GetRegionalAssignmentsQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Cloudland.APM.Models.Constant> constantRepository,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService)
    : AsnafBaseHandler<Mission, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetRegionalAssignmentsQuery, List<RegionalNeighborhoodAssignmentDTO>>
{
    private const string NeighborhoodsRootCode = "NEIGHBORHOODS";
    private static readonly HashSet<string> ClosedStatuses = ["dismissed", "completed", "unsealed"];

    public async Task<List<RegionalNeighborhoodAssignmentDTO>> Handle(
        GetRegionalAssignmentsQuery request,
        CancellationToken cancellationToken)
    {
        var regionQuery = constantRepository.MultipleResultQuery()
            .AndFilter(c => c.ConstantValue != null && c.ConstantValue.StartsWith("REG_") && !c.hidden);
        var regions = (await constantRepository.SearchAsync(regionQuery, cancellationToken)).ToList();
        var regionIds = regions.Select(r => r.Id).ToList();

        if (regionIds.Count == 0) return [];

        var neighQuery = constantRepository.MultipleResultQuery()
            .AndFilter(c => c.ParentId.HasValue && regionIds.Contains(c.ParentId.Value) && !c.hidden && !c.Disabled)
            .OrderBy(c => c.Priority);
        var neighborhoods = (await constantRepository.SearchAsync(neighQuery, cancellationToken))
            .OrderBy(c => c.Priority)
            .ThenBy(c => c.title)
            .ToList();

        var multiMissionQuery = _repository.MultipleResultQuery()
            .AndFilter(m => !m.hidden && !m.Disabled)
            .Include(q => q.Include(m => m.BaseProfile))
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.AllowedNeighborhoods))
            .Include(q => q.Include(m => m.Traces));

        var user = _httpContextAccessor.HttpContext?.User;
        var hasAdminPrivilege = accessGuard.HasChamberOrAdminPrivilege();
        if (user != null && !hasAdminPrivilege && user.HasRole("union"))
        {
            var scopedUnionId = await accessGuard.ResolveScopedUnionIdAsync(cancellationToken);
            if (!scopedUnionId.HasValue || scopedUnionId.Value == Guid.Empty)
            {
                return neighborhoods.Select(n => new RegionalNeighborhoodAssignmentDTO
                {
                    NeighborhoodConstantId = n.Id,
                    NeighborhoodTitle = n.title ?? string.Empty,
                    TotalMissions = 0,
                    CompletedMissions = 0
                }).ToList();
            }
            multiMissionQuery.AndFilter(m => m.UnionId == scopedUnionId.Value);
        }
        else if (user != null && !hasAdminPrivilege && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector")))
        {
            var currentProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!currentProfileId.HasValue || currentProfileId.Value == Guid.Empty)
            {
                return neighborhoods.Select(n => new RegionalNeighborhoodAssignmentDTO
                {
                    NeighborhoodConstantId = n.Id,
                    NeighborhoodTitle = n.title ?? string.Empty,
                    TotalMissions = 0,
                    CompletedMissions = 0
                }).ToList();
            }
            multiMissionQuery.AndFilter(m => m.BaseProfileId == currentProfileId.Value);
        }

        var allMissions = (await _repository.SearchAsync(multiMissionQuery, cancellationToken)).ToList();

        var result = new List<RegionalNeighborhoodAssignmentDTO>(neighborhoods.Count);

        foreach (var neigh in neighborhoods)
        {
            var nMissions = allMissions
                .Where(m => m.NeighborhoodConstantId == neigh.Id ||
                            m.AllowedNeighborhoods.Any(an => an.NeighborhoodConstantId == neigh.Id))
                .ToList();

            var total = nMissions.Count;
            var completed = nMissions.Count(m =>
            {
                var latestStatus = m.Traces
                    .Where(t => !t.hidden)
                    .OrderByDescending(t => t.CreateAt)
                    .FirstOrDefault()?.MissionStatus ?? m.Shops.FirstOrDefault()?.CurrentStatus;
                return !string.IsNullOrWhiteSpace(latestStatus) && ClosedStatuses.Contains(latestStatus);
            });

            var latest = nMissions
                .OrderByDescending(m => m.LastModifiedAt)
                .ThenByDescending(m => m.CreateAt)
                .FirstOrDefault();

            result.Add(new RegionalNeighborhoodAssignmentDTO
            {
                NeighborhoodConstantId = neigh.Id,
                NeighborhoodName = neigh.title ?? string.Empty,
                NeighborhoodTitle = neigh.title ?? string.Empty,
                TotalMissions = total,
                CompletedMissions = completed,
                ActiveMissionsCount = total - completed,
                AssignedInspectorId = latest?.BaseProfileId,
                AssignedInspectorName = latest?.BaseProfile != null
                    ? $"{latest.BaseProfile.FirstName} {latest.BaseProfile.LastName}".Trim()
                    : null,
                LastAssignedAt = latest?.MissionDate ?? latest?.CreateAt,
                AssignedDatePersian = (latest?.MissionDate ?? latest?.CreateAt) is { } mDate
                    ? JalaliDateHelper.ToJalaliDateString(mDate)
                    : null
            });
        }

        return result;
    }
}
