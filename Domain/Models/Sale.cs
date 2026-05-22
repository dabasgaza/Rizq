using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class Sale
{
    public int Id { get; set; }
    public int? CustomerId { get; set; }
    public DateTime SaleDate { get; set; } = DateTime.Now;
    public decimal SubTotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public string PaymentMethod { get; set; }
    public string Status { get; set; } = "Paid";

    public Customer Customer { get; set; }
    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}