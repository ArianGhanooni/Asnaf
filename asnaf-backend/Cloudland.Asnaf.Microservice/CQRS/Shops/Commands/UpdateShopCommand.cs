using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Behaviours;

namespace Cloudland.Asnaf.Microservice.CQRS.Shops.Commands;

public sealed record UpdateShopCommand(Guid Id, UpdateShopDTO Payload) : ICommand<ShopDTO>;
