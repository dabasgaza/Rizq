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

namespace Ui
{
    public partial class App : Application
    {
        public static IHost? AppHost { get; private set; }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            ThemeManager.Initialize(ThemeManager.ThemeMode.Light);

            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                .AddUserSecrets<App>()
                .Build();

            var connectionString = configuration
                .GetConnectionString("DefaultConnection");

            AppHost = Host.CreateDefaultBuilder()
                .ConfigureServices((context, services) =>
                {
                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseSqlServer(connectionString);
                        options.AddInterceptors(new ExceptionInterceptor());
                        options.AddInterceptors(new QueryPerformanceInterceptor());
                    });

                    services.AddSingleton<IDbContextFactory, DbContextFactory>();

                    services.AddScoped<IProductService, ProductService>();
                    services.AddScoped<ICustomerService, CustomerService>();
                    services.AddScoped<ISaleService, SaleService>();
                    services.AddScoped<IExpenseService, ExpenseService>();
                    services.AddScoped<ICategoryService, CategoryService>();
                    services.AddScoped<ISupplierService, SupplierService>();
                    services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();

                    services.AddScoped<IValidator<Product>, ProductValidator>();
                    services.AddScoped<IValidator<Customer>, CustomerValidator>();
                    services.AddScoped<IValidator<Sale>, SaleValidator>();
                    services.AddScoped<IValidator<Expense>, ExpenseValidator>();
                    services.AddScoped<IValidator<Supplier>, SupplierValidator>();
                    services.AddScoped<IValidator<PurchaseOrder>, PurchaseOrderValidator>();

                    services.AddSingleton<IMessagingService, MessagingService>();
                    services.AddTransient<DashboardPage>();
                    services.AddTransient<ProductsPage>();
                    services.AddTransient<CustomersPage>();
                    services.AddTransient<SalesPage>();
                    services.AddTransient<ExpensesPage>();
                    services.AddTransient<SettingsPage>();
                    services.AddTransient<SuppliersPage>();
                    services.AddTransient<PurchaseOrdersPage>();

                    services.AddSingleton<MainWindow>();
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
            }

            var mainWindow = AppHost.Services.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }

        protected override async void OnExit(ExitEventArgs e)
        {   
            if (AppHost != null)
            {
                await AppHost.StopAsync();
                AppHost.Dispose();
            }

            base.OnExit(e);
        }
    }
}
