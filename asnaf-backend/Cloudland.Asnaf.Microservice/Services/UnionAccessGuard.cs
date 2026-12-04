using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class UnionAccessGuard(
    IHttpContextAccessor httpContextAccessor,
    IRepository<UserUnion> userUnionRepository) : IUnionAccessGuard
{
    public bool HasChamberOrAdminPrivilege()
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user == null) return false;

        return user.HasRole("admin")
            || user.HasRole("bossRoom")
            || user.HasRole("bossroom")
            || user.HasRole("room")
            || user.HasRole("general");
    }

    public async Task<Guid?> ResolveScopedUnionIdAsync(CancellationToken cancellationToken)
    {
        if (HasChamberOrAdminPrivilege())
        {
            return null;
        }

        var user = httpContextAccessor.HttpContext?.User;
        if (user == null || !user.HasRole("union"))
        {
            return Guid.Empty;
        }

        var fusionUserId = user.GetUserId();
        if (!fusionUserId.HasValue || fusionUserId.Value == Guid.Empty)
        {
            return Guid.Empty;
        }

        var query = userUnionRepository.SingleResultQuery()
            .AndFilter(uu => !uu.hidden && !uu.Disabled && uu.BaseProfile != null && uu.BaseProfile.FusionUserId == fusionUserId.Value)
            .Include(q => q.Include(uu => uu.BaseProfile));

        var userUnion = await userUnionRepository.SingleOrDefaultAsync(query, cancellationToken);
        return userUnion?.UnionId ?? Guid.Empty;
    }

    public async Task EnsureCanManageUnionUsersAsync(Guid targetUnionId, CancellationToken cancellationToken)
    {
        if (HasChamberOrAdminPrivilege())
        {
            return;
        }

        var user = httpContextAccessor.HttpContext?.User;
        if (user == null || !user.HasRole("union"))
        {
            throw new UnauthorizedAccessException("شما مجوز مدیریت کاربران اتحادیه را ندارید.");
        }

        var scopedUnionId = await ResolveScopedUnionIdAsync(cancellationToken);
        if (!scopedUnionId.HasValue || scopedUnionId.Value == Guid.Empty || scopedUnionId.Value != targetUnionId)
        {
            throw new UnauthorizedAccessException("کاربر اتحادیه فقط مجاز به مدیریت کاربران اتحادیه متبوع خود است.");
        }
    }
}
