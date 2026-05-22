using System.Windows.Controls;
using Domain.Dtos;
using Service.Interfaces;

namespace Ui.Pages;

public partial class DashboardPage : UserControl
{
    private readonly IProductService _productService;
    private readonly ICustomerService _customerService;
    private readonly ISaleService _saleService;
    private readonly IExpenseService _expenseService;

    public DashboardPage(
        IProductService productService,
        ICustomerService customerService,
        ISaleService saleService,
        IExpenseService expenseService)
    {
        InitializeComponent();

        _productService = productService;
        _customerService = customerService;
        _saleService = saleService;
        _expenseService = expenseService;

        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        var products = await _productService.GetAllAsync();
        if (products.IsSuccess)
        {
            ProductsCard.Value = products.Value!.Count.ToString();
            LowStockCard.Value = products.Value.Count(p => p.CurrentStock <= 5).ToString();
        }

        var customers = await _customerService.GetAllAsync();
        if (customers.IsSuccess)
            CustomersCard.Value = customers.Value!.Count.ToString();

        var sales = await _saleService.GetAllAsync();
        if (sales.IsSuccess)
        {
            SalesGrid.ItemsSource = sales.Value;
            SalesCard.Value = sales.Value!.Sum(s => s.Total).ToString("N0");
        }

        var expenses = await _expenseService.GetAllAsync();
        if (expenses.IsSuccess)
            ExpensesGrid.ItemsSource = expenses.Value;
    }
}
