using PropertyChanged;

namespace Domain.Models;

/// <summary>دفعة مالية — تسجيل حركة دفع مرتبطة بفاتورة بيع (نقدي، آجل، تقسيط)</summary>
[AddINotifyPropertyChangedInterface]
public class Payment
{
    /// <summary>المعرف الفريد للدفعة</summary>
    public int Id { get; set; }

    /// <summary>المبلغ المدفوع في هذه الدفعة</summary>
    public decimal Amount { get; set; }

    /// <summary>تاريخ الدفع</summary>
    public DateTime Date { get; set; } = DateTime.Now;

    /// <summary>معرف طريقة الدفع المستخدمة</summary>
    public int PaymentMethodId { get; set; }

    /// <summary>نوع المرجع المرتبط بهذه الدفعة (مثال: Sale)</summary>
    public string ReferenceType { get; set; }

    /// <summary>معرف المرجع المرتبط بالدفعة (مثال: معرف الفاتورة)</summary>
    public int ReferenceId { get; set; }

    /// <summary>طريقة الدفع المرتبطة</summary>
    public PaymentMethod PaymentMethod { get; set; }
}
