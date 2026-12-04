using Cloudland.APM.DataBaseContext;
using Cloudland.APM.Models.Configuration;
using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;

Console.WriteLine("=== Seeding Admin User into Asnaf DB ===");

EnvLoader.Load();

var factory = new DesignTimeDbContextFactory();
using var db = factory.CreateDbContext(args);

try
{
    var fusionUserId = Guid.Parse("b134f643-eeb1-43d0-9c0a-2c55f0eb48b4");
    var existingProfile = await db.BaseProfiles
        .Include(b => b.UserAdmin)
        .FirstOrDefaultAsync(b => b.FusionUserId == fusionUserId || b.NationalCode == "1741234567");

    if (existingProfile == null)
    {
        var profileId = Guid.NewGuid();
        var now = DateTime.Now;
        var profile = new BaseProfile
        {
            Id = profileId,
            FusionUserId = fusionUserId,
            NationalCode = "1741234567",
            FirstName = "آرین",
            LastName = "قانونی",
            PhoneNumber = "09222839410",
            title = "آرین قانونی",
            CreateAt = now,
            LastModifiedAt = now,
            UserCreated = fusionUserId,
            LastModifiedUser = fusionUserId,
            CustomerId = Guid.NewGuid(),
            AllowDelete = false,
            AllowUpdate = true,
            Disabled = false,
            hidden = false,
            Version = Guid.NewGuid()
        };
        await db.BaseProfiles.AddAsync(profile);

        var admin = new UserAdmin
        {
            Id = Guid.NewGuid(),
            BaseProfileId = profileId,
            title = "مدیر ارشد سامانه",
            CreateAt = now,
            LastModifiedAt = now,
            UserCreated = fusionUserId,
            LastModifiedUser = fusionUserId,
            CustomerId = profile.CustomerId,
            AllowDelete = false,
            AllowUpdate = true,
            Disabled = false,
            hidden = false,
            Version = Guid.NewGuid()
        };
        await db.UserAdmins.AddAsync(admin);

        await db.SaveChangesAsync();
        Console.WriteLine($"[SUCCESS] Seeded BaseProfile {profileId} and UserAdmin {admin.Id}");
    }
    else
    {
        Console.WriteLine($"[INFO] BaseProfile already exists: ID {existingProfile.Id}, Name {existingProfile.FirstName} {existingProfile.LastName}");
        if (existingProfile.UserAdmin == null)
        {
            var now = DateTime.Now;
            var admin = new UserAdmin
            {
                Id = Guid.NewGuid(),
                BaseProfileId = existingProfile.Id,
                title = "مدیر ارشد سامانه",
                CreateAt = now,
                LastModifiedAt = now,
                UserCreated = fusionUserId,
                LastModifiedUser = fusionUserId,
                CustomerId = existingProfile.CustomerId,
                AllowDelete = false,
                AllowUpdate = true,
                Disabled = false,
                hidden = false,
                Version = Guid.NewGuid()
            };
            await db.UserAdmins.AddAsync(admin);
            await db.SaveChangesAsync();
            Console.WriteLine($"[SUCCESS] Seeded UserAdmin {admin.Id} for existing profile");
        }
    }

    var baseProfilesCount = await db.BaseProfiles.CountAsync();
    var userAdminsCount = await db.UserAdmins.CountAsync();
    Console.WriteLine($"Verified Database Counts -> tblBaseProfile: {baseProfilesCount}, tblUserAdmin: {userAdminsCount}");
}
catch (Exception ex)
{
    Console.WriteLine($"[ERROR] {ex.Message}");
    if (ex.InnerException != null)
        Console.WriteLine($"[INNER] {ex.InnerException.Message}");
}
