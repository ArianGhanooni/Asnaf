using Cloudland.Asnaf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cloudland.APM.DatabaseConfiguration;

public sealed class TransactionConfiguration : BaseTableConfiguration<Transaction, Guid>
{
    public override void Configure(EntityTypeBuilder<Transaction> builder)
    {
        base.Configure(builder);
        builder.ToTable("tblTransaction");

        builder.Property(x => x.PaymentCode).HasMaxLength(100).IsRequired();

        builder.HasOne(x => x.Mission)
            .WithMany(m => m.Transactions)
            .HasForeignKey(x => x.MissionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

