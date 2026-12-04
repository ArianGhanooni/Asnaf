using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class UserAdminConfiguration : BaseTableConfiguration<UserAdmin, Guid>
{
    public override void Configure(EntityTypeBuilder<UserAdmin> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblUserAdmin");

        builder.HasIndex(x => x.BaseProfileId).IsUnique();

        builder.HasOne(x => x.BaseProfile)
            .WithOne(p => p.UserAdmin)
            .HasForeignKey<UserAdmin>(x => x.BaseProfileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

