using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول عناصر فاتورة البيع (SaleItems) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، وأنواع بيانات الكمية وسعر الوحدة.
/// </summary>
public class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    /// <summary>
    /// تكوين الكيان SaleItem باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Quantity).HasColumnType("decimal(18,2)");
        builder.Property(e => e.UnitPrice).HasColumnType("decimal(18,2)");
    }
}
