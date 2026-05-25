using System.ComponentModel;
using PropertyChanged;

namespace Domain.Models;

/// <summary>صنف في فاتورة البيع — منتج مع الكمية والسعر والدفعة المرتبطة</summary>
[AddINotifyPropertyChangedInterface]
public class SaleItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>المعرف الفريد لعنصر البيع</summary>
    public int Id { get; set; }

    /// <summary>معرف الفاتورة التي ينتمي إليها العنصر</summary>
    public int SaleId { get; set; }

    /// <summary>معرف المنتج المباع</summary>
    public int ProductId { get; set; }

    /// <summary>معرف دفعة المنتج (اختياري — يُستخدم مع المنتجات ذات الصلاحية)</summary>
    public int? ProductBatchId { get; set; }

    /// <summary>الكمية المباعة</summary>
    public decimal Quantity { get; set; }

    /// <summary>سعر بيع الوحدة في وقت الفاتورة</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>إجمالي السطر = الكمية × سعر الوحدة (محسوب آلياً)</summary>
    [DependsOn(nameof(Quantity), nameof(UnitPrice))]
    public decimal LineTotal => Quantity * UnitPrice;

    /// <summary>الفاتورة المرتبطة</summary>
    public Sale Sale { get; set; }

    /// <summary>المنتج المباع</summary>
    public Product Product { get; set; }

    /// <summary>دفعة المنتج المرتبطة (تتبع FIFO)</summary>
    public ProductBatch ProductBatch { get; set; }
}
