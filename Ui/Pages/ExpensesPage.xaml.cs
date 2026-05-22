using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Domain.Dtos;
using Domain.Models;
using MaterialDesignThemes.Wpf;
using Service.Interfaces;
using Service.Validation;
using Ui.Pages.Dialogs;
using Ui.Services;

namespace Ui.Pages;

public partial class ExpensesPage : UserControl
{
    private readonly IExpenseService _expenseService;
    private readonly IValidator<Expense> _validator;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    public ExpensesPage(IExpenseService expenseService, IValidator<Expense> validator, IMessagingService messaging)
    {
        InitializeComponent();
        _expenseService = expenseService;
        _validator = validator;
        _messaging = messaging;
        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        var result = await _expenseService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterExpense;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    private bool FilterExpense(object item)
    {
        var dto = (ExpenseDto)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            dto.Description.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ||
            dto.Category.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ExpenseDialog(_validator, _messaging);
        dialog.DataContext = new Expense { Date = DateTime.Now };
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _expenseService.CreateAsync((Expense)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم إضافة المصروف بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _expenseService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        if (entityResult.Value is null) { _messaging.ShowError("المصروف غير موجود"); return; }

        var dialog = new ExpenseDialog(_validator, _messaging);
        dialog.DataContext = entityResult.Value;
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _expenseService.UpdateAsync(entityResult.Value);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تحديث المصروف");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف هذا المصروف؟");
        var result = await DialogHost.Show(confirm, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _expenseService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف المصروف");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }
}