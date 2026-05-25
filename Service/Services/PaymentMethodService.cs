using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Service.Common;
using Service.Data;
using Service.Interfaces;

namespace Service.Services;

/// <summary>
/// خدمة طرق الدفع — المسؤولة عن إدارة قائمة طرق الدفع في النظام.
/// طرق الدفع تشمل الخيارات المتاحة للعميل عند إتمام عملية بيع أو شراء
/// مثل: نقدي، آجل، بطاقة ائتمان، شبكة، تحويل بنكي، إلخ.
/// توفر الخدمة العمليات التالية:
/// 1- جلب جميع طرق الدفع (مرتبة أبجدياً) لعرضها في القوائم المنسدلة.
/// 2- إضافة طريقة دفع جديدة مع التحقق من عدم وجود اسم مكرر.
/// 3- تعديل طريقة دفع موجودة مع منع تغيير الاسم إذا كانت الطريقة مستخدمة في مبيعات أو مدفوعات سابقة.
/// 4- حذف طريقة دفع مع التحقق من عدم استخدامها في فواتير مبيعات أو سندات صرف/قبض سابقة.
/// قواعد العمل المهمة:
/// - لا يمكن حذف طريقة دفع مستخدمة في النظام (حماية للبيانات المالية التاريخية).
/// - لا يمكن تغيير اسم طريقة دفع مستخدمة (لضمان اتساق التقارير المالية).
/// - أسماء طرق الدفع يجب أن تكون فريدة (غير مكررة).
/// </summary>
public class PaymentMethodService(IDbContextFactory factory, ILogger<PaymentMethodService> logger) : IPaymentMethodService
{
    private readonly ILogger<PaymentMethodService> _logger = logger;

    /// <summary>
    /// جلب جميع طرق الدفع المسجلة في قاعدة البيانات وترتيبها أبجدياً حسب الاسم.
    /// تُستخدم هذه الدالة بشكل أساسي لملء القوائم المنسدلة (ComboBox/DropDown)
    /// في شاشات إضافة وتعديل فواتير المبيعات والمشتريات والمدفوعات.
    /// تقوم بفتح اتصال بقاعدة البيانات، واستعلام جميع سجلات طرق الدفع،
    /// وترتيبها تصاعدياً (A-Z) حسب حقل Name.
    /// في حال نجحت العملية تُعاد القائمة مرتبة. في حال حدوث خطأ يُسجل وتُعاد رسالة فشل.
    /// </summary>
    /// <returns>قائمة بجميع طرق الدفع مرتبة أبجدياً تصاعدياً. أو رسالة خطأ في حال الفشل.</returns>
    public async Task<Result<List<PaymentMethod>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var list = await db.PaymentMethods
                .OrderBy(p => p.Name)
                .ToListAsync();
            return Result<List<PaymentMethod>>.Success(list);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<List<PaymentMethod>>(_logger);
        }
    }

    /// <summary>
    /// إضافة طريقة دفع جديدة إلى النظام.
    /// يتم استخدام هذه الدالة لإضافة خيارات دفع جديدة مثل "بطاقة فيزا" أو "تحويل بنكي".
    /// الخطوات:
    /// 1- التحقق من أن اسم طريقة الدفع غير فارغ (إذا كان فارغاً تُعاد رسالة خطأ).
    /// 2- إزالة المسافات الزائدة من الاسم (Trim).
    /// 3- التحقق من عدم وجود طريقة دفع أخرى بنفس الاسم (تتم المقارنة بتجاهل حالة الأحرف).
    /// 4- إذا وُجد اسم مكرر تُعاد رسالة "طريقة الدفع هذه موجودة بالفعل".
    /// 5- إضافة طريقة الدفع إلى قاعدة البيانات وحفظ التغييرات.
    /// 6- إعادة طريقة الدفع المُنشأة مع المعرف الجديد.
    /// </summary>
    /// <param name="pm">كيان طريقة الدفع المراد إضافته (يحتوي على الاسم على الأقل).</param>
    /// <returns>طريقة الدفع المُنشأة مع المعرف الجديد (Id). أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<PaymentMethod>> CreateAsync(PaymentMethod pm)
    {
        try
        {
            // التحقق من أن الاسم غير فارغ
            if (string.IsNullOrWhiteSpace(pm.Name))
                return Result<PaymentMethod>.Failure("اسم طريقة الدفع مطلوب");

            pm.Name = pm.Name.Trim();

            using var db = factory.Create();
            // منع التكرار (تجاهل حالة الأحرف)
            var exists = await db.PaymentMethods
                .AnyAsync(p => p.Name.ToLower() == pm.Name.ToLower());

            if (exists)
                return Result<PaymentMethod>.Failure("طريقة الدفع هذه موجودة بالفعل");

            db.PaymentMethods.Add(pm);
            await db.SaveChangesAsync();

            return Result<PaymentMethod>.Success(pm);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<PaymentMethod>(_logger);
        }
    }

    /// <summary>
    /// تحديث بيانات طريقة دفع موجودة في النظام.
    /// تمر العملية بعدة مراحل من التحقق:
    /// 1- التحقق من أن الاسم غير فارغ بعد إزالة المسافات الزائدة.
    /// 2- البحث عن الكيان الأصلي في قاعدة البيانات — إذا لم يُوجد تُعاد رسالة "طريقة الدفع غير موجودة".
    /// 3- التحقق من عدم وجود طريقة دفع أخرى بنفس الاسم (باستثناء الطريقة الحالية نفسها).
    /// 4- التحقق المهم: إذا تغيّر اسم طريقة الدفع، نتأكد من أنها غير مستخدمة في فواتير مبيعات
    ///    أو مدفوعات سابقة — لأن تغيير الاسم سيؤثر على التقارير المالية التاريخية.
    /// 5- إذا كانت مستخدمة وتم تغيير الاسم، تُعاد رسالة تمنع التعديل.
    /// 6- إذا اجتازت جميع الشروط، يتم تحديث الاسم وحفظ التغييرات.
    /// هذه القيود تحافظ على اتساق البيانات المالية والتقارير التاريخية في النظام.
    /// </summary>
    /// <param name="pm">كيان طريقة الدفع بعد التعديل (يجب أن يحتوي على المعرف Id والاسم الجديد).</param>
    /// <returns>طريقة الدفع المحدّثة بعد الحفظ. أو رسالة خطأ توضيحية تشرح سبب الرفض.</returns>
    public async Task<Result<PaymentMethod>> UpdateAsync(PaymentMethod pm)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(pm.Name))
                return Result<PaymentMethod>.Failure("اسم طريقة الدفع مطلوب");

            pm.Name = pm.Name.Trim();

            using var db = factory.Create();
            var original = await db.PaymentMethods.FindAsync(pm.Id);
            if (original == null)
                return Result<PaymentMethod>.Failure("طريقة الدفع غير موجودة");

            var exists = await db.PaymentMethods
                .AnyAsync(p => p.Name.ToLower() == pm.Name.ToLower() && p.Id != pm.Id);

            if (exists)
                return Result<PaymentMethod>.Failure("هناك طريقة دفع أخرى بنفس الاسم");

            // إذا تغيّر الاسم، نتحقق من أن طريقة الدفع غير مستخدمة في فواتير المبيعات أو المدفوعات السابقة
            if (original.Name != pm.Name)
            {
                var inUse = await db.Sales.AnyAsync(s => s.PaymentMethodId == pm.Id) ||
                             await db.Payments.AnyAsync(p => p.PaymentMethodId == pm.Id);
                if (inUse)
                    return Result<PaymentMethod>.Failure("لا يمكن تعديل اسم طريقة الدفع لأنها مستخدمة بالفعل في مبيعات أو عمليات سابقة.");
            }

            original.Name = pm.Name;
            db.PaymentMethods.Update(original);
            await db.SaveChangesAsync();

            return Result<PaymentMethod>.Success(original);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<PaymentMethod>(_logger);
        }
    }

    /// <summary>
    /// حذف طريقة دفع من النظام مع التحقق من عدم استخدامها.
    /// قبل الحذف، تقوم الدالة بالتحقق من:
    /// 1- وجود طريقة الدفع في قاعدة البيانات — إذا لم تُوجد تُعاد رسالة "طريقة الدفع غير موجودة".
    /// 2- عدم استخدام طريقة الدفع هذه في أي فاتورة مبيعات سابقة.
    /// 3- عدم استخدامها في أي سند دفع (Payment) سابق.
    /// في حال كانت طريقة الدفع مستخدمة في أي عملية سابقة، يُمنع الحذف وتُعاد رسالة توضيحية.
    /// هذا القيد يمنع فقدان المرجعية في السجلات المالية التاريخية.
    /// إذا اجتازت جميع الشروط، يتم حذف طريقة الدفع نهائياً من قاعدة البيانات.
    /// </summary>
    /// <param name="id">معرف طريقة الدفع المراد حذفها.</param>
    /// <returns>نتيجة العملية: Success إذا تم الحذف بنجاح. Failure مع رسالة توضيحية تشرح سبب رفض الحذف.</returns>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var pm = await db.PaymentMethods.FindAsync(id);
            if (pm == null)
                return Result.Failure("طريقة الدفع غير موجودة");

            // التحقق من عدم استخدام طريقة الدفع في فواتير المبيعات أو سندات الصرف/القبض
            var inUse = await db.Sales.AnyAsync(s => s.PaymentMethodId == pm.Id) ||
                         await db.Payments.AnyAsync(p => p.PaymentMethodId == pm.Id);
            if (inUse)
                return Result.Failure("لا يمكن حذف طريقة الدفع هذه لأنها مستخدمة بالفعل في فواتير مبيعات أو سندات صرف/قبض");

            db.PaymentMethods.Remove(pm);
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult(_logger);
        }
    }
}
