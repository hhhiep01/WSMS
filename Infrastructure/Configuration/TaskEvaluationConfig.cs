using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class TaskEvaluationConfig : IEntityTypeConfiguration<TaskEvaluation>
    {
        public void Configure(EntityTypeBuilder<TaskEvaluation> builder)
        {
            builder.ToTable("TaskEvaluations");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnName("id");

            builder.Property(x => x.TaskId)
                .HasColumnName("task_id")
                .IsRequired();

            builder.Property(x => x.EvaluatorId)
                .HasColumnName("evaluator_id")
                .IsRequired();

            builder.Property(x => x.EvaluationRound)
                .HasColumnName("evaluation_round")
                .IsRequired();

            builder.Property(x => x.ProgressPercent)
                .HasColumnName("progress_percent")
                .HasPrecision(5, 2)
                .IsRequired();

            builder.Property(x => x.QualityPercent)
                .HasColumnName("quality_percent")
                .HasPrecision(5, 2)
                .IsRequired();

            builder.Property(x => x.ActualScore)
                .HasColumnName("actual_score")
                .HasPrecision(18, 6)
                .IsRequired();

            builder.Property(x => x.ConvertedScore)
                .HasColumnName("converted_score")
                .HasPrecision(18, 6)
                .IsRequired();

            builder.Property(x => x.Decision)
                .HasColumnName("decision")
                .HasConversion<string>()
                .IsRequired();

            builder.Property(x => x.Comment)
                .HasColumnName("comment");

            builder.Property(x => x.IsFinal)
                .HasColumnName("is_final")
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(x => x.EvaluatedAt)
                .HasColumnName("evaluated_at")
                .IsRequired();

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

            builder.HasIndex(x => new { x.TaskId, x.EvaluationRound })
                .IsUnique()
                .HasDatabaseName("UX_TaskEvaluations_task_id_evaluation_round");

            builder.HasIndex(x => x.EvaluatorId);

            builder.HasOne(x => x.Task)
                .WithMany(x => x.Evaluations)
                .HasForeignKey(x => x.TaskId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Evaluator)
                .WithMany(x => x.PerformedEvaluations)
                .HasForeignKey(x => x.EvaluatorId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
