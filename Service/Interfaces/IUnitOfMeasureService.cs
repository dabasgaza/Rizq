using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

/// <summary>
/// خدمة وحدات القياس — المسؤولة عن إدارة وحدات قياس المنتجات في النظام.
/// توفر عمليات جلب وإضافة وتحديث وحذف وحدات القياس المستخدمة في تعريف المنتجات.
/// </summary>
public interface IUnitOfMeasureService
{
    /// <summary>
    /// جلب جميع وحدات القياس المتاحة في النظام.
    /// </summary>
    /// <returns>قائمة بكائنات UnitOfMeasure محصورة داخل Result</returns>
    Task<Result<List<UnitOfMeasure>>> GetAllAsync();

    /// <summary>
    /// إضافة وحدة قياس جديدة إلى النظام.
    /// </summary>
    /// <param name="uom">كيان وحدة القياس المراد إضافتها</param>
    /// <returns>كيان وحدة القياس المضاف محصوراً داخل Result</returns>
    Task<Result<UnitOfMeasure>> CreateAsync(UnitOfMeasure uom);

    /// <summary>
    /// تحديث بيانات وحدة قياس موجودة.
    /// </summary>
    /// <param name="uom">كيان وحدة القياس مع البيانات المحدثة</param>
    /// <returns>كيان وحدة القياس المحدث محصوراً داخل Result</returns>
    Task<Result<UnitOfMeasure>> UpdateAsync(UnitOfMeasure uom);

    /// <summary>
    /// حذف وحدة قياس من النظام بناءً على معرفها.
    /// </summary>
    /// <param name="id">معرف وحدة القياس المراد حذفها</param>
    /// <returns>Result يشير إلى نجاح أو فشل العملية</returns>
    Task<Result> DeleteAsync(int id);
}
