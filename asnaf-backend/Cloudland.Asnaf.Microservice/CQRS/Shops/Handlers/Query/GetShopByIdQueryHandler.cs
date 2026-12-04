using AutoMapper;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Shops.Queries;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Shops.Handlers.Query;

public sealed class GetShopByIdQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<Shop> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService)
    : AsnafBaseHandler<Shop, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetShopByIdQuery, ShopDTO?>
{
    public async Task<ShopDTO?> Handle(GetShopByIdQuery request, CancellationToken cancellationToken)
    {
        var query = _repository.SingleResultQuery()
            .AndFilter(s => !s.hidden && s.Id == request.Id)
            .Include(q => q.Include(s => s.Union))
            .Include(q => q.Include(s => s.Mission).ThenInclude(m => m!.BaseProfile));
        var shop = await _repository.SingleOrDefaultAsync(query, cancellationToken);

        if (shop == null) return null;

        var user = _httpContextAccessor.HttpContext?.User;
        var hasAdminPrivilege = accessGuard.HasChamberOrAdminPrivilege();
        if (user != null && !hasAdminPrivilege && user.HasRole("union"))
        {
            var scopedUnionId = await accessGuard.ResolveScopedUnionIdAsync(cancellationToken);
            if (!scopedUnionId.HasValue || scopedUnionId.Value != shop.UnionId)
            {
                throw new UnauthorizedAccessException("شما مجوز مشاهده واحد صنفی اتحادیه دیگر را ندارید.");
            }
        }
        else if (user != null && !hasAdminPrivilege && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector")))
        {
            var currentProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!currentProfileId.HasValue || shop.Mission == null || shop.Mission.BaseProfileId != currentProfileId.Value)
            {
                throw new UnauthorizedAccessException("شما مجوز مشاهده واحد صنفی بازرس دیگر را ندارید.");
            }
        }

        var list = await lookupService.EnrichShopsAsync([shop], cancellationToken);
        return list.FirstOrDefault();
    }
}
