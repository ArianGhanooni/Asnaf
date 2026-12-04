using System.Net;
using Asp.Versioning;
using Cloudland.APM.DTO.Auth;
using Cloudland.APM.Microservices.Authentication.CQRS.Queries.Captcha;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cloudland.APM.Microservices.Authentication.Controllers;

[ApiVersion("1.0")]
[Route("api/v1/[controller]")]
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[AllowAnonymous]
public class CaptchaController(IMediator mediator) : ControllerBase
{
    [HttpGet("Generate")]
    [ProducesResponseType(typeof(CaptchaResponseDTO), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> Generate()
    {
        var result = await mediator.Send(new GenerateCaptchaQuery());
        return Ok(result);
    }
}

