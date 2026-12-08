using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rahkar.Domain.Entities;

namespace Rahkar.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("Products");
        b.HasIndex(x => x.Code);
        b.HasIndex(x => x.ProductCategoryId);
        b.Property(x => x.Title).HasMaxLength(256).IsRequired();
        b.Property(x => x.Code).HasMaxLength(64);
        b.Property(x => x.Brand).HasMaxLength(128);
        b.Property(x => x.Price).HasPrecision(18, 0);
        b.HasOne(x => x.ProductCategory).WithMany().HasForeignKey(x => x.ProductCategoryId);
        b.HasMany(x => x.Media).WithOne(x => x.Product).HasForeignKey(x => x.ProductId);
        b.HasMany(x => x.AttributeValues).WithOne(x => x.Product).HasForeignKey(x => x.ProductId);
    }
}

public class ProductMediaConfiguration : IEntityTypeConfiguration<ProductMedia>
{
    public void Configure(EntityTypeBuilder<ProductMedia> b)
    {
        b.ToTable("ProductMedia");
        b.Property(x => x.Url).HasMaxLength(1024).IsRequired();
        b.Property(x => x.MediaType).HasMaxLength(32);
        b.HasIndex(x => x.ProductId);
    }
}

public class ProductAttributeDefinitionConfiguration : IEntityTypeConfiguration<ProductAttributeDefinition>
{
    public void Configure(EntityTypeBuilder<ProductAttributeDefinition> b)
    {
        b.ToTable("ProductAttributeDefinitions");
        b.Property(x => x.Code).HasMaxLength(64).IsRequired();
        b.Property(x => x.Title).HasMaxLength(256).IsRequired();
        b.Property(x => x.LookupTableName).HasMaxLength(128);
        b.Property(x => x.LookupDataMember).HasMaxLength(64);
        b.Property(x => x.LookupDisplayMember).HasMaxLength(64);
        b.Property(x => x.Unit).HasMaxLength(32);
        b.HasIndex(x => new { x.ProductCategoryId, x.Code });
        b.HasIndex(x => x.IsFilterable);
        b.HasOne(x => x.ProductCategory).WithMany().HasForeignKey(x => x.ProductCategoryId).OnDelete(DeleteBehavior.SetNull);
        b.Property(x => x.MinValue).HasPrecision(18, 4);
        b.Property(x => x.MaxValue).HasPrecision(18, 4);
    }
}

public class ProductAttributeValueConfiguration : IEntityTypeConfiguration<ProductAttributeValue>
{
    public void Configure(EntityTypeBuilder<ProductAttributeValue> b)
    {
        b.ToTable("ProductAttributeValues");
        b.HasIndex(x => new { x.ProductId, x.AttributeDefinitionId }).IsUnique();
        b.HasIndex(x => x.ValueNumber);
        b.HasIndex(x => x.ValueText);
        b.Property(x => x.ValueNumber).HasPrecision(18, 4);
        b.Property(x => x.ValueText).HasMaxLength(512);
        b.Property(x => x.ValueLookupKey).HasMaxLength(128);
        b.HasOne(x => x.AttributeDefinition).WithMany(x => x.Values).HasForeignKey(x => x.AttributeDefinitionId);
    }
}
