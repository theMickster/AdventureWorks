using AdventureWorks.Domain.Entities;
using AdventureWorks.Domain.Entities.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AdventureWorks.Infrastructure.Persistence.Configurations;

public class ProductModelProductDescriptionCultureConfiguration : IEntityTypeConfiguration<ProductModelProductDescriptionCulture>
{
    public void Configure(EntityTypeBuilder<ProductModelProductDescriptionCulture> builder)
    {
        builder.ToTable("ProductModelProductDescriptionCulture", "Production");

        builder.HasKey(a => new { a.ProductModelId, a.ProductDescriptionId, a.CultureId });

        builder.HasOne(a => a.ProductModel)
            .WithMany(b => b.ProductModelProductDescriptionCulture)
            .HasForeignKey(a => a.ProductModelId);

        builder.HasOne(a => a.ProductDescription)
            .WithMany(b => b.ProductModelProductDescriptionCulture)
            .HasForeignKey(a => a.ProductDescriptionId);

    }
}