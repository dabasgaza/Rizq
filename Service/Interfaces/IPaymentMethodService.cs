using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

/// <summary>
/// خدمة طرق الدفع — المسؤولة عن إدارة وسائل الدفع المتاحة في النظام.
/// توفر عمليات جلب طرق الدفع وإضافة وتحديث وحذف كل طريقة.
/// </summary>
public interface IPaymentMethodService
{
    /// <summary>
    /// جلب جميع طرق الدفع المتاحة في النظام.
    /// </summary>
    /// <returns>قائمة بكائنات PaymentMethod محصورة داخل Result</returns>
    Task<Result<List<PaymentMethod>>> GetAllAsync();

    /// <summary>
    /// إضافة طريقة دفع جديدة إلى النظام.
    /// </summary>
    /// <param name="pm">كيان طريقة الدفع المراد إضافتها</param>
    /// <returns>كيان طريقة الدفع المضاف محصوراً داخل Result</returns>
    Task<Result<PaymentMethod>> CreateAsync(PaymentMethod pm);

    /// <summary>
    /// تحديث بيانات طريقة دفع موجودة.
    /// </summary>
    /// <param name="pm">كيان طريقة الدفع مع البيانات المحدثة</param>
    /// <returns>كيان طريقة الدفع المحدث محصوراً داخل Result</returns>
    Task<Result<PaymentMethod>> UpdateAsync(PaymentMethod pm);

    /// <summary>
    /// حذف طريقة دفع من النظام بناءً على معرفها.
    /// </summary>
    /// <param name="id">معرف طريقة الدفع المراد حذفها</param>
    /// <returns>Result يشير إلى نجاح أو فشل العملية</returns>
    Task<Result> DeleteAsync(int id);
}
