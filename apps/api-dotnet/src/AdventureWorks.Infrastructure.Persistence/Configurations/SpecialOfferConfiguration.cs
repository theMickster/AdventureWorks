using AdventureWorks.Domain.Entities;
using AdventureWorks.Domain.Entities.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AdventureWorks.Infrastructure.Persistence.Configurations;

public class SpecialOfferConfiguration : IEntityTypeConfiguration<SpecialOffer>
{
    public void Configure(EntityTypeBuilder<SpecialOffer> builder)
    {
        builder.ToTable("SpecialOffer", "Sales");

        builder.HasKey(a => a.SpecialOfferId);

        // The EF default, decimal(18,2), would round a discount of 0.125 to 0.13 on save.
        builder.Property(a => a.DiscountPct).HasColumnType("smallmoney");
    }
}