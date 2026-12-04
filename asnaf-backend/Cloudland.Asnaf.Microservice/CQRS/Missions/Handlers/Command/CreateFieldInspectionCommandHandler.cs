using System.Text.Json;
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

public sealed class CreateFieldInspectionCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Union> unionRepository,
    IRepository<Shop> shopRepository,
    IRepository<UserInspector> inspectorRepository,
    IRepository<BaseProfile> profileRepository,
    IRepository<MissionAllowedNeighborhood> allowedNeighborhoodRepository,
    IRepository<Trace> traceRepository,
    IRepository<Cloudland.APM.Models.Constant> constantRepository,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService,
    IMelipayamakSmsService smsService,
    IFuzzyRiskEngineService fuzzyRiskEngine,
    IMissionSearchService missionSearchService,
    ILogger<CreateFieldInspectionCommandHandler> logger)
    : AsnafBaseHandler<Mission, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<CreateFieldInspectionCommand, MissionDTO>
{
    public async Task<MissionDTO> Handle(CreateFieldInspectionCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Payload;

        var user = _httpContextAccessor.HttpContext?.User;
        if (user != null && !accessGuard.HasChamberOrAdminPrivilege() && user.HasRole("union"))
        {
            await accessGuard.EnsureCanManageUnionUsersAsync(dto.UnionId, cancellationToken);
        }

        var unionQuery = unionRepository.SingleResultQuery().AndFilter(u => !u.hidden && u.Id == dto.UnionId);
        var union = await unionRepository.SingleOrDefaultAsync(unionQuery, cancellationToken);
        if (union == null)
        {
            throw new InvalidOperationException("اتحادیه انتخاب‌شده در سامانه یافت نشد.");
        }

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.UtcNow;
        var resolvedInspectorProfileId = await ResolveInspectorBaseProfileIdAsync(dto.InspectorBaseProfileId, currentUserId, cancellationToken);

        var resolvedDistrictId = await lookupService.ResolveRegionIdAsync(dto.MunicipalDistrictConstantId, cancellationToken);
        var resolvedPriorityId = await lookupService.ResolvePriorityIdAsync(dto.PriorityConstantId, cancellationToken);
        var resolvedNeighborhoodId = dto.NeighborhoodConstantId;
        var newInspectionStatusConstantId = await lookupService.ResolveMissionStatusConstantIdAsync("new_inspection", cancellationToken);

        Guid missionId = dto.MissionId.GetValueOrDefault();
        Mission? mission = null;
        if (missionId != Guid.Empty)
        {
            var missionQuery = _repository.SingleResultQuery().AndFilter(m => !m.hidden && m.Id == missionId);
            mission = await _repository.SingleOrDefaultAsync(missionQuery, cancellationToken);
            if (mission != null && user != null && !accessGuard.HasChamberOrAdminPrivilege() && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector")))
            {
                var currentProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
                if (!currentProfileId.HasValue || currentProfileId.Value != mission.BaseProfileId)
                {
                    throw new UnauthorizedAccessException("بازرس فقط مجاز به ثبت سرکشی روی ماموریت‌های اختصاص‌یافته به خود است.");
                }
            }
        }

        var cleanTitle = string.IsNullOrWhiteSpace(dto.Title)
            ? $"بازرسی میدانی - {dto.BusinessUnitName}".Trim()
            : dto.Title.CleanPersianText().NormalizeDigits();
        var cleanDesc = string.IsNullOrWhiteSpace(dto.Desc) ? null : dto.Desc.CleanPersianText().NormalizeDigits();

        if (mission == null)
        {
            mission = new Mission
            {
                Id = Guid.NewGuid(),
                ParentMissionId = null,
                UnionId = dto.UnionId,
                BaseProfileId = resolvedInspectorProfileId,
                NeighborhoodConstantId = resolvedNeighborhoodId ?? Guid.Empty,
                MunicipalDistrictConstantId = resolvedDistrictId,
                PriorityConstantId = resolvedPriorityId,
                desc = cleanDesc,
                MissionDate = now,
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
            await _repository.AddAsync(mission, cancellationToken);

            if (resolvedNeighborhoodId.HasValue && resolvedNeighborhoodId.Value != Guid.Empty)
            {
                var allowedNeigh = new MissionAllowedNeighborhood
                {
                    Id = Guid.NewGuid(),
                    MissionId = mission.Id,
                    NeighborhoodConstantId = resolvedNeighborhoodId.Value,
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
                    title = "محدوده مجاز بازرسی میدانی"
                };
                await allowedNeighborhoodRepository.AddAsync(allowedNeigh, cancellationToken);
            }
        }

        Shop shop;
        if (dto.ShopId.HasValue && dto.ShopId.Value != Guid.Empty)
        {
            var shopQuery = shopRepository.SingleResultQuery().AndFilter(s => !s.hidden && s.Id == dto.ShopId.Value);
            var existingShop = await shopRepository.SingleOrDefaultAsync(shopQuery, cancellationToken);

            if (existingShop == null)
            {
                throw new KeyNotFoundException("واحد صنفی انتخاب‌شده در سامانه یافت نشد.");
            }

            if (!string.IsNullOrWhiteSpace(dto.BusinessUnitName))
                existingShop.BusinessUnitName = dto.BusinessUnitName.CleanPersianText().NormalizeDigits();
            if (!string.IsNullOrWhiteSpace(dto.OperatorFirstName))
                existingShop.OperatorFirstName = dto.OperatorFirstName.CleanPersianText().NormalizeDigits();
            if (!string.IsNullOrWhiteSpace(dto.OperatorLastName))
                existingShop.OperatorLastName = dto.OperatorLastName.CleanPersianText().NormalizeDigits();
            if (!string.IsNullOrWhiteSpace(dto.OperatorNationalCode))
                existingShop.OperatorNationalCode = dto.OperatorNationalCode.NormalizeDigits();
            if (dto.OperatorBirthDate.HasValue)
                existingShop.OperatorBirthDate = dto.OperatorBirthDate;
            if (!string.IsNullOrWhiteSpace(dto.OperatorPhoneNumber))
                existingShop.OperatorPhoneNumber = dto.OperatorPhoneNumber.NormalizeIranianPhone();
            if (!string.IsNullOrWhiteSpace(dto.BusinessUnitAddress))
                existingShop.BusinessUnitAddress = dto.BusinessUnitAddress.CleanPersianText().NormalizeDigits();

            if (dto.Latitude.HasValue) existingShop.Latitude = dto.Latitude.Value;
            if (dto.Longitude.HasValue) existingShop.Longitude = dto.Longitude.Value;

            if (resolvedNeighborhoodId.HasValue) existingShop.NeighborhoodConstantId = resolvedNeighborhoodId;
            if (resolvedDistrictId != Guid.Empty) existingShop.MunicipalDistrictConstantId = resolvedDistrictId;
            if (dto.InspectionReasonConstantId.HasValue) existingShop.InspectionReasonConstantId = dto.InspectionReasonConstantId;

            existingShop.MissionId = mission.Id;
            existingShop.CurrentStatus = "new_inspection";
            existingShop.LastModifiedAt = now;
            existingShop.LastModifiedUser = currentUserId;

            shopRepository.Update(existingShop);
            shop = existingShop;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(dto.BusinessUnitName))
            {
                throw new InvalidOperationException("نام واحد صنفی الزامی است.");
            }

            shop = new Shop
            {
                Id = Guid.NewGuid(),
                MissionId = mission.Id,
                UnionId = dto.UnionId,
                BusinessUnitName = dto.BusinessUnitName.CleanPersianText().NormalizeDigits(),
                OperatorFirstName = (dto.OperatorFirstName ?? "").CleanPersianText().NormalizeDigits(),
                OperatorLastName = (dto.OperatorLastName ?? "").CleanPersianText().NormalizeDigits(),
                OperatorNationalCode = string.IsNullOrWhiteSpace(dto.OperatorNationalCode) ? null : dto.OperatorNationalCode.NormalizeDigits(),
                OperatorBirthDate = dto.OperatorBirthDate,
                OperatorPhoneNumber = string.IsNullOrWhiteSpace(dto.OperatorPhoneNumber) ? null : dto.OperatorPhoneNumber.NormalizeIranianPhone(),
                BusinessUnitAddress = string.IsNullOrWhiteSpace(dto.BusinessUnitAddress) ? null : dto.BusinessUnitAddress.CleanPersianText().NormalizeDigits(),
                Latitude = dto.Latitude ?? 0,
                Longitude = dto.Longitude ?? 0,
                NeighborhoodConstantId = resolvedNeighborhoodId,
                MunicipalDistrictConstantId = resolvedDistrictId,
                InspectionReasonConstantId = dto.InspectionReasonConstantId,
                CurrentStatus = "new_inspection",
                title = dto.BusinessUnitName.CleanPersianText().NormalizeDigits(),
                CreateAt = now,
                LastModifiedAt = now,
                UserCreated = currentUserId,
                LastModifiedUser = currentUserId,
                CustomerId = Guid.NewGuid(),
                AllowDelete = true,
                AllowUpdate = true,
                Disabled = false,
                hidden = false,
                Version = Guid.NewGuid()
            };

            await shopRepository.AddAsync(shop, cancellationToken);
        }

        var isNewShop = !dto.ShopId.HasValue || dto.ShopId == Guid.Empty;
        var riskSettings = await fuzzyRiskEngine.GetSettingsAsync(cancellationToken);

        Cloudland.APM.Models.Constant? reasonConst = null;
        string? reasonShortTitle = null;
        var defaultNoLicense = false;
        var defaultNonCoop = false;
        var defaultNoSign = false;

        var effectiveReasonId = shop.InspectionReasonConstantId ?? dto.InspectionReasonConstantId;
        if (effectiveReasonId is { } rId && rId != Guid.Empty)
        {
            var reasonQuery = constantRepository.SingleResultQuery()
                .AndFilter(c => c.Id == rId && !c.hidden);
            reasonConst = await constantRepository.SingleOrDefaultAsync(reasonQuery, cancellationToken);
            (reasonShortTitle, defaultNoLicense, defaultNonCoop, defaultNoSign) = ParseInspectionReasonDefaults(reasonConst);
        }

        if (dto.HasLicense.HasValue)
            shop.HasLicense = dto.HasLicense.Value;
        else if (isNewShop && defaultNoLicense)
            shop.HasLicense = false;

        if (dto.SimbaTrackingCode != null)
            shop.SimbaTrackingCode = string.IsNullOrWhiteSpace(dto.SimbaTrackingCode)
                ? null
                : dto.SimbaTrackingCode.NormalizeDigits().Trim();

        if (dto.HasNonCooperation.HasValue)
            shop.HasNonCooperation = dto.HasNonCooperation.Value;
        else if (defaultNonCoop)
            shop.HasNonCooperation = true;

        if (dto.HasNoSignboard.HasValue)
            shop.HasNoSignboard = dto.HasNoSignboard.Value;
        else if (defaultNoSign)
            shop.HasNoSignboard = true;

        if (dto.IsWarningExpired.HasValue)
            shop.IsWarningExpired = dto.IsWarningExpired.Value;

        var riskEval = fuzzyRiskEngine.ApplyEvaluationToShop(shop, riskSettings, null, now);

        var initialStatus = "new_inspection";
        var initialStatusConstantId = newInspectionStatusConstantId;
        if (riskEval.Score > riskSettings.ThresholdHighMax &&
            (shop.HasNonCooperation || riskEval.EffectiveWarningExpiryDegree >= riskSettings.Rule2ImmediateThreshold))
        {
            initialStatus = "readySeal";
            var readySealStatusId = await lookupService.ResolveMissionStatusConstantIdAsync(initialStatus, cancellationToken);
            if (readySealStatusId != Guid.Empty)
            {
                initialStatusConstantId = readySealStatusId;
            }
            shop.CurrentStatus = initialStatus;
            riskEval = fuzzyRiskEngine.ApplyEvaluationToShop(shop, riskSettings, null, now);
        }

        if (!dto.PriorityConstantId.HasValue || dto.PriorityConstantId == Guid.Empty)
        {
            string? targetPriorityCode = riskEval.Score > riskSettings.ThresholdHighMax
                ? "PRIORITY_URGENT"
                : (riskEval.Score > riskSettings.ThresholdMediumMax ? "PRIORITY_HIGH" : null);

            if (!string.IsNullOrWhiteSpace(targetPriorityCode))
            {
                var escalatedPriorityId = await lookupService.ResolvePriorityByCodeAsync(targetPriorityCode, cancellationToken);
                if (escalatedPriorityId != Guid.Empty)
                {
                    mission.PriorityConstantId = escalatedPriorityId;
                }
            }
        }

        var trace = new Trace
        {
            Id = Guid.NewGuid(),
            MissionId = mission.Id,
            MissionStatus = initialStatus,
            MissionStatusConstantId = initialStatusConstantId != Guid.Empty ? initialStatusConstantId : null,
            desc = cleanDesc ?? "ثبت سرکشی جدید",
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
            title = "سرکشی جدید"
        };

        await traceRepository.AddAsync(trace, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        await missionSearchService.IndexMissionByIdAsync(mission.Id, cancellationToken);

        bool smsSent = false;
        string? smsStatusMessage = null;

        // ارسال آنی پیامک به متصدی واحد صنفی پس از ثبت سرکشی جدید
        if (!string.IsNullOrWhiteSpace(shop.OperatorPhoneNumber))
        {
            try
            {
                var inspectionReason = reasonShortTitle;
                if (string.IsNullOrWhiteSpace(inspectionReason))
                {
                    inspectionReason = reasonConst?.title;
                }
                if (string.IsNullOrWhiteSpace(inspectionReason) && !string.IsNullOrWhiteSpace(cleanDesc))
                {
                    inspectionReason = cleanDesc.Split('|')[0].Trim();
                }

                var operatorFullName = $"{shop.OperatorFirstName} {shop.OperatorLastName}".Trim();
                var inspectionDatePersian = JalaliDateHelper.ToJalaliDateString(now);

                var smsResult = await smsService.SendFieldInspectionNotificationAsync(
                    shop.OperatorPhoneNumber,
                    operatorFullName,
                    shop.BusinessUnitName,
                    inspectionReason ?? string.Empty,
                    inspectionDatePersian,
                    cancellationToken);

                smsSent = smsResult.Success;
                smsStatusMessage = smsResult.Message;

                if (smsResult.Success)
                {
                    logger.LogInformation("Field inspection SMS sent to {Mobile} for Shop {ShopId} (RecID={Value})",
                        shop.OperatorPhoneNumber, shop.Id, smsResult.Value);
                }
                else
                {
                    logger.LogWarning("Field inspection SMS failed for {Mobile} (Shop {ShopId}): {Message}",
                        shop.OperatorPhoneNumber, shop.Id, smsResult.Message);
                }
            }
            catch (Exception ex)
            {
                smsSent = false;
                smsStatusMessage = "خطای غیرمنتظره در ارسال پیامک.";
                logger.LogError(ex, "Unexpected error sending field inspection SMS to {Mobile} for Shop {ShopId}",
                    shop.OperatorPhoneNumber, shop.Id);
            }
        }
        else
        {
            smsSent = false;
            smsStatusMessage = "شماره همراه متصدی ثبت نشده است — پیامک ارسال نشد.";
        }

        mission.Shops = [shop];
        mission.Traces = [trace];

        var enriched = await lookupService.EnrichMissionsAsync([mission], cancellationToken);
        enriched[0].SmsSent = smsSent;
        enriched[0].SmsStatusMessage = smsStatusMessage;
        return enriched[0];
    }

    private static (string? ShortTitle, bool DefaultNoLicense, bool DefaultNonCoop, bool DefaultNoSign) ParseInspectionReasonDefaults(
        Cloudland.APM.Models.Constant? reasonConst)
    {
        if (reasonConst == null || string.IsNullOrWhiteSpace(reasonConst.JsonData))
            return (null, false, false, false);

        try
        {
            using var doc = JsonDocument.Parse(reasonConst.JsonData);
            var root = doc.RootElement;
            string? shortTitle = null;
            if (root.TryGetProperty("shortTitle", out var stProp) && stProp.ValueKind == JsonValueKind.String)
                shortTitle = stProp.GetString()?.Trim();

            var noLic = root.TryGetProperty("defaultNoLicense", out var nlProp) && nlProp.ValueKind == JsonValueKind.True;
            var nonCoop = root.TryGetProperty("defaultNonCooperation", out var ncProp) && ncProp.ValueKind == JsonValueKind.True;
            var noSign = root.TryGetProperty("defaultNoSign", out var nsProp) && nsProp.ValueKind == JsonValueKind.True;
            return (shortTitle, noLic, nonCoop, noSign);
        }
        catch (JsonException)
        {
            return (null, false, false, false);
        }
    }

    private async Task<Guid> ResolveInspectorBaseProfileIdAsync(Guid? providedId, Guid callerUserId, CancellationToken ct)
    {
        if (providedId.HasValue && providedId.Value != Guid.Empty)
        {
            var resolved = await lookupService.ResolveBaseProfileIdAsync(providedId.Value, ct);
            if (resolved.HasValue) return resolved.Value;
        }

        var callerProfileQuery = profileRepository.SingleResultQuery().AndFilter(p => !p.hidden && (p.FusionUserId == callerUserId || p.Id == callerUserId));
        var callerProfile = await profileRepository.SingleOrDefaultAsync(callerProfileQuery, ct);
        if (callerProfile != null) return callerProfile.Id;

        var fallbackQuery = inspectorRepository.MultipleResultQuery().AndFilter(i => !i.hidden && !i.Disabled);
        var fallbackIns = (await inspectorRepository.SearchAsync(fallbackQuery, ct)).FirstOrDefault();
        if (fallbackIns != null) return fallbackIns.BaseProfileId;

        throw new KeyNotFoundException("پروفایل بازرس مورد نظر یافت نشد.");
    }
}
