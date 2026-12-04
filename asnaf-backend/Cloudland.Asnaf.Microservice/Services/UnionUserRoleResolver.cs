using Cloudland.APM.Models;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.Asnaf.Microservice.Extensions;
using EntityFrameworkCore.Repository.Interfaces;
using Microsoft.Extensions.Options;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class UnionUserRoleResolver(
    IRepository<Cloudland.APM.Models.Constant> constantRepository,
    IOptions<AsnafLookupOptions> lookupOptions) : IUnionUserRoleResolver
{
    public async Task<(string RoleKey, string RoleTitle)> ResolveAndValidateRoleAsync(
        string? roleKey,
        string? roleTitle,
        CancellationToken cancellationToken)
    {
        var roleRootCode = lookupOptions.Value.UnionUserRoleRootCode;
        var rootQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => !c.hidden && !c.Disabled && c.ConstantValue == roleRootCode);
        var roleRoot = await constantRepository.SingleOrDefaultAsync(rootQuery, cancellationToken);

        if (roleRoot == null)
        {
            throw new InvalidOperationException("ساختار ثوابت انواع کاربران اتحادیه در سیستم یافت نشد.");
        }

        var childrenQuery = constantRepository.MultipleResultQuery()
            .AndFilter(c => !c.hidden && !c.Disabled && c.ParentId == roleRoot.Id)
            .OrderBy(c => c.Priority);
        var roleConstants = await constantRepository.SearchAsync(childrenQuery, cancellationToken);

        var cleanKey = (roleKey ?? string.Empty).Trim().ToLowerInvariant();
        var cleanTitle = roleTitle.CleanPersianText().NormalizeDigits();

        var matched = !string.IsNullOrWhiteSpace(cleanKey)
            ? roleConstants.FirstOrDefault(c =>
                string.Equals((c.ConstantValue ?? string.Empty).Trim(), cleanKey, StringComparison.OrdinalIgnoreCase))
            : roleConstants.FirstOrDefault(c =>
                string.Equals((c.title ?? string.Empty).CleanPersianText().NormalizeDigits(), cleanTitle, StringComparison.Ordinal));

        if (matched == null)
        {
            throw new InvalidOperationException("نوع کاربر انتخاب‌شده در جدول ثوابت سیستم معتبر نیست.");
        }

        var resolvedKey = (matched.ConstantValue ?? string.Empty).Trim().ToLowerInvariant();
        if (resolvedKey is not ("union" or "inspector"))
        {
            throw new InvalidOperationException("نوع کاربر باید صرفاً یکی از نقش‌های کاربر اتحادیه (union) یا بازرس (inspector) باشد.");
        }

        var resolvedTitle = string.IsNullOrWhiteSpace(matched.title) ? resolvedKey : matched.title.Trim();
        return (resolvedKey, resolvedTitle);
    }
}
