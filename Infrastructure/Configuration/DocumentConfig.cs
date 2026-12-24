using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Infrastructure.Configuration;
public class DocumentConfig : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Documents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DocumentNumber).HasColumnName("document_number").HasMaxLength(100);
        builder.Property(x => x.DocumentDate).HasColumnName("document_date").HasColumnType("date");
        builder.Property(x => x.DocumentName).HasColumnName("document_name").HasMaxLength(255).IsRequired();
        builder.Property(x => x.FilePath).HasColumnName("file_path").HasColumnType("text").IsConcurrencyToken();
        builder.Property(x => x.Note).HasColumnName("note").HasColumnType("text");
        builder.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(x => x.CreatedDate).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.ModifiedBy).HasColumnName("modified_by");
        builder.Property(x => x.ModifiedDate).HasColumnName("modified_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false).IsRequired();
        builder.HasOne(x => x.CreatedByAccount).WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict).IsRequired();
        builder.HasIndex(x => x.DocumentDate);
    }
}
