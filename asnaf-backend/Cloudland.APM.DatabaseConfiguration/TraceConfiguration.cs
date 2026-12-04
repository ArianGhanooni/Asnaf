using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class TraceConfiguration : BaseTableConfiguration<Trace, Guid>
{
    public override void Configure(EntityTypeBuilder<Trace> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblTrace");

        builder.Property(x => x.MissionStatus).HasMaxLength(50).IsRequired();
        builder.Property(x => x.MissionStatusConstantId).IsRequired(false);

        builder.HasOne(x => x.Mission)
            .WithMany(m => m.Traces)
            .HasForeignKey(x => x.MissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
