using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class CommonCriterionConfig : IEntityTypeConfiguration<CommonCriterion>
    {
        public void Configure(EntityTypeBuilder<CommonCriterion> builder)
        {
            builder.ToTable("CommonCriteria");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnName("id");

            builder.Property(x => x.OrganizationId)
                .HasColumnName("organization_id")
                .IsRequired();

            builder.Property(x => x.ParentId)
                .HasColumnName("parent_id");

            builder.Property(x => x.Code)
                .HasColumnName("code")
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.Content)
                .HasColumnName("content")
                .IsRequired()
                .HasMaxLength(1000);

            builder.Property(x => x.MaxScore)
                .HasColumnName("max_score")
                .HasPrecision(10, 2)
                .IsRequired();

            builder.Property(x => x.CriterionType)
                .HasColumnName("criterion_type")
                .HasConversion<string>()
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.SortOrder)
                .HasColumnName("sort_order")
                .IsRequired()
                .HasDefaultValue(0);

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

            builder.HasIndex(x => new { x.OrganizationId, x.Code })
                .IsUnique();

            builder.HasOne(x => x.Organization)
                .WithMany(x => x.CommonCriteria)
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Parent)
                .WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
