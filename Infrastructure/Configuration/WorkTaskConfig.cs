using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class WorkTaskConfig : IEntityTypeConfiguration<WorkTask>
    {
        public void Configure(EntityTypeBuilder<WorkTask> builder)
        {
            builder.ToTable("Tasks");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnName("id");

            builder.Property(x => x.PeriodId)
                .HasColumnName("period_id")
                .IsRequired();

            builder.Property(x => x.WorkTemplateId)
                .HasColumnName("work_template_id");

            builder.Property(x => x.AssignedBy)
                .HasColumnName("assigned_by")
                .IsRequired();

            builder.Property(x => x.AssigneeId)
                .HasColumnName("assignee_id")
                .IsRequired();

            builder.Property(x => x.Title)
                .HasColumnName("title")
                .HasMaxLength(500)
                .IsRequired();

            builder.Property(x => x.Description)
                .HasColumnName("description");

            builder.Property(x => x.ExpectedOutput)
                .HasColumnName("expected_output");

            builder.Property(x => x.WorkType)
                .HasColumnName("work_type")
                .HasConversion(
                    value => value.ToString(),
                    value => ParseWorkType(value))
                .IsRequired();

            builder.Property(x => x.AssignedDate)
                .HasColumnName("assigned_date")
                .IsRequired();

            builder.Property(x => x.DueDate)
                .HasColumnName("due_date")
                .IsRequired();

            builder.Property(x => x.CompletedDate)
                .HasColumnName("completed_date");

            builder.Property(x => x.BaseScore)
                .HasColumnName("base_score")
                .HasPrecision(10, 2)
                .IsRequired();

            builder.Property(x => x.DifficultyPercent)
                .HasColumnName("difficulty_percent")
                .HasPrecision(5, 2)
                .HasDefaultValue(100)
                .IsRequired();

            builder.Property(x => x.ProgressPercent)
                .HasColumnName("progress_percent")
                .HasPrecision(5, 2)
                .HasDefaultValue(0)
                .IsRequired();

            builder.Property(x => x.ResultDescription)
                .HasColumnName("result_description");

            builder.Property(x => x.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .HasDefaultValue(WorkTaskStatus.NEW)
                .IsRequired();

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

            builder.HasOne(x => x.Period)
                .WithMany(x => x.Tasks)
                .HasForeignKey(x => x.PeriodId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.WorkTemplate)
                .WithMany(x => x.Tasks)
                .HasForeignKey(x => x.WorkTemplateId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(x => x.Assigner)
                .WithMany(x => x.AssignedTasks)
                .HasForeignKey(x => x.AssignedBy)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Assignee)
                .WithMany(x => x.ReceivedTasks)
                .HasForeignKey(x => x.AssigneeId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        private static WorkType ParseWorkType(string value)
        {
            if (Enum.TryParse<WorkType>(value, true, out var workType))
            {
                return workType;
            }

            var normalizedValue = value.Trim().ToUpperInvariant();
            return normalizedValue switch
            {
                "THƯỜNG XUYÊN" or "THUONG XUYEN" or "THUONG_XUYEN" => WorkType.REGULAR,
                "ĐỘT XUẤT" or "DOT XUAT" or "DOT_XUAT" or "AD HOC" or "AD-HOC" => WorkType.AD_HOC,
                _ => throw new InvalidOperationException($"Cannot convert work type '{value}' to {nameof(WorkType)}.")
            };
        }
    }
}
