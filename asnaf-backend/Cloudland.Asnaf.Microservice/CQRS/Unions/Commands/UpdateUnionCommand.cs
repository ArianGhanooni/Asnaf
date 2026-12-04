using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Behaviours;

namespace Cloudland.Asnaf.Microservice.CQRS.Unions.Commands;

public sealed record UpdateUnionCommand(UpdateUnionDTO Union) : ICommand<UnionDTO>;

