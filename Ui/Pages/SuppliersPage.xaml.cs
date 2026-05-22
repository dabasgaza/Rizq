using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Controls;
using Domain.Dtos;
using Domain.Models;
using MaterialDesignThemes.Wpf;
using Service.Interfaces;
using Service.Validation;
using Ui.Pages.Dialogs;
using Ui.Services;

namespace Ui.Pages;

public partial class SuppliersPage : UserControl
{
    private readonly ISupplierService _supplierService;
    private readonly IValidator<Supplier> _validator;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    public SuppliersPage(ISupplierService supplierService, IValidator<Supplier> validator, IMessagingService messaging)
    {
        InitializeComponent();
        _supplierService = supplierService;
        _validator = validator;
        _messaging = messaging;
        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        var result = await _supplierService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterSupplier;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    private bool FilterSupplier(object item)
    {
        var dto = (SupplierDto)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            dto.Name.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ||
            (dto.Phone?.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>فتح نافذة إضافة مورد جديد</summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SupplierDialog(_validator, _messaging);
        dialog.DataContext = new Supplier();
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _supplierService.CreateAsync((Supplier)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم إضافة المورد بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>فتح نافذة تعديل المورد المحدد</summary>
    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _supplierService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        if (entityResult.Value is null) { _messaging.ShowError("المورد غير موجود"); return; }

        var dialog = new SupplierDialog(_validator, _messaging);
        dialog.DataContext = entityResult.Value;
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _supplierService.UpdateAsync(entityResult.Value);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تحديث بيانات المورد");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>حذف المورد بعد التأكيد</summary>
    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف هذا المورد؟");
        var result = await DialogHost.Show(confirm, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _supplierService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف المورد");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }
}
