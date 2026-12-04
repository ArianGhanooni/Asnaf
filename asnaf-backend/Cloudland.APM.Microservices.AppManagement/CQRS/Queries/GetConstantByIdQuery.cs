using System;
using Cloudland.APM.DTO;
using Cloudland.APM.Microservices.AppManagement.CQRS.Queries.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Queries;

public sealed record GetConstantByIdQuery(Guid Id) : BaseQueryById<ConstantDTO, Guid>(Id);

