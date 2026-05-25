using PropertyChanged;

namespace Domain.Models;

/// <summary>طريقة الدفع — الخيارات المتاحة للعميل عند الدفع (نقدي، بطاقة ائتمان، تحويل بنكي)</summary>
[AddINotifyPropertyChangedInterface]
public class PaymentMethod
{
    /// <summary>المعرف الفريد لطريقة الدفع</summary>
    public int Id { get; set; }

    /// <summary>اسم طريقة الدفع (مثال: نقدي، مدى، بطاقة ائتمان)</summary>
    public string Name { get; set; } = string.Empty;
}
