using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Queries;

public sealed record GetRegionalAssignmentsQuery(
    string? FromDatePersian = null,
    string? ToDatePersian = null) : IRequest<List<RegionalNeighborhoodAssignmentDTO>>;
