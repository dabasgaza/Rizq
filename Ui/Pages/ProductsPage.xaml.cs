using System;
using System.ComponentModel;
using System.Linq;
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

public partial class ProductsPage : UserControl
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly IValidator<Product> _validator;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    public ProductsPage(IProductService productService, ICategoryService categoryService, IValidator<Product> validator, IMessagingService messaging)
    {
        InitializeComponent();
        _productService = productService;
        _categoryService = categoryService;
        _validator = validator;
        _messaging = messaging;
        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        var result = await _productService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterProduct;
            MainGrid.ItemsSource = _view;

            var categories = result.Value!
                .Select(p => p.CategoryName)
                .Distinct()
                .OrderBy(x => x)
                .ToList();
            categories.Insert(0, "الكل");
            CategoryFilter.ItemsSource = categories;
            CategoryFilter.SelectedIndex = 0;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    private bool FilterProduct(object item)
    {
        var dto = (ProductDto)item;
        var matchesSearch = string.IsNullOrEmpty(_searchTerm) ||
            dto.Name.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ||
            dto.Barcode.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase);

        var cat = CategoryFilter.SelectedItem?.ToString();
        var matchesCategory = cat == null || cat == "الكل" || dto.CategoryName == cat;

        return matchesSearch && matchesCategory;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    private void CategoryFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _view?.Refresh();
    }

    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var catResult = await _categoryService.GetAllAsync();
        if (!catResult.IsSuccess) { _messaging.ShowError(catResult.Error!); return; }

        var categories = catResult.Value!.Select(c => new CategoryLookup(c.Id, c.Name));
        var dialog = new ProductDialog(_validator, _messaging, _categoryService, categories);
        dialog.DataContext = new Product();
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _productService.CreateAsync((Product)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم إضافة المنتج بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _productService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        if (entityResult.Value is null) { _messaging.ShowError("المنتج غير موجود"); return; }

        var catResult = await _categoryService.GetAllAsync();
        if (!catResult.IsSuccess) { _messaging.ShowError(catResult.Error!); return; }

        var categories = catResult.Value!.Select(c => new CategoryLookup(c.Id, c.Name));
        var dialog = new ProductDialog(_validator, _messaging, _categoryService, categories);
        dialog.DataContext = entityResult.Value;
        var result = await DialogHost.Show(dialog, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _productService.UpdateAsync(entityResult.Value);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تحديث المنتج");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف هذا المنتج؟");
        var result = await DialogHost.Show(confirm, "RootDialog");

        if (result is true)
        {
            var serviceResult = await _productService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف المنتج");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }
}