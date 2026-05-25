using PropertyChanged;

namespace Domain.Models;

/// <summary>وحدة القياس — الوحدة المستخدمة لقياس المنتج (كيلو، لتر، حبة، صندوق)</summary>
[AddINotifyPropertyChangedInterface]
public class UnitOfMeasure
{
    /// <summary>المعرف الفريد لوحدة القياس</summary>
    public int Id { get; set; }

    /// <summary>اسم وحدة القياس (مثال: كجم، لتر، قطعة)</summary>
    public string Name { get; set; }

    /// <summary>المنتجات التي تستخدم وحدة القياس هذه</summary>
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
