using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

/// <summary>
/// واجهة خدمة المبيعات المسؤولة عن إدارة فواتير البيع ومعاملاتها في النظام.
/// توفر دوال إنشاء وتعديل وحذف فواتير البيع مع التعامل مع المخزون والأرصدة.
/// </summary>
public interface ISaleService
{
    /// <summary>
    /// يجلب جميع عمليات البيع (الفواتير) بصيغة (DTO) لتسهيل العرض.
    /// </summary>
    /// <returns>قائمة من SaleDto محصورة داخل Result</returns>
    Task<Result<List<SaleDto>>> GetAllAsync();

    /// <summary>
    /// يجلب بيانات فاتورة بيع محددة بصيغة (DTO) بناءً على المعرف الخاص بها.
    /// </summary>
    /// <param name="id">معرف الفاتورة</param>
    /// <returns>كائن SaleDto إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<SaleDto?>> GetByIdAsync(int id);

    /// <summary>
    /// يجلب كيان عملية البيع بالكامل (Entity) متضمناً تفاصيل الفاتورة مثل العناصر والدفعات.
    /// </summary>
    /// <param name="id">معرف الفاتورة</param>
    /// <returns>كيان Sale إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<Sale?>> GetEntityByIdAsync(int id);

    /// <summary>
    /// يضيف عملية بيع (فاتورة) جديدة إلى قاعدة البيانات بعد التأكد من المخزون والأرصدة.
    /// </summary>
    /// <param name="entity">كيان البيع المراد إضافته</param>
    /// <returns>كائن SaleDto للفاتورة المضافة محصوراً داخل Result</returns>
    Task<Result<SaleDto>> CreateAsync(Sale entity);

    /// <summary>
    /// يحدث بيانات فاتورة بيع موجودة (إذا كانت حالة النظام تسمح بتعديل الفواتير).
    /// </summary>
    /// <param name="entity">كيان البيع مع البيانات المحدثة</param>
    /// <returns>كائن SaleDto للفاتورة المحدثة محصوراً داخل Result</returns>
    Task<Result<SaleDto>> UpdateAsync(Sale entity);

    /// <summary>
    /// يحذف فاتورة بيع بناءً على معرفها ويعيد الكميات إلى المخزون (بحسب قواعد العمل).
    /// </summary>
    /// <param name="id">معرف الفاتورة المراد حذفها</param>
    /// <returns>Result يشير إلى نجاح أو فشل العملية</returns>
    Task<Result> DeleteAsync(int id);
}
