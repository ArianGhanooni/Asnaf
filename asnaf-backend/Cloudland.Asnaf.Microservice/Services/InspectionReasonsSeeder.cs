using Cloudland.APM.DataBaseContext;
using Cloudland.APM.Models;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.Services;

public static class InspectionReasonsSeeder
{
    private sealed record ReasonSpec(string Code, string Title, int Priority, string JsonData);

    private static readonly ReasonSpec[] Specs =
    [
        new(
            "REASON_ARTICLE_27_NO_LICENSE",
            "ماده ۲۷ قانون نظام صنفی (فاقد پروانه کسب)",
            1,
            "{\"shortTitle\":\"ماده ۲۷ (فاقد پروانه کسب)\",\"defaultNoLicense\":true,\"defaultNonCooperation\":false,\"defaultNoSign\":false}"
        ),
        new(
            "REASON_ARTICLE_27_RENEWAL",
            "ماده ۲۷ قانون نظام صنفی (نیاز به تمدید پروانه کسب)",
            2,
            "{\"shortTitle\":\"ماده ۲۷ (نیاز به تمدید پروانه کسب)\",\"defaultNoLicense\":false,\"defaultNonCooperation\":false,\"defaultNoSign\":false}"
        ),
        new(
            "REASON_ARTICLE_28_RELOCATION",
            "ماده ۲۸ قانون نظام صنفی (جابه‌جایی)",
            3,
            "{\"shortTitle\":\"ماده ۲۸ (جابه‌جایی)\",\"defaultNoLicense\":false,\"defaultNonCooperation\":false,\"defaultNoSign\":false}"
        ),
        new(
            "REASON_ARTICLE_28_MEMBERSHIP",
            "ماده ۲۸ قانون نظام صنفی (حق عضویت)",
            4,
            "{\"shortTitle\":\"ماده ۲۸ (حق عضویت)\",\"defaultNoLicense\":false,\"defaultNonCooperation\":false,\"defaultNoSign\":false}"
        ),
        new(
            "REASON_NON_COOPERATION",
            "عدم همکاری متصدی با بازرس میدانی در ارائه مدارک صنفی",
            5,
            "{\"shortTitle\":\"عدم همکاری با بازرس\",\"defaultNoLicense\":false,\"defaultNonCooperation\":true,\"defaultNoSign\":false}"
        ),
    ];

    public static async Task EnsureSyncedAsync(IServiceProvider services, ILogger logger)
    {
        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<APMDBContext>();

            var root = await db.Constants
                .FirstOrDefaultAsync(c => !c.hidden && c.ParentId == null && c.ConstantValue == "INSPECTION_REASONS");

            var now = DateTime.UtcNow;
            if (root == null)
            {
                root = new Constant
                {
                    Id = Guid.NewGuid(),
                    ParentId = null,
                    title = "علل بازرسی صنفی",
                    ConstantValue = "INSPECTION_REASONS",
                    ChildMustBeShow = true,
                    Priority = 10,
                    CreateAt = now,
                    LastModifiedAt = now,
                    CustomerId = Guid.NewGuid(),
                    AllowDelete = false,
                    AllowUpdate = true,
                    Disabled = false,
                    hidden = false,
                    Version = Guid.NewGuid(),
                };
                db.Constants.Add(root);
                await db.SaveChangesAsync();
            }

            var children = await db.Constants
                .Where(c => !c.hidden && c.ParentId == root.Id)
                .ToListAsync();

            var activeCodes = Specs.Select(s => s.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var child in children)
            {
                if (string.IsNullOrWhiteSpace(child.ConstantValue) || !activeCodes.Contains(child.ConstantValue))
                {
                    if (!child.Disabled)
                    {
                        child.Disabled = true;
                        child.LastModifiedAt = now;
                    }
                }
            }

            foreach (var spec in Specs)
            {
                var existing = children.FirstOrDefault(c =>
                    string.Equals(c.ConstantValue, spec.Code, StringComparison.OrdinalIgnoreCase));

                if (existing != null)
                {
                    existing.title = spec.Title;
                    existing.Priority = spec.Priority;
                    existing.JsonData = spec.JsonData;
                    existing.Disabled = false;
                    existing.hidden = false;
                    existing.LastModifiedAt = now;
                }
                else
                {
                    db.Constants.Add(new Constant
                    {
                        Id = Guid.NewGuid(),
                        ParentId = root.Id,
                        title = spec.Title,
                        ConstantValue = spec.Code,
                        Priority = spec.Priority,
                        JsonData = spec.JsonData,
                        ChildMustBeShow = true,
                        CreateAt = now,
                        LastModifiedAt = now,
                        CustomerId = Guid.NewGuid(),
                        AllowDelete = true,
                        AllowUpdate = true,
                        Disabled = false,
                        hidden = false,
                        Version = Guid.NewGuid(),
                    });
                }
            }

            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to sync INSPECTION_REASONS constants at startup.");
        }
    }
}
