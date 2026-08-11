using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class EmployeePeriodResultConfig : IEntityTypeConfiguration<EmployeePeriodResult>
    {
        public void Configure(EntityTypeBuilder<EmployeePeriodResult> builder)
        {
            builder.ToTable("EmployeePeriodResults");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnName("id");

            builder.Property(x => x.PeriodId)
                .HasColumnName("period_id")
                .IsRequired();

            builder.Property(x => x.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            builder.Property(x => x.CommonScore)
                .HasColumnName("common_score")
                .HasPrecision(18, 6)
                .HasDefaultValue(0)
                .IsRequired();

            builder.Property(x => x.TaskScore)
                .HasColumnName("task_score")
                .HasPrecision(18, 6)
                .HasDefaultValue(0)
                .IsRequired();

            builder.Property(x => x.TotalScore)
                .HasColumnName("total_score")
                .HasPrecision(18, 6)
                .HasDefaultValue(0)
                .IsRequired();

            builder.Property(x => x.SelfProposedRating)
                .HasColumnName("self_proposed_rating")
                .HasConversion(
                    value => value.HasValue ? value.Value.ToString() : null,
                    value => string.IsNullOrWhiteSpace(value)
                        ? null
                        : Enum.Parse<PerformanceRating>(value, true))
                .HasMaxLength(30);

            builder.Property(x => x.ManagerScore)
                .HasColumnName("manager_score")
                .HasPrecision(18, 6);

            builder.Property(x => x.ManagerProposedRating)
                .HasColumnName("manager_proposed_rating")
                .HasConversion(
                    value => value.HasValue ? value.Value.ToString() : null,
                    value => string.IsNullOrWhiteSpace(value)
                        ? null
                        : Enum.Parse<PerformanceRating>(value, true))
                .HasMaxLength(30);

            builder.Property(x => x.KeyTaskAssessment)
                .HasColumnName("key_task_assessment");

            builder.Property(x => x.ReviewedBy)
                .HasColumnName("reviewed_by");

            builder.Property(x => x.ReviewedAt)
                .HasColumnName("reviewed_at");

            builder.Property(x => x.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .HasMaxLength(30)
                .HasDefaultValue(EmployeeEvaluationStatus.DRAFT)
                .IsRequired();

            builder.Property(x => x.SubmittedAt)
                .HasColumnName("submitted_at");

            builder.Property(x => x.IsDeleted)
                .HasColumnName("is_deleted")
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(x => x.CreatedDate)
                .HasColumnName("created_at")
                .IsRequired();

            builder.Property(x => x.ModifiedDate)
                .HasColumnName("updated_at");

            builder.Property(x => x.CreatedBy)
                .HasColumnName("created_by");

            builder.Property(x => x.ModifiedBy)
                .HasColumnName("modified_by");

            builder.HasIndex(x => new { x.PeriodId, x.UserId })
                .IsUnique();

            builder.HasOne(x => x.Period)
                .WithMany(x => x.EmployeePeriodResults)
                .HasForeignKey(x => x.PeriodId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.User)
                .WithMany(x => x.PeriodResults)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Reviewer)
                .WithMany(x => x.ReviewedPeriodResults)
                .HasForeignKey(x => x.ReviewedBy)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
