using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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

public partial class PurchaseOrdersPage : UserControl
{
    private readonly IPurchaseOrderService _purchaseOrderService;
    private readonly IProductService _productService;
    private readonly ISupplierService _supplierService;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    public PurchaseOrdersPage(
        IPurchaseOrderService purchaseOrderService,
        IProductService productService,
        ISupplierService supplierService,
        IMessagingService messaging)
    {
        InitializeComponent();
        _purchaseOrderService = purchaseOrderService;
        _productService = productService;
        _supplierService = supplierService;
        _messaging = messaging;
        
        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        var result = await _purchaseOrderService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterPurchaseOrder;
            MainGrid.ItemsSource = _view;
        }
        else
        {
            _messaging.ShowError(result.Error ?? "خطأ في تحميل فواتير الشراء");
        }
    }

    private bool FilterPurchaseOrder(object item)
    {
        var dto = (PurchaseOrderDto)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            dto.Id.ToString().Contains(_searchTerm) ||
            dto.SupplierName.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        // 1. Load active products
        var productsResult = await _productService.GetAllAsync();
        if (!productsResult.IsSuccess)
        {
            _messaging.ShowError(productsResult.Error ?? "فشل تحميل المنتجات");
            return;
        }

        // 2. Load suppliers
        var suppliersResult = await _supplierService.GetAllAsync();
        if (!suppliersResult.IsSuccess)
        {
            _messaging.ShowError(suppliersResult.Error ?? "فشل تحميل الموردين");
            return;
        }

        var dialog = new PurchaseOrderDialog(productsResult.Value!, suppliersResult.Value!);
        dialog.DataContext = new PurchaseOrder 
        { 
            OrderDate = DateTime.Now, 
            IsPaid = true 
        };

        var result = await DialogHost.Show(dialog, "RootDialog");
        if (result is true)
        {
            var serviceResult = await _purchaseOrderService.CreateAsync((PurchaseOrder)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تسجيل فاتورة الشراء بنجاح");
                await LoadDataAsync();
            }
            else
            {
                _messaging.ShowError(serviceResult.Error ?? "فشل حفظ فاتورة الشراء");
            }
        }
    }
}
