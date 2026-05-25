using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول طرق الدفع (PaymentMethods) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id) واسم طريقة الدفع (مثل: نقدي، بطاقة، حوالة).
/// </summary>
public class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    /// <summary>
    /// تكوين الكيان PaymentMethod باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(50);
    }
}
