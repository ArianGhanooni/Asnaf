using System;
using Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands;

public sealed record DeleteAllChildsConstantCommandByParentId(Guid ParentId) : DeleteCommand<Guid>(ParentId);

