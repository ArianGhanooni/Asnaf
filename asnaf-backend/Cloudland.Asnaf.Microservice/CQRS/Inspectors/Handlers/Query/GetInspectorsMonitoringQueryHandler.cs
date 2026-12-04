using AutoMapper;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Inspectors.Queries;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Inspectors.Handlers.Query;

public sealed class GetInspectorsMonitoringQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<UserInspector> repository,
    IRepository<UserRoom> userRoomRepository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Mission> missionRepository,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService)
    : AsnafBaseHandler<UserInspector, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetInspectorsMonitoringQuery, List<InspectorMonitoringDTO>>
{
    private static readonly HashSet<string> ClosedStatuses = ["dismissed", "completed", "unsealed"];
    private const double OnlineThresholdSeconds = 60.0;

    public async Task<List<InspectorMonitoringDTO>> Handle(
        GetInspectorsMonitoringQuery request,
        CancellationToken cancellationToken)
    {
        var multiQuery = _repository.MultipleResultQuery()
            .AndFilter(ui => !ui.hidden && ui.BaseProfile != null && !ui.BaseProfile.hidden)
            .Include(q => q.Include(ui => ui.BaseProfile))
            .Include(q => q.Include(ui => ui.Union));

        var user = _httpContextAccessor.HttpContext?.User;
        var hasAdminPrivilege = accessGuard.HasChamberOrAdminPrivilege();
        Guid? scopedUnionId = null;
        Guid? scopedInspectorProfileId = null;
        var isScopedInspector = user != null && !hasAdminPrivilege && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector"));

        if (user != null && !hasAdminPrivilege && user.HasRole("union"))
        {
            scopedUnionId = await accessGuard.ResolveScopedUnionIdAsync(cancellationToken);
            if (!scopedUnionId.HasValue || scopedUnionId.Value == Guid.Empty)
            {
                return [];
            }
            multiQuery.AndFilter(ui => ui.UnionId == scopedUnionId.Value);
        }
        else if (isScopedInspector)
        {
            scopedInspectorProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!scopedInspectorProfileId.HasValue || scopedInspectorProfileId.Value == Guid.Empty)
            {
                return [];
            }
            multiQuery.AndFilter(ui => ui.BaseProfileId == scopedInspectorProfileId.Value);
        }
        else if (request.UnionId.HasValue && request.UnionId.Value != Guid.Empty)
        {
            multiQuery.AndFilter(ui => ui.UnionId == request.UnionId.Value);
        }

        if (request.OnlyActive == true)
        {
            multiQuery.AndFilter(ui => !ui.Disabled && ui.BaseProfile != null && !ui.BaseProfile.Disabled);
        }

        var search = request.Search.CleanPersianText().NormalizeDigits();
        if (!string.IsNullOrWhiteSpace(search))
        {
            multiQuery.AndFilter(ui =>
                (ui.BaseProfile != null && ui.BaseProfile.FirstName != null && ui.BaseProfile.FirstName.Contains(search)) ||
                (ui.BaseProfile != null && ui.BaseProfile.LastName != null && ui.BaseProfile.LastName.Contains(search)) ||
                (ui.BaseProfile != null && ui.BaseProfile.PhoneNumber != null && ui.BaseProfile.PhoneNumber.Contains(search)) ||
                (ui.Union != null && ui.Union.title != null && ui.Union.title.Contains(search)));
        }

        var inspectors = (await _repository.SearchAsync(multiQuery, cancellationToken)).ToList();

        // Also query Chamber Inspectors (UserRoom with desc == "roomInspector") for chamber/admin users or the scoped roomInspector
        List<UserRoom> roomInspectors = [];
        if ((hasAdminPrivilege && (!request.UnionId.HasValue || request.UnionId.Value == Guid.Empty)) ||
            (isScopedInspector && user!.HasRole("roomInspector") && scopedInspectorProfileId.HasValue))
        {
            var roomQuery = userRoomRepository.MultipleResultQuery()
                .AndFilter(r => !r.hidden && (r.desc == "roomInspector" || r.desc == "inspectorroom") && r.BaseProfile != null && !r.BaseProfile.hidden)
                .Include(q => q.Include(r => r.BaseProfile));

            if (isScopedInspector && scopedInspectorProfileId.HasValue)
            {
                roomQuery.AndFilter(r => r.BaseProfileId == scopedInspectorProfileId.Value);
            }

            if (request.OnlyActive == true)
            {
                roomQuery.AndFilter(r => !r.Disabled && r.BaseProfile != null && !r.BaseProfile.Disabled);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                roomQuery.AndFilter(r =>
                    (r.BaseProfile != null && r.BaseProfile.FirstName != null && r.BaseProfile.FirstName.Contains(search)) ||
                    (r.BaseProfile != null && r.BaseProfile.LastName != null && r.BaseProfile.LastName.Contains(search)) ||
                    (r.BaseProfile != null && r.BaseProfile.PhoneNumber != null && r.BaseProfile.PhoneNumber.Contains(search)) ||
                    (r.title != null && r.title.Contains(search)));
            }

            roomInspectors = (await userRoomRepository.SearchAsync(roomQuery, cancellationToken)).ToList();
        }

        var missionQuery = missionRepository.MultipleResultQuery()
            .AndFilter(m => !m.hidden)
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.Traces));
        if (scopedUnionId.HasValue && scopedUnionId.Value != Guid.Empty)
        {
            missionQuery.AndFilter(m => m.UnionId == scopedUnionId.Value);
        }
        else if (isScopedInspector && scopedInspectorProfileId.HasValue)
        {
            missionQuery.AndFilter(m => m.BaseProfileId == scopedInspectorProfileId.Value);
        }
        var allMissions = (await missionRepository.SearchAsync(missionQuery, cancellationToken)).ToList();

        var activeMissionsByProfile = allMissions
            .Where(m =>
            {
                var latestStatus = m.Traces
                    .Where(t => !t.hidden)
                    .OrderByDescending(t => t.CreateAt)
                    .FirstOrDefault()?.MissionStatus ?? m.Shops.FirstOrDefault()?.CurrentStatus ?? "";
                return !ClosedStatuses.Contains(latestStatus);
            })
            .GroupBy(m => m.BaseProfileId)
            .ToDictionary(g => g.Key, g => g.Count());

        var now = DateTime.UtcNow;
        var groupedInspectors = inspectors
            .GroupBy(ins => ins.BaseProfileId)
            .Select(group =>
            {
                var primary = group
                    .OrderByDescending(x => x.LastLocationAt ?? DateTime.MinValue)
                    .ThenByDescending(x => x.LastModifiedAt)
                    .First();

                var unionNames = group
                    .Select(x => (x.Union?.OfficialName ?? x.Union?.title ?? string.Empty).Trim())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                return (Primary: primary, UnionTitle: string.Join("، ", unionNames));
            })
            .ToList();

        var result = new List<InspectorMonitoringDTO>(groupedInspectors.Count + roomInspectors.Count);

        foreach (var entry in groupedInspectors)
        {
            var ins = entry.Primary;
            var profile = ins.BaseProfile;
            var fullName = $"{profile?.FirstName} {profile?.LastName}".Trim();
            if (string.IsNullOrWhiteSpace(fullName))
            {
                fullName = ins.title ?? "بازرس";
            }

            var hasLocation = ins.LastLatitude.HasValue && ins.LastLongitude.HasValue &&
                              GeoCoordinateValidator.IsValidCoordinate(ins.LastLatitude.Value, ins.LastLongitude.Value);

            var isOnline = hasLocation && ins.LastLocationAt.HasValue &&
                           (now - ins.LastLocationAt.Value).TotalSeconds <= OnlineThresholdSeconds;

            var activeCount = activeMissionsByProfile.GetValueOrDefault(ins.BaseProfileId, 0);

            result.Add(new InspectorMonitoringDTO
            {
                InspectorId = ins.Id,
                BaseProfileId = ins.BaseProfileId,
                FusionUserId = profile?.FusionUserId ?? Guid.Empty,
                FullName = fullName,
                PhoneNumber = profile?.PhoneNumber ?? string.Empty,
                NationalCode = profile?.NationalCode ?? string.Empty,
                UnionId = ins.UnionId,
                UnionName = entry.UnionTitle,
                Score = ins.Score,
                LastLatitude = ins.LastLatitude,
                LastLongitude = ins.LastLongitude,
                LastLocationAt = ins.LastLocationAt,
                IsOnline = isOnline,
                HasActiveLocation = hasLocation,
                ActiveMissionsCount = activeCount,
                IsActive = !ins.Disabled && !(profile?.Disabled ?? false)
            });
        }

        foreach (var ri in roomInspectors)
        {
            var profile = ri.BaseProfile;
            var fullName = $"{profile?.FirstName} {profile?.LastName}".Trim();
            if (string.IsNullOrWhiteSpace(fullName))
            {
                fullName = ri.title ?? "بازرس اتاق اصناف";
            }

            var hasLocation = ri.LastLatitude.HasValue && ri.LastLongitude.HasValue &&
                              GeoCoordinateValidator.IsValidCoordinate(ri.LastLatitude.Value, ri.LastLongitude.Value);

            var isOnline = hasLocation && ri.LastLocationAt.HasValue &&
                           (now - ri.LastLocationAt.Value).TotalSeconds <= OnlineThresholdSeconds;

            var activeCount = activeMissionsByProfile.GetValueOrDefault(ri.BaseProfileId, 0);

            result.Add(new InspectorMonitoringDTO
            {
                InspectorId = ri.Id,
                BaseProfileId = ri.BaseProfileId,
                FusionUserId = profile?.FusionUserId ?? Guid.Empty,
                FullName = fullName,
                PhoneNumber = profile?.PhoneNumber ?? string.Empty,
                NationalCode = profile?.NationalCode ?? string.Empty,
                UnionId = Guid.Empty,
                UnionName = "اتاق اصناف شهرستان اهواز",
                Score = ri.Score,
                LastLatitude = ri.LastLatitude,
                LastLongitude = ri.LastLongitude,
                LastLocationAt = ri.LastLocationAt,
                IsOnline = isOnline,
                HasActiveLocation = hasLocation,
                ActiveMissionsCount = activeCount,
                IsActive = !ri.Disabled && !(profile?.Disabled ?? false)
            });
        }

        return result;
    }
}
