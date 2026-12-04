using Cloudland.Asnaf.Microservice.CQRS.Behaviours;

namespace Cloudland.Asnaf.Microservice.CQRS.UserUnions.Commands;

public sealed record DeleteUserUnionCommand(Guid Id) : ICommand<bool>;

