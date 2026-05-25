using MaterialDesignThemes.Wpf;

namespace Ui.Services;

/// <summary>
/// التطبيق العملي لواجهة IMessagingService — يعرض إشعارات Snackbar منبثقة
/// مع تمييز بصري واضح حسب نوع الرسالة (معلومات، نجاح، تحذير، خطأ).
/// يستخدم SnackbarMessageQueue من مكتبة MaterialDesignThemes.Wpf لإدارة
/// قائمة انتظار الرسائل وترتيب عرضها تباعاً في أسفل الشاشة.
/// كل رسالة تُعرض مع:
/// - رمز تعريفي يميز نوعها (ℹ, ✓, ⚠, ✕)
/// - زر إجراء (Action) يسمح للمستخدم بإخفاء الرسالة (مثل "حسناً" أو "تم")
/// - لون مميز لكل نوع (أزرق، أخضر، برتقالي، أحمر) يتم تطبيقه عبر XAML Style
/// الإشعارات تختفي تلقائياً بعد فترة قصيرة، ولا تعيق عمل المستخدم.
/// </summary>
public class MessagingService : IMessagingService
{
    /// <summary>
    /// قائمة انتظار رسائل Snackbar — مسؤولة عن تنظيم وعرض الإشعارات الواردة تباعاً.
    /// عندما يتم إرسال رسالة جديدة، تُضاف إلى نهاية قائمة الانتظار،
    /// وعندما تختفي الرسالة الحالية، تظهر الرسالة التالية تلقائياً.
    /// هذا يمنع ازدحام الشاشة بعدة إشعارات في نفس الوقت.
    /// يتم ربط قائمة الانتظار هذه مع عنصر Snackbar في MainWindow.xaml
    /// عبر السطر: GlobalSnackbar.MessageQueue = ((MessagingService)_messaging).MessageQueue;
    /// </summary>
    public SnackbarMessageQueue MessageQueue { get; } = new();

    /// <summary>
    /// يعرض رسالة معلومات — تُستخدم للإشعارات العامة.
    /// تستدعي Enqueue مع النص المُسبوق برمز "ℹ"، وتُظهر زر "حسناً" للمستخدم.
    /// مثال: ShowInfo("تم تحديث بيانات العميل");
    /// </summary>
    public void ShowInfo(string message)
    {
        MessageQueue.Enqueue($"ℹ {message}", "حسناً", () => { });
    }

    /// <summary>
    /// يعرض رسالة نجاح — تُستخدم عند إتمام عملية بنجاح.
    /// تستدعي Enqueue مع النص المُسبوق برمز "✓"، وتُظهر زر "تم" للمستخدم.
    /// مثال: ShowSuccess("تم حفظ الفاتورة بنجاح");
    /// </summary>
    public void ShowSuccess(string message)
    {
        MessageQueue.Enqueue($"✓ {message}", "تم", () => { });
    }

    /// <summary>
    /// يعرض رسالة تحذير — تُستخدم لتنبيه المستخدم.
    /// تستدعي Enqueue مع النص المُسبوق برمز "⚠"، وتُظهر زر "تنبيه" للمستخدم.
    /// مثال: ShowWarning("الرصيد الحالي أقل من الحد الأدنى");
    /// </summary>
    public void ShowWarning(string message)
    {
        MessageQueue.Enqueue($"⚠ {message}", "تنبيه", () => { });
    }

    /// <summary>
    /// يعرض رسالة خطأ — تُستخدم عند فشل عملية.
    /// تستدعي Enqueue مع النص المُسبوق برمز "✕"، وتُظهر زر "خطأ" للمستخدم.
    /// مثال: ShowError("فشل الاتصال بالخادم");
    /// </summary>
    public void ShowError(string message)
    {
        MessageQueue.Enqueue($"✕ {message}", "خطأ", () => { });
    }
}
