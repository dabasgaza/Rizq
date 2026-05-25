using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Domain.Models;
using Microsoft.Extensions.Hosting;
using Service.Data;
using Service.Data.Interceptors;
using Service.Interfaces;
using Service.Services;
using Service.Validation;
using Ui.Pages;
using Ui.Services;
using Ui.Themes;
using System.Windows;
using Serilog;

namespace Ui
{
    /// <summary>
    /// مدخل التطبيق الرئيسي (Application Entry Point) — يقوم بتنفيذ جميع خطوات بدء التشغيل بالترتيب التالي:
    /// 1. تهيئة السمة (Theme) الافتراضية (فاتحة) عبر ThemeManager.Initialize.
    /// 2. تحميل الإعدادات من ملف appsettings.json وأسرار المستخدم (User Secrets).
    /// 3. تهيئة Serilog (مكتبة تسجيل الأحداث) من الإعدادات المُحمّلة.
    /// 4. تسجيل معالجات الأخطاء العالمية (UI Dispatcher، AppDomain، TaskScheduler).
    /// 5. إنشاء مضيف التطبيق (Host) وتسجيل جميع الخدمات في حاوية Dependency Injection:
    ///    - خدمات قاعدة البيانات (DbContext، Interceptors، DbContextFactory).
    ///    - خدمات الأعمال (IProductService, ICustomerService, ...).
    ///    - أدوات التحقق من الصحة (IValidator&lt;Product&gt;, IValidator&lt;Customer&gt;, ...).
    ///    - صفحات التطبيق (DashboardPage, ProductsPage, ...).
    ///    - النافذة الرئيسية (MainWindow).
    /// 6. تشغيل المضيف (Host.StartAsync).
    /// 7. تشغيل الترحيلات التلقائية لقاعدة البيانات (Database.Migrate).
    /// 8. إضافة بيانات افتراضية (وحدات القياس وطرق الدفع) إذا كانت قاعدة البيانات فارغة.
    /// 9. عرض النافذة الرئيسية للمستخدم.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// مضيف التطبيق العام (Generic Host) — يحمل كافة الخدمات المسجلة عبر Host.CreateDefaultBuilder.
        /// يُستخدم للوصول إلى الخدمات المسجلة في حاوية DI من أي مكان في التطبيق،
        /// مثل استدعاء IMessagingService من معالجات الأخطاء العالمية.
        /// يتم بناؤه في OnStartup ويتم إيقافه وتصريفه في OnExit.
        /// مثال: App.AppHost?.Services.GetService&lt;IMessagingService&gt;();
        /// </summary>
        public static IHost? AppHost { get; private set; }

        /// <summary>
        /// يُستدعى تلقائياً عند بدء تشغيل التطبيق (Startup).
        /// ينفذ جميع خطوات تهيئة النظام بالتسلسل التالي:
        /// 1. تهيئة السمة الفاتحة الافتراضية.
        /// 2. تحميل إعدادات التطبيق من appsettings.json و User Secrets.
        /// 3. تهيئة Serilog (تسجيل الأحداث في ملف وسجلات Windows).
        /// 4. ربط معالجات الأخطاء العالمية لالتقاط أي استثناء غير متوقع.
        /// 5. بناء Host مع تسجيل جميع خدمات التطبيق (قاعدة بيانات، خدمات، تحقق، صفحات).
        /// 6. بدء Host ثم تشغيل ترحيلات قاعدة البيانات تلقائياً (Migrate).
        /// 7. إضافة بيانات أولية (وحدات قياس وطرق دفع) إذا لم تكن موجودة.
        /// 8. عرض النافذة الرئيسية MainWindow للمستخدم.
        /// </summary>
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            ThemeManager.Initialize(ThemeManager.ThemeMode.Light);

            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                .AddUserSecrets<App>()
                .Build();

            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration)
                .CreateLogger();

            DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;

            var connectionString = configuration
                .GetConnectionString("DefaultConnection");

            AppHost = Host.CreateDefaultBuilder()
                .UseSerilog()
                .ConfigureServices((context, services) =>
                {
                    services.AddSingleton<ExceptionInterceptor>();
                    services.AddSingleton<QueryPerformanceInterceptor>();

                    services.AddDbContext<AppDbContext>((sp, options) =>
                    {
                        options.UseSqlServer(connectionString);
                        options.AddInterceptors(sp.GetRequiredService<ExceptionInterceptor>());
                        options.AddInterceptors(sp.GetRequiredService<QueryPerformanceInterceptor>());
                    });

                    services.AddSingleton<IDbContextFactory, DbContextFactory>();

                    services.AddScoped<IProductService, ProductService>();
                    services.AddScoped<ICustomerService, CustomerService>();
                    services.AddScoped<ISaleService, SaleService>();
                    services.AddScoped<IExpenseService, ExpenseService>();
                    services.AddScoped<ICategoryService, CategoryService>();
                    services.AddScoped<ISupplierService, SupplierService>();
                    services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
                    services.AddScoped<IUnitOfMeasureService, UnitOfMeasureService>();
                    services.AddScoped<IPaymentMethodService, PaymentMethodService>();
                    services.AddScoped<IUserService, UserService>();
                    services.AddScoped<IDashboardService, DashboardService>();

                    services.AddScoped<IValidator<Product>, ProductValidator>();
                    services.AddScoped<IValidator<Customer>, CustomerValidator>();
                    services.AddScoped<IValidator<Sale>, SaleValidator>();
                    services.AddScoped<IValidator<Expense>, ExpenseValidator>();
                    services.AddScoped<IValidator<Supplier>, SupplierValidator>();
                    services.AddScoped<IValidator<PurchaseOrder>, PurchaseOrderValidator>();

                    services.AddSingleton<IMessagingService, MessagingService>();
                    services.AddSingleton<SessionContext>();
                    services.AddTransient<LoginWindow>();
                    services.AddTransient<DashboardPage>();
                    services.AddTransient<ProductsPage>();
                    services.AddTransient<CustomersPage>();
                    services.AddTransient<SalesPage>();
                    services.AddTransient<ExpensesPage>();
                    services.AddTransient<SettingsPage>();
                    services.AddTransient<SuppliersPage>();
                    services.AddTransient<PurchaseOrdersPage>();
                    services.AddTransient<LogsPage>();
                    services.AddTransient<UnitsPage>();
                    services.AddTransient<PaymentMethodsPage>();
                    services.AddTransient<CategoriesPage>();

                    services.AddTransient<MainWindow>();
                })
                .Build();

            await AppHost.StartAsync();

            using (var db = AppHost.Services.GetRequiredService<IDbContextFactory>().Create())
            {
                db.Database.Migrate();
                if (!db.UnitsOfMeasure.Any())
                {
                    db.UnitsOfMeasure.Add(new UnitOfMeasure { Name = "حبة" });
                    db.UnitsOfMeasure.Add(new UnitOfMeasure { Name = "كيلو" });
                    db.SaveChanges();
                }

                if (!db.PaymentMethods.Any())
                {
                    db.PaymentMethods.Add(new PaymentMethod { Name = "نقدي" });
                    db.PaymentMethods.Add(new PaymentMethod { Name = "بطاقة ائتمان" });
                    db.PaymentMethods.Add(new PaymentMethod { Name = "مدى" });
                    db.PaymentMethods.Add(new PaymentMethod { Name = "تحويل بنكي" });
                    db.PaymentMethods.Add(new PaymentMethod { Name = "آجل" });
                    db.SaveChanges();
                }
            }

            var userService = AppHost.Services.GetRequiredService<IUserService>();
            await userService.SeedDefaultAdminAsync();

            var loginWindow = AppHost.Services.GetRequiredService<LoginWindow>();
            loginWindow.Show();
        }

        /// <summary>
        /// معالجة الأخطاء غير المعالجة التي تحدث في خيط واجهة المستخدم (UI Dispatcher).
        /// تُستدعى عندما يرمي كود واجهة المستخدم استثناءً لم يتم التقاطه في أي كتلة try-catch.
        /// تقوم بتسجيل الاستثناء في Serilog كمستوى Fatal (خطأ قاتل)،
        /// ثم تستدعي ShowFriendlyError لعرض رسالة ودية للمستخدم بدلاً من ظهور شاشة تعطل التطبيق.
        /// في النهاية، تعيّن e.Handled = true لمنع إغلاق التطبيق.
        /// </summary>
        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            Log.Fatal(e.Exception, "حدث استثناء غير معالج في واجهة المستخدم (UI Dispatcher)");
            ShowFriendlyError(e.Exception);
            e.Handled = true;
        }

        /// <summary>
        /// معالجة الأخطاء غير المعالجة في نطاق التطبيق بالكامل (AppDomain).
        /// تُستدعى عندما يحدث استثناء في أي مكان في التطبيق ولم يتم التقاطه،
        /// خاصة في الخيوط الخلفية أو الأحداث غير المرتبطة بواجهة المستخدم.
        /// تتحقق أولاً من أن e.ExceptionObject هو بالفعل Exception،
        /// ثم تسجله في Serilog كمستوى Fatal وتعرض رسالة خطأ للمستخدم.
        /// ملاحظة: بعد هذه الدالة، قد يتم إغلاق التطبيق حسب نوع الاستثناء.
        /// </summary>
        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                Log.Fatal(ex, "حدث استثناء غير معالج في النطاق الحالي للبرنامج (AppDomain)");
                ShowFriendlyError(ex);
            }
        }

        /// <summary>
        /// معالجة الأخطاء غير المعالجة في المهام غير المراقبة (Unobserved Task Exceptions).
        /// تُستدعى عندما يحدث استثناء في مهمة (Task) غير مراقبة (await غير مستخدم أو Task غير مرتبط).
        /// تسجل الاستثناء في Serilog كمستوى Fatal،
        /// تعرض رسالة خطأ للمستخدم عبر ShowFriendlyError،
        /// ثم تستدعي e.SetObserved() لتعليم الاستثناء كـ "مُعالَج" ومنع انهيار التطبيق.
        /// </summary>
        private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            Log.Fatal(e.Exception, "حدث استثناء غير معالج في المهام الخلفية المتروكة (TaskScheduler)");
            ShowFriendlyError(e.Exception);
            e.SetObserved();
        }

        /// <summary>
        /// تعرض رسالة خطأ مفهومة وودية للمستخدم دون ذكر تفاصيل تقنية معقدة.
        /// تحاول أولاً استخدام IMessagingService المسجلة في حاوية DI لعرض الرسالة
        /// عبر Snackbar (إشعار منبثق في أسفل الشاشة). إذا فشلت (مثلاً لأن الخدمة غير متاحة)،
        /// تستخدم MessageBox كخطة احتياطية مع ضبط المحاذاة لليمين (RTL) للغة العربية.
        /// الرسالة المعروضة: "حدث خطأ غير متوقع في النظام. تم تسجيل تفاصيل الخطأ في ملف السجلات."
        /// </summary>
        /// <param name="ex">الاستثناء الذي حدث — يُستخدم لتسجيل التفاصيل في السجلات</param>
        private void ShowFriendlyError(Exception ex)
        {
            try
            {
                var messaging = AppHost?.Services.GetService<IMessagingService>();
                if (messaging != null)
                {
                    messaging.ShowError("حدث خطأ غير متوقع في النظام. تم تسجيل تفاصيل الخطأ في ملف السجلات.");
                    return;
                }
            }
            catch
            {
            }

            MessageBox.Show("حدث خطأ غير متوقع في النظام. تم تسجيل تفاصيل الخطأ في السجلات للرجوع إليها.", "تنبيه خطأ غير متوقع", MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK, MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading);
        }

        /// <summary>
        /// يُستدعى تلقائياً عند خروج التطبيق (بإغلاق النافذة أو من خلال إدارة المهام).
        /// يقوم بتنظيف الموارد قبل الخروج:
        /// 1. إيقاف مضيف التطبيق (AppHost.StopAsync) — ينهي جميع الخدمات الخلفية.
        /// 2. تصريف (Dispose) المضيف — تحرير الموارد المُستخدمة.
        /// 3. إغلاق وتفريغ Serilog (Log.CloseAndFlush) — التأكد من كتابة جميع رسائل السجل
        ///    في الملفات قبل إغلاق التطبيق، حتى لا نفقد أي معلومات عن الجلسة الحالية.
        /// </summary>
        protected override async void OnExit(ExitEventArgs e)
        {
            if (AppHost != null)
            {
                await AppHost.StopAsync();
                AppHost.Dispose();
            }

            Log.CloseAndFlush();
            base.OnExit(e);
        }
    }
}
