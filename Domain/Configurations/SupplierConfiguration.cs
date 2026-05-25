using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول الموردين (Suppliers) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، والقيود على اسم المورد ورقم الهاتف والعنوان والرصيد،
/// والعلاقات مع أوامر الشراء ومدفوعات الموردين.
/// </summary>
public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    /// <summary>
    /// تكوين الكيان Supplier باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Phone).HasMaxLength(50);
        builder.Property(e => e.Address).HasMaxLength(500);
        builder.Property(e => e.Balance).HasColumnType("decimal(18,2)");
        builder.HasMany(e => e.PurchaseOrders).WithOne(e => e.Supplier).HasForeignKey(e => e.SupplierId);
        builder.HasMany(e => e.Payments).WithOne(e => e.Supplier).HasForeignKey(e => e.SupplierId);
    }
}
