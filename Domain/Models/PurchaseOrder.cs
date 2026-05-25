using PropertyChanged;

namespace Domain.Models;

/// <summary>أمر شراء — فاتورة مشتريات من المورد تحتوي على أصناف وكميات وتواريخ</summary>
[AddINotifyPropertyChangedInterface]
public class PurchaseOrder
{
    /// <summary>المعرف الفريد لأمر الشراء</summary>
    public int Id { get; set; }

    /// <summary>معرف المورد</summary>
    public int SupplierId { get; set; }

    /// <summary>تاريخ الأمر</summary>
    public DateTime OrderDate { get; set; } = DateTime.Now;

    /// <summary>إجمالي قيمة أمر الشراء</summary>
    public decimal Total { get; set; }

    /// <summary>المبلغ المدفوع للمورد</summary>
    public decimal PaidAmount { get; set; }

    /// <summary>حالة الدفع (مدفوع بالكامل، جزئي، غير مدفوع)</summary>
    public string PaymentStatus { get; set; } = "Paid";

    /// <summary>المورد المرتبط بالأمر</summary>
    public Supplier Supplier { get; set; }

    /// <summary>قائمة أصناف الأمر</summary>
    public ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();
}
