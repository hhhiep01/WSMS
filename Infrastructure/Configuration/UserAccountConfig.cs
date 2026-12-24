using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration
{
    public class UserAccountConfig : IEntityTypeConfiguration<UserAccount>
    {
        public void Configure(EntityTypeBuilder<UserAccount> builder)
        {
            builder.ToTable("Users");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Email)
                .IsRequired()
                .HasMaxLength(255);

            builder.HasIndex(x => x.Email)
                .IsUnique();

            builder.Property(x => x.FullName)
                .HasMaxLength(100);

            builder.Property(x => x.MustChangePassword)
                .HasColumnName("must_change_password")
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(x => x.PasswordChangedAt)
                .HasColumnName("password_changed_at")
                .HasColumnType("timestamp with time zone");

            builder.Property(x => x.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(true)
                .IsRequired();

            builder.Property(x => x.LastLoginAt)
                .HasColumnName("last_login_at")
                .HasColumnType("timestamp with time zone");

            builder.Property(x => x.CreatedDate)
                .HasColumnType("timestamp with time zone");

            builder.Property(x => x.ModifiedDate)
                .HasColumnType("timestamp with time zone");

            builder.Property(x => x.TokenVersion)
                .HasColumnName("token_version")
                .HasDefaultValue(0)
                .IsConcurrencyToken()
                .IsRequired();

            builder.HasIndex(x => x.RoleId);
        }
    }
}
