using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Handlers.Command;

public sealed class DeleteMissionCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Mission> missionRepository,
    IRepository<Shop> shopRepository,
    IRepository<Trace> traceRepository,
    IRepository<MissionAllowedNeighborhood> allowedNeighborhoodRepository,
    IRepository<Transaction> transactionRepository,
    IHttpContextAccessor httpContextAccessor,
    IMissionSearchService missionSearchService,
    ILogger<DeleteMissionCommandHandler> logger)
    : IRequestHandler<DeleteMissionCommand, bool>
{
    public async Task<bool> Handle(DeleteMissionCommand request, CancellationToken cancellationToken)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user == null || !user.HasRole("admin"))
        {
            throw new UnauthorizedAccessException("حذف رکورد ماموریت فقط برای نقش مدیر سیستم (admin) مجاز است.");
        }

        var query = missionRepository.SingleResultQuery()
            .AndFilter(m => m.Id == request.MissionId)
            .Include(q => q.Include(m => m.Shops))
            .Include(q => q.Include(m => m.ChildMissions))
            .Include(q => q.Include(m => m.AllowedNeighborhoods))
            .Include(q => q.Include(m => m.Traces))
            .Include(q => q.Include(m => m.Transactions));

        var mission = await missionRepository.SingleOrDefaultAsync(query, cancellationToken);
        if (mission == null)
        {
            throw new KeyNotFoundException("ماموریت مورد نظر یافت نشد.");
        }

        foreach (var shop in mission.Shops.ToList())
        {
            shop.MissionId = null;
            shopRepository.Update(shop);
        }

        foreach (var child in mission.ChildMissions.ToList())
        {
            child.ParentMissionId = null;
            missionRepository.Update(child);
        }

        if (mission.AllowedNeighborhoods.Count > 0)
        {
            allowedNeighborhoodRepository.RemoveRange(mission.AllowedNeighborhoods.ToList());
        }

        if (mission.Traces.Count > 0)
        {
            traceRepository.RemoveRange(mission.Traces.ToList());
        }

        if (mission.Transactions.Count > 0)
        {
            transactionRepository.RemoveRange(mission.Transactions.ToList());
        }

        missionRepository.Remove(mission);
        await unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        await missionSearchService.DeleteMissionAsync(request.MissionId, cancellationToken);

        logger.LogWarning("Mission {MissionId} was permanently DELETED by admin {User}.",
            request.MissionId, user.Identity?.Name ?? "admin");

        return true;
    }
}
