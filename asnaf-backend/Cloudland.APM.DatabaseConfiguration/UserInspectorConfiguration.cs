using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class UserInspectorConfiguration : BaseTableConfiguration<UserInspector, Guid>
{
    public override void Configure(EntityTypeBuilder<UserInspector> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblUserInspector");

        builder.Property(x => x.LastLatitude).IsRequired(false);
        builder.Property(x => x.LastLongitude).IsRequired(false);
        builder.Property(x => x.LastLocationAt).IsRequired(false);

        builder.HasIndex(x => x.BaseProfileId).IsUnique();

        builder.HasOne(x => x.BaseProfile)
            .WithOne(p => p.UserInspector)
            .HasForeignKey<UserInspector>(x => x.BaseProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Union)
            .WithMany(u => u.UserInspectors)
            .HasForeignKey(x => x.UnionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

