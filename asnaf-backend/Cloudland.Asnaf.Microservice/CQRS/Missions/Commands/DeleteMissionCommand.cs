using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;

public sealed record DeleteMissionCommand(Guid MissionId) : IRequest<bool>;
