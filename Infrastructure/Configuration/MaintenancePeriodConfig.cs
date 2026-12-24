using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration;

public class MaintenancePeriodConfig : IEntityTypeConfiguration<MaintenancePeriod>
{
    public void Configure(EntityTypeBuilder<MaintenancePeriod> builder)
    {
        builder.ToTable("MaintenancePeriods", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_MaintenancePeriods_Quarter",
                "quarter BETWEEN 1 AND 4");
            tableBuilder.HasCheckConstraint(
                "CK_MaintenancePeriods_Status",
                "status IN ('OPEN', 'LOCKED')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Year)
            .HasColumnName("year")
            .IsRequired();

        builder.Property(x => x.Quarter)
            .HasColumnName("quarter")
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasMaxLength(10)
            .HasDefaultValue(MaintenancePeriodStatuses.Open)
            .IsRequired();

        builder.Property(x => x.Note)
            .HasColumnName("note")
            .HasColumnType("text");

        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by")
            .IsRequired();

        builder.Property(x => x.CreatedDate)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(x => x.ModifiedBy)
            .HasColumnName("modified_by");

        builder.Property(x => x.ModifiedDate)
            .HasColumnName("modified_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false)
            .IsRequired();

        builder.HasOne(x => x.CreatedByAccount)
            .WithMany()
            .HasForeignKey(x => x.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        builder.HasIndex(x => new { x.Year, x.Quarter })
            .IsUnique();
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.CreatedBy);
    }
}
