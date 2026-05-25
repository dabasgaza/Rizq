using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

/// <summary>
/// واجهة خدمة العملاء المسؤولة عن العمليات الأساسية المتعلقة بالعملاء والديون الخاصة بهم.
/// توفر دوال إدارة العملاء (جلب، إضافة، تعديل، حذف) بالإضافة إلى إدارة الدفعات وكشوف الحساب.
/// </summary>
public interface ICustomerService
{
    /// <summary>
    /// يجلب جميع العملاء بصيغة (DTO) لتسهيل العرض في واجهة المستخدم.
    /// </summary>
    /// <returns>قائمة من CustomerDto محصورة داخل Result</returns>
    Task<Result<List<CustomerDto>>> GetAllAsync();

    /// <summary>
    /// يجلب بيانات عميل محدد بصيغة (DTO) بناءً على المعرف الخاص به.
    /// </summary>
    /// <param name="id">معرف العميل</param>
    /// <returns>كائن CustomerDto إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<CustomerDto?>> GetByIdAsync(int id);

    /// <summary>
    /// يجلب كيان العميل بالكامل (Entity) بناءً على المعرف. يُستخدم غالباً لأغراض التعديل.
    /// </summary>
    /// <param name="id">معرف العميل</param>
    /// <returns>كيان Customer إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<Customer?>> GetEntityByIdAsync(int id);

    /// <summary>
    /// يضيف عميلاً جديداً إلى قاعدة البيانات بعد التحقق من صحة بياناته.
    /// </summary>
    /// <param name="entity">كيان العميل المراد إضافته</param>
    /// <returns>كائن CustomerDto للعميل المضاف محصوراً داخل Result</returns>
    Task<Result<CustomerDto>> CreateAsync(Customer entity);

    /// <summary>
    /// يحدث بيانات عميل موجود في النظام.
    /// </summary>
    /// <param name="entity">كيان العميل مع البيانات المحدثة</param>
    /// <returns>كائن CustomerDto للعميل المحدث محصوراً داخل Result</returns>
    Task<Result<CustomerDto>> UpdateAsync(Customer entity);

    /// <summary>
    /// يحذف عميلاً بناءً على معرفه (إذا لم تكن عليه ديون أو معاملات سابقة تمنع ذلك).
    /// </summary>
    /// <param name="id">معرف العميل المراد حذفه</param>
    /// <returns>Result يشير إلى نجاح أو فشل العملية</returns>
    Task<Result> DeleteAsync(int id);

    /// <summary>
    /// يسجل دفعة جديدة لسداد جزء أو كل الديون المترتبة على العميل.
    /// </summary>
    /// <param name="customerId">معرف العميل</param>
    /// <param name="amount">المبلغ المدفوع</param>
    /// <param name="notes">ملاحظات حول الدفعة (اختياري)</param>
    /// <returns>Result يشير إلى نجاح أو فشل العملية</returns>
    Task<Result> RecordDebtPaymentAsync(int customerId, decimal amount, string notes);

    /// <summary>
    /// يجلب كشف حساب للعميل يشمل جميع الحركات المالية (مبيعات، دفعات) خلال فترة محددة.
    /// </summary>
    /// <param name="customerId">معرف العميل</param>
    /// <param name="startDate">تاريخ البداية</param>
    /// <param name="endDate">تاريخ النهاية</param>
    /// <returns>قائمة من LedgerTransactionDto تمثل حركات كشف الحساب محصورة داخل Result</returns>
    Task<Result<List<LedgerTransactionDto>>> GetAccountStatementAsync(int customerId, DateTime startDate, DateTime endDate);
}
