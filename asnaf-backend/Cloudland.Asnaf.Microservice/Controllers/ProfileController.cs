using System.Net;
using AutoMapper;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.Controllers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Profile.Commands;
using Cloudland.Asnaf.Microservice.CQRS.Profile.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cloudland.Asnaf.Microservice.Controllers;

public sealed class ProfileController(
    IMediator mediator,
    IMapper mapper) : AsnafBaseController<UserProfileDTO, Guid>(mediator, mapper)
{
    [HttpGet("Me")]
    [ProducesResponseType(typeof(UserProfileDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    [ProducesResponseType((int)HttpStatusCode.Unauthorized)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var fusionUserId = User.GetUserId();
        if (!fusionUserId.HasValue || fusionUserId.Value == Guid.Empty)
        {
            return Unauthorized("شناسه کاربر در توکن احراز هویت یافت نشد.");
        }

        var profile = await _mediator.Send(new GetMyProfileQuery(fusionUserId.Value), cancellationToken);
        return Ok(profile);
    }

    [HttpPut("Me")]
    [Authorize(Roles = "admin,bossRoom,bossroom,room,general,union,inspector,roomInspector")]
    [ProducesResponseType(typeof(UserProfileDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    [ProducesResponseType((int)HttpStatusCode.Unauthorized)]
    [ProducesResponseType((int)HttpStatusCode.Forbidden)]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateMyProfileDTO dto, CancellationToken cancellationToken)
    {
        var fusionUserId = User.GetUserId();
        if (!fusionUserId.HasValue || fusionUserId.Value == Guid.Empty)
        {
            return Unauthorized("شناسه کاربر در توکن احراز هویت یافت نشد.");
        }

        var updated = await _mediator.Send(new UpdateMyProfileCommand(fusionUserId.Value, dto), cancellationToken);
        return Ok(updated);
    }
}

