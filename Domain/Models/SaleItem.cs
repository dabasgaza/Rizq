using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class SaleItem
{
    public int Id { get; set; }
    public int SaleId { get; set; }
    public int ProductId { get; set; }
    public int? ProductBatchId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>إجمالي السطر = الكمية × سعر الوحدة (محسوب آلياً)</summary>
    [DependsOn(nameof(Quantity), nameof(UnitPrice))]
    public decimal LineTotal => Quantity * UnitPrice;

    public Sale Sale { get; set; }
    public Product Product { get; set; }
    public ProductBatch ProductBatch { get; set; }
}