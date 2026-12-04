using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

public record DeleteCommand<PK>(PK Id) : IRequest<int>;

public record DeleteCommand<PK1, PK2>(PK1 Id, PK2 Id2) : IRequest<int>;

