using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

public record ReindexCommand<T> : IRequest<long>;

