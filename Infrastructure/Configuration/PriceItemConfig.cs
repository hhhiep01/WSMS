using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration;

public class PriceItemConfig : IEntityTypeConfiguration<PriceItem>
{
    public void Configure(EntityTypeBuilder<PriceItem> builder)
    {
        builder.ToTable("PriceItems");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RepairActionId)
            .HasColumnName("repair_action_id")
            .IsRequired();

        builder.Property(x => x.Year)
            .HasColumnName("year")
            .IsRequired();

        builder.Property(x => x.Unit)
            .HasColumnName("unit")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.UnitPrice)
            .HasColumnName("unit_price")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.Note)
            .HasColumnName("note")
            .HasColumnType("text");

        builder.Property(x => x.CreatedDate)
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.ModifiedDate)
            .HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.RepairAction)
            .WithMany()
            .HasForeignKey(x => x.RepairActionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.RepairActionId, x.Year })
            .IsUnique();
        builder.HasIndex(x => x.Year);
    }
}
