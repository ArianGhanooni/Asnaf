using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Inspectors.Queries;

public sealed record GetInspectorsMonitoringQuery(
    Guid? UnionId = null,
    string? Search = null,
    bool? OnlyActive = null) : IRequest<List<InspectorMonitoringDTO>>;
