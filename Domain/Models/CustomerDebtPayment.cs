using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class CustomerDebtPayment
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public decimal Amount { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;
    public string Notes { get; set; }

    public Customer Customer { get; set; }
}