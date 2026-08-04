using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class WorkTemplateConfig : IEntityTypeConfiguration<WorkTemplate>
    {
        public void Configure(EntityTypeBuilder<WorkTemplate> builder)
        {
            builder.ToTable("WorkTemplates");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnName("id");

            builder.Property(x => x.WorkCategoryId)
                .HasColumnName("work_category_id")
                .IsRequired();

            builder.Property(x => x.Name)
                .HasColumnName("name")
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(x => x.ExpectedOutput)
                .HasColumnName("expected_output");

            builder.Property(x => x.StandardDeadline)
                .HasColumnName("standard_deadline")
                .HasMaxLength(255);

            builder.Property(x => x.WorkType)
                .HasColumnName("work_type")
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.BaseScore)
                .HasColumnName("base_score")
                .HasPrecision(10, 2)
                .IsRequired();

            builder.Property(x => x.DifficultyPercent)
                .HasColumnName("difficulty_percent")
                .HasPrecision(5, 2)
                .IsRequired()
                .HasDefaultValue(100);

            builder.Property(x => x.EvidenceRequirement)
                .HasColumnName("evidence_requirement");

            builder.Property(x => x.IsActive)
                .HasColumnName("is_active")
                .IsRequired()
                .HasDefaultValue(true);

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

            builder.HasIndex(x => new { x.WorkCategoryId, x.Name })
                .IsUnique();

            builder.HasOne(x => x.WorkCategory)
                .WithMany(x => x.WorkTemplates)
                .HasForeignKey(x => x.WorkCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
