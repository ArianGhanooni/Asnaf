using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Models;

namespace Cloudland.Asnaf.Microservice.Services;

public interface IUserProfileService
{
    Task<UserProfileDTO> BuildUserProfileDtoAsync(
        BaseProfile profile,
        IEnumerable<string> tokenRoles,
        string? fallbackUsername,
        CancellationToken cancellationToken);

    Task UpdateFusionUserProfileAsync(
        Guid fusionUserId,
        string firstName,
        string lastName,
        string phoneNumber,
        CancellationToken cancellationToken);
}

