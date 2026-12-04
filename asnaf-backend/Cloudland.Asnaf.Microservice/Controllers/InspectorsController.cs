using System.Net;
using Asp.Versioning;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Inspectors.Commands;
using Cloudland.Asnaf.Microservice.CQRS.Inspectors.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cloudland.Asnaf.Microservice.Controllers;

[ApiVersion("1.0")]
[Route("api/v1/[controller]")]
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Authorize]
public sealed class InspectorsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<InspectorMonitoringDTO>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? unionId,
        [FromQuery] string? search,
        [FromQuery] bool? onlyActive,
        CancellationToken cancellationToken)
    {
        var inspectors = await mediator.Send(new GetInspectorsMonitoringQuery(unionId, search, onlyActive), cancellationToken);
        return Ok(inspectors);
    }

    [HttpPost("location")]
    [ProducesResponseType(typeof(bool), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> UpdateLocation(
        [FromBody] UpdateInspectorLocationDTO dto,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UpdateInspectorLocationCommand(dto), cancellationToken);
        return Ok(result);
    }

    [HttpDelete("location")]
    [ProducesResponseType(typeof(bool), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> ClearLocation(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ClearInspectorLocationCommand(), cancellationToken);
        return Ok(result);
    }
}
