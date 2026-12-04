using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Shops.Queries;

public sealed record GetShopsQuery(
    Guid? UnionId = null,
    Guid? NeighborhoodId = null,
    string? Status = null,
    string? Search = null,
    int? MinRiskScore = null,
    string? RiskLevel = null,
    string? SortBy = null) : IRequest<List<ShopDTO>>;
