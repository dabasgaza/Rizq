using System.ComponentModel;
using PropertyChanged;

namespace Domain.Models;

/// <summary>صنف في أمر الشراء — منتج مع الكمية والسعر والدفعة المرتبطة</summary>
[AddINotifyPropertyChangedInterface]
public class PurchaseOrderItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>المعرف الفريد للعنصر</summary>
    public int Id { get; set; }

    /// <summary>معرف أمر الشراء الذي ينتمي إليه العنصر</summary>
    public int PurchaseOrderId { get; set; }

    /// <summary>معرف المنتج المشترى</summary>
    public int ProductId { get; set; }

    /// <summary>معرف دفعة المنتج المرتبطة (اختياري)</summary>
    public int? ProductBatchId { get; set; }

    /// <summary>الكمية المشتراة</summary>
    public decimal Quantity { get; set; }

    /// <summary>سعر الوحدة عند الشراء</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>رقم الدفعة (غير مخزن في قاعدة البيانات — يُستخدم واجهياً فقط)</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string BatchNo { get; set; } = string.Empty;

    /// <summary>تاريخ الإنتاج (غير مخزن — يُستخدم واجهياً)</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime ProductionDate { get; set; } = DateTime.Today;

    /// <summary>تاريخ انتهاء الصلاحية (غير مخزن — يُستخدم واجهياً)</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime? ExpiryDate { get; set; }

    /// <summary>إجمالي السطر = الكمية × سعر الوحدة</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal LineTotal => Quantity * UnitPrice;

    /// <summary>أمر الشراء المرتبط</summary>
    public PurchaseOrder PurchaseOrder { get; set; }

    /// <summary>المنتج المشترى</summary>
    public Product Product { get; set; }

    /// <summary>دفعة المنتج المرتبطة</summary>
    public ProductBatch ProductBatch { get; set; }
}
