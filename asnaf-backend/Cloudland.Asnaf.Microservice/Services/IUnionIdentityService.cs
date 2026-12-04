namespace Cloudland.Asnaf.Microservice.Services;

public sealed record FusionUserInfo(string Username, string? Role);

public interface IUnionIdentityService
{
    Task<Dictionary<Guid, string>> GetAllFusionUsernamesAsync();

    Task<Dictionary<Guid, FusionUserInfo>> GetAllFusionUsersAsync();

    Task<Guid> CreateOrRegisterUnionUserAsync(
        string username,
        string firstName,
        string lastName,
        string phoneNumber,
        string password,
        string roleName,
        bool isActive);

    Task UpdateUnionUserAsync(
        Guid fusionUserId,
        string username,
        string firstName,
        string lastName,
        string phoneNumber,
        string? newPassword,
        string roleName,
        bool isActive);

    Task SetUserActiveStateAsync(Guid fusionUserId, bool isActive);

    Task DeleteOrUnregisterUnionUserAsync(Guid fusionUserId, bool deleteWholeAccount);
}
