using System;
using Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands;

public sealed record StoreJsonDataCommand(Guid NodeId, string? NodeType, string DataObject)
    : Base.StoreJsonDataCommand<Guid>(NodeId, NodeType, DataObject);

