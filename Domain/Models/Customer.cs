using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Phone { get; set; }
    public string Address { get; set; }
    public decimal TotalDebt { get; set; }

    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
    public ICollection<CustomerDebtPayment> DebtPayments { get; set; } = new List<CustomerDebtPayment>();
}