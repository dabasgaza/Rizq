using Domain.Dtos;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Service.Common;
using Service.Data;
using Service.Interfaces;
using Service.Validation;

namespace Service.Services;

/// <summary>
/// خدمة المصروفات — المسؤولة عن إدارة جميع عمليات المصروفات في النظام.
/// المصروفات تشمل جميع النفقات التشغيلية مثل الإيجار والفواتير والرواتب والصيانة
/// وخلافه من المصاريف اليومية والشهرية.
/// توفر الخدمة العمليات الأساسية:
/// 1- جلب جميع المصروفات أو مصروف محدد (بصيغة ExpenseDto للعرض أو Expense Entity للتعديل).
/// 2- إضافة مصروف جديد مع التحقق من صحة البيانات عبر Validator.
/// 3- تعديل مصروف موجود مع التحقق من صحة البيانات الجديدة.
/// 4- حذف مصروف مع التحقق من وجوده قبل الحذف.
/// يتم تحويل البيانات إلى ExpenseDto عند العرض لتخفيف حجم البيانات المرسلة
/// ولإظهار الحقول المطلوبة فقط (التاريخ، الفئة، الوصف، المبلغ).
/// جميع الأخطاء تُسجل في ملف السجل (Log) عبر ILogger.
/// </summary>
public class ExpenseService(IDbContextFactory factory, IValidator<Expense> validator, ILogger<ExpenseService> logger) : IExpenseService
{
    private readonly ILogger<ExpenseService> _logger = logger;

    /// <summary>
    /// جلب جميع المصروفات المسجلة في قاعدة البيانات وتحويلها إلى ExpenseDto.
    /// تُستخدم هذه الدالة في شاشة قائمة المصروفات الأساسية.
    /// تقوم بفتح اتصال بقاعدة البيانات، واستعلام جميع سجلات المصروفات،
    /// وتحويل كل سجل إلى ExpenseDto الذي يحتوي فقط على:
    /// المعرف، التاريخ، الفئة، الوصف، المبلغ.
    /// يتم استخدام الإسقاط (Projection) عبر Select لتقليل كمية البيانات المنقولة
    /// وتحسين أداء الاستعلام.
    /// تُعاد القائمة مرتبة حسب ترتيب الإضافة في قاعدة البيانات (الأحدث في الأسفل).
    /// في حال نجحت العملية تُعاد القائمة. في حال حدوث خطأ يُسجل وتُعاد رسالة فشل.
    /// </summary>
    /// <returns>قائمة تحتوي على جميع المصروفات بصيغة ExpenseDto (المعرف، التاريخ، الفئة، الوصف، المبلغ).</returns>
    public async Task<Result<List<ExpenseDto>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var expenses = await db.Expenses
                .Select(e => new ExpenseDto(
                    e.Id,
                    e.Date,
                    e.Category,
                    e.Description,
                    e.Amount
                ))
                .ToListAsync();
            return Result<List<ExpenseDto>>.Success(expenses);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<List<ExpenseDto>>(_logger);
        }
    }

    /// <summary>
    /// جلب مصروف محدد عن طريق معرفه وعرضه بصيغة ExpenseDto.
    /// تُستخدم هذه الدالة عندما نريد عرض تفاصيل مصروف معين أو
    /// عند فتح نافذة تعديل مصروف (بعد تحميل البيانات الأولية).
    /// تقوم بالبحث في قاعدة البيانات عن المصروف ذي المعرف المطلوب،
    /// وتحويل النتيجة إلى ExpenseDto (المعرف، التاريخ، الفئة، الوصف، المبلغ).
    /// إذا لم يُعثر على مصروف بهذا المعرف تُعاد قيمة null دون خطأ.
    /// في حال حدوث مشكلة في قاعدة البيانات يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <param name="id">معرف المصروف (رقم فريد) المراد البحث عنه.</param>
    /// <returns>كائن ExpenseDto يحتوي على بيانات المصروف إذا وُجد، أو null إذا لم يُعثر عليه. أو رسالة خطأ في حال مشكلة في قاعدة البيانات.</returns>
    public async Task<Result<ExpenseDto?>> GetByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var expense = await db.Expenses
                .Where(e => e.Id == id)
                .Select(e => new ExpenseDto(
                    e.Id,
                    e.Date,
                    e.Category,
                    e.Description,
                    e.Amount
                ))
                .FirstOrDefaultAsync();
            return Result<ExpenseDto?>.Success(expense);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<ExpenseDto?>(_logger);
        }
    }

    /// <summary>
    /// جلب كيان المصروف الكامل (Entity) بدلاً من DTO.
    /// الفرق بين هذه الدالة و GetByIdAsync أن هذه الدالة تُعيد كيان Expense الكامل
    /// بجميع خصائصه (حتى تلك غير الموجودة في ExpenseDto).
    /// تُستخدم هذه الدالة بشكل أساسي في:
    /// - واجهات التعديل (Dialog Binding) حيث نحتاج الكيان الكامل للتعديل.
    /// - العمليات التي تحتاج خصائص إضافية غير متوفرة في ExpenseDto.
    /// تستخدم طريقة FindAsync للبحث عن الكيان عن طريق المعرف الأساسي (Primary Key).
    /// إذا لم يُعثر على المصروف تُعاد قيمة null.
    /// </summary>
    /// <param name="id">معرف المصروف (رقم فريد) المراد البحث عنه.</param>
    /// <returns>كيان Expense الكامل إذا وُجد، أو null إذا لم يُعثر عليه. أو رسالة خطأ في حال وجود مشكلة.</returns>
    public async Task<Result<Expense?>> GetEntityByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Expenses.FindAsync(id);
            return Result<Expense?>.Success(entity);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<Expense?>(_logger);
        }
    }

    /// <summary>
    /// إضافة مصروف جديد إلى النظام.
    /// الهدف هو توثيق أي نفقة مالية تقوم بها المنشأة (مثل فاتورة كهرباء، إيجار، رواتب).
    /// الخطوات التي تمر بها العملية:
    /// 1- التحقق من صحة بيانات المصروف باستخدام Validator (يتحقق من أن المبلغ موجب وأن التاريخ صحيح إلخ).
    /// 2- إذا فشل التحقق، تُعاد رسالة الخطأ مباشرة.
    /// 3- إذا نجح التحقق، يُضاف المصروف إلى قاعدة البيانات ويتم حفظ التغييرات.
    /// 4- بعد الحفظ، يُعاد كائن ExpenseDto يحتوي على بيانات المصروف الجديد
    ///    بما في ذلك المعرف (Id) الذي ولّدته قاعدة البيانات تلقائياً.
    /// في حال حدوث خطأ أثناء الحفظ يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <param name="entity">كيان المصروف المراد إضافته (يحتوي على التاريخ والفئة والوصف والمبلغ). يجب أن يكون المبلغ أكبر من صفر.</param>
    /// <returns>كائن ExpenseDto للمصروف المُنشأ مع المعرف الجديد (Id). أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<ExpenseDto>> CreateAsync(Expense entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<ExpenseDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Expenses.Add(entity);
            await db.SaveChangesAsync();

            return Result<ExpenseDto>.Success(new ExpenseDto(
                entity.Id, entity.Date, entity.Category, entity.Description, entity.Amount));
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<ExpenseDto>(_logger);
        }
    }

    /// <summary>
    /// تحديث بيانات مصروف موجود في النظام.
    /// يُستخدم هذا الإجراء عندما نحتاج إلى تصحيح بيانات مصروف سابق
    /// (مثل تغيير المبلغ أو تصحيح التاريخ أو تعديل الوصف).
    /// الخطوات التي تمر بها العملية:
    /// 1- التحقق من صحة البيانات المُعدّلة باستخدام Validator (نفس التحقق المستخدم في الإضافة).
    /// 2- إذا فشل التحقق، تُعاد رسالة الخطأ.
    /// 3- إذا نجح التحقق، يتم تحديث بيانات المصروف في قاعدة البيانات.
    /// 4- حفظ التغييرات وإعادة كائن ExpenseDto بالبيانات المحدّثة.
    /// ملاحظة مهمة: يجب أن يحتوي الكيان المرسل على المعرف (Id) الصحيح للمصروف المطلوب تعديله.
    /// هذه الدالة تستبدل جميع قيم المصروف بالقيم الجديدة المرسلة.
    /// </summary>
    /// <param name="entity">كيان المصروف بعد التعديل (يجب أن يحتوي على المعرف Id الخاص بالمصروف المطلوب تعديله).</param>
    /// <returns>كائن ExpenseDto للمصروف المحدّث. أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<ExpenseDto>> UpdateAsync(Expense entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<ExpenseDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Expenses.Update(entity);
            await db.SaveChangesAsync();

            return Result<ExpenseDto>.Success(new ExpenseDto(
                entity.Id, entity.Date, entity.Category, entity.Description, entity.Amount));
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<ExpenseDto>(_logger);
        }
    }

    /// <summary>
    /// حذف مصروف من النظام بشكل نهائي.
    /// الخطوات:
    /// 1- البحث عن المصروف في قاعدة البيانات باستخدام المعرف (Id).
    /// 2- إذا لم يُعثر على المصروف تُعاد رسالة "المصروف غير موجود".
    /// 3- إذا وُجد المصروف، يتم حذفه نهائياً من قاعدة البيانات.
    /// 4- حفظ التغييرات وإعادة نتيجة نجاح.
    /// ملاحظة: هذا الحذف نهائي ولا يمكن التراجع عنه.
    /// يُنصح باستخدام هذه الدالة فقط عند الضرورة وبعد التأكد من صحة الحذف.
    /// في حال حدوث خطأ أثناء الحذف يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <param name="id">معرف المصروف المراد حذفه.</param>
    /// <returns>نتيجة العملية: Success إذا تم الحذف بنجاح. Failure مع رسالة توضيحية في حال وجود خطأ.</returns>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Expenses.FindAsync(id);
            if (entity is null)
                return Result.Failure("المصروف غير موجود");

            db.Expenses.Remove(entity);
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult(_logger);
        }
    }
}
