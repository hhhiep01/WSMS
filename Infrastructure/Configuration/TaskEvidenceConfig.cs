using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class TaskEvidenceConfig : IEntityTypeConfiguration<TaskEvidence>
    {
        public void Configure(EntityTypeBuilder<TaskEvidence> builder)
        {
            builder.ToTable("TaskEvidences");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnName("id");

            builder.Property(x => x.TaskId)
                .HasColumnName("task_id")
                .IsRequired();

            builder.Property(x => x.EvidenceType)
                .HasColumnName("evidence_type")
                .HasConversion<string>()
                .IsRequired();

            builder.Property(x => x.DocumentNumber)
                .HasColumnName("document_number")
                .HasMaxLength(255);

            builder.Property(x => x.DocumentDate)
                .HasColumnName("document_date");

            builder.Property(x => x.Description)
                .HasColumnName("description");

            builder.Property(x => x.FileName)
                .HasColumnName("file_name")
                .HasMaxLength(500);

            builder.Property(x => x.FileUrl)
                .HasColumnName("file_url");

            builder.Property(x => x.ContentType)
                .HasColumnName("content_type")
                .HasMaxLength(255);

            builder.Property(x => x.FileSize)
                .HasColumnName("file_size");

            builder.Property(x => x.UploadedBy)
                .HasColumnName("uploaded_by")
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

            builder.HasIndex(x => x.TaskId);
            builder.HasIndex(x => x.UploadedBy);

            builder.HasOne(x => x.Task)
                .WithMany(x => x.Evidences)
                .HasForeignKey(x => x.TaskId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Uploader)
                .WithMany(x => x.UploadedEvidences)
                .HasForeignKey(x => x.UploadedBy)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
