using Cloudland.Asnaf.Microservice.CQRS.Behaviours;

namespace Cloudland.Asnaf.Microservice.CQRS.Unions.Commands;

public sealed record DeleteUnionCommand(Guid Id) : ICommand<bool>;

