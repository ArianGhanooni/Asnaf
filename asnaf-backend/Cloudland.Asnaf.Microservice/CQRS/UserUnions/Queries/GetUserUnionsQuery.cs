using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.UserUnions.Queries;

public sealed record GetUserUnionsQuery(Guid? UnionId = null) : IRequest<List<UserUnionDTO>>;

