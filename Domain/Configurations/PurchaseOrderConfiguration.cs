using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Total).HasColumnType("decimal(18,2)");
        builder.HasMany(e => e.Items).WithOne(e => e.PurchaseOrder).HasForeignKey(e => e.PurchaseOrderId);
    }
}
