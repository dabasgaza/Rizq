using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class PurchaseOrderItem
{
    public int Id { get; set; }
    public int PurchaseOrderId { get; set; }
    public int ProductId { get; set; }
    public int? ProductBatchId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string BatchNo { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime ProductionDate { get; set; } = DateTime.Today;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime? ExpiryDate { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal LineTotal => Quantity * UnitPrice;

    public PurchaseOrder PurchaseOrder { get; set; }
    public Product Product { get; set; }
    public ProductBatch ProductBatch { get; set; }
}