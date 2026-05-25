using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول دفعات المنتجات (ProductBatches) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، والقيود على رقم الدفعة والكمية وسعر التكلفة،
/// والعلاقة مع عناصر الفواتير (SaleItems).
/// </summary>
public class ProductBatchConfiguration : IEntityTypeConfiguration<ProductBatch>
{
    /// <summary>
    /// تكوين الكيان ProductBatch باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<ProductBatch> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.BatchNo).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Quantity).HasColumnType("decimal(18,2)");
        builder.Property(e => e.CostPrice).HasColumnType("decimal(18,2)");
        builder.HasMany(e => e.SaleItems).WithOne(e => e.ProductBatch).HasForeignKey(e => e.ProductBatchId);
    }
}
