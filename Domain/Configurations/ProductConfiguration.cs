using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول المنتجات (Products) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، والقيود على اسم المنتج والباركود والأسعار والمخزون،
/// وفهرس فريد على حقل الباركود، والعلاقات مع الدفعات وعناصر البيع وعناصر المشتريات.
/// </summary>
public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    /// <summary>
    /// تكوين الكيان Product باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Barcode).HasMaxLength(100);
        builder.Property(e => e.SellPrice).HasColumnType("decimal(18,2)");
        builder.Property(e => e.CostPrice).HasColumnType("decimal(18,2)");
        builder.Property(e => e.MinStock).HasColumnType("decimal(18,2)");
        builder.Property(e => e.CurrentStock).HasColumnType("decimal(18,2)");
        builder.HasIndex(e => e.Barcode).IsUnique();
        builder.HasMany(e => e.Batches).WithOne(e => e.Product).HasForeignKey(e => e.ProductId);
        builder.HasMany(e => e.SaleItems).WithOne(e => e.Product).HasForeignKey(e => e.ProductId);
        builder.HasMany(e => e.PurchaseOrderItems).WithOne(e => e.Product).HasForeignKey(e => e.ProductId);
    }
}
