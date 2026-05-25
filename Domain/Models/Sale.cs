using PropertyChanged;

namespace Domain.Models;

/// <summary>
/// يمثل عملية البيع (الفاتورة) في النظام.
/// </summary>
[AddINotifyPropertyChangedInterface]
public class Sale
{
    /// <summary>
    /// المعرف الفريد لعملية البيع
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// معرف العميل (اختياري، قد تكون مبيعات نقدية بدون تسجيل العميل)
    /// </summary>
    public int? CustomerId { get; set; }

    /// <summary>
    /// تاريخ ووقت عملية البيع
    /// </summary>
    public DateTime SaleDate { get; set; } = DateTime.Now;

    /// <summary>
    /// المجموع الفرعي قبل الخصم
    /// </summary>
    public decimal SubTotal { get; set; }

    /// <summary>
    /// قيمة الخصم المطبق على الفاتورة
    /// </summary>
    public decimal Discount { get; set; }

    /// <summary>
    /// المجموع النهائي بعد الخصم
    /// </summary>
    public decimal Total { get; set; }

    /// <summary>
    /// معرف طريقة الدفع المستخدمة (نقدي، بطاقة، الخ)
    /// </summary>
    public int PaymentMethodId { get; set; }

    /// <summary>
    /// حالة الفاتورة (مثال: Paid مدفوعة، Pending معلقة)
    /// </summary>
    public string Status { get; set; } = "Paid";

    // --- العلاقات (Navigation Properties) ---

    /// <summary>
    /// طريقة الدفع المرتبطة بالفاتورة
    /// </summary>
    public PaymentMethod PaymentMethod { get; set; }

    /// <summary>
    /// العميل المرتبط بالفاتورة
    /// </summary>
    public Customer Customer { get; set; }

    /// <summary>
    /// قائمة العناصر (المنتجات) المباعة في هذه الفاتورة
    /// </summary>
    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();

    /// <summary>
    /// قائمة الدفعات المرتبطة بهذه الفاتورة (في حالة الدفع المجزأ أو الآجل)
    /// </summary>
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}