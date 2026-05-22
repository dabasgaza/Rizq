using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

public class CustomerDebtPaymentConfiguration : IEntityTypeConfiguration<CustomerDebtPayment>
{
    public void Configure(EntityTypeBuilder<CustomerDebtPayment> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Amount).HasColumnType("decimal(18,2)");
        builder.Property(e => e.Notes).HasMaxLength(500);
    }
}
