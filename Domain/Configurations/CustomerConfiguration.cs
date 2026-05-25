using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول العملاء (Customers) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، والقيود على اسم العميل ورقم الهاتف والعنوان،
/// ونوع البيانات للديون وسقف الائتمان، والعلاقات مع فواتير البيع ومدفوعات الديون.
/// </summary>
public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    /// <summary>
    /// تكوين الكيان Customer باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Phone).HasMaxLength(50);
        builder.Property(e => e.Address).HasMaxLength(500);
        builder.Property(e => e.TotalDebt).HasColumnType("decimal(18,2)");
        builder.Property(e => e.CreditLimit).HasColumnType("decimal(18,2)");
        builder.HasMany(e => e.Sales).WithOne(e => e.Customer).HasForeignKey(e => e.CustomerId);
        builder.HasMany(e => e.DebtPayments).WithOne(e => e.Customer).HasForeignKey(e => e.CustomerId);
    }
}
