using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول مدفوعات الموردين (SupplierPayments) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، ونوع بيانات المبلغ، وطول حقل الملاحظات.
/// </summary>
public class SupplierPaymentConfiguration : IEntityTypeConfiguration<SupplierPayment>
{
    /// <summary>
    /// تكوين الكيان SupplierPayment باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<SupplierPayment> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Amount).HasColumnType("decimal(18,2)");
        builder.Property(e => e.Notes).HasMaxLength(500);
    }
}
