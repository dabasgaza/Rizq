using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول فواتير البيع (Sales) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، وأنواع بيانات المجموع الفرعي والخصم والإجمالي،
/// والعلاقة مع طريقة الدفع (PaymentMethod)، وحالة الفاتورة، والعلاقة مع عناصر الفاتورة (SaleItems).
/// </summary>
public class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    /// <summary>
    /// تكوين الكيان Sale باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.SubTotal).HasColumnType("decimal(18,2)");
        builder.Property(e => e.Discount).HasColumnType("decimal(18,2)");
        builder.Property(e => e.Total).HasColumnType("decimal(18,2)");
        builder.HasOne(e => e.PaymentMethod)
               .WithMany()
               .HasForeignKey(e => e.PaymentMethodId)
               .OnDelete(DeleteBehavior.Restrict);
        builder.Property(e => e.Status).HasMaxLength(50);
        builder.HasMany(e => e.Items).WithOne(e => e.Sale).HasForeignKey(e => e.SaleId);
    }
}
