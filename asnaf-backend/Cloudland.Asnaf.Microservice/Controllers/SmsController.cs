using Asp.Versioning;
using Cloudland.Asnaf.Microservice.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cloudland.Asnaf.Microservice.Controllers;

public sealed record SendTestSmsRequest(string To, string? Text = null);

[ApiVersion("1.0")]
[Route("api/v1/[controller]")]
[ApiController]
[Authorize(Roles = "admin,bossRoom,bossroom")]
public sealed class SmsController(IMelipayamakSmsService smsService) : ControllerBase
{
    [HttpPost("Test")]
    public async Task<IActionResult> SendTest([FromBody] SendTestSmsRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.To))
            return BadRequest(new { message = "شماره گیرنده الزامی است." });

        var result = await smsService.SendSmsAsync(request.To, request.Text?.Trim() ?? string.Empty, ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("Credit")]
    public async Task<IActionResult> GetCredit(CancellationToken ct)
    {
        var result = await smsService.GetCreditAsync(ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("Delivery/{recId:long}")]
    public async Task<IActionResult> GetDelivery(long recId, CancellationToken ct)
    {
        var result = await smsService.GetDeliveryStatusAsync(recId, ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
