using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configuration;

public class AssetConfig : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        builder.ToTable("Assets");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RouteId)
            .HasColumnName("route_id")
            .IsRequired();

        builder.Property(x => x.AssetTypeId)
            .HasColumnName("asset_type_id");

        builder.Property(x => x.SourceCode)
            .HasColumnName("source_code")
            .HasMaxLength(150);

        builder.Property(x => x.AssetName)
            .HasColumnName("asset_name")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(x => x.ManagementSymbol)
            .HasColumnName("management_symbol")
            .HasMaxLength(100);

        builder.Property(x => x.QcvnCode)
            .HasColumnName("qcvn_code")
            .HasMaxLength(150);

        builder.Property(x => x.GisChainage)
            .HasColumnName("gis_chainage")
            .HasMaxLength(100);

        builder.Property(x => x.GisBank)
            .HasColumnName("gis_bank")
            .HasMaxLength(50);

        builder.Property(x => x.GisX)
            .HasColumnName("gis_x")
            .HasPrecision(18, 6);

        builder.Property(x => x.GisY)
            .HasColumnName("gis_y")
            .HasPrecision(18, 6);

        builder.Property(x => x.PortcoastChainage)
            .HasColumnName("portcoast_chainage")
            .HasMaxLength(100);

        builder.Property(x => x.PortcoastBank)
            .HasColumnName("portcoast_bank")
            .HasMaxLength(50);

        builder.Property(x => x.PortcoastX)
            .HasColumnName("portcoast_x")
            .HasPrecision(18, 6);

        builder.Property(x => x.PortcoastY)
            .HasColumnName("portcoast_y")
            .HasPrecision(18, 6);

        builder.Property(x => x.Note)
            .HasColumnName("note")
            .HasColumnType("text");

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.CreatedDate)
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.ModifiedDate)
            .HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.Route)
            .WithMany()
            .HasForeignKey(x => x.RouteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AssetType)
            .WithMany()
            .HasForeignKey(x => x.AssetTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.RouteId, x.SourceCode });
        builder.HasIndex(x => new { x.RouteId, x.AssetName });
    }
}
