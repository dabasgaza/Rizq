using Service.Common;

namespace Service.Validation;

/// <summary>
/// واجهة عامة (Generic Interface) للتحقق من صحة الكيانات قبل معالجتها في طبقة الخدمات.
/// تُستخدم كعقد موحد بين جميع أدوات التحقق (Validators) في النظام، مما يضمن
/// تطبيق نمط موحد للتحقق من صحة البيانات بغض النظر عن نوع الكيان.
/// كل كيان في النظام (مثل Product و Customer و Sale) له أداة تحقق خاصة تنفذ هذه الواجهة،
/// وتحتوي على قواعد التحقق المناسبة لذلك الكيان.
/// مثال: ProductValidator : IValidator&lt;Product&gt; يقوم بالتحقق من اسم المنتج وسعره وباركوده.
/// </summary>
/// <typeparam name="T">نوع الكيان المراد التحقق من صحته، مثل Product أو Customer أو Sale</typeparam>
public interface IValidator<T>
{
    /// <summary>
    /// تنفذ عملية التحقق من صحة الكيان المُمرر وتُرجِع كائن Result.
    /// إذا كان الكيان صحيحاً (جميع القواعد مطابقة)، تُرجِع Result.Success.
    /// إذا كان هناك أي خطأ، تُرجِع Result.Failure مع قائمة بجميع الأخطاء المكتشفة.
    /// يتم استدعاء هذه الدالة قبل تنفيذ أي عملية حفظ أو تحديث في طبقة الخدمات
    /// لضمان أن البيانات المدخلة صحيحة قبل إرسالها إلى قاعدة البيانات.
    /// الاستخدام النموذجي: var result = validator.Validate(product); if (!result.IsSuccess) return result;
    /// </summary>
    /// <param name="entity">الكيان المراد التحقق منه (مثل كائن Product أو Customer)</param>
    /// <returns>كائن Result — Success إذا كان الكيان صحيحاً، أو Failure مع قائمة الأخطاء التفصيلية</returns>
    Result Validate(T entity);
}
