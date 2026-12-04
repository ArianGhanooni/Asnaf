using System.Text.RegularExpressions;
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
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Handlers.Command;

public sealed class AssignRegionalNeighborhoodCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Cloudland.APM.Models.Constant> constantRepository,
    IRepository<UserInspector> inspectorRepository,
    IRepository<BaseProfile> profileRepository,
    IRepository<Union> unionRepository,
    IRepository<MissionAllowedNeighborhood> allowedNeighborhoodRepository,
    IRepository<Trace> traceRepository,
    IAsnafLookupService lookupService,
    IMissionSearchService missionSearchService)
    : AsnafBaseHandler<Mission, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<AssignRegionalNeighborhoodCommand, MissionDTO>
{
    public async Task<MissionDTO> Handle(AssignRegionalNeighborhoodCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Payload;

        var inspectorIds = (dto.InspectorBaseProfileIds != null && dto.InspectorBaseProfileIds.Count > 0)
            ? dto.InspectorBaseProfileIds.Where(id => id != Guid.Empty).Distinct().ToList()
            : (dto.InspectorBaseProfileId.HasValue && dto.InspectorBaseProfileId.Value != Guid.Empty
                ? [dto.InspectorBaseProfileId.Value]
                : new List<Guid>());

        if (inspectorIds.Count == 0)
        {
            throw new InvalidOperationException("حداقل یک بازرس برای تخصیص سرکشی منطقه‌ای باید انتخاب شود.");
        }

        var neighborhoodIds = (dto.NeighborhoodConstantIds != null && dto.NeighborhoodConstantIds.Count > 0)
            ? dto.NeighborhoodConstantIds.Where(id => id != Guid.Empty).Distinct().ToList()
            : (dto.NeighborhoodConstantId.HasValue && dto.NeighborhoodConstantId.Value != Guid.Empty
                ? [dto.NeighborhoodConstantId.Value]
                : new List<Guid>());

        if (neighborhoodIds.Count == 0)
        {
            throw new InvalidOperationException("حداقل یک محله برای ماموریت سرکشی باید انتخاب شود.");
        }

        var primaryNeighborhoodId = neighborhoodIds.FirstOrDefault();

        var neighQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => !c.hidden && !c.Disabled && c.Id == primaryNeighborhoodId);
        var neighborhood = await constantRepository.SingleOrDefaultAsync(neighQuery, cancellationToken);

        var districtId = await lookupService.ResolveRegionIdAsync(dto.MunicipalDistrictConstantId, cancellationToken);
        var priorityId = await lookupService.ResolvePriorityIdAsync(dto.PriorityConstantId, cancellationToken);

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.UtcNow;

        var missionDateTime = JalaliDateHelper.ParsePersianDateTimeToUtc(dto.MissionDatePersian, dto.MissionTime)
                              ?? JalaliDateHelper.ParsePersianDateToUtcStart(dto.MissionDatePersian)
                              ?? now;

        var missionEndDateTime = JalaliDateHelper.ParsePersianDateToUtcEnd(dto.MissionEndDatePersian)
                                 ?? JalaliDateHelper.ParsePersianDateTimeToUtc(dto.MissionEndDatePersian, "23:59:59")
                                 ?? missionDateTime;

        var startDatePersian = dto.MissionDatePersian ?? JalaliDateHelper.ToJalaliDateString(missionDateTime);
        var endDatePersian = dto.MissionEndDatePersian ?? startDatePersian;
        var rangeTag = $"[بازه: {startDatePersian} تا {endDatePersian}]";
        var cleanTitle = string.IsNullOrWhiteSpace(dto.Title)
            ? $"ماموریت منطقه‌ای {(neighborhood != null ? $"محله {neighborhood.title}" : "")}".Trim()
            : dto.Title.CleanPersianText().NormalizeDigits();
        var rawDesc = string.IsNullOrWhiteSpace(dto.Desc) ? "" : dto.Desc.CleanPersianText().NormalizeDigits();
        var cleanDesc = rawDesc.Contains("بازه:") ? rawDesc : $"{rangeTag} {rawDesc}".Trim();

        var unionQuery = unionRepository.MultipleResultQuery().AndFilter(u => !u.hidden);
        var allUnions = (await unionRepository.SearchAsync(unionQuery, cancellationToken)).ToList();
        var defaultUnionId = allUnions.FirstOrDefault()?.Id ?? Guid.Empty;

        var createdParentMissions = new List<Mission>();

        foreach (var inspectorId in inspectorIds)
        {
            var resolvedBaseProfileId = await lookupService.ResolveBaseProfileIdAsync(inspectorId, cancellationToken)
                ?? throw new InvalidOperationException($"بازرس با شناسه {inspectorId} در سامانه یافت نشد.");

            var insQuery = inspectorRepository.SingleResultQuery()
                .AndFilter(ui => !ui.hidden && ui.BaseProfileId == resolvedBaseProfileId);
            var inspectorRecord = await inspectorRepository.SingleOrDefaultAsync(insQuery, cancellationToken);

            Guid unionId;
            if (dto.UnionId.HasValue && dto.UnionId.Value != Guid.Empty)
            {
                unionId = dto.UnionId.Value;
            }
            else if (inspectorRecord?.UnionId is { } uId && uId != Guid.Empty)
            {
                unionId = uId;
            }
            else
            {
                if (defaultUnionId == Guid.Empty)
                {
                    throw new InvalidOperationException("اتحادیه‌ای در سامانه یافت نشد.");
                }
                unionId = defaultUnionId;
            }

            // Option B: Check if inspector already has an active regional mission overlapping this date range
            var existingMissionsQuery = _repository.MultipleResultQuery()
                .AndFilter(m => !m.hidden && !m.Disabled && m.BaseProfileId == resolvedBaseProfileId && m.ParentMissionId == null)
                .Include(q => q.Include(m => m.AllowedNeighborhoods))
                .Include(q => q.Include(m => m.Traces));
            var existingMissions = (await _repository.SearchAsync(existingMissionsQuery, cancellationToken)).ToList();

            Mission? overlappingMission = null;
            DateTime overlappingStart = missionDateTime;
            DateTime overlappingEnd = missionEndDateTime;

            foreach (var existing in existingMissions)
            {
                if (!IsActiveRegionalMission(existing)) continue;
                var (exStart, exEnd) = ExtractMissionDateRange(existing, now);
                if (RangesOverlap(exStart, exEnd, missionDateTime, missionEndDateTime))
                {
                    overlappingMission = existing;
                    overlappingStart = exStart;
                    overlappingEnd = exEnd;
                    break;
                }
            }

            if (overlappingMission != null)
            {
                var existingAllowedIds = (overlappingMission.AllowedNeighborhoods ?? [])
                    .Where(an => !an.hidden)
                    .Select(an => an.NeighborhoodConstantId)
                    .ToHashSet();

                var addedCount = 0;
                foreach (var nid in neighborhoodIds)
                {
                    if (existingAllowedIds.Contains(nid)) continue;
                    var allowedNeigh = new MissionAllowedNeighborhood
                    {
                        Id = Guid.NewGuid(),
                        MissionId = overlappingMission.Id,
                        NeighborhoodConstantId = nid,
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
                        title = "محدوده مجاز ماموریت"
                    };
                    await allowedNeighborhoodRepository.AddAsync(allowedNeigh, cancellationToken);
                    addedCount++;
                }

                var mergedStart = overlappingStart < missionDateTime ? overlappingStart : missionDateTime;
                var mergedEnd = overlappingEnd > missionEndDateTime ? overlappingEnd : missionEndDateTime;
                var mergedStartPersian = JalaliDateHelper.ToJalaliDateString(mergedStart);
                var mergedEndPersian = JalaliDateHelper.ToJalaliDateString(mergedEnd);
                var mergedRangeTag = $"[بازه: {mergedStartPersian} تا {mergedEndPersian}]";

                var existingDesc = overlappingMission.desc ?? string.Empty;
                var updatedDesc = ReplaceOrPrependRangeTag(existingDesc, mergedRangeTag);
                if (!string.IsNullOrWhiteSpace(rawDesc) && !updatedDesc.Contains(rawDesc, StringComparison.OrdinalIgnoreCase))
                {
                    updatedDesc = $"{updatedDesc} | {rawDesc}".Trim();
                }

                overlappingMission.MissionDate = mergedStart;
                overlappingMission.MissionEndDate = mergedEnd;
                overlappingMission.desc = updatedDesc;
                overlappingMission.LastModifiedAt = now;
                overlappingMission.LastModifiedUser = currentUserId;
                _repository.Update(overlappingMission);

                var mergeTrace = new Trace
                {
                    Id = Guid.NewGuid(),
                    MissionId = overlappingMission.Id,
                    MissionStatus = "regional_assigned",
                    desc = $"ادغام {addedCount} محله جدید در مأموریت فعال ({mergedRangeTag})",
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
                    title = "ادغام و افزودن محله به مأموریت منطقه‌ای"
                };
                await traceRepository.AddAsync(mergeTrace, cancellationToken);

                createdParentMissions.Add(overlappingMission);
                continue;
            }

            var parentMission = new Mission
            {
                Id = Guid.NewGuid(),
                ParentMissionId = null,
                UnionId = unionId,
                BaseProfileId = resolvedBaseProfileId,
                NeighborhoodConstantId = primaryNeighborhoodId,
                MunicipalDistrictConstantId = districtId,
                PriorityConstantId = priorityId,
                desc = cleanDesc,
                MissionDate = missionDateTime,
                MissionEndDate = missionEndDateTime,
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
                title = cleanTitle
            };

            await _repository.AddAsync(parentMission, cancellationToken);
            createdParentMissions.Add(parentMission);

            foreach (var nid in neighborhoodIds)
            {
                var allowedNeigh = new MissionAllowedNeighborhood
                {
                    Id = Guid.NewGuid(),
                    MissionId = parentMission.Id,
                    NeighborhoodConstantId = nid,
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
                    title = "محدوده مجاز ماموریت"
                };
                await allowedNeighborhoodRepository.AddAsync(allowedNeigh, cancellationToken);
            }

            var parentTrace = new Trace
            {
                Id = Guid.NewGuid(),
                MissionId = parentMission.Id,
                MissionStatus = "regional_assigned",
                desc = cleanDesc ?? $"تخصیص ماموریت منطقه‌ای برای محله {neighborhood?.title ?? ""}",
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
                title = "ارجاع بازرسی منطقه‌ای"
            };

            await traceRepository.AddAsync(parentTrace, cancellationToken);
        }

        // Regional patrol assignments remain parent-level neighborhood assignments and must never
        // overwrite existing inspected shops' MissionId or CurrentStatus.

        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        foreach (var parent in createdParentMissions)
        {
            await missionSearchService.IndexMissionByIdAsync(parent.Id, cancellationToken);
        }

        var primaryParentMission = createdParentMissions[0];
        var loadQuery = _repository.SingleResultQuery()
            .AndFilter(m => m.Id == primaryParentMission.Id)
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.AllowedNeighborhoods))
            .Include(q => q.Include(m => m.Traces));
        var loaded = await _repository.SingleOrDefaultAsync(loadQuery, cancellationToken) ?? primaryParentMission;

        var enriched = await lookupService.EnrichMissionsAsync([loaded], cancellationToken);
        return enriched[0];
    }

    private static bool IsActiveRegionalMission(Mission mission)
    {
        var latestStatus = (mission.Traces ?? [])
            .Where(t => !t.hidden)
            .OrderByDescending(t => t.CreateAt)
            .Select(t => t.MissionStatus)
            .FirstOrDefault()?.Trim().ToLowerInvariant();

        if (latestStatus is "completed" or "done" or "cancelled" or "voided" or "sealed" or "dismissed" or "unsealed")
        {
            return false;
        }

        return latestStatus == "regional_assigned" || (mission.AllowedNeighborhoods?.Any(an => !an.hidden) ?? false);
    }

    private static (DateTime StartUtc, DateTime EndUtc) ExtractMissionDateRange(Mission mission, DateTime fallbackNow)
    {
        var baseStart = mission.MissionDate ?? mission.CreateAt;
        if (baseStart == default) baseStart = fallbackNow;

        if (!string.IsNullOrWhiteSpace(mission.desc))
        {
            var match = Regex.Match(
                mission.desc,
                @"(?:بازه|تا)\s*[:\s]*(\d{4}[/-]\d{1,2}[/-]\d{1,2})\s*تا\s*(\d{4}[/-]\d{1,2}[/-]\d{1,2})");
            if (match.Success)
            {
                var startStr = match.Groups[1].Value.Replace('-', '/');
                var endStr = match.Groups[2].Value.Replace('-', '/');
                var parsedStart = JalaliDateHelper.ParsePersianDateToUtcStart(startStr);
                var parsedEnd = JalaliDateHelper.ParsePersianDateToUtcEnd(endStr);
                if (parsedStart.HasValue && parsedEnd.HasValue)
                {
                    return (parsedStart.Value, parsedEnd.Value);
                }
            }
        }

        return (baseStart, baseStart);
    }

    private static bool RangesOverlap(DateTime startA, DateTime endA, DateTime startB, DateTime endB) =>
        startA.Date <= endB.Date && endA.Date >= startB.Date;

    private static string ReplaceOrPrependRangeTag(string desc, string newRangeTag)
    {
        var pattern = @"\[?بازه\s*:\s*\d{4}[/-]\d{1,2}[/-]\d{1,2}\s*تا\s*\d{4}[/-]\d{1,2}[/-]\d{1,2}\]?";
        if (Regex.IsMatch(desc, pattern))
        {
            return Regex.Replace(desc, pattern, newRangeTag).Trim();
        }
        return $"{newRangeTag} {desc}".Trim();
    }
}
