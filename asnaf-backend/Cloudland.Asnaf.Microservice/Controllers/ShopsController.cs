using System.Net;
using Asp.Versioning;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Shops.Commands;
using Cloudland.Asnaf.Microservice.CQRS.Shops.Queries;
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
public sealed class ShopsController(
    IMediator mediator,
    IFuzzyRiskEngineService fuzzyRiskEngine) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<ShopDTO>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? unionId,
        [FromQuery] Guid? neighborhoodId,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int? minRiskScore,
        [FromQuery] string? riskLevel,
        [FromQuery] string? sortBy,
        CancellationToken cancellationToken)
    {
        var shops = await mediator.Send(
            new GetShopsQuery(unionId, neighborhoodId, status, search, minRiskScore, riskLevel, sortBy),
            cancellationToken);
        return Ok(shops);
    }

    [HttpGet("paged")]
    [ProducesResponseType(typeof(PagedShopsDTO), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? unionId = null,
        [FromQuery] string? unionName = null,
        [FromQuery] Guid? neighborhoodId = null,
        [FromQuery] string? regionName = null,
        [FromQuery] string? inspectorName = null,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int? minRiskScore = null,
        [FromQuery] string? riskLevel = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool? onlyExpiredWarnings = null,
        [FromQuery] bool? onlyAssignedToCurrentInspector = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetPagedShopsQuery(
                page,
                pageSize,
                unionId,
                unionName,
                neighborhoodId,
                regionName,
                inspectorName,
                status,
                search,
                minRiskScore,
                riskLevel,
                sortBy,
                onlyExpiredWarnings,
                onlyAssignedToCurrentInspector),
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("risk-settings")]
    [ProducesResponseType(typeof(FuzzyRiskSettingsDTO), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetRiskSettings(CancellationToken cancellationToken)
    {
        var settings = await fuzzyRiskEngine.GetSettingsAsync(cancellationToken);
        return Ok(settings);
    }

    [HttpPost("evaluate-risk")]
    [ProducesResponseType(typeof(FuzzyRiskEvaluationDTO), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> EvaluateRisk([FromBody] FuzzyRiskInputDTO input, CancellationToken cancellationToken)
    {
        var result = await fuzzyRiskEngine.EvaluateAsync(input, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ShopDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var shop = await mediator.Send(new GetShopByIdQuery(id), cancellationToken);
        if (shop == null)
        {
            return NotFound("واحد صنفی مورد نظر یافت نشد.");
        }
        return Ok(shop);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ShopDTO), (int)HttpStatusCode.Created)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateShopDTO dto, CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new CreateShopCommand(dto), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ShopDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateShopDTO dto, CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(new UpdateShopCommand(id, dto), cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType((int)HttpStatusCode.NoContent)]
    [ProducesResponseType((int)HttpStatusCode.NotFound)]
    [ProducesResponseType((int)HttpStatusCode.Forbidden)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteShopCommand(id), cancellationToken);
        return NoContent();
    }
}
