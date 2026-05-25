using Service.Common;

namespace Service.Interfaces;

/// <summary>
/// خدمة الفئات — المسؤولة عن إدارة فئات المنتجات وتوفيرها لقوائم الاختيار في النظام.
/// توفر عمليات جلب جميع الفئات وإضافة فئات جديدة.
/// </summary>
public interface ICategoryService
{
    /// <summary>
    /// جلب جميع الفئات المتاحة لعرضها في قوائم اختيار فئة المنتج.
    /// </summary>
    /// <returns>قائمة بكائنات الفئة (Category) محصورة داخل Result</returns>
    Task<Result<List<Domain.Models.Category>>> GetAllAsync();

    /// <summary>
    /// إضافة فئة جديدة إلى قاعدة البيانات.
    /// </summary>
    /// <param name="category">كيان الفئة المراد إضافته</param>
    /// <returns>كيان الفئة المضاف حديثاً محصوراً داخل Result</returns>
    Task<Result<Domain.Models.Category>> CreateAsync(Domain.Models.Category category);

    /// <summary>
    /// تحديث بيانات فئة موجودة في قاعدة البيانات.
    /// </summary>
    /// <param name="category">كيان الفئة المراد تحديثه</param>
    /// <returns>كيان الفئة المحدث محصوراً داخل Result</returns>
    Task<Result<Domain.Models.Category>> UpdateAsync(Domain.Models.Category category);

    /// <summary>
    /// حذف فئة من قاعدة البيانات بعد التأكد من عدم ارتباطها بأي منتج.
    /// </summary>
    /// <param name="id">معرف الفئة المراد حذفها</param>
    /// <returns>نتيجة العملية (نجاح أو فشل)</returns>
    Task<Result> DeleteAsync(int id);
}
