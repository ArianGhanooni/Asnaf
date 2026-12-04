using Cloudland.Asnaf.Microservice.CQRS.Behaviours;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;

public sealed record MarkMissionErrorCommand(Guid MissionId, string? Reason) : ICommand<bool>;

