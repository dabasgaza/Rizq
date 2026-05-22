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

public partial class CustomersPage : UserControl
{
    private readonly ICustomerService _customerService;
    private readonly IValidator<Customer> _validator;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    public CustomersPage(ICustomerService customerService, IValidator<Customer> validator, IMessagingService messaging)
    {
        InitializeComponent();
        _customerService = customerService;
        _validator = validator;
        _messaging = messaging;
        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        var result = await _customerService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterCustomer;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    private bool FilterCustomer(object item)
    {
        var dto = (CustomerDto)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            dto.Name.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ||
            (dto.Phone?.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>فتح نافذة إضافة عميل جديد</summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CustomerDialog(_validator, _messaging);
        dialog.DataContext = new Customer();
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _customerService.CreateAsync((Customer)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم إضافة العميل بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>فتح نافذة تعديل العميل المحدد</summary>
    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _customerService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        if (entityResult.Value is null) { _messaging.ShowError("العميل غير موجود"); return; }

        var dialog = new CustomerDialog(_validator, _messaging);
        dialog.DataContext = entityResult.Value;
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _customerService.UpdateAsync(entityResult.Value);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تحديث بيانات العميل");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>حذف العميل بعد التأكيد</summary>
    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف هذا العميل؟");
        var result = await DialogHost.Show(confirm, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _customerService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف العميل");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>تسجيل دفعة سداد للعميل المحدد</summary>
    private async void PayDebtBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _customerService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        var customer = entityResult.Value;
        if (customer is null) { _messaging.ShowError("العميل غير موجود"); return; }

        if (customer.TotalDebt <= 0)
        {
            _messaging.ShowError("هذا العميل ليس لديه أي ديون مسجلة لسدادها");
            return;
        }

        var dialog = new DebtPaymentDialog(_messaging);
        var model = new DebtPaymentModel
        {
            CustomerName = customer.Name,
            CurrentDebt = customer.TotalDebt,
            Amount = 0,
            Notes = ""
        };
        dialog.DataContext = model;
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _customerService.RecordDebtPaymentAsync(id, model.Amount, model.Notes);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تسجيل دفعة السداد بنجاح وتحديث حساب العميل");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }
}