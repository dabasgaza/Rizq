using PropertyChanged;

namespace Domain.Models;

/// <summary>دفعة إنتاج/شراء — تسجيل كمية من المنتج مع تاريخ الإنتاج والصلاحية وتكلفة الشراء</summary>
[AddINotifyPropertyChangedInterface]
public class ProductBatch
{
    /// <summary>المعرف الفريد للدفعة</summary>
    public int Id { get; set; }

    /// <summary>معرف المنتج المرتبط بالدفعة</summary>
    public int ProductId { get; set; }

    /// <summary>رقم الدفعة / رقم التشغيلة (Batch Number)</summary>
    public string BatchNo { get; set; }

    /// <summary>تاريخ الإنتاج</summary>
    public DateTime ProductionDate { get; set; }

    /// <summary>تاريخ انتهاء الصلاحية (إن وجد)</summary>
    public DateTime? ExpiryDate { get; set; }

    /// <summary>الكمية في هذه الدفعة</summary>
    public decimal Quantity { get; set; }

    /// <summary>سعر التكلفة لهذه الدفعة</summary>
    public decimal CostPrice { get; set; }

    /// <summary>المنتج المرتبط بالدفعة</summary>
    public Product Product { get; set; }

    /// <summary>عناصر المبيعات التي استخدمت من هذه الدفعة (تطبيق FIFO)</summary>
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
}
