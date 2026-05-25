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
/// خدمة المنتجات — المسؤولة عن إدارة جميع عمليات المنتجات في النظام.
/// المنتجات هي السلع أو الخدمات التي تبيعها المنشأة، ولكل منتج اسم وباركود وسعر بيع
/// وسعر تكلفة وكمية متوفرة وفئة وفئة وحدة قياس.
/// تشمل مسؤوليات الخدمة:
/// 1- جلب المنتجات النشطة فقط (IsActive == true) بصيغة ProductDto للعرض.
/// 2- جلب منتج محدد بصيغة DTO أو Entity كامل.
/// 3- إضافة منتج جديد مع التحقق من البيانات عبر Validator.
/// 4- تعديل منتج موجود مع التحقق من البيانات.
/// 5- حذف منتج — مع العلم أن النظام يستخدم الحذف المنطقي (Soft Delete)
///    بتعطيل المنتج (IsActive = false) بدلاً من حذفه فعلياً، للحفاظ على سلامة
///    فواتير المبيعات والمشتريات السابقة التي تشير إلى هذا المنتج.
/// جميع عمليات الكتابة تخضع للتحقق عبر Validator قبل التنفيذ.
/// </summary>
public class ProductService(IDbContextFactory factory, IValidator<Product> validator, ILogger<ProductService> logger) : IProductService
{
    private readonly ILogger<ProductService> _logger = logger;

    /// <summary>
    /// جلب جميع المنتجات النشطة (غير المحذوفة منطقياً) من قاعدة البيانات.
    /// تقوم الدالة باستعلام المنتجات التي تكون حالتها IsActive == true فقط،
    /// أي أنها تستبعد المنتجات المعطلة أو المحذوفة منطقياً (Soft Delete).
    /// يتم تحويل النتيجة إلى ProductDto الذي يحتوي على الحقول الأساسية للعرض:
    /// المعرف، الاسم، الباركود، اسم الفئة، الكمية المتوفرة، سعر البيع، سعر التكلفة.
    /// يتم جلب اسم الفئة عبر العلاقة (Category.Name) — وبالتالي يجب أن تكون
    /// العلاقة بين Product و Category محملة (Eager Loading) عبر Include.
    /// تُستخدم هذه الدالة في شاشات البيع وقائمة المنتجات والتقارير.
    /// في حال نجحت العملية تُعاد قائمة المنتجات النشطة. في حال الخطأ يُسجل وتُعاد رسالة فشل.
    /// </summary>
    /// <returns>قائمة ProductDto تحتوي على المنتجات النشطة فقط (معرف، اسم، باركود، فئة، مخزون، سعر بيع، سعر تكلفة).</returns>
    public async Task<Result<List<ProductDto>>> GetAllAsync()
    {
        try
        {
            // إنشاء اتصال بقاعدة البيانات باستخدام المصنع (Factory)
            using var db = factory.Create();
            var products = await db.Products
                .Where(p => p.IsActive) // استرجاع المنتجات الفعالة فقط
                .Select(p => new ProductDto( // تحويل (Projection) من Product إلى ProductDto
                    p.Id,
                    p.Name,
                    p.Barcode,
                    p.Category.Name,
                    p.CurrentStock,
                    p.SellPrice,
                    p.CostPrice
                ))
                .ToListAsync();

            // إرجاع النتيجة بنجاح
            return Result<List<ProductDto>>.Success(products);
        }
        catch (Exception ex)
        {
            // في حال حدوث خطأ يتم تسجيله وإرجاع نتيجة فشل
            return ex.ToFailureResult<List<ProductDto>>(_logger);
        }
    }

    /// <summary>
    /// جلب بيانات منتج محدد عن طريق معرفه وإعادتها بصيغة ProductDto.
    /// تُستخدم هذه الدالة عندما نريد عرض تفاصيل منتج معين في واجهة المستخدم،
    /// مثل شاشة تفاصيل المنتج أو عند إضافة منتج إلى فاتورة.
    /// تقوم بالبحث في قاعدة البيانات عن المنتج ذي المعرف المطلوب،
    /// وتحويل النتيجة إلى ProductDto.
    /// إذا لم يُعثر على منتج بهذا المعرف تُعاد قيمة null.
    /// في حال حدوث مشكلة في قاعدة البيانات يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <param name="id">معرف المنتج (رقم فريد) المراد البحث عنه.</param>
    /// <returns>كائن ProductDto يحتوي على بيانات المنتج إذا وُجد، أو null إذا لم يُعثر عليه. أو رسالة خطأ.</returns>
    public async Task<Result<ProductDto?>> GetByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var product = await db.Products
                .Where(p => p.Id == id)
                .Select(p => new ProductDto(
                    p.Id,
                    p.Name,
                    p.Barcode,
                    p.Category.Name,
                    p.CurrentStock,
                    p.SellPrice,
                    p.CostPrice
                ))
                .FirstOrDefaultAsync();

            return Result<ProductDto?>.Success(product);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<ProductDto?>(_logger);
        }
    }

    /// <summary>
    /// جلب كيان المنتج الكامل (Product Entity) بدلاً من ProductDto.
    /// الفرق بين هذه الدالة و GetByIdAsync أن هذه الدالة تُعيد كيان Product الكامل
    /// بجميع خصائصه (بما في ذلك الخصائص غير الموجودة في ProductDto).
    /// تُستخدم هذه الدالة بشكل أساسي في:
    /// - واجهات التعديل (Dialog Binding) حيث نحتاج الكيان الكامل للتعديل.
    /// - العمليات التي تحتاج خصائص إضافية مثل IsActive أو UnitOfMeasureId.
    /// تستخدم طريقة FindAsync للبحث عن الكيان عن طريق المعرف الأساسي (Primary Key).
    /// إذا لم يُعثر على المنتج تُعاد قيمة null.
    /// </summary>
    /// <param name="id">معرف المنتج (رقم فريد) المراد البحث عنه.</param>
    /// <returns>كيان Product الكامل إذا وُجد، أو null إذا لم يُعثر عليه. أو رسالة خطأ.</returns>
    public async Task<Result<Product?>> GetEntityByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Products.FindAsync(id);
            return Result<Product?>.Success(entity);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<Product?>(_logger);
        }
    }

    /// <summary>
    /// إضافة منتج جديد إلى النظام.
    /// الهدف هو إدخال منتج جديد لقائمة المنتجات ليصبح متاحاً للبيع والشراء.
    /// الخطوات التي تمر بها العملية:
    /// 1- التحقق من صحة بيانات المنتج باستخدام Validator (يتحقق من الاسم والباركود والأسعار إلخ).
    /// 2- إذا فشل التحقق، تُعاد رسالة الخطأ من Validator مباشرة.
    /// 3- إذا نجح التحقق، يُضاف المنتج إلى قاعدة البيانات ويتم حفظ التغييرات.
    /// 4- بعد الحفظ، يُعاد كائن ProductDto يحتوي على بيانات المنتج الجديد
    ///    بما في ذلك المعرف (Id) الذي ولّدته قاعدة البيانات تلقائياً واسم الفئة.
    /// ملاحظة: المنتج الجديد يُضاف بحالة نشط (IsActive = true) تلقائياً.
    /// في حال حدوث خطأ أثناء الحفظ يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <param name="entity">كيان المنتج المراد إضافته (الاسم والباركود وسعر البيع والتكلفة والفئة إلخ). يجب أن يكون الاسم غير فارغ.</param>
    /// <returns>كائن ProductDto للمنتج المُضاف مع المعرف الجديد واسم الفئة. أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<ProductDto>> CreateAsync(Product entity)
    {
        // التحقق من صحة بيانات المنتج باستخدام خدمة التحقق (Validator)
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<ProductDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Products.Add(entity); // إضافة المنتج للسياق
            await db.SaveChangesAsync(); // حفظ التغييرات في قاعدة البيانات

            // إرجاع المنتج الجديد بصيغة Dto
            return Result<ProductDto>.Success(new ProductDto(
                entity.Id, entity.Name, entity.Barcode,
                entity.Category?.Name ?? "", entity.CurrentStock, entity.SellPrice, entity.CostPrice));
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<ProductDto>(_logger);
        }
    }

    /// <summary>
    /// تحديث بيانات منتج موجود في النظام.
    /// يُستخدم عندما نريد تعديل أسعار المنتج أو اسمه أو باركوده أو تغيير فئته.
    /// الخطوات:
    /// 1- التحقق من صحة البيانات المُعدّلة باستخدام Validator.
    /// 2- إذا فشل التحقق، تُعاد رسالة الخطأ.
    /// 3- إذا نجح التحقق، يتم تحديث كيان المنتج في قاعدة البيانات باستخدام Update.
    /// 4- حفظ التغييرات وإعادة كائن ProductDto بالبيانات المحدّثة.
    /// ملاحظة مهمة: يجب أن يحتوي الكيان المرسل على المعرف (Id) الصحيح للمنتج المطلوب تعديله.
    /// هذه الدالة تستبدل جميع قيم المنتج بالقيم الجديدة المرسلة.
    /// الحقول مثل CurrentStock لا تتأثر بهذه العملية (تُدار من خلال فواتير البيع والشراء).
    /// </summary>
    /// <param name="entity">كيان المنتج بعد التعديل (يجب أن يحتوي على المعرف Id الخاص بالمنتج المطلوب تعديله).</param>
    /// <returns>كائن ProductDto للمنتج المحدّث. أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<ProductDto>> UpdateAsync(Product entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<ProductDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Products.Update(entity); // تحديث بيانات المنتج
            await db.SaveChangesAsync(); // تطبيق التحديثات

            return Result<ProductDto>.Success(new ProductDto(
                entity.Id, entity.Name, entity.Barcode,
                entity.Category?.Name ?? "", entity.CurrentStock, entity.SellPrice, entity.CostPrice));
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<ProductDto>(_logger);
        }
    }

    /// <summary>
    /// حذف منتج — مع العلم أن النظام لا يقوم بحذف المنتج فعلياً من قاعدة البيانات.
    /// بدلاً من الحذف الفعلي (Hard Delete)، يقوم النظام بتعطيل المنتج (Soft Delete)
    /// عن طريق تعيين الخاصية IsActive = false.
    /// سبب استخدام Soft Delete:
    /// - فواتير المبيعات والمشتريات السابقة تحتوي على مراجع للمنتج.
    /// - حذف المنتج فعلياً سيؤدي إلى فقدان هذه المراجع وحدوث أخطاء في التقارير.
    /// - بتعطيل المنتج يختفي من قوائم البيع والمنتجات النشطة لكن تبقى مراجعه سليمة.
    /// الخطوات:
    /// 1- البحث عن المنتج في قاعدة البيانات.
    /// 2- إذا لم يُوجد تُعاد رسالة "المنتج غير موجود".
    /// 3- التحقق من عدم وجود أصناف بيع مرتبطة بالمنتج (SaleItems).
    ///    إذا وُجدت مبيعات سابقة للمنتج تُعاد رسالة تمنع الحذف (حتى التعطيل).
    /// 4- تعطيل المنتج (IsActive = false) دون حذفه من قاعدة البيانات.
    /// 5- حفظ التغييرات وإعادة نتيجة نجاح.
    /// </summary>
    /// <param name="id">معرف المنتج المراد حذفه (تعطيله).</param>
    /// <returns>نتيجة العملية: Success إذا تم تعطيل المنتج بنجاح. Failure مع رسالة توضيحية في حال وجود خطأ أو مبيعات مرتبطة.</returns>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();

            // البحث عن المنتج
            var entity = await db.Products.FindAsync(id);
            if (entity is null)
                return Result.Failure("المنتج غير موجود");

            // لا يمكن حذف المنتج حتى ولو تعطيلاً في حال كان مقترناً بمبيعات
            // لمنع حدوث مشاكل في الاستعلامات
            if (await db.SaleItems.AnyAsync(si => si.ProductId == id))
                return Result.Failure("لا يمكن حذف المنتج لأنه موجود في فواتير مبيعات");

            // تعطيل المنتج (Soft Delete)
            entity.IsActive = false;
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult(_logger);
        }
    }
}
