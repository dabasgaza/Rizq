using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول المدفوعات (Payments) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، ونوع بيانات المبلغ، والعلاقة مع طرق الدفع (PaymentMethod)،
/// وحقل نوع المرجع (ReferenceType) المرتبط بالحركة المالية.
/// </summary>
public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    /// <summary>
    /// تكوين الكيان Payment باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Amount).HasColumnType("decimal(18,2)");
        builder.HasOne(e => e.PaymentMethod)
               .WithMany()
               .HasForeignKey(e => e.PaymentMethodId)
               .OnDelete(DeleteBehavior.Restrict);
        builder.Property(e => e.ReferenceType).HasMaxLength(50);
    }
}
