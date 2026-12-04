using System.Collections.Generic;
using Cloudland.APM.DTO;
using Cloudland.APM.Models.ResultModel;
using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Queries.Base;

public record BaseQueryPaging<T, PK>(PK Id, int PageNumber, int RowInPage)
    : IRequest<IEnumerable<T>> where T : BaseDTO<PK>;

public record BaseQueryPaging<T>(int PageNumber, int PageSize) : IRequest<PagedResult<T>>;

