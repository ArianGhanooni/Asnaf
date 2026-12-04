using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Dashboard.Queries;

public sealed record GetPagedAuditReportsQuery(
    int VoidedPage = 1,
    int VoidedPageSize = 15,
    int TracesPage = 1,
    int TracesPageSize = 20,
    string? Search = null,
    string? FromDatePersian = null,
    string? ToDatePersian = null,
    Guid? UnionId = null,
    string? UnionName = null,
    string? InspectorName = null) : IRequest<PagedAuditReportsDTO>;
