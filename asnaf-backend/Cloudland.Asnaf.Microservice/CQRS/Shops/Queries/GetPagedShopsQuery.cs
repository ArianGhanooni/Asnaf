using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Shops.Queries;

public sealed record GetPagedShopsQuery(
    int Page = 1,
    int PageSize = 20,
    Guid? UnionId = null,
    string? UnionName = null,
    Guid? NeighborhoodId = null,
    string? RegionName = null,
    string? InspectorName = null,
    string? Status = null,
    string? Search = null,
    int? MinRiskScore = null,
    string? RiskLevel = null,
    string? SortBy = null,
    bool? OnlyExpiredWarnings = null,
    bool? OnlyAssignedToCurrentInspector = null) : IRequest<PagedShopsDTO>;
