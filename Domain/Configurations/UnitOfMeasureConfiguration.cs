using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول وحدات القياس (UnitsOfMeasure) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، واسم وحدة القياس، والعلاقة مع جدول المنتجات.
/// </summary>
public class UnitOfMeasureConfiguration : IEntityTypeConfiguration<UnitOfMeasure>
{
    /// <summary>
    /// تكوين الكيان UnitOfMeasure باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<UnitOfMeasure> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(50);
        builder.HasMany(e => e.Products).WithOne(e => e.UnitOfMeasure).HasForeignKey(e => e.UnitOfMeasureId);
    }
}
