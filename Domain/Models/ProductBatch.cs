using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class ProductBatch
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string BatchNo { get; set; }
    public DateTime ProductionDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public decimal Quantity { get; set; }
    public decimal CostPrice { get; set; }

    public Product Product { get; set; }
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
}