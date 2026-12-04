using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Queries;

public sealed record GetPagedMissionsQuery(
    int Page = 1,
    int PageSize = 20,
    string? FromDatePersian = null,
    string? ToDatePersian = null,
    string? Status = null,
    Guid? NeighborhoodId = null,
    Guid? UnionId = null,
    Guid? InspectorId = null,
    string? UnionName = null,
    string? InspectorName = null,
    string? RegionName = null,
    string? Search = null,
    bool? OnlyMine = null,
    int? MinRiskScore = null,
    string? RiskLevel = null,
    string? SortBy = null,
    string? MissionKind = null) : IRequest<PagedMissionsDTO>;
