using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration;

public class ComponentTypeConfig : IEntityTypeConfiguration<ComponentType>
{
    public void Configure(EntityTypeBuilder<ComponentType> builder)
    {
        builder.ToTable("ComponentTypes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ComponentGroup)
            .HasColumnName("component_group")
            .HasMaxLength(100);

        builder.Property(x => x.ComponentName)
            .HasColumnName("component_name")
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.Specification)
            .HasColumnName("specification")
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

        builder.HasIndex(x => new { x.ComponentName, x.Specification })
            .IsUnique()
            .AreNullsDistinct(false);
    }
}
