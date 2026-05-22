using System.Windows;
using System.Windows.Controls;
using Ui.Services;
using Ui.Themes;

namespace Ui.Pages;

public partial class SettingsPage : UserControl
{
    private readonly IMessagingService _messaging;

    public SettingsPage(IMessagingService messaging)
    {
        InitializeComponent();
        _messaging = messaging;

        // تحميل الحالة الحالية للمظهر
        DarkModeToggle.IsChecked = ThemeManager.IsDarkMode;
    }

    /// <summary>حفظ معلومات المتجر (تطوير مستقبلي)</summary>
    private void SaveStoreBtn_Click(object sender, RoutedEventArgs e)
    {
        _messaging.ShowSuccess("تم حفظ إعدادات المتجر");
    }

    /// <summary>حفظ إعدادات المظهر (تطوير مستقبلي)</summary>
    private void SaveAppearanceBtn_Click(object sender, RoutedEventArgs e)
    {
        _messaging.ShowSuccess("تم حفظ إعدادات المظهر");
    }

    /// <summary>تبديل السمة الفاتحة/الداكنة</summary>
    private void DarkModeToggle_Changed(object sender, RoutedEventArgs e)
    {
        ThemeManager.ToggleTheme();
        var mode = ThemeManager.IsDarkMode ? "داكن" : "فاتح";
        _messaging.ShowInfo($"تم التبديل إلى الوضع {mode}");
    }

    /// <summary>إنشاء نسخة احتياطية</summary>
    private void BackupBtn_Click(object sender, RoutedEventArgs e)
    {
        _messaging.ShowInfo("النسخ الاحتياطي — قيد التطوير");
    }

    /// <summary>استعادة نسخة سابقة</summary>
    private void RestoreBtn_Click(object sender, RoutedEventArgs e)
    {
        _messaging.ShowInfo("استعادة النسخ — قيد التطوير");
    }

    /// <summary>تهيئة المصنع — بعد التأكيد</summary>
    private async void FactoryResetBtn_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show(
            "هل أنت متأكد؟ سيؤدي هذا إلى حذف جميع البيانات بشكل دائم!",
            "تهيئة المصنع",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm == MessageBoxResult.Yes)
            _messaging.ShowWarning("تم تهيئة النظام — قيد التطوير");
    }
}