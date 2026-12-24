using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration;

public class RouteConfig : IEntityTypeConfiguration<Route>
{
    public void Configure(EntityTypeBuilder<Route> builder)
    {
        builder.ToTable("Routes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RouteCode)
            .HasColumnName("route_code")
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.RouteName)
            .HasColumnName("route_name")
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.CreatedDate)
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.ModifiedDate)
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.RouteCode)
            .IsUnique();
    }
}
