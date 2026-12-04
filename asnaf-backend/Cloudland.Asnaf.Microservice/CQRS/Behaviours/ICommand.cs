using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Behaviours;

public interface ICommand<out TResponse> : IRequest<TResponse>
{
}

