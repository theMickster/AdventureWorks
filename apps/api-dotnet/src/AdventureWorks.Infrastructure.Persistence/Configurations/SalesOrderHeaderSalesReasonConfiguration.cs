using AdventureWorks.Domain.Entities;
using AdventureWorks.Domain.Entities.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AdventureWorks.Infrastructure.Persistence.Configurations;

public class SalesOrderHeaderSalesReasonConfiguration : IEntityTypeConfiguration<SalesOrderHeaderSalesReason>
{
    public void Configure(EntityTypeBuilder<SalesOrderHeaderSalesReason> builder)
    {
        builder.ToTable("SalesOrderHeaderSalesReason", "Sales");

        builder.HasKey(a => new { a.SalesOrderId, a.SalesReasonId });

        builder.HasOne(a => a.SalesOrder)
            .WithMany(b => b.SalesOrderHeaderSalesReasons)
            .HasForeignKey(a => a.SalesOrderId);

        builder.HasOne(a => a.SalesReason)
            .WithMany(b => b.SalesOrderHeaderSalesReason)
            .HasForeignKey(a => a.SalesReasonId);

    }
}