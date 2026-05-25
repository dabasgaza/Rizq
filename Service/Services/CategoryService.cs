using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Service.Common;
using Service.Data;
using Service.Interfaces;

namespace Service.Services;

/// <summary>
/// خدمة الفئات — تقوم بإدارة عمليات الفئات (Categories) في النظام.
/// الفئات تُستخدم لتنظيم المنتجات ضمن مجموعات مثل "مشروبات" و"مواد غذائية" و"منظفات".
/// توفر هذه الخدمة عمليتين أساسيتين:
/// 1- جلب جميع الفئات لعرضها في قوائم منسدلة عند إضافة أو تعديل منتج.
/// 2- إضافة فئة جديدة مع التحقق من عدم وجود فئة مكررة بنفس الاسم.
/// جميع العمليات تتعامل مع قاعدة البيانات عبر DbContext ويتم تسجيل الأخطاء في حال حدوثها.
/// </summary>
public class CategoryService(IDbContextFactory factory, ILogger<CategoryService> logger) : ICategoryService
{
    private readonly ILogger<CategoryService> _logger = logger;

    /// <summary>
    /// جلب جميع الفئات المخزنة في قاعدة البيانات وترتيبها أبجدياً حسب الاسم.
    /// تقوم الدالة بفتح اتصال بقاعدة البيانات، ثم استعلام جميع سجلات الفئات
    /// وترتيبها تصاعدياً (A-Z) حسب حقل Name.
    /// تُستخدم هذه القائمة عادةً في الواجهة لعرض خيارات الفئات في القوائم المنسدلة
    /// عند إضافة أو تعديل منتج، أو في شاشات التقارير والفلترة.
    /// في حال نجحت العملية تُعاد قائمة الفئات مرتبة. في حال حدوث خطأ في قاعدة البيانات
    /// يتم تسجيل الخطأ في السجل (Log) وإعادة رسالة فشل.
    /// </summary>
    /// <returns>قائمة بجميع الفئات مرتبة أبجدياً تصاعدياً. في حال الفشل تُعاد رسالة الخطأ.</returns>
    public async Task<Result<List<Category>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var categories = await db.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();
            return Result<List<Category>>.Success(categories);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<List<Category>>(_logger);
        }
    }

    /// <summary>
    /// إضافة فئة جديدة إلى النظام مع التحقق الكامل من صحة البيانات.
    /// تمر العملية بالخطوات التالية:
    /// 1- التحقق من أن اسم الفئة غير فارغ (إذا كان فارغاً تُعاد رسالة "اسم الفئة مطلوب").
    /// 2- التحقق من عدم وجود فئة أخرى بنفس الاسم في قاعدة البيانات (تتم المقارنة بتجاهل حالة الأحرف).
    /// 3- إذا وُجدت فئة مكررة تُعاد رسالة "هذه الفئة موجودة بالفعل".
    /// 4- تنظيف البيانات (إزالة المسافات الزائدة من الاسم، وتعيين قيمة افتراضية للوصف إن كان فارغاً).
    /// 5- إضافة الفئة إلى قاعدة البيانات وحفظ التغييرات.
    /// 6- إعادة الفئة المُنشأة مع المعرف الجديد الذي ولّدته قاعدة البيانات.
    /// في حال حدوث أي خطأ أثناء الحفظ يتم تسجيله وإعادة رسالة فشل.
    /// قواعد العمل المهمة: أسماء الفئات يجب أن تكون فريدة (غير مكررة)،
    /// والاسم يعتبر مكرراً حتى لو اختلفت حالة الأحرف (مثال: "مواد" = "مواد").
    /// </summary>
    /// <param name="category">كيان الفئة المراد إضافته ويحتوي على الاسم (Name) والوصف (Description). الاسم إلزامي والوصف اختياري.</param>
    /// <returns>الفئة المُنشأة مع المعرف الجديد (Id) الذي ولّدته قاعدة البيانات. أو رسالة خطأ توضيحية في حال فشل العملية.</returns>
    public async Task<Result<Category>> CreateAsync(Category category)
    {
        try
        {
            // التحقق من أن اسم الفئة ليس فارغاً
            if (string.IsNullOrWhiteSpace(category.Name))
            {
                return Result<Category>.Failure("اسم الفئة مطلوب");
            }

            using var db = factory.Create();
            // التحقق من عدم وجود فئة بنفس الاسم (تجاهل حالة الأحرف)
            var exists = await db.Categories
                .AnyAsync(c => c.Name.ToLower() == category.Name.Trim().ToLower());

            if (exists)
            {
                return Result<Category>.Failure("هذه الفئة موجودة بالفعل");
            }

            category.Name = category.Name.Trim();
            category.Description ??= "";
            db.Categories.Add(category);
            await db.SaveChangesAsync();

            return Result<Category>.Success(category);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<Category>(_logger);
        }
    }

    /// <summary>
    /// تحديث بيانات فئة موجودة في النظام.
    /// الخطوات:
    /// 1- التحقق من أن الاسم غير فارغ بعد إزالة المسافات الزائدة.
    /// 2- التحقق من عدم وجود فئة أخرى بنفس الاسم (باستثناء الفئة الحالية نفسها).
    /// 3- إذا وُجدت فئة أخرى بنفس الاسم تُعاد رسالة "هناك فئة أخرى بنفس الاسم".
    /// 4- تحديث الفئة وحفظ التغييرات.
    /// </summary>
    public async Task<Result<Category>> UpdateAsync(Category category)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(category.Name))
            {
                return Result<Category>.Failure("اسم الفئة مطلوب");
            }

            category.Name = category.Name.Trim();

            using var db = factory.Create();
            // منع التكرار مع استثناء الفئة الحالية نفسها
            var exists = await db.Categories
                .AnyAsync(c => c.Name.ToLower() == category.Name.ToLower() && c.Id != category.Id);

            if (exists)
            {
                return Result<Category>.Failure("هناك فئة أخرى بنفس الاسم");
            }

            category.Description ??= "";
            db.Categories.Update(category);
            await db.SaveChangesAsync();

            return Result<Category>.Success(category);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<Category>(_logger);
        }
    }

    /// <summary>
    /// حذف فئة من النظام مع التحقق من عدم ارتباطها بمنتجات.
    /// </summary>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var category = await db.Categories.FindAsync(id);
            if (category == null)
            {
                return Result.Failure("الفئة غير موجودة");
            }

            // التحقق من عدم استخدام الفئة في المنتجات
            var inUse = await db.Products.AnyAsync(p => p.CategoryId == id);
            if (inUse)
            {
                return Result.Failure("لا يمكن حذف هذه الفئة لأنها مرتبطة بمنتجات موجودة في النظام");
            }

            db.Categories.Remove(category);
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult(_logger);
        }
    }
}
