using Domain.Models;
using PropertyChanged;

namespace Domain.Models;

/// <summary>
/// يمثل كيان المنتج في النظام.
/// </summary>
[AddINotifyPropertyChangedInterface]
public class Product
{
    /// <summary>
    /// المعرف الفريد للمنتج
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// اسم المنتج
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// الرمز الشريطي (الباركود) الخاص بالمنتج
    /// </summary>
    public string Barcode { get; set; }

    /// <summary>
    /// معرف الفئة التي ينتمي إليها المنتج
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// معرف وحدة القياس الخاصة بالمنتج (الافتراضي: 1)
    /// </summary>
    public int UnitOfMeasureId { get; set; } = 1;

    /// <summary>
    /// سعر بيع المنتج للعميل
    /// </summary>
    public decimal SellPrice { get; set; }

    /// <summary>
    /// سعر تكلفة شراء المنتج
    /// </summary>
    public decimal CostPrice { get; set; }

    /// <summary>
    /// الحد الأدنى للمخزون (للتنبيه عند نقص الكمية)
    /// </summary>
    public decimal MinStock { get; set; }

    /// <summary>
    /// الكمية الحالية المتوفرة في المخزون
    /// </summary>
    public decimal CurrentStock { get; set; }

    /// <summary>
    /// يحدد ما إذا كان للمنتج تاريخ صلاحية أم لا
    /// </summary>
    public bool HasExpiry { get; set; }

    /// <summary>
    /// حالة المنتج (نشط / غير نشط) للتحكم في ظهوره
    /// </summary>
    public bool IsActive { get; set; } = true;

    // --- العلاقات (Navigation Properties) ---

    /// <summary>
    /// الفئة المرتبطة بالمنتج
    /// </summary>
    public Category Category { get; set; }

    /// <summary>
    /// وحدة القياس المرتبطة بالمنتج
    /// </summary>
    public UnitOfMeasure UnitOfMeasure { get; set; }

    /// <summary>
    /// دفعات الإنتاج/الشراء المرتبطة بهذا المنتج
    /// </summary>
    public ICollection<ProductBatch> Batches { get; set; } = new List<ProductBatch>();

    /// <summary>
    /// عناصر المبيعات التي تحتوي على هذا المنتج
    /// </summary>
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();

    /// <summary>
    /// عناصر أوامر الشراء التي تحتوي على هذا المنتج
    /// </summary>
    public ICollection<PurchaseOrderItem> PurchaseOrderItems { get; set; } = new List<PurchaseOrderItem>();
}