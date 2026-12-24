using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration;

public class RepairActionConfig : IEntityTypeConfiguration<RepairAction>
{
    public void Configure(EntityTypeBuilder<RepairAction> builder)
    {
        builder.ToTable("RepairActions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.AssetTypeId)
            .HasColumnName("asset_type_id");

        builder.Property(x => x.ActionCode)
            .HasColumnName("action_code")
            .HasMaxLength(100);

        builder.Property(x => x.ActionName)
            .HasColumnName("action_name")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.DefaultUnit)
            .HasColumnName("default_unit")
            .HasMaxLength(50);

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.CreatedDate)
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.ModifiedDate)
            .HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.AssetType)
            .WithMany()
            .HasForeignKey(x => x.AssetTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.ActionCode)
            .IsUnique();
        builder.HasIndex(x => x.AssetTypeId);
    }
}
