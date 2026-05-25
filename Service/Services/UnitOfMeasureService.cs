using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Service.Common;
using Service.Data;
using Service.Interfaces;

namespace Service.Services;

/// <summary>
/// خدمة وحدات القياس — المسؤولة عن إدارة قائمة وحدات القياس في النظام.
/// وحدات القياس تُستخدم لقياس كمية المنتجات مثل: كجم (كيلوغرام)، قطعة، لتر،
/// كرتون، حبة، طن، إلخ.
/// توفر الخدمة العمليات التالية:
/// 1- جلب جميع وحدات القياس (مرتبة أبجدياً) لعرضها في القوائم المنسدلة.
/// 2- إضافة وحدة قياس جديدة مع التحقق من عدم وجود اسم مكرر.
/// 3- تعديل وحدة قياس موجودة مع التحقق من عدم وجود وحدة أخرى بنفس الاسم.
/// 4- حذف وحدة قياس مع التحقق من عدم ارتباطها بأي منتج في النظام.
/// قواعد العمل المهمة:
/// - لا يمكن حذف وحدة قياس مرتبطة بمنتجات (حماية للبيانات).
/// - أسماء وحدات القياس يجب أن تكون فريدة (غير مكررة)، وتتم المقارنة بتجاهل حالة الأحرف.
/// </summary>
public class UnitOfMeasureService(IDbContextFactory factory, ILogger<UnitOfMeasureService> logger) : IUnitOfMeasureService
{
    private readonly ILogger<UnitOfMeasureService> _logger = logger;

    /// <summary>
    /// جلب جميع وحدات القياس المسجلة في قاعدة البيانات وترتيبها أبجدياً حسب الاسم.
    /// تُستخدم هذه الدالة بشكل أساسي لملء القوائم المنسدلة (ComboBox/DropDown)
    /// في شاشات إضافة وتعديل المنتجات.
    /// تقوم بفتح اتصال بقاعدة البيانات، واستعلام جميع سجلات وحدات القياس،
    /// وترتيبها تصاعدياً (A-Z) حسب حقل Name.
    /// في حال نجحت العملية تُعاد القائمة مرتبة. في حال حدوث خطأ يُسجل وتُعاد رسالة فشل.
    /// </summary>
    /// <returns>قائمة بجميع وحدات القياس مرتبة أبجدياً تصاعدياً. أو رسالة خطأ في حال الفشل.</returns>
    public async Task<Result<List<UnitOfMeasure>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var list = await db.UnitsOfMeasure
                .OrderBy(u => u.Name)
                .ToListAsync();
            return Result<List<UnitOfMeasure>>.Success(list);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<List<UnitOfMeasure>>(_logger);
        }
    }

    /// <summary>
    /// إضافة وحدة قياس جديدة إلى النظام.
    /// تُستخدم لإضافة خيارات قياس جديدة مثل "كجم"، "قطعة"، "لتر"، إلخ.
    /// الخطوات:
    /// 1- التحقق من أن الاسم غير فارغ — إذا كان فارغاً تُعاد رسالة "اسم وحدة القياس مطلوب".
    /// 2- إزالة المسافات الزائدة من الاسم (Trim).
    /// 3- التحقق من عدم وجود وحدة قياس أخرى بنفس الاسم في قاعدة البيانات
    ///    (تتم المقارنة بتجاهل حالة الأحرف — "كجم" = "كجم").
    /// 4- إذا وُجد اسم مكرر تُعاد رسالة "هذه الوحدة موجودة بالفعل".
    /// 5- إضافة وحدة القياس إلى قاعدة البيانات وحفظ التغييرات.
    /// 6- إعادة وحدة القياس المُنشأة مع المعرف الجديد.
    /// في حال حدوث خطأ أثناء الحفظ يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <param name="uom">كيان وحدة القياس المراد إضافته (الاسم فقط مطلوب).</param>
    /// <returns>وحدة القياس المُنشأة مع المعرف الجديد (Id). أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<UnitOfMeasure>> CreateAsync(UnitOfMeasure uom)
    {
        try
        {
            // التحقق من أن الاسم غير فارغ
            if (string.IsNullOrWhiteSpace(uom.Name))
                return Result<UnitOfMeasure>.Failure("اسم وحدة القياس مطلوب");

            uom.Name = uom.Name.Trim();

            using var db = factory.Create();
            // منع التكرار (تجاهل حالة الأحرف)
            var exists = await db.UnitsOfMeasure
                .AnyAsync(u => u.Name.ToLower() == uom.Name.ToLower());

            if (exists)
                return Result<UnitOfMeasure>.Failure("هذه الوحدة موجودة بالفعل");

            db.UnitsOfMeasure.Add(uom);
            await db.SaveChangesAsync();

            return Result<UnitOfMeasure>.Success(uom);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<UnitOfMeasure>(_logger);
        }
    }

    /// <summary>
    /// تحديث بيانات وحدة قياس موجودة في النظام.
    /// الخطوات:
    /// 1- التحقق من أن الاسم غير فارغ بعد إزالة المسافات الزائدة.
    /// 2- التحقق من عدم وجود وحدة قياس أخرى بنفس الاسم
    ///    (باستثناء الوحدة الحالية نفسها — يتم المقارنة باستخدام Id).
    /// 3- إذا وُجدت وحدة أخرى بنفس الاسم تُعاد رسالة "هناك وحدة قياس أخرى بنفس الاسم".
    /// 4- إذا اجتازت التحقق، يتم تحديث وحدة القياس في قاعدة البيانات وحفظ التغييرات.
    /// 5- إعادة وحدة القياس المحدّثة.
    /// ملاحظة: يتم استبدال جميع قيم الكيان بالقيم الجديدة (تحديث كامل وليس جزئي).
    /// </summary>
    /// <param name="uom">كيان وحدة القياس بعد التعديل (يجب أن يحتوي على المعرف Id الصحيح).</param>
    /// <returns>وحدة القياس المحدّثة. أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<UnitOfMeasure>> UpdateAsync(UnitOfMeasure uom)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(uom.Name))
                return Result<UnitOfMeasure>.Failure("اسم وحدة القياس مطلوب");

            uom.Name = uom.Name.Trim();

            using var db = factory.Create();
            // منع التكرار مع استثناء الوحدة الحالية نفسها
            var exists = await db.UnitsOfMeasure
                .AnyAsync(u => u.Name.ToLower() == uom.Name.ToLower() && u.Id != uom.Id);

            if (exists)
                return Result<UnitOfMeasure>.Failure("هناك وحدة قياس أخرى بنفس الاسم");

            db.UnitsOfMeasure.Update(uom);
            await db.SaveChangesAsync();

            return Result<UnitOfMeasure>.Success(uom);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<UnitOfMeasure>(_logger);
        }
    }

    /// <summary>
    /// حذف وحدة قياس من النظام مع التحقق من عدم ارتباطها بمنتجات.
    /// الخطوات:
    /// 1- البحث عن وحدة القياس في قاعدة البيانات باستخدام المعرف (Id).
    /// 2- إذا لم تُوجد تُعاد رسالة "وحدة القياس غير موجودة".
    /// 3- التحقق من عدم وجود منتجات مرتبطة بوحدة القياس هذه
    ///    (إذا كان أي منتج يستخدم هذه الوحدة، يمنع الحذف).
    /// 4- إذا كانت الوحدة مرتبطة بمنتجات تُعاد رسالة
    ///    "لا يمكن حذف هذه الوحدة لأنها مرتبطة بمنتجات موجودة في النظام".
    /// 5- إذا اجتازت التحقق، يتم حذف وحدة القياس نهائياً من قاعدة البيانات.
    /// 6- حفظ التغييرات وإعادة نتيجة نجاح.
    /// هذا القيد يمنع فقدان المرجعية في المنتجات المرتبطة بهذه الوحدة.
    /// </summary>
    /// <param name="id">معرف وحدة القياس المراد حذفها.</param>
    /// <returns>نتيجة العملية: Success إذا تم الحذف بنجاح. Failure مع رسالة توضيحية في حال وجود خطأ أو ارتباط بمنتجات.</returns>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var uom = await db.UnitsOfMeasure.FindAsync(id);
            if (uom == null)
                return Result.Failure("وحدة القياس غير موجودة");

            // التحقق من عدم استخدام وحدة القياس في المنتجات
            var inUse = await db.Products.AnyAsync(p => p.UnitOfMeasureId == id);
            if (inUse)
                return Result.Failure("لا يمكن حذف هذه الوحدة لأنها مرتبطة بمنتجات موجودة في النظام");

            db.UnitsOfMeasure.Remove(uom);
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult(_logger);
        }
    }
}
