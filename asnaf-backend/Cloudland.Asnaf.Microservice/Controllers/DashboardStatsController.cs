using System.Net;
using Asp.Versioning;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Dashboard.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cloudland.Asnaf.Microservice.Controllers;

[ApiVersion("1.0")]
[Route("api/v1/[controller]")]
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Authorize]
public sealed class DashboardStatsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [HttpGet("stats")]
    [ProducesResponseType(typeof(DashboardOverviewDTO), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetStats(
        [FromQuery] Guid? unionId,
        [FromQuery] string? fromDatePersian,
        [FromQuery] string? toDatePersian,
        CancellationToken cancellationToken)
    {
        var stats = await mediator.Send(new GetDashboardStatsQuery(unionId, fromDatePersian, toDatePersian), cancellationToken);
        return Ok(stats);
    }

    [HttpGet("admin-reports")]
    [ProducesResponseType(typeof(AdminReportsOverviewDTO), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetAdminReports(
        [FromQuery] Guid? unionId,
        [FromQuery] string? fromDatePersian,
        [FromQuery] string? toDatePersian,
        CancellationToken cancellationToken)
    {
        var reports = await mediator.Send(new GetAdminReportsQuery(unionId, fromDatePersian, toDatePersian), cancellationToken);
        return Ok(reports);
    }

    [HttpGet("admin-reports/audit-paged")]
    [ProducesResponseType(typeof(PagedAuditReportsDTO), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetPagedAuditReports(
        [FromQuery] int voidedPage = 1,
        [FromQuery] int voidedPageSize = 15,
        [FromQuery] int tracesPage = 1,
        [FromQuery] int tracesPageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? fromDatePersian = null,
        [FromQuery] string? toDatePersian = null,
        [FromQuery] Guid? unionId = null,
        [FromQuery] string? unionName = null,
        [FromQuery] string? inspectorName = null,
        CancellationToken cancellationToken = default)
    {
        var reports = await mediator.Send(
            new GetPagedAuditReportsQuery(
                voidedPage,
                voidedPageSize,
                tracesPage,
                tracesPageSize,
                search,
                fromDatePersian,
                toDatePersian,
                unionId,
                unionName,
                inspectorName),
            cancellationToken);
        return Ok(reports);
    }

    [HttpGet("admin-reports/table-paged")]
    [ProducesResponseType(typeof(PagedReportTableDTO), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetPagedReportTable(
        [FromQuery] string tableKey,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? fromDatePersian = null,
        [FromQuery] string? toDatePersian = null,
        [FromQuery] Guid? unionId = null,
        [FromQuery] string? unionName = null,
        [FromQuery] string? inspectorName = null,
        [FromQuery] string? regionName = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetPagedReportTableQuery(
                tableKey,
                page,
                pageSize,
                search,
                fromDatePersian,
                toDatePersian,
                unionId,
                unionName,
                inspectorName,
                regionName),
            cancellationToken);
        return Ok(result);
    }
}
