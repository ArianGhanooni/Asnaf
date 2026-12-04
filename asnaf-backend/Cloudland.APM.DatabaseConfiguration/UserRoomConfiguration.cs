using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class UserRoomConfiguration : BaseTableConfiguration<UserRoom, Guid>
{
    public override void Configure(EntityTypeBuilder<UserRoom> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblUserRoom");

        builder.HasIndex(x => x.BaseProfileId).IsUnique();

        builder.Property(x => x.LastLatitude).IsRequired(false);
        builder.Property(x => x.LastLongitude).IsRequired(false);
        builder.Property(x => x.LastLocationAt).IsRequired(false);

        builder.HasOne(x => x.BaseProfile)
            .WithOne(p => p.UserRoom)
            .HasForeignKey<UserRoom>(x => x.BaseProfileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

