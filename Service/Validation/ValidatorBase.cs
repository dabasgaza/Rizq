using Service.Common;

namespace Service.Validation;

/// <summary>
/// صنف أساسي مجرّد (Abstract Base Class) يطبّق نمط أسلوب القالب (Template Method)
/// للتحقق من صحة الكيانات. يوفر دوال مساعدة جاهزة للتحقق من القيم الشائعة:
/// - NotNull: للتحقق من أن الحقل ليس فارغاً
/// - Positive: للتحقق من أن القيمة الرقمية موجبة
/// - AddError: لإضافة خطأ مخصص
/// كل أداة تحقق مشتقة (مثل ProductValidator) تحتاج فقط إلى تطبيق دالة ValidateEntity
/// وتستخدم الدوال المساعدة المتوفرة. هذا يوحّد منطق الأخطاء ويقلل من تكرار الكود.
/// مثال: ProductValidator ترث ValidatorBase&lt;Product&gt; وتستدعي NotNull(product.Name, "اسم المنتج").
/// </summary>
/// <typeparam name="T">نوع الكيان المراد التحقق من صحته، مثل Product أو Customer أو Sale</typeparam>
public abstract class ValidatorBase<T> : IValidator<T>
{
    private readonly List<string> _errors = [];

    /// <summary>
    /// ينفذ عملية التحقق الكاملة للكيان وفق الخطوات التالية:
    /// 1. يمسح قائمة الأخطاء السابقة (_errors.Clear()) لضمان بداية نظيفة.
    /// 2. يستدعي الدالة المجردة ValidateEntity(entity) المطبّقة في الصنف المشتق
    ///    والتي تحتوي على قواعد التحقق الخاصة بالكيان.
    /// 3. بعد انتهاء التحقق، يفحص عدد الأخطاء:
    ///    - إذا كان 0: يُرجِع Result.Success().
    ///    - إذا كان أكبر من 0: يُرجِع Result.Failure(_errors) مع قائمة بجميع الأخطاء.
    /// مثال الاستخدام:
    ///   var validator = new ProductValidator();
    ///   var result = validator.Validate(product);
    ///   if (!result.IsSuccess) { foreach (var error in result.Errors) { ... } }
    /// </summary>
    /// <param name="entity">الكيان المراد التحقق منه (مثل كائن Product أو Customer)</param>
    /// <returns>كائن Result — Success إذا لم يكن هناك أخطاء، أو Failure مع قائمة الأخطاء التفصيلية</returns>
    public Result Validate(T entity)
    {
        _errors.Clear();
        ValidateEntity(entity);
        return _errors.Count == 0 ? Result.Success() : Result.Failure(_errors);
    }

    /// <summary>
    /// دالة مجردة (Abstract) يجب على كل صنف مشتق أن يطبّقها (override) لتحديد
    /// قواعد التحقق الخاصة بالكيان. في هذه الدالة، تستخدم الصفوف المشتقة
    /// الدوال المساعدة (NotNull، Positive، AddError) للتحقق من صحة البيانات.
    /// مثال على تطبيق في ProductValidator:
    ///   protected override void ValidateEntity(Product entity) {
    ///       NotNull(entity.Name, "اسم المنتج");
    ///       NotNull(entity.Barcode, "الباركود");
    ///       Positive(entity.Price, "السعر");
    ///       if (entity.Name != null &amp;&amp; entity.Name.Length &gt; 100)
    ///           AddError("اسم المنتج لا يتجاوز 100 حرف");
    ///   }
    /// </summary>
    /// <param name="entity">الكيان المراد التحقق منه — يتم فحص خصائصه وفقاً لقواعد العمل</param>
    protected abstract void ValidateEntity(T entity);

    /// <summary>
    /// تُضيف خطأً مخصصاً إلى قائمة الأخطاء الداخلية (_errors).
    /// تُستخدم عندما يكون هناك شرط تحقق خاص لا تغطيه الدوال المساعدة القياسية
    /// مثل NotNull أو Positive. مثلاً: التحقق من أن تاريخ انتهاء الصلاحية بعد تاريخ الإنتاج،
    /// أو التحقق من أن الكمية لا تتجاوز حداً معيناً.
    /// مثال: AddError("تاريخ الانتهاء يجب أن يكون بعد تاريخ الإنتاج");
    /// </summary>
    /// <param name="error">نص الخطأ المخصص بالعربية، مثل "الكمية يجب أن لا تتجاوز 1000"</param>
    protected void AddError(string error) => _errors.Add(error);

    /// <summary>
    /// تتحقق من أن القيمة المدخلة ليست فارغة (null) أو نصاً فارغاً ("").
    /// إذا كانت القيمة null أو سلسلة فارغة، تُضيف خطأً إلى القائمة بالصيغة:
    /// "{fieldName} مطلوب".
    /// تُستخدم للحقول الإجبارية التي يجب على المستخدم إدخالها، مثل اسم المنتج أو رقم الهاتف.
    /// مثال: NotNull(product.Name, "اسم المنتج"); // يُضيف "اسم المنتج مطلوب" إذا كان فارغاً.
    /// </summary>
    /// <param name="value">القيمة المراد فحصها — يمكن أن تكون string أو أي كائن آخر</param>
    /// <param name="fieldName">اسم الحقل الذي يظهر في رسالة الخطأ، مثل "اسم المنتج" أو "رقم الهاتف"</param>
    protected void NotNull(object? value, string fieldName)
    {
        if (value is null or string { Length: 0 })
            _errors.Add($"{fieldName} مطلوب");
    }

    /// <summary>
    /// تتحقق من أن القيمة الرقمية موجبة (أكبر من أو تساوي صفر).
    /// إذا كانت القيمة سالبة (أقل من 0)، تُضيف خطأً إلى القائمة بالصيغة:
    /// "{fieldName} يجب أن يكون قيمة موجبة".
    /// تُستخدم للحقول الرقمية التي لا تقبل القيم السالبة، مثل السعر، الكمية، الخصم.
    /// مثال: Positive(product.Price, "السعر"); // يُضيف "السعر يجب أن يكون قيمة موجبة" إذا كان سالباً.
    /// </summary>
    /// <param name="value">القيمة الرقمية المراد فحصها (decimal)</param>
    /// <param name="fieldName">اسم الحقل الذي يظهر في رسالة الخطأ، مثل "السعر" أو "الكمية"</param>
    protected void Positive(decimal value, string fieldName)
    {
        if (value < 0)
            _errors.Add($"{fieldName} يجب أن يكون قيمة موجبة");
    }
}
