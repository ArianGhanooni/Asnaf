using System.Collections.Generic;
using Cloudland.APM.DTO;
using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Queries.Base;

public record BaseQuery<T> : IRequest<IEnumerable<T>>;

public record BaseQuery<T, PK>(PK Id) : IRequest<IEnumerable<T>> where T : BaseDTO<PK>;

