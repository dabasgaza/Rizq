using Domain.Models;
using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Barcode { get; set; }
    public int CategoryId { get; set; }
    public int UnitOfMeasureId { get; set; } = 1;
    public decimal SellPrice { get; set; }
    public decimal CostPrice { get; set; }
    public decimal MinStock { get; set; }
    public decimal CurrentStock { get; set; }
    public bool HasExpiry { get; set; }
    public bool IsActive { get; set; } = true;

    public Category Category { get; set; }
    public UnitOfMeasure UnitOfMeasure { get; set; }
    public ICollection<ProductBatch> Batches { get; set; } = new List<ProductBatch>();
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    public ICollection<PurchaseOrderItem> PurchaseOrderItems { get; set; } = new List<PurchaseOrderItem>();
}