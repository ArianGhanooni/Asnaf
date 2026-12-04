using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class UnionConfiguration : BaseTableConfiguration<Union, Guid>
{
    public override void Configure(EntityTypeBuilder<Union> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblUnion");

        builder.Property(x => x.OfficialName).HasMaxLength(200).IsRequired().IsUnicode();
        builder.Property(x => x.PresidentName).HasMaxLength(100).IsUnicode();
        builder.Property(x => x.PhoneNumber).HasMaxLength(20);
        builder.Property(x => x.Address).HasMaxLength(500).IsUnicode();
    }
}
