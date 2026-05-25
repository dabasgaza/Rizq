using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Domain.Enums;
using Service.Interfaces;
using Ui.Services;

namespace Ui.Pages;

/// <summary>
/// صفحة لوحة الإحصائيات الرئيسية (Dashboard) - الصفحة الأولى التي تظهر بعد تسجيل الدخول.
/// تعرض ملخصاً ديناميكياً للفترة الزمنية المحددة: المبيعات، المصروفات، صافي الأرباح، ونقص المخزون.
/// </summary>
public partial class DashboardPage : UserControl
{
    private readonly IDashboardService _dashboardService;
    private readonly IMessagingService _messaging;
    private bool _isInitialized = false;
    private bool _hasDataBeenLoadedSuccessfully = false;

    /// <summary>
    /// المُنشئ - يستقبل الخدمة الموحدة IDashboardService وخدمة الرسائل IMessagingService.
    /// </summary>
    public DashboardPage(IDashboardService dashboardService, IMessagingService messaging)
    {
        InitializeComponent();

        _dashboardService = dashboardService;
        _messaging = messaging;

        _isInitialized = true;

        // إعادة تحميل البيانات تلقائياً كلما ظهرت الصفحة للمستخدم
        IsVisibleChanged += async (s, e) =>
        {
            if ((bool)e.NewValue)
            {
                await LoadDataAsync();
            }
        };
    }

    private async void PeriodFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized || _dashboardService == null) return;
        await LoadDataAsync();
    }

    /// <summary>
    /// تحميل بيانات الإحصائيات من قاعدة البيانات للفترة المحددة.
    /// </summary>
    private async Task LoadDataAsync()
    {
        if (PeriodFilterComboBox == null) return;

        // 1. إظهار مؤشر التحميل
        LoadingIndicator.Visibility = Visibility.Visible;

        try
        {
            // 2. قراءة الفترة الزمنية المحددة
            var selectedItem = PeriodFilterComboBox.SelectedItem as ComboBoxItem;
            string tag = selectedItem?.Tag?.ToString() ?? "Today";
            
            if (!Enum.TryParse<DashboardPeriod>(tag, out var period))
            {
                period = DashboardPeriod.Today;
            }

            // 3. استدعاء الخدمة لجلب البيانات
            var result = await _dashboardService.GetSummaryAsync(period);

            if (result.IsSuccess && result.Value != null)
            {
                var summary = result.Value;

                // 4. تحديث مؤشرات الأداء (KPIs)
                SalesCard.Value = summary.PeriodSalesTotal.ToString("N0");
                ExpensesCard.Value = summary.PeriodExpensesTotal.ToString("N0");
                ProfitCard.Value = summary.PeriodNetProfit.ToString("N0");
                LowStockCard.Value = summary.LowStockCount.ToString();

                // 5. تحديث لون بطاقة صافي الأرباح (أخضر للربح، أحمر للخسارة)
                if (summary.PeriodNetProfit >= 0)
                {
                    ProfitCard.IconForeground = (Brush)TryFindResource("SuccessBrush") ?? Brushes.Green;
                    ProfitCard.IconBackground = (Brush)TryFindResource("SuccessLightBrush") ?? Brushes.LightGreen;
                }
                else
                {
                    ProfitCard.IconForeground = (Brush)TryFindResource("ErrorBrush") ?? Brushes.Red;
                    ProfitCard.IconBackground = (Brush)TryFindResource("ErrorLightBrush") ?? Brushes.MistyRose;
                }

                // 6. تحديث الجداول (أحدث 10 سجلات)
                SalesGrid.ItemsSource = summary.RecentSales;
                ExpensesGrid.ItemsSource = summary.RecentExpenses;

                _hasDataBeenLoadedSuccessfully = true;

                // إظهار المحتوى وإخفاء رسالة الخطأ
                MainContentArea.Visibility = Visibility.Visible;
                ErrorMessageTextBlock.Visibility = Visibility.Collapsed;
            }
            else
            {
                // معالجة حالة الفشل في استرجاع البيانات
                string errorMsg = result.Error ?? "فشل غير معروف في جلب البيانات الإحصائية.";
                _messaging.ShowError(errorMsg);

                if (!_hasDataBeenLoadedSuccessfully)
                {
                    // فشل في أول تحميل (لا توجد بيانات سابقة لعرضها)
                    MainContentArea.Visibility = Visibility.Collapsed;
                    ErrorMessageTextBlock.Text = errorMsg;
                    ErrorMessageTextBlock.Visibility = Visibility.Visible;
                }
                else
                {
                    // فشل في تحميل لاحق (نبقي البيانات السابقة ظاهرة ونكتفي بالتنبيه)
                    MainContentArea.Visibility = Visibility.Visible;
                    ErrorMessageTextBlock.Visibility = Visibility.Collapsed;
                }
            }
        }
        catch (Exception ex)
        {
            string systemErrorMsg = $"حدث خطأ غير متوقع في النظام: {ex.Message}";
            _messaging.ShowError(systemErrorMsg);

            if (!_hasDataBeenLoadedSuccessfully)
            {
                MainContentArea.Visibility = Visibility.Collapsed;
                ErrorMessageTextBlock.Text = systemErrorMsg;
                ErrorMessageTextBlock.Visibility = Visibility.Visible;
            }
        }
        finally
        {
            // 7. إخفاء مؤشر التحميل دائماً عند الانتهاء
            LoadingIndicator.Visibility = Visibility.Collapsed;
        }
    }
}
