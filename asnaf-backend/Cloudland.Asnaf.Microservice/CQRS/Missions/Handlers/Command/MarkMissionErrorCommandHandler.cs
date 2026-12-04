using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Handlers.Command;

public sealed class MarkMissionErrorCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> missionRepository,
    IRepository<Shop> shopRepository,
    IHttpContextAccessor httpContextAccessor,
    IUnionAccessGuard accessGuard,
    IMissionSearchService missionSearchService,
    ILogger<MarkMissionErrorCommandHandler> logger)
    : IRequestHandler<MarkMissionErrorCommand, bool>
{
    public async Task<bool> Handle(MarkMissionErrorCommand request, CancellationToken cancellationToken)
    {
        var query = missionRepository.SingleResultQuery()
            .AndFilter(m => !m.hidden && m.Id == request.MissionId)
            .Include(q => q.Include(m => m.Shops));
        var mission = await missionRepository.SingleOrDefaultAsync(query, cancellationToken);

        if (mission == null)
        {
            throw new KeyNotFoundException("ماموریت مورد نظر جهت ابطال یافت نشد یا پیش‌تر حذف/پنهان شده است.");
        }

        var user = httpContextAccessor.HttpContext?.User;
        var hasAdminPrivilege = accessGuard.HasChamberOrAdminPrivilege();
        if (user != null && !hasAdminPrivilege && user.HasRole("union"))
        {
            await accessGuard.EnsureCanManageUnionUsersAsync(mission.UnionId, cancellationToken);
        }

        var currentUserId = user?.GetUserId() ?? Guid.Empty;
        var userName = user?.Identity?.Name ?? "کاربر سامانه";
        var now = DateTime.UtcNow;

        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? "ثبت اشتباه / خطای کاربری"
            : request.Reason.CleanPersianText().NormalizeDigits();

        var voidNote = $"[خطای انسانی / ابطال: {reason} | توسط کاربر: {userName} (شناسه: {currentUserId})]";

        mission.hidden = true;
        mission.LastModifiedAt = now;
        mission.LastModifiedUser = currentUserId;
        mission.Version = Guid.NewGuid();
        mission.desc = string.IsNullOrWhiteSpace(mission.desc) ? voidNote : $"{mission.desc} | {voidNote}";

        foreach (var shop in mission.Shops)
        {
            shop.hidden = true;
            shop.LastModifiedAt = now;
            shop.LastModifiedUser = currentUserId;
            shop.Version = Guid.NewGuid();
            shop.desc = string.IsNullOrWhiteSpace(shop.desc) ? voidNote : $"{shop.desc} | {voidNote}";
            shopRepository.Update(shop);
        }

        missionRepository.Update(mission);
        await unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        await missionSearchService.DeleteMissionAsync(mission.Id, cancellationToken);

        logger.LogWarning("Mission {MissionId} was marked as VOID / Human Error by {User}. Reason: {Reason}",
            mission.Id, userName, reason);

        return true;
    }
}
