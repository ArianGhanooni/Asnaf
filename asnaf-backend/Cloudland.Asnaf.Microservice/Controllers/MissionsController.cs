using System.Net;
using Asp.Versioning;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;
using Cloudland.Asnaf.Microservice.CQRS.Missions.Queries;
using Cloudland.Asnaf.Microservice.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cloudland.Asnaf.Microservice.Controllers;

[ApiVersion("1.0")]
[Route("api/v1/[controller]")]
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Authorize]
public sealed class MissionsController(IMediator mediator, IMissionSearchService missionSearchService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<MissionDTO>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? fromDatePersian,
        [FromQuery] string? toDatePersian,
        [FromQuery] string? status,
        [FromQuery] Guid? neighborhoodId,
        [FromQuery] Guid? unionId,
        [FromQuery] Guid? inspectorId,
        [FromQuery] string? search,
        [FromQuery] bool? onlyMine,
        [FromQuery] int? minRiskScore,
        [FromQuery] string? riskLevel,
        [FromQuery] string? sortBy,
        CancellationToken cancellationToken)
    {
        var missions = await mediator.Send(
            new GetMissionsQuery(fromDatePersian, toDatePersian, status, neighborhoodId, unionId, inspectorId, search, onlyMine, minRiskScore, riskLevel, sortBy),
            cancellationToken);
        return Ok(missions);
    }

    [HttpGet("paged")]
    [ProducesResponseType(typeof(PagedMissionsDTO), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? fromDatePersian = null,
        [FromQuery] string? toDatePersian = null,
        [FromQuery] string? status = null,
        [FromQuery] Guid? neighborhoodId = null,
        [FromQuery] Guid? unionId = null,
        [FromQuery] Guid? inspectorId = null,
        [FromQuery] string? unionName = null,
        [FromQuery] string? inspectorName = null,
        [FromQuery] string? regionName = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? onlyMine = null,
        [FromQuery] int? minRiskScore = null,
        [FromQuery] string? riskLevel = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? missionKind = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetPagedMissionsQuery(
                page, pageSize, fromDatePersian, toDatePersian, status, neighborhoodId, unionId, inspectorId,
                unionName, inspectorName, regionName, search, onlyMine, minRiskScore, riskLevel, sortBy, missionKind),
            cancellationToken);
        return Ok(result);
    }

    [HttpPost("reindex")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    public async Task<IActionResult> Reindex(CancellationToken cancellationToken)
    {
        var indexed = await missionSearchService.ReindexAllMissionsAsync(cancellationToken);
        return Ok(new { indexed, message = $"{indexed} ماموریت در Elasticsearch ایندکس شد." });
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MissionDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var mission = await mediator.Send(new GetMissionByIdQuery(id), cancellationToken);
        if (mission == null)
        {
            return NotFound("ماموریت مورد نظر یافت نشد.");
        }
        return Ok(mission);
    }

    [HttpGet("regional-assignments")]
    [ProducesResponseType(typeof(List<RegionalNeighborhoodAssignmentDTO>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetRegionalAssignments(
        [FromQuery] string? fromDatePersian,
        [FromQuery] string? toDatePersian,
        CancellationToken cancellationToken)
    {
        var assignments = await mediator.Send(new GetRegionalAssignmentsQuery(fromDatePersian, toDatePersian), cancellationToken);
        return Ok(assignments);
    }

    [HttpPost("regional-assignments")]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general,union")]
    [ProducesResponseType(typeof(MissionDTO), (int)HttpStatusCode.Created)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> AssignRegional(
        [FromBody] AssignRegionalNeighborhoodDTO dto,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new AssignRegionalNeighborhoodCommand(dto), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("field-inspection")]
    [ProducesResponseType(typeof(MissionDTO), (int)HttpStatusCode.Created)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> CreateFieldInspection(
        [FromBody] CreateFieldInspectionDTO dto,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new CreateFieldInspectionCommand(dto), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("followup-assignments")]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general,union")]
    [ProducesResponseType(typeof(List<MissionDTO>), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> AssignFollowupBatch(
        [FromBody] AssignFollowupBatchDTO dto,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new AssignFollowupBatchCommand(dto), cancellationToken);
        return Ok(result);
    }

    [HttpPut("followup-assignments/{id:guid}")]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general,union")]
    [ProducesResponseType(typeof(MissionDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> UpdateFollowupAssignment(
        Guid id,
        [FromBody] UpdateFollowupAssignmentDTO dto,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UpdateFollowupAssignmentCommand(id, dto), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/traces")]
    [ProducesResponseType(typeof(MissionDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> AddTrace(
        Guid id,
        [FromBody] UpdateMissionStatusDTO dto,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(new AddMissionTraceCommand(id, dto), cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:guid}/resolution")]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general,union")]
    [ProducesResponseType(typeof(MissionDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> Resolve(
        Guid id,
        [FromBody] ResolveMissionDTO dto,
        CancellationToken cancellationToken)
    {
        var resolved = await mediator.Send(new ResolveMissionCommand(id, dto), cancellationToken);
        return Ok(resolved);
    }

    [HttpPost("{id:guid}/mark-error")]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general,union")]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> MarkAsError(
        Guid id,
        [FromBody] MarkMissionErrorDTO? dto,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new MarkMissionErrorCommand(id, dto?.Reason), cancellationToken);
        return Ok(new { success = true, message = "رکورد با موفقیت به دلیل خطای انسانی پنهان گردید." });
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.Forbidden)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteMissionCommand(id), cancellationToken);
        return Ok(new { success = true, message = "ماموریت با موفقیت حذف شد." });
    }
}
