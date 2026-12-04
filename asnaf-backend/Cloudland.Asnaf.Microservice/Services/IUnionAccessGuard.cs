namespace Cloudland.Asnaf.Microservice.Services;

public interface IUnionAccessGuard
{
    bool HasChamberOrAdminPrivilege();
    Task<Guid?> ResolveScopedUnionIdAsync(CancellationToken cancellationToken);
    Task EnsureCanManageUnionUsersAsync(Guid targetUnionId, CancellationToken cancellationToken);
}

