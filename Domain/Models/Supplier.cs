using PropertyChanged;

namespace Domain.Models;

/// <summary>المورد — يمثل الجهة الموردة للمنتجات (الموزعين والشركات)</summary>
[AddINotifyPropertyChangedInterface]
public class Supplier
{
    /// <summary>المعرف الفريد للمورد</summary>
    public int Id { get; set; }

    /// <summary>اسم المورد أو الشركة</summary>
    public string Name { get; set; }

    /// <summary>رقم هاتف المورد للتواصل</summary>
    public string Phone { get; set; }

    /// <summary>عنوان المورد</summary>
    public string Address { get; set; }

    /// <summary>الرصيد الحالي المستحق للمورد</summary>
    public decimal Balance { get; set; }

    /// <summary>أوامر الشراء المرتبطة بهذا المورد</summary>
    public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();

    /// <summary>الدفعات المالية المرسلة لهذا المورد</summary>
    public ICollection<SupplierPayment> Payments { get; set; } = new List<SupplierPayment>();
}
