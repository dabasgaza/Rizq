using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Domain.Dtos;
using Domain.Models;
using MaterialDesignThemes.Wpf;
using Service.Interfaces;
using Ui.Pages.Dialogs;
using Ui.Services;

namespace Ui.Pages;

public partial class SalesPage : UserControl
{
    private readonly ISaleService _saleService;
    private readonly IProductService _productService;
    private readonly ICustomerService _customerService;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    public SalesPage(ISaleService saleService, IProductService productService, ICustomerService customerService, IMessagingService messaging)
    {
        InitializeComponent();
        _saleService = saleService;
        _productService = productService;
        _customerService = customerService;
        _messaging = messaging;
        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        var result = await _saleService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterSale;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    private bool FilterSale(object item)
    {
        var dto = (SaleDto)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            dto.Id.ToString().Contains(_searchTerm) ||
            dto.CustomerName.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>فتح نافذة فاتورة بيع جديدة</summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        // تحميل البيانات المطلوبة للفاتورة
        var productsResult = await _productService.GetAllAsync();
        if (!productsResult.IsSuccess) { _messaging.ShowError(productsResult.Error!); return; }

        var customersResult = await _customerService.GetAllAsync();
        if (!customersResult.IsSuccess) { _messaging.ShowError(customersResult.Error!); return; }

        var dialog = new SaleDialog(productsResult.Value!, customersResult.Value!);
        dialog.DataContext = new Sale { SaleDate = DateTime.Now, PaymentMethod = "نقدي" };
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _saleService.CreateAsync((Sale)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حفظ الفاتورة بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }
}