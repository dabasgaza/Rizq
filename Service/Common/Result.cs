namespace Service.Common;

/// <summary>
/// يمثل نمط النتيجة (Result Pattern) المستخدم لإرجاع نتائج العمليات مع إمكانية النجاح أو الفشل.
/// يستخدم هذا النمط لتجنب استخدام الاستثناءات (Exceptions) في تدفق العمل العادي،
/// حيث يتم تغليف القيمة المرجعة مع حالة النجاح والرسائل الخطأ.
/// يساعد هذا الأسلوب على كتابة كود أنظف وأسهل للقراءة،
/// حيث أن كل دالة تُظهر بوضوح إمكانية نجاحها أو فشلها من خلال القيمة المرجعة.
/// بدلاً من إلقاء استثناء والاعتماد على try-catch في كل مكان،
/// المتصل بالدالة يفحص خاصية IsSuccess ليقرر الخطوة التالية.
/// </summary>
/// <typeparam name="T">نوع القيمة المرجعة عند نجاح العملية، مثلاً Product أو Customer أو أي كيان آخر.</typeparam>
public class Result<T>
{
    public bool IsSuccess { get; private set; }
    public T? Value { get; private set; }
    public string? Error { get; private set; }
    public List<string> Errors { get; private set; } = [];

    private Result() { }

    /// <summary>
    /// ينشئ كائن Result من نوع النجاح ويخزّن القيمة المطلوبة داخله.
    /// يستخدم هذا عندما تنجح العملية (مثل إيجاد منتج أو حفظ بيانات) ونريد إرجاع النتيجة.
    /// بعد الاستدعاء، يكون IsSuccess مساوياً true و Value يحتوي على القيمة المُرجَعة.
    /// مثال: return Result&lt;Product&gt;.Success(product);
    /// </summary>
    public static Result<T> Success(T value) => new() { IsSuccess = true, Value = value };

    /// <summary>
    /// ينشئ كائن Result من نوع الفشل ويخزّن رسالة خطأ واحدة داخله.
    /// يُستخدم عندما تفشل العملية (مثل وجود منتج مكرر أو عدم صلاحية البيانات) ونريد إعلام المتصل بسبب الفشل.
    /// خاصية Error تحتوي على النص التوضيحي للخطأ، وخاصية IsSuccess تكون false.
    /// مثال: return Result&lt;Product&gt;.Failure("المنتج غير موجود");
    /// </summary>
    public static Result<T> Failure(string error) => new() { IsSuccess = false, Error = error, Errors = [error] };

    /// <summary>
    /// ينشئ كائن Result من نوع الفشل ويخزّن قائمة من رسائل الخطأ داخله.
    /// يُستخدم في حالات التحقق من صحة البيانات (Validation) حيث قد يكون هناك عدة أخطاء في نفس الوقت،
    /// مثلاً "اسم المنتج مطلوب" و "السعر يجب أن يكون موجباً" معاً.
    /// القائمة تُملأ بكافة الأخطاء التي تم اكتشافها ليتم عرضها للمستخدم بشكل منظم.
    /// </summary>
    public static Result<T> Failure(IEnumerable<string> errors)
    {
        var list = errors.ToList();
        return new() { IsSuccess = false, Error = list.FirstOrDefault(), Errors = list };
    }
}

/// <summary>
/// يمثل نمط النتيجة (Result Pattern) بدون قيمة مرتجعة (مشابه لـ void).
/// يُستخدم للعمليات التي لا تحتاج إلى إرجاع قيمة عند نجاحها، مثل الحذف أو التحديث أو الإضافة،
/// حيث يهمنا فقط معرفة هل تمت العملية بنجاح أم لا، وما هو سبب الفشل إن حدث.
/// هذا مفيد في السيناريوهات التي نريد فيها فقط تأكيد نجاح العملية أو عرض الخطأ،
/// مثل إرجاع result بعد حذف مورد أو تعديل بيانات عميل.
/// </summary>
public class Result
{
    public bool IsSuccess { get; private set; }
    public string? Error { get; private set; }
    public List<string> Errors { get; private set; } = [];

    private Result() { }

    /// <summary>
    /// ينشئ كائن Result من نوع النجاح بدون قيمة مرتجعة.
    /// يُستخدم في العمليات التي تهمنا فيها فقط نتيجة النجاح،
    /// مثل تأكيد حذف سجل أو تحديث بيانات.
    /// بعد الاستدعاء، IsSuccess يكون true ولا توجد رسالة خطأ.
    /// مثال: return Result.Success();
    /// </summary>
    public static Result Success() => new() { IsSuccess = true };

    /// <summary>
    /// ينشئ كائن Result من نوع الفشل ويخزّن رسالة خطأ واحدة.
    /// يُستخدم عندما تفشل عملية لا تُرجع قيمة، مثلاً فشل حذف منتج مرتبط بفواتير.
    /// المتصل يتحقق من IsSuccess، وإذا كانت false يقرأ Error لفهم سبب الفشل.
    /// مثال: return Result.Failure("لا يمكن حذف هذا العنصر لارتباطه بسجلات أخرى");
    /// </summary>
    public static Result Failure(string error) => new() { IsSuccess = false, Error = error, Errors = [error] };

    /// <summary>
    /// ينشئ كائن Result من نوع الفشل ويخزّن قائمة من رسائل الخطأ.
    /// يُستخدم في التحقق المتعدد (Multi-Validation) حيث يمكن أن نكتشف عدة مشاكل دفعة واحدة،
    /// مثلاً "الاسم مطلوب" و "الرقم غير صحيح" في نفس الطلب.
    /// القائمة Errors تحتوي على كافة الأخطاء ليتم عرضها للمستخدم دفعة واحدة.
    /// </summary>
    public static Result Failure(IEnumerable<string> errors)
    {
        var list = errors.ToList();
        return new() { IsSuccess = false, Error = list.FirstOrDefault(), Errors = list };
    }
}
