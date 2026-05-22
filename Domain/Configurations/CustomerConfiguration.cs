using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Phone).HasMaxLength(50);
        builder.Property(e => e.Address).HasMaxLength(500);
        builder.Property(e => e.TotalDebt).HasColumnType("decimal(18,2)");
        builder.HasMany(e => e.Sales).WithOne(e => e.Customer).HasForeignKey(e => e.CustomerId);
        builder.HasMany(e => e.DebtPayments).WithOne(e => e.Customer).HasForeignKey(e => e.CustomerId);
    }
}
