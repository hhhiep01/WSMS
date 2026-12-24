using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration;

public class AssetTypeConfig : IEntityTypeConfiguration<AssetType>
{
    public void Configure(EntityTypeBuilder<AssetType> builder)
    {
        builder.ToTable("AssetTypes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TypeCode)
            .HasColumnName("type_code")
            .HasMaxLength(50);

        builder.Property(x => x.TypeName)
            .HasColumnName("type_name")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.CreatedDate)
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.ModifiedDate)
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.TypeCode)
            .IsUnique();
    }
}
