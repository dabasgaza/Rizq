using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول تسديدات ديون العملاء (CustomerDebtPayments) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، ونوع البيانات للمبلغ، وطول حقل الملاحظات.
/// </summary>
public class CustomerDebtPaymentConfiguration : IEntityTypeConfiguration<CustomerDebtPayment>
{
    /// <summary>
    /// تكوين الكيان CustomerDebtPayment باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<CustomerDebtPayment> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Amount).HasColumnType("decimal(18,2)");
        builder.Property(e => e.Notes).HasMaxLength(500);
    }
}
