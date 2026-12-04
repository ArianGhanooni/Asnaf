using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

public record StoreJsonDataCommand<PK>(PK NodeId, string? NodeType, string DataObject)
    : IRequest<bool>;

