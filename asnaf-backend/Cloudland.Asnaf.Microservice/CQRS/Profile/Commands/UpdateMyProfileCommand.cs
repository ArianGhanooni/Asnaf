using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Behaviours;

namespace Cloudland.Asnaf.Microservice.CQRS.Profile.Commands;

public sealed record UpdateMyProfileCommand(Guid FusionUserId, UpdateMyProfileDTO Payload) : ICommand<UserProfileDTO>;

