using Asp.Versioning;
using AutoMapper;
using Cloudland.APM.DTO;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cloudland.Asnaf.Microservice.Controllers.Base;

[ApiVersion("1.0")]
[Route("api/v1/[controller]")]
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Authorize]
public abstract class AsnafBaseController<TDto, TKey>(
    IMediator mediator,
    IMapper mapper) : ControllerBase
    where TDto : BaseDTO<TKey>
{
    protected readonly IMediator _mediator = mediator;
    protected readonly IMapper _mapper = mapper;
}

