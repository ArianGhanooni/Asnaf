using System.Net;
using Asp.Versioning;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Neshan.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cloudland.Asnaf.Microservice.Controllers;

[ApiVersion("1.0")]
[Route("api/v1/[controller]")]
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Authorize]
public sealed class NeshanController(IMediator mediator) : ControllerBase
{
    [HttpGet("reverse")]
    [ProducesResponseType(typeof(NeshanReverseResultDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> Reverse(
        [FromQuery] double lat,
        [FromQuery] double lng,
        CancellationToken cancellationToken)
    {
        if (!GeoCoordinateValidator.IsValidCoordinate(lat, lng))
        {
            return BadRequest("مختصات جغرافیایی واردشده معتبر نیست.");
        }

        var result = await mediator.Send(new ReverseGeocodeQuery(lat, lng), cancellationToken);
        return Ok(result ?? new NeshanReverseResultDTO());
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(NeshanSearchResultDTO), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> Search(
        [FromQuery] string term,
        [FromQuery] double? lat,
        [FromQuery] double? lng,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new SearchNeshanQuery(term ?? string.Empty, lat, lng), cancellationToken);
        return Ok(result);
    }

    [HttpGet("direction")]
    [ProducesResponseType(typeof(NeshanDirectionResultDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> Direction(
        [FromQuery] double originLat,
        [FromQuery] double originLng,
        [FromQuery] double destLat,
        [FromQuery] double destLng,
        [FromQuery] string? type = "car",
        [FromQuery] bool traffic = true,
        [FromQuery] bool alternative = true,
        CancellationToken cancellationToken = default)
    {
        if (!GeoCoordinateValidator.IsValidCoordinate(originLat, originLng) ||
            !GeoCoordinateValidator.IsValidCoordinate(destLat, destLng))
        {
            return BadRequest("مختصات مبدأ یا مقصد واردشده معتبر نیست.");
        }

        var result = await mediator.Send(
            new GetNeshanDirectionQuery(
                originLat,
                originLng,
                destLat,
                destLng,
                type ?? "car",
                traffic,
                alternative),
            cancellationToken);
        return Ok(result);
    }
}
