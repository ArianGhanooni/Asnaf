using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Shops.Queries;

public sealed record GetShopByIdQuery(Guid Id) : IRequest<ShopDTO?>;
