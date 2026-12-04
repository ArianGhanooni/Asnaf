using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Queries;

public sealed record GetMissionByIdQuery(Guid Id) : IRequest<MissionDTO?>;
