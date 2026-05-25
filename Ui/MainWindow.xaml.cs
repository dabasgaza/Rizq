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
        private readonly SessionContext _session;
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
            ["Logs"] = "سجلات النظام",
            ["Units"] = "وحدات القياس",
            ["PaymentMethods"] = "طرق الدفع",
            ["Categories"] = "تصنيفات المنتجات",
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
            ["Logs"] = PackIconKind.ShieldAlert,
            ["Units"] = PackIconKind.ScaleBalance,
            ["PaymentMethods"] = PackIconKind.CreditCardSettings,
            ["Categories"] = PackIconKind.Shape,
        };

        /// <summary>
        /// مُنشئ النافذة الرئيسية — يُستدعى عند إنشاء النافذة عبر حاوية DI.
        /// يقوم بالخطوات التالية:
        /// 1. حفظ مراجع IMessagingService و IServiceProvider لاستخدامها لاحقاً.
        /// 2. ربط SnackbarMessageQueue من MessagingService مع عنصر GlobalSnackbar في XAML،
        ///    حتى تتمكن جميع صفحات التطبيق من عرض الإشعارات عبر نفس قائمة الانتظار.
        /// 3. ضبط أبعاد النافذة القصوى (MaxHeight, MaxWidth) حسب دقة الشاشة.
        /// 4. تعيين النافذة على وضع ملء الشاشة (WindowState.Maximized).
        /// 5. تحديد زر "لوحة التحكم" (Dashboard) كالصفحة الافتراضية عند بدء التشغيل.
        /// </summary>
        public MainWindow(IMessagingService messaging, IServiceProvider services, SessionContext session)
        {
            InitializeComponent();

            _messaging = messaging;
            _services = services;
            _session = session;
            GlobalSnackbar.MessageQueue = ((MessagingService)_messaging).MessageQueue;

            MaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
            MaxWidth = SystemParameters.MaximizedPrimaryScreenWidth;
            WindowState = WindowState.Maximized;

            ApplyRoleRestrictions();
            RB_Dashboard.IsChecked = true;
        }

        private void ApplyRoleRestrictions()
        {
            var isAdmin = _session.IsAdmin;
            RB_SettingsHeader.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            RB_Categories.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            RB_Units.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            RB_PaymentMethods.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            RB_Settings.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            RB_Logs.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// يُستدعى عند النقر على أحد أزرار التنقل الجانبي (NavRail).
        /// يتحقق من أن الزر الذي أرسل الحدث هو RadioButton ومُحدّد (IsChecked == true).
        /// يستخرج مفتاح الصفحة من خاصية Uid الخاصة بالزر.
        /// إذا كان المفتاح صالحاً:
        /// 1. يستدعي ShowPage(pageKey) لعرض الصفحة المطلوبة (تحميلها إذا كانت أول مرة).
        /// 2. يحدّث عنوان الصفحة (ViewTitle) من قاموس PageTitles.
        /// 3. يحدّث أيقونة الصفحة (ViewIcon) من قاموس PageIcons.
        /// </summary>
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

        /// <summary>
        /// تعرض الصفحة المطلوبة بواسطة مفتاحها (pageKey).
        /// آلية العمل:
        /// 1. تبحث عن الصفحة في قاموس _pages (الذي يخزّن الصفحات التي تم تحميلها مسبقاً).
        /// 2. إذا لم تكن الصفحة موجودة (أول مرة تُطلب)، تستدعي CreatePage(pageKey) لإنشائها
        ///    عبر حاوية DI، ثم تُضيفها إلى _pages وتُدرجها في PageContainer.
        /// 3. بعد التأكد من وجود الصفحة، تمر على جميع الصفحات في _pages وتجعل:
        ///    - الصفحة المطلوبة: Visible (مرئية)
        ///    - باقي الصفحات: Collapsed (مخفية)
        /// هذا أسلوب التحميل البطيء (Lazy Loading) يحسّن أداء التطبيق لأنه لا يحمّل
        /// كل الصفحات دفعة واحدة عند بدء التشغيل.
        /// </summary>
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

        /// <summary>
        /// تنشئ كائن الصفحة المطلوبة من حاوية Dependency Injection باستخدام IServiceProvider.
        /// تستخدم تعبير switch على pageKey لاستدعاء GetRequiredService للنوع المناسب.
        /// الصفحات المُسجلة: Dashboard, Products, Customers, Suppliers, Sales, PurchaseOrders,
        /// Expenses, Settings, Logs, Units, PaymentMethods.
        /// إذا كان المفتاح غير معروف، ترمي KeyNotFoundException.
        /// مثال: CreatePage("Products") يُرجِع new ProductsPage(...) من حاوية DI.
        /// </summary>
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
            "Logs" => _services.GetRequiredService<LogsPage>(),
            "Units" => _services.GetRequiredService<UnitsPage>(),
            "PaymentMethods" => _services.GetRequiredService<PaymentMethodsPage>(),
            "Categories" => _services.GetRequiredService<CategoriesPage>(),
            _ => throw new KeyNotFoundException()
        };

        /// <summary>
        /// يُصغّر النافذة إلى شريط المهام (Taskbar).
        /// يُستدعى عند النقر على زر التصغير (_) في شريط عنوان النافذة.
        /// يغيّر WindowState إلى Minimized لتختفي النافذة ويظهر رمزها في شريط المهام.
        /// </summary>
        private void MinimizeBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        /// <summary>
        /// يُبدّل النافذة بين وضع ملء الشاشة (Maximized) والحجم العادي (Normal).
        /// يُستدعى عند النقر على زر التكبير/الاستعادة (□) في شريط عنوان النافذة.
        /// إذا كانت النافذة مكبرة حالياً، يُرجّعها للحجم الطبيعي.
        /// إذا كانت بحجم طبيعي، يكبّرها لملء الشاشة.
        /// بعد التبديل، يستدعي UpdateMaximizeIcon لتحديث الأيقونة المعروضة
        /// (مربع تكبير للوضع الطبيعي، أيقونة استعادة للوضع المكبر).
        /// </summary>
        private void MaximizeBtn_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            UpdateMaximizeIcon();
        }

        /// <summary>
        /// يُغلق النافذة الرئيسية وبالتالي يُنهي التطبيق.
        /// يُستدعى عند النقر على زر الإغلاق (X) في شريط عنوان النافذة.
        /// يستدعي Close() التي تُطلِق حدث OnExit في App.xaml.cs
        /// حيث يتم تنظيف الموارد وإغلاق Serilog.
        /// </summary>
        private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

        /// <summary>
        /// تُحدّث رؤية أيقونتي التكبير (MaxIcon) والاستعادة (RestoreIcon) حسب حالة النافذة الحالية.
        /// إذا كانت النافذة مكبّرة (WindowState == Maximized):
        /// - تُخفي أيقونة التكبير (MaxIcon.Visibility = Collapsed)
        /// - تُظهر أيقونة الاستعادة (RestoreIcon.Visibility = Visible)
        /// إذا كانت النافذة بحجم طبيعي:
        /// - تُظهر أيقونة التكبير
        /// - تُخفي أيقونة الاستعادة
        /// هذا يعطي المستخدم إشارة بصرية واضحة عن وظيفة الزر.
        /// </summary>
        private void UpdateMaximizeIcon()
        {
            var maxIcon = FindName("MaxIcon") as Shape;
            var restoreIcon = FindName("RestoreIcon") as Shape;
            if (maxIcon == null || restoreIcon == null) return;

            maxIcon.Visibility = WindowState == WindowState.Maximized ? Visibility.Collapsed : Visibility.Visible;
            restoreIcon.Visibility = WindowState == WindowState.Maximized ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// يُبدّل بين السمة الفاتحة (Light) والداكنة (Dark) والعكس.
        /// يُستدعى عند النقر على زر أيقونة السمة (شمس/قمر) في شريط العنوان.
        /// يستدعي ThemeManager.ToggleTheme() التي تقوم بالتبديل وتطبيق السمة الجديدة.
        /// ثم يحدّث أيقونة الزر لتعكس السمة الحالية:
        /// - إذا أصبحت السمة داكنة: تظهر أيقونة شمس (🌞) — لأن النقر سيحوّلها للفاتحة.
        /// - إذا أصبحت السمة فاتحة: تظهر أيقونة قمر (🌙) — لأن النقر سيحوّلها للداكنة.
        /// </summary>
        private void ThemeToggleBtn_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.ToggleTheme();
            var newMode = ThemeManager.CurrentTheme;
            if (ThemeIcon != null && ThemeIcons.TryGetValue(newMode, out var kind))
                ThemeIcon.Kind = kind;
        }

        /// <summary>
        /// يكبّر حجم الخط في التطبيق بإضافة 0.1 إلى مقياس الخط الحالي.
        /// الحد الأقصى المسموح: 2.0 (200%).
        /// يحسب القيمة الجديدة: CurrentFontScale + 0.1 ويقرّبها إلى منزلة عشرية واحدة.
        /// إذا كانت القيمة الجديدة ضمن الحد المسموح (<= 2.0):
        /// - يستدعي ThemeManager.ApplyFontScale(newScale) لتطبيق المقياس الجديد.
        /// - يستدعي UpdateZoomDisplay() لتحديث النص المعروض (مثل "110%").
        /// يُستخدم هذا لتكبير الواجهة للمستخدمين الذين يحتاجون خطوطاً أكبر.
        /// </summary>
        private void ZoomInBtn_Click(object sender, RoutedEventArgs e)
        {
            double newScale = Math.Round(ThemeManager.CurrentFontScale + 0.1, 1);
            if (newScale <= 2.0)
            {
                ThemeManager.ApplyFontScale(newScale);
                UpdateZoomDisplay();
            }
        }

        /// <summary>
        /// يُصغّر حجم الخط في التطبيق بإنقاص 0.1 من مقياس الخط الحالي.
        /// الحد الأدنى المسموح: 0.5 (50%).
        /// يحسب القيمة الجديدة: CurrentFontScale - 0.1 ويقرّبها إلى منزلة عشرية واحدة.
        /// إذا كانت القيمة الجديدة ضمن الحد المسموح (>= 0.5):
        /// - يستدعي ThemeManager.ApplyFontScale(newScale) لتطبيق المقياس الجديد.
        /// - يستدعي UpdateZoomDisplay() لتحديث النص المعروض (مثل "90%").
        /// </summary>
        private void ZoomOutBtn_Click(object sender, RoutedEventArgs e)
        {
            double newScale = Math.Round(ThemeManager.CurrentFontScale - 0.1, 1);
            if (newScale >= 0.5)
            {
                ThemeManager.ApplyFontScale(newScale);
                UpdateZoomDisplay();
            }
        }

        /// <summary>
        /// تُحدّث النص المعروض (ZoomLevel TextBlock) بنسبة التكبير/التصغير الحالية.
        /// تقرأ CurrentFontScale من ThemeManager وتحوّلها إلى نسبة مئوية.
        /// مثال: إذا كان المقياس 1.0، يعرض "100%".
        /// إذا كان المقياس 1.5، يعرض "150%".
        /// تُستدعى بعد كل عملية تكبير أو تصغير لتحديث واجهة المستخدم.
        /// </summary>
        private void UpdateZoomDisplay()
        {
            if (ZoomLevel != null)
                ZoomLevel.Text = $"{(int)(ThemeManager.CurrentFontScale * 100)}%";
        }

        /// <summary>
        /// تُظهر طبقة التعتيم الخلفية (DimOverlay) لتغميق محتوى النافذة الرئيسية.
        /// تُستخدم عند عرض نافذة منبثقة (Dialog/Modal) لجذب انتباه المستخدم
        /// إلى النافذة المنبثقة ومنع التفاعل مع المحتوى الخلفي.
        /// تغيّر Visibility إلى Visible (مرئية).
        /// </summary>
        public void ShowOverlay()
        {
            if (DimOverlay != null)
                DimOverlay.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// تُخفي طبقة التعتيم الخلفية (DimOverlay) بعد إغلاق النافذة المنبثقة.
        /// تُعيد Visibility إلى Collapsed (مخفية) لتظهر النافذة الرئيسية بشكل طبيعي.
        /// </summary>
        public void HideOverlay()
        {
            if (DimOverlay != null)
                DimOverlay.Visibility = Visibility.Collapsed;
        }

        private void LogoutBtn_Click(object sender, RoutedEventArgs e)
        {
            _session.Logout();
            var loginWindow = _services.GetRequiredService<LoginWindow>();
            loginWindow.Show();
            Close();
        }
    }
}
