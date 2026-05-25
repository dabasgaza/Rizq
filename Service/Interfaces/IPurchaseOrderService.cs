using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

/// <summary>
/// خدمة أوامر الشراء — المسؤولة عن إدارة فواتير المشتريات من الموردين.
/// توفر عمليات الجلب والإضافة والتعديل والحذف لأوامر الشراء المسجلة في النظام.
/// </summary>
public interface IPurchaseOrderService
{
    /// <summary>
    /// جلب جميع أوامر الشراء بصيغة (DTO) لتسهيل العرض.
    /// </summary>
    /// <returns>قائمة من PurchaseOrderDto محصورة داخل Result</returns>
    Task<Result<List<PurchaseOrderDto>>> GetAllAsync();

    /// <summary>
    /// جلب بيانات أمر شراء محدد بصيغة (DTO) بناءً على المعرف.
    /// </summary>
    /// <param name="id">معرف أمر الشراء</param>
    /// <returns>كائن PurchaseOrderDto إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<PurchaseOrderDto?>> GetByIdAsync(int id);

    /// <summary>
    /// جلب كيان أمر الشراء بالكامل (Entity) لأغراض التعديل.
    /// </summary>
    /// <param name="id">معرف أمر الشراء</param>
    /// <returns>كيان PurchaseOrder إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<PurchaseOrder?>> GetEntityByIdAsync(int id);

    /// <summary>
    /// إضافة أمر شراء جديد إلى قاعدة البيانات.
    /// </summary>
    /// <param name="entity">كيان أمر الشراء المراد إضافته</param>
    /// <returns>كائن PurchaseOrderDto لأمر الشراء المضاف محصوراً داخل Result</returns>
    Task<Result<PurchaseOrderDto>> CreateAsync(PurchaseOrder entity);

    /// <summary>
    /// تحديث بيانات أمر شراء موجود.
    /// </summary>
    /// <param name="entity">كيان أمر الشراء مع البيانات المحدثة</param>
    /// <returns>كائن PurchaseOrderDto لأمر الشراء المحدث محصوراً داخل Result</returns>
    Task<Result<PurchaseOrderDto>> UpdateAsync(PurchaseOrder entity);

    /// <summary>
    /// حذف أمر شراء بناءً على معرفه.
    /// </summary>
    /// <param name="id">معرف أمر الشراء المراد حذفه</param>
    /// <returns>Result يشير إلى نجاح أو فشل العملية</returns>
    Task<Result> DeleteAsync(int id);
}
