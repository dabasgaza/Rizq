using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

/// <summary>
/// تكوين جدول المصروفات (Expenses) في قاعدة البيانات.
/// يحدد المفتاح الأساسي (Id)، والقيود على تصنيف المصروف ومبلغه ووصفه.
/// </summary>
public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    /// <summary>
    /// تكوين الكيان Expense باستخدام EntityTypeBuilder.
    /// </summary>
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Category).HasMaxLength(100);
        builder.Property(e => e.Amount).HasColumnType("decimal(18,2)");
        builder.Property(e => e.Description).HasMaxLength(1000);
    }
}
