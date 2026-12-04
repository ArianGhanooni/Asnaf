using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Shops.Commands;

public sealed record DeleteShopCommand(Guid Id) : IRequest<bool>;
