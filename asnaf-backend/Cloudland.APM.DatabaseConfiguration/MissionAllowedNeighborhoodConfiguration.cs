using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class MissionAllowedNeighborhoodConfiguration : BaseTableConfiguration<MissionAllowedNeighborhood, Guid>
{
    public override void Configure(EntityTypeBuilder<MissionAllowedNeighborhood> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblMissionAllowedNeighborhood");

        builder.HasOne(x => x.Mission)
            .WithMany(m => m.AllowedNeighborhoods)
            .HasForeignKey(x => x.MissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.NeighborhoodConstantId)
            .IsRequired();

        builder.HasIndex(x => x.NeighborhoodConstantId);
    }
}

