using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Service.Data.Interceptors;

/// <summary>
/// اعتراض (Interceptor) من نوع DbCommandInterceptor يُستخدم لمراقبة أداء الاستعلامات
/// في قاعدة البيانات. يقوم بقياس الوقت الذي يستغرقه كل استعلام للتنفيذ باستخدام Stopwatch.
/// إذا تجاوز زمن التنفيذ العتبة المحددة (500 مللي ثانية)، يسجل تحذيراً (Warning)
/// في سجل الأحداث (ILogger) مع نص الاستعلام الكامل ومدته بالمللي ثانية.
/// هذا يساعد فريق التطوير في اكتشاف استعلامات الأداء البطيء (Slow Queries)
/// وتحسينها عن طريق إضافة الفهارس المناسبة أو تحسين كتابة الاستعلام.
/// يستخدم ConcurrentDictionary لتخزين الموقّتات لضمان السلامة في البيئات متعددة الخيوط.
/// </summary>
public class QueryPerformanceInterceptor(ILogger<QueryPerformanceInterceptor> logger) : DbCommandInterceptor
{
    private readonly ILogger<QueryPerformanceInterceptor> _logger = logger;
    private static readonly TimeSpan SlowThreshold = TimeSpan.FromMilliseconds(500);
    private static readonly ConcurrentDictionary<Guid, Stopwatch> _timers = new();

    /// <summary>
    /// تُستدعى قبل تنفيذ استعلام قراءة متزامن (Synchronous Reader).
    /// تقوم ببدء تشغيل Stopwatch جديد وتخزينه في القاموس ConcurrentDictionary
    /// باستخدام معرف الأمر (CommandId) كمفتاح. هذا يسمح بقياس الوقت بدقة
    /// لكل استعلام على حدة، حتى في حالة تنفيذ استعلامات متعددة في نفس الوقت.
    /// </summary>
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        _timers[eventData.CommandId] = Stopwatch.StartNew();
        return base.ReaderExecuting(command, eventData, result);
    }

    /// <summary>
    /// تُستدعى قبل تنفيذ استعلام قراءة غير متزامن (Async Reader).
    /// تعمل بنفس طريقة ReaderExecuting — تبدأ Stopwatch جديد وتخزنه في
    /// ConcurrentDictionary بنفس المفتاح (CommandId).
    /// الغرض هو تغطية كل من الاستعلامات المتزامنة وغير المتزامنة لضمان
    /// عدم تفويت أي استعلام بطيء بغض النظر عن نمط التنفيذ.
    /// </summary>
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        _timers[eventData.CommandId] = Stopwatch.StartNew();
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    /// <summary>
    /// تُستدعى بعد اكتمال تنفيذ استعلام القراءة المتزامن.
    /// تستدعي الدالة المساعدة LogIfSlow التي تتحقق من الوقت المستغرق
    /// وتسجل تحذيراً إذا كان أبطأ من الحد المسموح (500 مللي ثانية).
    /// </summary>
    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result)
    {
        LogIfSlow(eventData);
        return base.ReaderExecuted(command, eventData, result);
    }

    /// <summary>
    /// تُستدعى بعد اكتمال تنفيذ استعلام القراءة غير المتزامن.
    /// تعمل بنفس طريقة ReaderExecuted — تستدعي LogIfSlow للتحقق من الوقت
    /// وتسجيل تحذير في حال كان الاستعلام بطيئاً. تضمن هذه الدالة تغطية
    /// كاملة لكلا النوعين من الاستعلامات (متزامن وغير متزامن).
    /// </summary>
    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        LogIfSlow(eventData);
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    /// <summary>
    /// دالة مساعدة (Helper) تُستدعى بعد اكتمال تنفيذ أي استعلام.
    /// تقوم بالخطوات التالية:
    /// 1. تبحث عن Stopwatch الخاص بهذا الاستعلام في ConcurrentDictionary
    ///    باستخدام CommandId وتُزيله (TryRemove) لمنع تسرب الذاكرة (Memory Leak).
    /// 2. تُوقف المؤقت (Stop).
    /// 3. تقارن الوقت المستغرق (Elapsed) مع العتبة SlowThreshold (500ms).
    /// 4. إذا كان الوقت أكبر من العتبة، تسجل تحذيراً في ILogger يحتوي على:
    ///    - المدة بالمللي ثانية
    ///    - النص الكامل للاستعلام (CommandText)
    /// هذا يساعد في تحديد الاستعلامات التي تحتاج إلى تحسين أداء.
    /// </summary>
    private void LogIfSlow(CommandExecutedEventData eventData)
    {
        if (_timers.TryRemove(eventData.CommandId, out var sw))
        {
            sw.Stop();
            if (sw.Elapsed > SlowThreshold)
                _logger.LogWarning("استعلام بطيء كشف في قاعدة البيانات: {Duration}ms - الاستعلام: {CommandText}", sw.Elapsed.TotalMilliseconds, eventData.Command.CommandText);
        }
    }
}
