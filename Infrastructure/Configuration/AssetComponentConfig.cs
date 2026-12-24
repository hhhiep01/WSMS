using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration;

public class AssetComponentConfig : IEntityTypeConfiguration<AssetComponent>
{
    public void Configure(EntityTypeBuilder<AssetComponent> builder)
    {
        builder.ToTable("AssetComponents");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.AssetId)
            .HasColumnName("asset_id")
            .IsRequired();

        builder.Property(x => x.ComponentTypeId)
            .HasColumnName("component_type_id")
            .IsRequired();

        builder.Property(x => x.Quantity)
            .HasColumnName("quantity")
            .HasPrecision(18, 3)
            .IsRequired();

        builder.Property(x => x.Note)
            .HasColumnName("note")
            .HasColumnType("text");

        builder.Property(x => x.CreatedDate)
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.ModifiedDate)
            .HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.Asset)
            .WithMany()
            .HasForeignKey(x => x.AssetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ComponentType)
            .WithMany()
            .HasForeignKey(x => x.ComponentTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.AssetId, x.ComponentTypeId })
            .IsUnique();
    }
}
