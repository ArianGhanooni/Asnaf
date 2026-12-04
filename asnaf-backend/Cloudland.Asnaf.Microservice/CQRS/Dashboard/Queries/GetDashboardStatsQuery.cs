using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Dashboard.Queries;

public sealed record GetDashboardStatsQuery(
    Guid? UnionId = null,
    string? FromDatePersian = null,
    string? ToDatePersian = null) : IRequest<DashboardOverviewDTO>;
