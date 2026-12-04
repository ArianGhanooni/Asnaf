using AutoMapper;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Handlers.Command;

public sealed class AddMissionTraceCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Trace> traceRepository,
    IRepository<Shop> shopRepository,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService,
    IFuzzyRiskEngineService fuzzyRiskEngine,
    IMissionSearchService missionSearchService)
    : AsnafBaseHandler<Mission, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<AddMissionTraceCommand, MissionDTO>
{
    public async Task<MissionDTO> Handle(AddMissionTraceCommand request, CancellationToken cancellationToken)
    {
        var query = _repository.SingleResultQuery()
            .AndFilter(m => !m.hidden && m.Id == request.MissionId)
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.AllowedNeighborhoods))
            .Include(q => q.Include(m => m.Traces));
        var mission = await _repository.SingleOrDefaultAsync(query, cancellationToken);

        if (mission == null)
        {
            throw new KeyNotFoundException("ماموریت مورد نظر یافت نشد.");
        }

        var user = _httpContextAccessor.HttpContext?.User;
        var hasAdminPrivilege = accessGuard.HasChamberOrAdminPrivilege();
        if (user != null && !hasAdminPrivilege && user.HasRole("union"))
        {
            await accessGuard.EnsureCanManageUnionUsersAsync(mission.UnionId, cancellationToken);
        }
        else if (user != null && !hasAdminPrivilege && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector")))
        {
            var currentProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!currentProfileId.HasValue || currentProfileId.Value != mission.BaseProfileId)
            {
                throw new UnauthorizedAccessException("بازرس فقط مجاز به ثبت فرآیند روی ماموریت‌های اختصاص‌یافته به خود است.");
            }
        }

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.UtcNow;
        var status = request.Payload.MissionStatus.Trim();
        var cleanDesc = string.IsNullOrWhiteSpace(request.Payload.Desc)
            ? null
            : request.Payload.Desc.CleanPersianText().NormalizeDigits();

        var trace = new Trace
        {
            Id = Guid.NewGuid(),
            MissionId = mission.Id,
            MissionStatus = status,
            desc = cleanDesc,
            CreateAt = now,
            LastModifiedAt = now,
            UserCreated = currentUserId,
            LastModifiedUser = currentUserId,
            CustomerId = Guid.NewGuid(),
            AllowDelete = true,
            AllowUpdate = true,
            Disabled = false,
            hidden = false,
            Version = Guid.NewGuid(),
            title = $"گزارش وضعیت {status}"
        };

        await traceRepository.AddAsync(trace, cancellationToken);

        var riskSettings = await fuzzyRiskEngine.GetSettingsAsync(cancellationToken);
        foreach (var s in mission.Shops)
        {
            if (request.Payload.HasLicense.HasValue)
                s.HasLicense = request.Payload.HasLicense.Value;
            else if (string.Equals(status, "licensed", StringComparison.OrdinalIgnoreCase))
                s.HasLicense = true;

            if (request.Payload.SimbaTrackingCode != null)
                s.SimbaTrackingCode = string.IsNullOrWhiteSpace(request.Payload.SimbaTrackingCode)
                    ? null
                    : request.Payload.SimbaTrackingCode.NormalizeDigits().Trim();

            if (request.Payload.HasNonCooperation.HasValue)
                s.HasNonCooperation = request.Payload.HasNonCooperation.Value;
            if (request.Payload.HasNoSignboard.HasValue)
                s.HasNoSignboard = request.Payload.HasNoSignboard.Value;
            if (request.Payload.IsWarningExpired.HasValue)
                s.IsWarningExpired = request.Payload.IsWarningExpired.Value;

            s.CurrentStatus = status;
            s.LastModifiedAt = now;
            s.LastModifiedUser = currentUserId;
            fuzzyRiskEngine.ApplyEvaluationToShop(s, riskSettings, [.. mission.Traces, trace], now);
            shopRepository.Update(s);
        }

        mission.LastModifiedAt = now;
        mission.LastModifiedUser = currentUserId;
        _repository.Update(mission);

        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        await missionSearchService.IndexMissionByIdAsync(mission.Id, cancellationToken);

        var loadQuery = _repository.SingleResultQuery()
            .AndFilter(m => m.Id == mission.Id)
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.AllowedNeighborhoods))
            .Include(q => q.Include(m => m.Traces));
        var loaded = await _repository.SingleOrDefaultAsync(loadQuery, cancellationToken) ?? mission;

        var enriched = await lookupService.EnrichMissionsAsync([loaded], cancellationToken);
        return enriched[0];
    }
}
