using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

public class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.SubTotal).HasColumnType("decimal(18,2)");
        builder.Property(e => e.Discount).HasColumnType("decimal(18,2)");
        builder.Property(e => e.Total).HasColumnType("decimal(18,2)");
        builder.Property(e => e.PaymentMethod).HasMaxLength(50);
        builder.Property(e => e.Status).HasMaxLength(50);
        builder.HasMany(e => e.Items).WithOne(e => e.Sale).HasForeignKey(e => e.SaleId);
    }
}
