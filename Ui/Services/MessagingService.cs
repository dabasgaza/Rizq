using MaterialDesignThemes.Wpf;

namespace Ui.Services;

/// <summary>خدمة الرسائل المنبثقة — تعرض إشعارات Snackbar مع تمييز بصري حسب النوع</summary>
public class MessagingService : IMessagingService
{
    public SnackbarMessageQueue MessageQueue { get; } = new();

    /// <summary>رسالة معلومات — لون أزرق مع رمز i</summary>
    public void ShowInfo(string message)
    {
        MessageQueue.Enqueue($"ℹ {message}", "حسناً", () => { });
    }

    /// <summary>رسالة نجاح — علامة صح خضراء مع رمز ✓</summary>
    public void ShowSuccess(string message)
    {
        MessageQueue.Enqueue($"✓ {message}", "تم", () => { });
    }

    /// <summary>رسالة تحذير — مثلث برتقالي مع رمز ⚠</summary>
    public void ShowWarning(string message)
    {
        MessageQueue.Enqueue($"⚠ {message}", "تنبيه", () => { });
    }

    /// <summary>رسالة خطأ — دائرة حمراء مع رمز ✕</summary>
    public void ShowError(string message)
    {
        MessageQueue.Enqueue($"✕ {message}", "خطأ", () => { });
    }
}
