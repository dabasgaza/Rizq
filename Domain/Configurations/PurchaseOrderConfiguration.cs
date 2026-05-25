using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول أوامر الشراء (PurchaseOrders) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، وأنواع بيانات الإجمالي والمبلغ المدفوع،
/// والعلاقة مع عناصر أمر الشراء (PurchaseOrderItems).
/// </summary>
public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    /// <summary>
    /// تكوين الكيان PurchaseOrder باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Total).HasColumnType("decimal(18,2)");
        builder.Property(e => e.PaidAmount).HasColumnType("decimal(18,2)");
        builder.HasMany(e => e.Items).WithOne(e => e.PurchaseOrder).HasForeignKey(e => e.PurchaseOrderId);
    }
}
