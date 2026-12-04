using System;
using System.Collections.Generic;
using Cloudland.APM.DTO;
using Cloudland.APM.Microservices.AppManagement.CQRS.Queries.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Queries;

public sealed record GetRootChildConstantQuery(Guid RootId)
    : BaseQueryById<List<ConstantDTO>, Guid>(RootId);

