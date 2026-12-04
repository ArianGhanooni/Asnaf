using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Queries;

public sealed record GetMissionsQuery(
    string? FromDatePersian = null,
    string? ToDatePersian = null,
    string? Status = null,
    Guid? NeighborhoodId = null,
    Guid? UnionId = null,
    Guid? InspectorId = null,
    string? Search = null,
    bool? OnlyMine = null,
    int? MinRiskScore = null,
    string? RiskLevel = null,
    string? SortBy = null) : IRequest<List<MissionDTO>>;
