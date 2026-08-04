using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class EvaluationPeriodConfig : IEntityTypeConfiguration<EvaluationPeriod>
    {
        public void Configure(EntityTypeBuilder<EvaluationPeriod> builder)
        {
            builder.ToTable("EvaluationPeriods");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnName("id");

            builder.Property(x => x.OrganizationId)
                .HasColumnName("organization_id")
                .IsRequired();

            builder.Property(x => x.Name)
                .HasColumnName("name")
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(x => x.PeriodType)
                .HasColumnName("period_type")
                .HasConversion<string>()
                .IsRequired();

            builder.Property(x => x.StartDate)
                .HasColumnName("start_date")
                .IsRequired();

            builder.Property(x => x.EndDate)
                .HasColumnName("end_date")
                .IsRequired();

            builder.Property(x => x.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .IsRequired()
                .HasDefaultValue(PeriodStatus.DRAFT);

            builder.Property(x => x.IsDeleted)
                .HasColumnName("is_deleted")
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(x => x.CreatedDate)
                .HasColumnName("created_at")
                .IsRequired();

            builder.Property(x => x.ModifiedDate)
                .HasColumnName("updated_at");

            builder.Property(x => x.CreatedBy)
                .HasColumnName("created_by");

            builder.Property(x => x.ModifiedBy)
                .HasColumnName("modified_by");

            builder.HasIndex(x => new { x.OrganizationId, x.Name })
                .IsUnique();

            builder.HasOne(x => x.Organization)
                .WithMany(x => x.EvaluationPeriods)
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
