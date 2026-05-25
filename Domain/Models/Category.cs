using PropertyChanged;

namespace Domain.Models;

/// <summary>فئة المنتجات — تُستخدم لتصنيف المنتجات في مجموعات منطقية لتسهيل البحث والتقارير</summary>
[AddINotifyPropertyChangedInterface]
public class Category
{
    /// <summary>المعرف الفريد للفئة</summary>
    public int Id { get; set; }

    /// <summary>اسم الفئة (مثال: ألبان، خضروات، لحوم)</summary>
    public string Name { get; set; }

    /// <summary>وصف مختصر للفئة</summary>
    public string Description { get; set; }

    /// <summary>قائمة المنتجات التابعة لهذه الفئة</summary>
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
