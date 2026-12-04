using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Unions.Queries;

public sealed record GetUnionByIdQuery(Guid Id) : IRequest<UnionDTO?>;

