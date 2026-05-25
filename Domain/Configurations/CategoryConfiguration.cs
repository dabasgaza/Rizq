using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول الفئات (Categories) في قاعدة البيانات.
/// يحدد اسم الجدول، المفتاح الأساسي (Id)، والقيود على اسم الفئة ووصفها،
/// بالإضافة إلى العلاقة مع جدول المنتجات (Products).
/// </summary>
public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    /// <summary>
    /// تكوين الكيان Category باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Description).HasMaxLength(500);
        builder.HasMany(e => e.Products).WithOne(e => e.Category).HasForeignKey(e => e.CategoryId);
    }
}
