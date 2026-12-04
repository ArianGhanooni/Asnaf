using AutoMapper;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.APM.Utils.Calendar;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Handlers.Command;

public sealed class AssignFollowupBatchCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Shop> shopRepository,
    IRepository<Trace> traceRepository,
    IRepository<UserInspector> inspectorRepository,
    IRepository<BaseProfile> profileRepository,
    IAsnafLookupService lookupService,
    IMissionSearchService missionSearchService)
    : AsnafBaseHandler<Mission, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<AssignFollowupBatchCommand, List<MissionDTO>>
{
    public async Task<List<MissionDTO>> Handle(AssignFollowupBatchCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Payload;
        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.UtcNow;

        var resolvedInspectorProfileId = await lookupService.ResolveBaseProfileIdAsync(dto.InspectorBaseProfileId, cancellationToken)
            ?? throw new KeyNotFoundException("پروفایل بازرس مورد نظر یافت نشد.");
        var resolvedPriorityId = await lookupService.ResolvePriorityIdAsync(dto.PriorityConstantId, cancellationToken);
        var missionDate = JalaliDateHelper.ParsePersianDateToUtcStart(dto.MissionDatePersian)
                          ?? JalaliDateHelper.ParsePersianDateTimeToUtc(dto.MissionDatePersian, dto.MissionTime)
                          ?? now;
        // مأموریت‌های اخطار ۷۲ ساعته و پلمپ بدون محدودیت تاریخ پایان ثبت می‌شوند
        DateTime? missionEndDate = string.IsNullOrWhiteSpace(dto.MissionEndDatePersian)
            ? null
            : JalaliDateHelper.ParsePersianDateToUtcEnd(dto.MissionEndDatePersian);
        var hasExplicitRange = !string.IsNullOrWhiteSpace(dto.MissionDatePersian) || !string.IsNullOrWhiteSpace(dto.MissionEndDatePersian);
        var startPersian = dto.MissionDatePersian ?? JalaliDateHelper.ToJalaliDateString(missionDate);
        var endPersian = dto.MissionEndDatePersian ?? startPersian;
        var rangeTag = hasExplicitRange ? $"[بازه: {startPersian} تا {endPersian}]" : string.Empty;

        var cleanOrderNo = string.IsNullOrWhiteSpace(dto.OrderNo) ? null : dto.OrderNo.Trim().NormalizeDigits();
        var cleanNotes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.CleanPersianText().NormalizeDigits();

        var statusForTrace = dto.ActionType == "seal_execution" ? "seal_ordered" : "warning_72h";
        var actionLabel = dto.ActionType == "seal_execution" ? "اجرای حکم پلمپ انتظامی" : "ابلاغ و پیگیری اخطار ۷۲ ساعته";

        var createdMissions = new List<Mission>();

        foreach (var shopId in dto.ShopIds.Distinct())
        {
            var shopQuery = shopRepository.SingleResultQuery().AndFilter(s => !s.hidden && s.Id == shopId);
            var shop = await shopRepository.SingleOrDefaultAsync(shopQuery, cancellationToken);
            if (shop == null) continue;

            Mission? activeMission = null;
            if (shop.MissionId.HasValue)
            {
                var activeMissionQuery = _repository.SingleResultQuery()
                    .AndFilter(m => !m.hidden && m.Id == shop.MissionId.Value);
                activeMission = await _repository.SingleOrDefaultAsync(activeMissionQuery, cancellationToken);
            }

            var parentId = activeMission?.ParentMissionId ?? activeMission?.Id;
            var neighborhoodId = shop.NeighborhoodConstantId ?? activeMission?.NeighborhoodConstantId ?? Guid.Empty;
            var districtId = shop.MunicipalDistrictConstantId ?? activeMission?.MunicipalDistrictConstantId ?? Guid.Empty;

            var newMission = new Mission
            {
                Id = Guid.NewGuid(),
                ParentMissionId = parentId,
                UnionId = shop.UnionId,
                BaseProfileId = resolvedInspectorProfileId,
                NeighborhoodConstantId = neighborhoodId,
                MunicipalDistrictConstantId = districtId,
                PriorityConstantId = resolvedPriorityId,
                desc = string.Join(" ", new[]
                {
                    rangeTag,
                    cleanNotes,
                    string.IsNullOrWhiteSpace(cleanOrderNo) ? null : $"| شماره دستور: {cleanOrderNo}"
                }.Where(s => !string.IsNullOrWhiteSpace(s))),
                MissionDate = missionDate,
                MissionEndDate = missionEndDate,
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
                title = $"{actionLabel} - {shop.BusinessUnitName}".Trim()
            };

            await _repository.AddAsync(newMission, cancellationToken);

            var trace = new Trace
            {
                Id = Guid.NewGuid(),
                MissionId = newMission.Id,
                MissionStatus = statusForTrace,
                desc = string.IsNullOrWhiteSpace(cleanNotes) ? (string.IsNullOrWhiteSpace(cleanOrderNo) ? $"ارجاع ماموریت دسته جمعی: {actionLabel}" : $"ارجاع ماموریت دسته جمعی: {actionLabel} | شماره نامه: {cleanOrderNo}") : $"{cleanNotes} | شماره نامه: {cleanOrderNo}",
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
                title = actionLabel
            };

            await traceRepository.AddAsync(trace, cancellationToken);

            shop.MissionId = newMission.Id;
            shop.CurrentStatus = statusForTrace;
            shop.LastModifiedAt = now;
            shop.LastModifiedUser = currentUserId;
            shopRepository.Update(shop);

            newMission.Shops = [shop];
            newMission.Traces = [trace];
            createdMissions.Add(newMission);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        foreach (var created in createdMissions)
        {
            await missionSearchService.IndexMissionByIdAsync(created.Id, cancellationToken);
        }

        return await lookupService.EnrichMissionsAsync(createdMissions, cancellationToken);
    }
}
