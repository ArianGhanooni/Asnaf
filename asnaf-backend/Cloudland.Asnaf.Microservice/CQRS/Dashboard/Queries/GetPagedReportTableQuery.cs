using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Dashboard.Queries;

public sealed record GetPagedReportTableQuery(
    string TableKey,
    int Page = 1,
    int PageSize = 10,
    string? Search = null,
    string? FromDatePersian = null,
    string? ToDatePersian = null,
    Guid? UnionId = null,
    string? UnionName = null,
    string? InspectorName = null,
    string? RegionName = null) : IRequest<PagedReportTableDTO>;
