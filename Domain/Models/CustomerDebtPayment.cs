using PropertyChanged;

namespace Domain.Models;

/// <summary>دفعة من دين العميل — تسجيل المبالغ التي يسددها العميل لتسوية ديونه</summary>
[AddINotifyPropertyChangedInterface]
public class CustomerDebtPayment
{
    /// <summary>المعرف الفريد للدفعة</summary>
    public int Id { get; set; }

    /// <summary>معرف العميل الذي قام بالدفع</summary>
    public int CustomerId { get; set; }

    /// <summary>المبلغ المدفوع</summary>
    public decimal Amount { get; set; }

    /// <summary>تاريخ الدفع</summary>
    public DateTime Date { get; set; } = DateTime.Now;

    /// <summary>ملاحظات إضافية عن الدفعة</summary>
    public string Notes { get; set; }

    /// <summary>العميل المرتبط بالدفعة</summary>
    public Customer Customer { get; set; }
}
