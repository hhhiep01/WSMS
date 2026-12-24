using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Infrastructure.Configuration;

public class RepairRecordConfig : IEntityTypeConfiguration<RepairRecord>
{
    public void Configure(EntityTypeBuilder<RepairRecord> builder)
    {
        builder.ToTable("RepairRecords", table =>
        {
            table.HasCheckConstraint("CK_RepairRecords_Quantity", "quantity > 0");
            table.HasCheckConstraint("CK_RepairRecords_UnitPrice", "unit_price_snapshot >= 0");
            table.HasCheckConstraint("CK_RepairRecords_Amount", "amount_snapshot >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PeriodId).HasColumnName("period_id");
        builder.Property(x => x.AssetId).HasColumnName("asset_id");
        builder.Property(x => x.RepairActionId).HasColumnName("repair_action_id");
        builder.Property(x => x.ComponentTypeId).HasColumnName("component_type_id");
        builder.Property(x => x.PriceItemId).HasColumnName("price_item_id");
        builder.Property(x => x.DocumentId).HasColumnName("document_id");
        builder.Property(x => x.Cause).HasColumnName("cause").HasColumnType("text");
        builder.Property(x => x.DamageCauseId).HasColumnName("damage_cause_id");
        builder.HasOne(x => x.DamageCause).WithMany().HasForeignKey(x => x.DamageCauseId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Quantity).HasColumnName("quantity").HasPrecision(18, 3);
        builder.Property(x => x.Unit).HasColumnName("unit").HasMaxLength(50).IsRequired();
        builder.Property(x => x.UnitPriceSnapshot).HasColumnName("unit_price_snapshot").HasPrecision(18, 2);
        builder.Property(x => x.AmountSnapshot).HasColumnName("amount_snapshot").HasPrecision(18, 2);
        builder.Property(x => x.Note).HasColumnName("note").HasColumnType("text");
        builder.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(x => x.ModifiedBy).HasColumnName("modified_by");
        builder.Property(x => x.CreatedDate).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.ModifiedDate).HasColumnName("modified_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);
        builder.HasOne(x => x.MaintenancePeriod).WithMany().HasForeignKey(x => x.PeriodId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RepairAction).WithMany().HasForeignKey(x => x.RepairActionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ComponentType).WithMany().HasForeignKey(x => x.ComponentTypeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PriceItem).WithMany().HasForeignKey(x => x.PriceItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CreatedByAccount).WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict).IsRequired();
        builder.HasOne(x => x.ModifiedByAccount).WithMany().HasForeignKey(x => x.ModifiedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
