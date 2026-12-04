using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

public record UpdateCommand<T>(T Entity) : IRequest<T>;

public record UpdateCommand<T, PK>(T Entity) : IRequest<PK>;

