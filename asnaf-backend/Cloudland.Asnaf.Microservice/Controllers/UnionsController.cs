using System.Net;
using AutoMapper;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.Controllers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Unions.Commands;
using Cloudland.Asnaf.Microservice.CQRS.Unions.Queries;
using Cloudland.Asnaf.Microservice.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Cloudland.Asnaf.Microservice.Controllers;

public sealed class UnionsController(
    IMediator mediator,
    IMapper mapper) : AsnafBaseController<UnionDTO, Guid>(mediator, mapper)
{
    [HttpGet]
    [ProducesResponseType(typeof(List<UnionDTO>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] Guid? categoryId, CancellationToken cancellationToken)
    {
        var unions = await _mediator.Send(new GetAllUnionsQuery(search, categoryId), cancellationToken);
        return Ok(unions);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UnionDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var union = await _mediator.Send(new GetUnionByIdQuery(id), cancellationToken);
        if (union == null)
        {
            return NotFound("اتحادیه مورد نظر یافت نشد.");
        }
        return Ok(union);
    }

    [HttpPost]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general")]
    [ProducesResponseType(typeof(UnionDTO), (int)HttpStatusCode.Created)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateUnionDTO dto, CancellationToken cancellationToken)
    {
        var created = await _mediator.Send(new CreateUnionCommand(dto), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general")]
    [ProducesResponseType(typeof(UnionDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> Update([FromBody] UpdateUnionDTO dto, CancellationToken cancellationToken)
    {
        var updated = await _mediator.Send(new UpdateUnionCommand(dto), cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin,bossRoom,bossroom")]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteUnionCommand(id), cancellationToken);
        return Ok(new { success = true, message = "اتحادیه با موفقیت حذف گردید." });
    }
}

