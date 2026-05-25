using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

/// <summary>
/// واجهة خدمة المصروفات المسؤولة عن إدارة تسجيل المصروفات وتعديلها في النظام.
/// توفر عمليات الجلب والإضافة والتعديل والحذف للمصروفات المسجلة.
/// </summary>
public interface IExpenseService
{
    /// <summary>
    /// يجلب جميع المصروفات المسجلة بصيغة (DTO) لتسهيل العرض.
    /// </summary>
    /// <returns>قائمة من ExpenseDto محصورة داخل Result</returns>
    Task<Result<List<ExpenseDto>>> GetAllAsync();

    /// <summary>
    /// يجلب بيانات مصروف محدد بصيغة (DTO).
    /// </summary>
    /// <param name="id">معرف المصروف</param>
    /// <returns>كائن ExpenseDto إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<ExpenseDto?>> GetByIdAsync(int id);

    /// <summary>
    /// يجلب كيان المصروف بالكامل (Entity) لأغراض التعديل (Binding).
    /// </summary>
    /// <param name="id">معرف المصروف</param>
    /// <returns>كيان Expense إن وُجد، أو null محصوراً داخل Result</returns>
    Task<Result<Expense?>> GetEntityByIdAsync(int id);

    /// <summary>
    /// يسجل مصروفاً جديداً في النظام بعد التحقق من البيانات.
    /// </summary>
    /// <param name="entity">كيان المصروف المراد تسجيله</param>
    /// <returns>كائن ExpenseDto للمصروف المسجل محصوراً داخل Result</returns>
    Task<Result<ExpenseDto>> CreateAsync(Expense entity);

    /// <summary>
    /// يحدث تفاصيل مصروف موجود (المبلغ، التاريخ، الملاحظات).
    /// </summary>
    /// <param name="entity">كيان المصروف مع البيانات المحدثة</param>
    /// <returns>كائن ExpenseDto للمصروف المحدث محصوراً داخل Result</returns>
    Task<Result<ExpenseDto>> UpdateAsync(Expense entity);

    /// <summary>
    /// يحذف حركة مصروف مسجلة بالخطأ.
    /// </summary>
    /// <param name="id">معرف المصروف المراد حذفه</param>
    /// <returns>Result يشير إلى نجاح أو فشل العملية</returns>
    Task<Result> DeleteAsync(int id);
}
