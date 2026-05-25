using PropertyChanged;

namespace Domain.Models;

/// <summary>دفعة للمورد — تسجيل المبالغ المدفوعة للمورد لتسوية الرصيد</summary>
[AddINotifyPropertyChangedInterface]
public class SupplierPayment
{
    /// <summary>المعرف الفريد للدفعة</summary>
    public int Id { get; set; }

    /// <summary>معرف المورد المستلم للدفعة</summary>
    public int SupplierId { get; set; }

    /// <summary>المبلغ المدفوع</summary>
    public decimal Amount { get; set; }

    /// <summary>تاريخ الدفع</summary>
    public DateTime Date { get; set; } = DateTime.Now;

    /// <summary>ملاحظات إضافية عن الدفعة</summary>
    public string Notes { get; set; }

    /// <summary>المورد المرتبط بالدفعة</summary>
    public Supplier Supplier { get; set; }
}
