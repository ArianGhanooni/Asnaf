using System;
using Cloudland.APM.DTO;
using Cloudland.APM.Microservices.AppManagement.CQRS.Queries.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Queries;

public sealed record GetConstantByDateQuery(Guid RootId, DateTime dateTime) : BaseQuery<ConstantRecursiveDTO>;

