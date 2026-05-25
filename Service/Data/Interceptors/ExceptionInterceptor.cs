using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Service.Data.Interceptors;

/// <summary>
/// اعتراض (Interceptor) من نوع SaveChangesInterceptor يُستخدم لالتقاط الاستثناءات
/// التي تحدث أثناء محاولة حفظ التغييرات في قاعدة البيانات (SaveChanges).
/// يعمل هذا المعترض على خطوتين:
/// 1. قبل الحفظ (SavingChanges): يلتقط قائمة بالتغييرات المعلقة (إضافة، تعديل، حذف)
///    مع أسماء الكيانات ومعرفاتها ويخزنها في قائمة داخلية.
/// 2. عند فشل الحفظ (SaveChangesFailed): يسجل في سجل الأحداث (Logger) تفاصيل
///    الاستثناء مع ذكر الكيانات المعنية لتسهيل تتبع مصدر المشكلة.
/// يساعد هذا المطورين على معرفة أي كيان بالضبط تسبب في الخطأ دون الحاجة
/// لتصحيح الأخطاء (Debugging) يدوياً.
/// </summary>
public class ExceptionInterceptor(ILogger<ExceptionInterceptor> logger) : SaveChangesInterceptor
{
    private readonly ILogger<ExceptionInterceptor> _logger = logger;
    private List<string> _pendingChanges = [];

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        CaptureChanges(eventData);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CaptureChanges(eventData);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        LogFailure(eventData);
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        LogFailure(eventData);
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    /// <summary>
    /// تقوم باستعراض جميع التغييرات المعلقة في ChangeTracker لسياق قاعدة البيانات
    /// وتخزينها في القائمة الداخلية _pendingChanges.
    /// تبحث عن الكيانات التي حالتها Added (مضافة)، Modified (معدلة)، أو Deleted (محذوفة)
    /// وتخزن لكل منها: الحالة، اسم الكيان، وقيمة المعرف (Id).
    /// مثال على المدخل المُخزّن: "[Added] Product#5" أو "[Modified] Customer#12".
    /// تُستدعى هذه الدالة قبل محاولة الحفظ (في SavingChanges و SavingChangesAsync)
    /// لتكون المعلومات متاحة عند الحاجة إليها في حال فشل الحفظ.
    /// </summary>
    private void CaptureChanges(DbContextEventData eventData)
    {
        var context = eventData.Context;
        if (context == null) return;

        _pendingChanges = context.ChangeTracker.Entries()
            .Where(e => e.State is Microsoft.EntityFrameworkCore.EntityState.Added
                            or Microsoft.EntityFrameworkCore.EntityState.Modified
                            or Microsoft.EntityFrameworkCore.EntityState.Deleted)
            .Select(e => $"[{e.State}] {e.Entity.GetType().Name}#{e.Property("Id")?.CurrentValue}")
            .ToList();
    }

    /// <summary>
    /// تُستدعى عند فشل عملية SaveChanges وترمي استثناءً.
    /// تقوم بتسجيل رسالة خطأ في سجل الأحداث (ILogger) تحتوي على:
    /// - قائمة الكيانات التي كانت محاولة الحفظ تشملها (معرفاتها وأنواعها)
    /// - نص الاستثناء (Exception.Message)
    /// إذا كانت قائمة التغييرات المعلقة فارغة، تسجل فقط الاستثناء بدون تفاصيل إضافية.
    /// هذا يساعد فريق التطوير على تحديد مصدر المشكلة بسرعة من خلال مراجعة
    /// سجل الأخطاء، بدلاً من إعادة تصحيح الأخطاء (Debugging) يدوياً.
    /// </summary>
    private void LogFailure(DbContextErrorEventData eventData)
    {
        var ex = eventData.Exception;
        var entries = string.Join(", ", _pendingChanges);

        if (!string.IsNullOrEmpty(entries))
        {
            _logger.LogError(ex, "فشل حفظ التغييرات في قاعدة البيانات. الكيانات المعنية: {Entities}. التفاصيل: {Message}", entries, ex.Message);
        }
        else
        {
            _logger.LogError(ex, "فشل حفظ التغييرات في قاعدة البيانات. التفاصيل: {Message}", ex.Message);
        }
    }
}
