using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class EmployeeCriterionScoreConfig : IEntityTypeConfiguration<EmployeeCriterionScore>
    {
        public void Configure(EntityTypeBuilder<EmployeeCriterionScore> builder)
        {
            builder.ToTable("EmployeeCriterionScores");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnName("id");

            builder.Property(x => x.PeriodId)
                .HasColumnName("period_id")
                .IsRequired();

            builder.Property(x => x.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            builder.Property(x => x.CriterionId)
                .HasColumnName("criterion_id")
                .IsRequired();

            builder.Property(x => x.IsMet)
                .HasColumnName("is_met")
                .IsRequired();

            builder.Property(x => x.SelfScore)
                .HasColumnName("self_score")
                .HasPrecision(10, 2)
                .HasDefaultValue(0)
                .IsRequired();

            builder.Property(x => x.SelfNote)
                .HasColumnName("self_note");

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

            builder.HasIndex(x => new { x.PeriodId, x.UserId, x.CriterionId })
                .IsUnique();

            builder.HasOne(x => x.Period)
                .WithMany(x => x.EmployeeCriterionScores)
                .HasForeignKey(x => x.PeriodId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.User)
                .WithMany(x => x.CriterionScores)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Criterion)
                .WithMany(x => x.EmployeeCriterionScores)
                .HasForeignKey(x => x.CriterionId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
