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

public sealed class UpdateFollowupAssignmentCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Shop> shopRepository,
    IRepository<Trace> traceRepository,
    IAsnafLookupService lookupService,
    IMissionSearchService missionSearchService)
    : AsnafBaseHandler<Mission, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<UpdateFollowupAssignmentCommand, MissionDTO>
{
    public async Task<MissionDTO> Handle(UpdateFollowupAssignmentCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Payload;
        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.UtcNow;

        var missionQuery = _repository.SingleResultQuery()
            .AndFilter(m => !m.hidden && m.Id == request.MissionId)
            .Include(q => q.Include(m => m.Shops));
        var mission = await _repository.SingleOrDefaultAsync(missionQuery, cancellationToken)
            ?? throw new KeyNotFoundException("مأموریت پیگیری مورد نظر یافت نشد.");

        var resolvedInspectorProfileId = await lookupService.ResolveBaseProfileIdAsync(dto.InspectorBaseProfileId, cancellationToken)
            ?? throw new KeyNotFoundException("پروفایل بازرس مورد نظر یافت نشد.");

        var statusForTrace = dto.ActionType == "seal_execution" ? "seal_ordered" : "warning_72h";
        var actionLabel = dto.ActionType == "seal_execution" ? "اجرای حکم پلمپ انتظامی" : "ابلاغ و پیگیری اخطار ۷۲ ساعته";

        var cleanOrderNo = string.IsNullOrWhiteSpace(dto.OrderNo) ? null : dto.OrderNo.Trim().NormalizeDigits();
        var cleanNotes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.CleanPersianText().NormalizeDigits();

        if (dto.PriorityConstantId.HasValue && dto.PriorityConstantId.Value != Guid.Empty)
        {
            mission.PriorityConstantId = await lookupService.ResolvePriorityIdAsync(dto.PriorityConstantId, cancellationToken);
        }

        var primaryShopName = mission.Shops.FirstOrDefault(s => !s.hidden)?.BusinessUnitName;
        mission.BaseProfileId = resolvedInspectorProfileId;
        mission.title = string.IsNullOrWhiteSpace(primaryShopName)
            ? actionLabel
            : $"{actionLabel} - {primaryShopName}".Trim();
        mission.desc = string.Join(" ", new[]
        {
            cleanNotes,
            string.IsNullOrWhiteSpace(cleanOrderNo) ? null : $"| شماره دستور: {cleanOrderNo}"
        }.Where(s => !string.IsNullOrWhiteSpace(s)));
        mission.LastModifiedAt = now;
        mission.LastModifiedUser = currentUserId;
        _repository.Update(mission);

        var linkedShopsQuery = shopRepository.MultipleResultQuery()
            .AndFilter(s => !s.hidden && s.MissionId == mission.Id);
        var linkedShops = (await shopRepository.SearchAsync(linkedShopsQuery, cancellationToken)).ToList();
        foreach (var shop in linkedShops)
        {
            shop.CurrentStatus = statusForTrace;
            shop.LastModifiedAt = now;
            shop.LastModifiedUser = currentUserId;
            shopRepository.Update(shop);
        }

        var traceDesc = string.IsNullOrWhiteSpace(cleanNotes)
            ? (string.IsNullOrWhiteSpace(cleanOrderNo) ? $"ویرایش تخصیص مأموریت: {actionLabel}" : $"ویرایش تخصیص مأموریت: {actionLabel} | شماره نامه: {cleanOrderNo}")
            : $"{cleanNotes}{(string.IsNullOrWhiteSpace(cleanOrderNo) ? "" : $" | شماره نامه: {cleanOrderNo}")}";

        var trace = new Trace
        {
            Id = Guid.NewGuid(),
            MissionId = mission.Id,
            MissionStatus = statusForTrace,
            desc = traceDesc,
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
            title = "ویرایش تخصیص مأموریت پیگیری"
        };
        await traceRepository.AddAsync(trace, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        await missionSearchService.IndexMissionByIdAsync(mission.Id, cancellationToken);

        var enriched = await lookupService.EnrichMissionsAsync([mission], cancellationToken);
        return enriched[0];
    }
}

