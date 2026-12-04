using System;
using System.Collections.Generic;
using Cloudland.APM.DTO;
using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Queries;

public sealed record GetConstantsByIdsQuery(List<Guid> Ids) : IRequest<List<ConstantDTO>>;

