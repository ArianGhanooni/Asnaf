using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Behaviours;

namespace Cloudland.Asnaf.Microservice.CQRS.UserUnions.Commands;

public sealed record ToggleUserUnionStatusCommand(Guid Id) : ICommand<UserUnionStatusResultDTO>;
