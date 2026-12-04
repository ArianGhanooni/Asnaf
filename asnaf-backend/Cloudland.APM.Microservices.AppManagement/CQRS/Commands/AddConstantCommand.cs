using Cloudland.APM.DTO;
using Cloudland.APM.Microservices.AppManagement.CQRS.Commands.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Commands;

public sealed record AddConstantCommand(ConstantDTO constant) : AddCommand<ConstantDTO?>(constant);

