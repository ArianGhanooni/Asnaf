using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class ShopConfiguration : BaseTableConfiguration<Shop, Guid>
{
    public override void Configure(EntityTypeBuilder<Shop> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblShop");

        builder.Property(x => x.BusinessUnitName).HasMaxLength(200).IsRequired().IsUnicode();
        builder.Property(x => x.OperatorFirstName).HasMaxLength(100).IsRequired().IsUnicode();
        builder.Property(x => x.OperatorLastName).HasMaxLength(100).IsRequired().IsUnicode();
        builder.Property(x => x.OperatorNationalCode).HasMaxLength(10);
        builder.Property(x => x.OperatorBirthDate).HasColumnType("datetime2");
        builder.Property(x => x.OperatorPhoneNumber).HasMaxLength(20);
        builder.Property(x => x.BusinessUnitAddress).HasMaxLength(500).IsUnicode();
        builder.Property(x => x.CurrentStatus).HasMaxLength(50);
        builder.Property(x => x.SimbaTrackingCode).HasMaxLength(50);
        builder.Property(x => x.RiskLevel).HasMaxLength(20).HasDefaultValue("low");
        builder.Property(x => x.RiskActionRecommendation).HasMaxLength(300).IsUnicode();

        builder.Property(x => x.Latitude).HasPrecision(10, 7);
        builder.Property(x => x.Longitude).HasPrecision(10, 7);

        builder.HasOne(x => x.Union)
            .WithMany(u => u.Shops)
            .HasForeignKey(x => x.UnionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Mission)
            .WithMany(m => m.Shops)
            .HasForeignKey(x => x.MissionId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

