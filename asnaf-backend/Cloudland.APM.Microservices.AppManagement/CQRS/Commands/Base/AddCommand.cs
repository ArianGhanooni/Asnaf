using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

public record AddCommand<T>(T Entity) : IRequest<T>;

public record AddCommand<T, PK>(T Entity) : IRequest<PK>;

