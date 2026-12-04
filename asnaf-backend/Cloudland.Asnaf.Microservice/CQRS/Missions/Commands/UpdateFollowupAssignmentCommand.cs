using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Behaviours;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;

public sealed record UpdateFollowupAssignmentCommand(Guid MissionId, UpdateFollowupAssignmentDTO Payload) : ICommand<MissionDTO>;

