using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Profile.Queries;

public sealed record GetMyProfileQuery(Guid FusionUserId) : IRequest<UserProfileDTO>;

