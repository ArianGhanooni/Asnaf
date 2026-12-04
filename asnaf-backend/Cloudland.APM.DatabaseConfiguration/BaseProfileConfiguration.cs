using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class BaseProfileConfiguration : BaseTableConfiguration<BaseProfile, Guid>
{
    public override void Configure(EntityTypeBuilder<BaseProfile> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblBaseProfile");

        builder.HasIndex(x => x.NationalCode).IsUnique();
        builder.HasIndex(x => x.FusionUserId).IsUnique();

        builder.Property(x => x.NationalCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired().IsUnicode();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired().IsUnicode();
        builder.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.AvatarUrl).HasMaxLength(500);
    }
}

