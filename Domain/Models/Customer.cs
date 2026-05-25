using PropertyChanged;

namespace Domain.Models;

/// <summary>
/// يمثل كيان العميل في النظام.
/// </summary>
[AddINotifyPropertyChangedInterface]
public class Customer
{
    /// <summary>
    /// المعرف الفريد للعميل
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// اسم العميل
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// رقم هاتف العميل
    /// </summary>
    public string Phone { get; set; }

    /// <summary>
    /// عنوان العميل
    /// </summary>
    public string Address { get; set; }

    /// <summary>
    /// إجمالي الديون المستحقة على العميل
    /// </summary>
    public decimal TotalDebt { get; set; }

    /// <summary>
    /// الحد الائتماني المسموح به للعميل (أقصى مبلغ للدين)
    /// </summary>
    public decimal CreditLimit { get; set; }

    // --- العلاقات (Navigation Properties) ---

    /// <summary>
    /// المبيعات التي تمت لهذا العميل
    /// </summary>
    public ICollection<Sale> Sales { get; set; } = new List<Sale>();

    /// <summary>
    /// الدفعات التي سددها العميل من ديونه
    /// </summary>
    public ICollection<CustomerDebtPayment> DebtPayments { get; set; } = new List<CustomerDebtPayment>();
}