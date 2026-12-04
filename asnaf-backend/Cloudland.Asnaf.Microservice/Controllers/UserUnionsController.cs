using System.Net;
using AutoMapper;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.Controllers.Base;
using Cloudland.Asnaf.Microservice.CQRS.UserUnions.Commands;
using Cloudland.Asnaf.Microservice.CQRS.UserUnions.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cloudland.Asnaf.Microservice.Controllers;

public sealed class UserUnionsController(
    IMediator mediator,
    IMapper mapper) : AsnafBaseController<UserUnionDTO, Guid>(mediator, mapper)
{
    [HttpGet]
    [ProducesResponseType(typeof(List<UserUnionDTO>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetAll([FromQuery] Guid? unionId, CancellationToken cancellationToken)
    {
        var users = await _mediator.Send(new GetUserUnionsQuery(unionId), cancellationToken);
        return Ok(users);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserUnionDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await _mediator.Send(new GetUserUnionByIdQuery(id), cancellationToken);
        if (user == null)
        {
            return NotFound("کاربر اتحادیه یافت نشد.");
        }
        return Ok(user);
    }

    [HttpPost]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general,union")]
    [ProducesResponseType(typeof(UserUnionDTO), (int)HttpStatusCode.Created)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.Forbidden)]
    public async Task<IActionResult> Create([FromBody] CreateUserUnionDTO dto, CancellationToken cancellationToken)
    {
        var created = await _mediator.Send(new CreateUserUnionCommand(dto), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general,union")]
    [ProducesResponseType(typeof(UserUnionDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    [ProducesResponseType((int)HttpStatusCode.Forbidden)]
    public async Task<IActionResult> Update([FromBody] UpdateUserUnionDTO dto, CancellationToken cancellationToken)
    {
        var updated = await _mediator.Send(new UpdateUserUnionCommand(dto), cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("ToggleStatus/{id:guid}")]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general,union")]
    [ProducesResponseType(typeof(UserUnionStatusResultDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    [ProducesResponseType((int)HttpStatusCode.Forbidden)]
    public async Task<IActionResult> ToggleStatus(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new ToggleUserUnionStatusCommand(id), cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general,union")]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    [ProducesResponseType((int)HttpStatusCode.Forbidden)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteUserUnionCommand(id), cancellationToken);
        return Ok(new { success = true, message = "کاربر اتحادیه با موفقیت حذف گردید." });
    }
}

