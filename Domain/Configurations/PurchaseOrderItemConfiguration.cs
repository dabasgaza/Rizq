using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول عناصر أمر الشراء (PurchaseOrderItems) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، وأنواع بيانات الكمية وسعر الوحدة.
/// </summary>
public class PurchaseOrderItemConfiguration : IEntityTypeConfiguration<PurchaseOrderItem>
{
    /// <summary>
    /// تكوين الكيان PurchaseOrderItem باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<PurchaseOrderItem> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Quantity).HasColumnType("decimal(18,2)");
        builder.Property(e => e.UnitPrice).HasColumnType("decimal(18,2)");
    }
}
