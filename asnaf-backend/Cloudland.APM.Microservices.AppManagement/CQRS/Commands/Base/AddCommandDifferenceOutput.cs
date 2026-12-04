using Cloudland.APM.DTO;
using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

public record AddCommandDifferenceOutput<T, K, PK>(T Entity) : IRequest<K>
    where T : BaseDTO<PK>
    where K : BaseDTO<PK>;

