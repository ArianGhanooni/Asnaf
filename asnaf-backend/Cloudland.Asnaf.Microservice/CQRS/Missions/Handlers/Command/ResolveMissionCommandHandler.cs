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

public sealed class ResolveMissionCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Trace> traceRepository,
    IRepository<Shop> shopRepository,
    IRepository<Transaction> transactionRepository,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService,
    IFuzzyRiskEngineService fuzzyRiskEngine,
    IMissionSearchService missionSearchService)
    : AsnafBaseHandler<Mission, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<ResolveMissionCommand, MissionDTO>
{
    public async Task<MissionDTO> Handle(ResolveMissionCommand request, CancellationToken cancellationToken)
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
            if (!user.HasRole("roomInspector"))
            {
                throw new UnauthorizedAccessException("بازرس افتخاری مجاز به ثبت منع پیگیری یا فک پلمپ نیست.");
            }
            var currentProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!currentProfileId.HasValue || currentProfileId.Value != mission.BaseProfileId)
            {
                throw new UnauthorizedAccessException("بازرس فقط مجاز به ثبت فرآیند روی ماموریت‌های اختصاص‌یافته به خود است.");
            }
        }

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.UtcNow;

        var dto = request.Payload;
        var isDismissal = dto.ResolutionType == "dismissal";
        if (isDismissal && mission.Shops.Any(s => !s.hidden && string.Equals(s.CurrentStatus, "sealed", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("واحد صنفی پلمپ‌شده مجاز به دریافت منع پیگیری نیست و تنها می‌تواند فک پلمپ دریافت کند.");
        }
        var status = isDismissal ? "dismissed" : "unsealed";
        var resolutionLabel = isDismissal ? "منع پیگیری" : "فک پلمپ";

        var cleanPaymentCode = dto.PaymentCode.Trim().NormalizeDigits();
        var cleanLetterNo = string.IsNullOrWhiteSpace(dto.ResolutionLetterNo)
            ? null
            : dto.ResolutionLetterNo.Trim().NormalizeDigits();
        var cleanGraceDate = string.IsNullOrWhiteSpace(dto.GraceEndDate)
            ? null
            : dto.GraceEndDate.Trim().NormalizeDigits();
        var cleanNotes = string.IsNullOrWhiteSpace(dto.Notes)
            ? null
            : dto.Notes.CleanPersianText().NormalizeDigits();

        var descBuilder = new System.Text.StringBuilder();
        descBuilder.Append($"ثبت {resolutionLabel} | شناسه فیش واریزی: {cleanPaymentCode}");
        if (!string.IsNullOrWhiteSpace(cleanLetterNo))
        {
            descBuilder.Append($" | شماره نامه: {cleanLetterNo}");
        }
        if (!string.IsNullOrWhiteSpace(cleanGraceDate))
        {
            descBuilder.Append($" | مهلت مقرر تا: {cleanGraceDate}");
        }
        if (!string.IsNullOrWhiteSpace(cleanNotes))
        {
            descBuilder.Append($" | توضیحات: {cleanNotes}");
        }

        var trace = new Trace
        {
            Id = Guid.NewGuid(),
            MissionId = mission.Id,
            MissionStatus = status,
            desc = descBuilder.ToString(),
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
            title = $"ثبت نهایی {resolutionLabel}"
        };

        await traceRepository.AddAsync(trace, cancellationToken);

        if (!string.IsNullOrWhiteSpace(cleanPaymentCode))
        {
            var transaction = new Transaction
            {
                Id = Guid.NewGuid(),
                MissionId = mission.Id,
                PaymentCode = cleanPaymentCode,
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
                title = $"فیش {resolutionLabel}",
                desc = descBuilder.ToString()
            };
            await transactionRepository.AddAsync(transaction, cancellationToken);
        }

        var parsedGraceEndUtc = Cloudland.APM.Utils.Calendar.JalaliDateHelper.ParsePersianDateToUtcEnd(cleanGraceDate);
        if (isDismissal && !parsedGraceEndUtc.HasValue)
        {
            parsedGraceEndUtc = now.AddMonths(2);
        }

        var riskSettings = await fuzzyRiskEngine.GetSettingsAsync(cancellationToken);
        foreach (var s in mission.Shops)
        {
            if (string.Equals(status, "licensed", StringComparison.OrdinalIgnoreCase))
                s.HasLicense = true;

            if (isDismissal)
                s.GraceEndDate = parsedGraceEndUtc;

            s.CurrentStatus = status;
            s.LastModifiedAt = now;
            s.LastModifiedUser = currentUserId;
            fuzzyRiskEngine.ApplyEvaluationToShop(s, riskSettings, mission.Traces, now);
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
