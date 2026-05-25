using PropertyChanged;

namespace Domain.Models;

/// <summary>مصروف — يمثل أي دفعة مالية خارجة (إيجار، فواتير، رواتب، صيانة)</summary>
[AddINotifyPropertyChangedInterface]
public class Expense
{
    /// <summary>المعرف الفريد للمصروف</summary>
    public int Id { get; set; }

    /// <summary>فئة المصروف (مثال: إيجار، كهرباء، ماء، إصلاحات)</summary>
    public string Category { get; set; }

    /// <summary>المبلغ المدفوع</summary>
    public decimal Amount { get; set; }

    /// <summary>تاريخ تسجيل المصروف</summary>
    public DateTime Date { get; set; } = DateTime.Now;

    /// <summary>وصف تفصيلي للمصروف</summary>
    public string Description { get; set; }
}
