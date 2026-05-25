using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول مستخدمي النظام (Users) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، والقيود على اسم المستخدم وكلمة المرور والاسم الكامل،
/// وفهرس فريد على حقل اسم المستخدم (Username).
/// </summary>
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <summary>
    /// تكوين الكيان User باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Username).IsRequired().HasMaxLength(100);
        builder.Property(e => e.PasswordHash).IsRequired().HasMaxLength(500);
        builder.Property(e => e.FullName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Role).IsRequired().HasMaxLength(50).HasDefaultValue("Cashier");
        builder.HasIndex(e => e.Username).IsUnique();
    }
}
