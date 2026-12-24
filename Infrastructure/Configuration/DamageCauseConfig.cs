using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration;

public class DamageCauseConfig : IEntityTypeConfiguration<DamageCause>
{
    public void Configure(EntityTypeBuilder<DamageCause> builder)
    {
        builder.ToTable("DamageCauses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CauseCode).HasColumnName("cause_code").HasMaxLength(100);
        builder.Property(x => x.CauseName).HasColumnName("cause_name").HasMaxLength(255).IsRequired();
        builder.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.CreatedDate).HasColumnType("timestamp with time zone");
        builder.Property(x => x.ModifiedDate).HasColumnType("timestamp with time zone");
        builder.HasIndex(x => x.CauseCode).IsUnique();
    }
}
