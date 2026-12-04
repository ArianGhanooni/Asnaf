using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Queries.Base;

public record BaseQueryById<T, PK>(PK Id) : IRequest<T>;

