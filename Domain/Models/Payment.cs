using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class Payment
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;
    public string PaymentMethod { get; set; }
    public string ReferenceType { get; set; }
    public int ReferenceId { get; set; }
}