namespace Cloudland.Asnaf.Microservice.Services;

public interface IUnionUserRoleResolver
{
    Task<(string RoleKey, string RoleTitle)> ResolveAndValidateRoleAsync(
        string? roleKey,
        string? roleTitle,
        CancellationToken cancellationToken);
}

