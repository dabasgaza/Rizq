using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class PurchaseOrder
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public decimal Total { get; set; }
    public bool IsPaid { get; set; }

    public Supplier Supplier { get; set; }
    public ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();
}