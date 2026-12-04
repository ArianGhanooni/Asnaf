using System;
using Cloudland.APM.DTO;
using Cloudland.APM.Microservices.AppManagement.CQRS.Queries.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Queries;

public sealed record GetRootConstantPagingQuery(Guid RootId, int PageNumber, int PageSize)
    : BaseQueryPaging<ConstantDTO>(PageNumber, PageSize);

