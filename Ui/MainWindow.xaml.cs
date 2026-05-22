using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.DependencyInjection;
using Ui.Pages;
using Ui.Services;
using Ui.Themes;

namespace Ui
{
    public partial class MainWindow : Window
    {
        private readonly IMessagingService _messaging;
        private readonly IServiceProvider _services;
        private readonly Dictionary<string, UserControl> _pages = [];

        private static readonly Dictionary<ThemeManager.ThemeMode, PackIconKind> ThemeIcons = new()
        {
            [ThemeManager.ThemeMode.Light] = PackIconKind.WeatherNight,
            [ThemeManager.ThemeMode.Dark] = PackIconKind.WeatherSunny,
        };

        private static readonly Dictionary<string, string> PageTitles = new()
        {
            ["Dashboard"] = "لوحة التحكم",
            ["Products"] = "المنتجات",
            ["Customers"] = "العملاء",
            ["Suppliers"] = "الموردين",
            ["Sales"] = "المبيعات",
            ["PurchaseOrders"] = "المشتريات",
            ["Expenses"] = "المصروفات",
            ["Settings"] = "الإعدادات",
        };

        private static readonly Dictionary<string, PackIconKind> PageIcons = new()
        {
            ["Dashboard"] = PackIconKind.ViewDashboard,
            ["Products"] = PackIconKind.Package,
            ["Customers"] = PackIconKind.AccountGroup,
            ["Suppliers"] = PackIconKind.TruckDelivery,
            ["Sales"] = PackIconKind.Cart,
            ["PurchaseOrders"] = PackIconKind.CartArrowDown,
            ["Expenses"] = PackIconKind.CashMultiple,
            ["Settings"] = PackIconKind.Cog,
        };

        public MainWindow(IMessagingService messaging, IServiceProvider services)
        {
            InitializeComponent();

            _messaging = messaging;
            _services = services;
            GlobalSnackbar.MessageQueue = ((MessagingService)_messaging).MessageQueue;

            MaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
            MaxWidth = SystemParameters.MaximizedPrimaryScreenWidth;
            WindowState = WindowState.Maximized;

            RB_Dashboard.IsChecked = true;
        }

        private void NavRail_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.IsChecked == true && rb.Uid is string pageKey && !string.IsNullOrEmpty(pageKey))
            {
                ShowPage(pageKey);

                if (PageTitles.TryGetValue(pageKey, out var title))
                    ViewTitle.Text = title;

                if (PageIcons.TryGetValue(pageKey, out var icon))
                    ViewIcon.Kind = icon;
            }
        }

        private void ShowPage(string pageKey)
        {
            if (!_pages.TryGetValue(pageKey, out var page))
            {
                page = CreatePage(pageKey);
                _pages[pageKey] = page;
                PageContainer.Children.Add(page);
            }

            foreach (var (key, p) in _pages)
                p.Visibility = key == pageKey ? Visibility.Visible : Visibility.Collapsed;
        }

        private UserControl CreatePage(string pageKey) => pageKey switch
        {
            "Dashboard" => _services.GetRequiredService<DashboardPage>(),
            "Products" => _services.GetRequiredService<ProductsPage>(),
            "Customers" => _services.GetRequiredService<CustomersPage>(),
            "Suppliers" => _services.GetRequiredService<SuppliersPage>(),
            "Sales" => _services.GetRequiredService<SalesPage>(),
            "PurchaseOrders" => _services.GetRequiredService<PurchaseOrdersPage>(),
            "Expenses" => _services.GetRequiredService<ExpensesPage>(),
            "Settings" => _services.GetRequiredService<SettingsPage>(),
            _ => throw new KeyNotFoundException()
        };

        private void MinimizeBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void MaximizeBtn_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            UpdateMaximizeIcon();
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

        private void UpdateMaximizeIcon()
        {
            var maxIcon = FindName("MaxIcon") as Shape;
            var restoreIcon = FindName("RestoreIcon") as Shape;
            if (maxIcon == null || restoreIcon == null) return;

            maxIcon.Visibility = WindowState == WindowState.Maximized ? Visibility.Collapsed : Visibility.Visible;
            restoreIcon.Visibility = WindowState == WindowState.Maximized ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ThemeToggleBtn_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.ToggleTheme();
            var newMode = ThemeManager.CurrentTheme;
            if (ThemeIcon != null && ThemeIcons.TryGetValue(newMode, out var kind))
                ThemeIcon.Kind = kind;
        }

        private void ZoomInBtn_Click(object sender, RoutedEventArgs e)
        {
            double newScale = Math.Round(ThemeManager.CurrentFontScale + 0.1, 1);
            if (newScale <= 2.0)
            {
                ThemeManager.ApplyFontScale(newScale);
                UpdateZoomDisplay();
            }
        }

        private void ZoomOutBtn_Click(object sender, RoutedEventArgs e)
        {
            double newScale = Math.Round(ThemeManager.CurrentFontScale - 0.1, 1);
            if (newScale >= 0.5)
            {
                ThemeManager.ApplyFontScale(newScale);
                UpdateZoomDisplay();
            }
        }

        private void UpdateZoomDisplay()
        {
            if (ZoomLevel != null)
                ZoomLevel.Text = $"{(int)(ThemeManager.CurrentFontScale * 100)}%";
        }
    }
}
