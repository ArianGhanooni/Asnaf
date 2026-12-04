using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.UserUnions.Queries;

public sealed record GetUserUnionByIdQuery(Guid Id) : IRequest<UserUnionDTO?>;

