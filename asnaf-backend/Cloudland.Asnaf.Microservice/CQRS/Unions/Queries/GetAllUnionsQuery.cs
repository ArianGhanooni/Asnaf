using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Unions.Queries;

public sealed record GetAllUnionsQuery(string? Search = null, Guid? CategoryId = null) : IRequest<List<UnionDTO>>;

