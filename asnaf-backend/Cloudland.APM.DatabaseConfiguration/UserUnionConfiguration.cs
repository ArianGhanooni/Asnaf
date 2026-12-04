using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class UserUnionConfiguration : BaseTableConfiguration<UserUnion, Guid>
{
    public override void Configure(EntityTypeBuilder<UserUnion> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblUserUnion");

        builder.HasIndex(x => x.BaseProfileId).IsUnique();

        builder.HasOne(x => x.BaseProfile)
            .WithOne(p => p.UserUnion)
            .HasForeignKey<UserUnion>(x => x.BaseProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Union)
            .WithMany(u => u.UserUnions)
            .HasForeignKey(x => x.UnionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

