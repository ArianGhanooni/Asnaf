using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

public record DeleteListCommand<PK>(PK[] Ids) : IRequest<int>;

