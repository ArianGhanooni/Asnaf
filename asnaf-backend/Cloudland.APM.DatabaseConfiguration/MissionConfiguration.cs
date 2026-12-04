using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class MissionConfiguration : BaseTableConfiguration<Mission, Guid>
{
    public override void Configure(EntityTypeBuilder<Mission> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblMission");

        builder.Property(x => x.MissionDate).IsRequired(false);

        builder.HasOne(x => x.BaseProfile)
            .WithMany(p => p.Missions)
            .HasForeignKey(x => x.BaseProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Shops)
            .WithOne(s => s.Mission)
            .HasForeignKey(s => s.MissionId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(x => x.AllowedNeighborhoods)
            .WithOne(an => an.Mission)
            .HasForeignKey(an => an.MissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Union)
            .WithMany(u => u.Missions)
            .HasForeignKey(x => x.UnionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ParentMission)
            .WithMany(m => m.ChildMissions)
            .HasForeignKey(x => x.ParentMissionId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
