using System;
using Cloudland.APM.Microservices.AppManagement.CQRS.Queries.Base;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Queries;

public sealed record RetrieveJsonDataQuery(Guid NodeId, string? NodeType) : BaseQueryById<object?, Guid>(NodeId);

