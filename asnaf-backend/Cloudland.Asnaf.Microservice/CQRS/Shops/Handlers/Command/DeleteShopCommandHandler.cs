using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.Microservice.CQRS.Shops.Commands;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Shops.Handlers.Command;

public sealed class DeleteShopCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Shop> shopRepository,
    IHttpContextAccessor httpContextAccessor,
    IMissionSearchService missionSearchService,
    ILogger<DeleteShopCommandHandler> logger)
    : IRequestHandler<DeleteShopCommand, bool>
{
    public async Task<bool> Handle(DeleteShopCommand request, CancellationToken cancellationToken)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user == null || !user.HasRole("admin"))
        {
            throw new UnauthorizedAccessException("حذف واحد صنفی فقط برای نقش مدیر سیستم (admin) مجاز است.");
        }

        var query = shopRepository.SingleResultQuery()
            .AndFilter(s => !s.hidden && s.Id == request.Id);
        var shop = await shopRepository.SingleOrDefaultAsync(query, cancellationToken);
        if (shop == null)
        {
            throw new KeyNotFoundException("واحد صنفی مورد نظر یافت نشد.");
        }

        var currentUserId = user.GetUserId() ?? Guid.Empty;
        var missionId = shop.MissionId;

        shop.hidden = true;
        shop.LastModifiedAt = DateTime.UtcNow;
        shop.LastModifiedUser = currentUserId;
        shopRepository.Update(shop);

        await unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

        if (missionId.HasValue && missionId.Value != Guid.Empty)
        {
            await missionSearchService.IndexMissionByIdAsync(missionId.Value, cancellationToken);
        }

        logger.LogWarning("Shop {ShopId} ({ShopName}) was soft-deleted by admin {User}.",
            shop.Id, shop.BusinessUnitName, user.Identity?.Name ?? "admin");

        return true;
    }
}
