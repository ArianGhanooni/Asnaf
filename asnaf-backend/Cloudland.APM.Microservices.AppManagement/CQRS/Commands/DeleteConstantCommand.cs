using System;
using Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands;

public sealed record DeleteConstantCommand(Guid Id) : DeleteCommand<Guid>(Id);

