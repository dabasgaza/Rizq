using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

/// <summary>
/// واجهة خدمة المنتجات المسؤولة عن العمليات الأساسية المتعلقة بالمنتجات في النظام.
/// توفر دوال إدارة المنتجات (جلب، إضافة، تعديل، حذف) والتواصل مع قاعدة البيانات.
/// </summary>
public interface IProductService
{
    /// <summary>
    /// يجلب جميع المنتجات الفعالة بصيغة (DTO) لتسهيل العرض في الواجهة.
    /// </summary>
    /// <returns>قائمة من ProductDto محصورة داخل Result</returns>
    Task<Result<List<ProductDto>>> GetAllAsync();

    /// <summary>
    /// يجلب بيانات منتج محدد بصيغة (DTO) بناءً على المعرف الخاص به.
    /// </summary>
    /// <param name="id">معرف المنتج</param>
    /// <returns>كائن ProductDto إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<ProductDto?>> GetByIdAsync(int id);

    /// <summary>
    /// يجلب كيان المنتج بالكامل (Entity) بناءً على المعرف. يُستخدم غالباً لأغراض التعديل (Binding).
    /// </summary>
    /// <param name="id">معرف المنتج</param>
    /// <returns>كيان Product إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<Product?>> GetEntityByIdAsync(int id);

    /// <summary>
    /// يضيف منتجاً جديداً إلى قاعدة البيانات بعد التحقق من صحة بياناته.
    /// </summary>
    /// <param name="entity">كيان المنتج المراد إضافته</param>
    /// <returns>كائن ProductDto للمنتج المضاف محصوراً داخل Result</returns>
    Task<Result<ProductDto>> CreateAsync(Product entity);

    /// <summary>
    /// يحدث بيانات منتج موجود في النظام بعد التحقق من صحة البيانات الجديدة.
    /// </summary>
    /// <param name="entity">كيان المنتج مع البيانات المحدثة</param>
    /// <returns>كائن ProductDto للمنتج المحدث محصوراً داخل Result</returns>
    Task<Result<ProductDto>> UpdateAsync(Product entity);

    /// <summary>
    /// يقوم بتعطيل المنتج (Soft Delete) بناءً على معرفه لمنع استخدامه في عمليات جديدة.
    /// </summary>
    /// <param name="id">معرف المنتج المراد تعطيله</param>
    /// <returns>Result يشير إلى نجاح أو فشل العملية</returns>
    Task<Result> DeleteAsync(int id);
}
