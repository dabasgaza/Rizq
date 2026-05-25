using Domain.Models;
using Service.Interfaces;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Ui.Pages.Dialogs;
using Ui.Services;

namespace Ui.Pages;

/// <summary>
/// صفحة إدارة تصنيفات المنتجات — مسؤولة عن إدارة مجموعات المنتجات لتنظيم المخزون والمبيعات.
/// </summary>
public partial class CategoriesPage : UserControl
{
    private readonly ICategoryService _categoryService;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    public CategoriesPage(ICategoryService categoryService, IMessagingService messaging)
    {
        InitializeComponent();
        _categoryService = categoryService;
        _messaging = messaging;
        IsVisibleChanged += async (s, e) =>
        {
            if ((bool)e.NewValue)
            {
                await LoadDataAsync();
            }
        };
    }

    private async Task LoadDataAsync()
    {
        var result = await _categoryService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterCategory;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    private bool FilterCategory(object item)
    {
        var category = (Category)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            category.Name.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ||
            (category.Description?.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CategoryDialog();
        dialog.DataContext = new Category();
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _categoryService.CreateAsync((Category)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم إضافة الفئة بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var listResult = await _categoryService.GetAllAsync();
        if (!listResult.IsSuccess) { _messaging.ShowError(listResult.Error!); return; }

        var entity = listResult.Value!.FirstOrDefault(c => c.Id == id);
        if (entity is null) { _messaging.ShowError("الفئة غير موجودة"); return; }

        var dialog = new CategoryDialog();
        dialog.DataContext = new Category { Id = entity.Id, Name = entity.Name, Description = entity.Description };
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var updatedCategory = (Category)dialog.DataContext;
            var serviceResult = await _categoryService.UpdateAsync(updatedCategory);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تعديل الفئة بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف هذه الفئة؟");
        confirm.Owner = Window.GetWindow(this);
        var result = confirm.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _categoryService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف الفئة بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }
}
