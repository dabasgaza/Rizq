using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

/// <summary>
/// واجهة خدمة الموردين المسؤولة عن إدارة بيانات الموردين ومعاملاتهم المالية.
/// توفر دوال إدارة الموردين (جلب، إضافة، تعديل، حذف) بالإضافة إلى إدارة الدفعات وكشوف الحساب.
/// </summary>
public interface ISupplierService
{
    /// <summary>
    /// يجلب جميع الموردين المسجلين في النظام بصيغة (DTO).
    /// </summary>
    /// <returns>قائمة من SupplierDto محصورة داخل Result</returns>
    Task<Result<List<SupplierDto>>> GetAllAsync();

    /// <summary>
    /// يجلب بيانات مورد محدد بصيغة (DTO) بناءً على معرفه.
    /// </summary>
    /// <param name="id">معرف المورد</param>
    /// <returns>كائن SupplierDto إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<SupplierDto?>> GetByIdAsync(int id);

    /// <summary>
    /// يجلب كيان المورد بالكامل (Entity) للاستخدام عند التعديل في واجهات المستخدم.
    /// </summary>
    /// <param name="id">معرف المورد</param>
    /// <returns>كيان Supplier إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<Supplier?>> GetEntityByIdAsync(int id);

    /// <summary>
    /// يضيف مورداً جديداً إلى قاعدة البيانات.
    /// </summary>
    /// <param name="entity">كيان المورد المراد إضافته</param>
    /// <returns>كائن SupplierDto للمورد المضاف محصوراً داخل Result</returns>
    Task<Result<SupplierDto>> CreateAsync(Supplier entity);

    /// <summary>
    /// يحدث بيانات مورد موجود مسبقاً في النظام.
    /// </summary>
    /// <param name="entity">كيان المورد مع البيانات المحدثة</param>
    /// <returns>كائن SupplierDto للمورد المحدث محصوراً داخل Result</returns>
    Task<Result<SupplierDto>> UpdateAsync(Supplier entity);

    /// <summary>
    /// يحذف مورداً من النظام (إذا لم تكن هناك حركات مالية تمنع ذلك).
    /// </summary>
    /// <param name="id">معرف المورد المراد حذفه</param>
    /// <returns>Result يشير إلى نجاح أو فشل العملية</returns>
    Task<Result> DeleteAsync(int id);

    /// <summary>
    /// يسجل دفعة مالية صادرة لصالح المورد لسداد المستحقات.
    /// </summary>
    /// <param name="supplierId">معرف المورد</param>
    /// <param name="amount">قيمة الدفعة</param>
    /// <param name="notes">ملاحظات إضافية (اختياري)</param>
    /// <returns>Result يشير إلى نجاح أو فشل العملية</returns>
    Task<Result> RecordSupplierPaymentAsync(int supplierId, decimal amount, string notes);

    /// <summary>
    /// يجلب كشف حساب للمورد يعرض الحركات المالية (فواتير المشتريات والدفعات) خلال فترة معينة.
    /// </summary>
    /// <param name="supplierId">معرف المورد</param>
    /// <param name="startDate">تاريخ البداية</param>
    /// <param name="endDate">تاريخ النهاية</param>
    /// <returns>قائمة من LedgerTransactionDto تمثل حركات كشف الحساب محصورة داخل Result</returns>
    Task<Result<List<LedgerTransactionDto>>> GetAccountStatementAsync(int supplierId, DateTime startDate, DateTime endDate);
}
