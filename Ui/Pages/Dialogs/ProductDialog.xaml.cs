using Domain.Models;
using MaterialDesignThemes.Wpf;
using Service.Interfaces;
using Service.Validation;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Ui.Services;

namespace Ui.Pages.Dialogs;

/// <summary>نافذة إضافة أو تعديل منتج — الـ DataContext هو كيان Product مع Fody Binding</summary>
public partial class ProductDialog : UserControl
{
    private readonly IValidator<Product> _validator;
    private readonly IMessagingService _messaging;
    private readonly ICategoryService _categoryService;
    private readonly ObservableCollection<CategoryLookup> _categories = new();

    /// <param name="categories">قائمة الفئات المتاحة لاختيار الفئة</param>
    public ProductDialog(
        IValidator<Product> validator, 
        IMessagingService messaging, 
        ICategoryService categoryService,
        IEnumerable<CategoryLookup> categories)
    {
        _validator = validator;
        _messaging = messaging;
        _categoryService = categoryService;

        foreach (var cat in categories)
        {
            _categories.Add(cat);
        }

        InitializeComponent();
        CategoryCombo.ItemsSource = _categories;
    }

    private void AddCategoryBtn_Click(object sender, RoutedEventArgs e)
    {
        QuickAddCategoryGrid.Visibility = Visibility.Visible;
        NewCategoryNameTextBox.Text = "";
        NewCategoryNameTextBox.Focus();
    }

    private void CancelNewCategoryBtn_Click(object sender, RoutedEventArgs e)
    {
        QuickAddCategoryGrid.Visibility = Visibility.Collapsed;
        NewCategoryNameTextBox.Text = "";
    }

    private async void SaveNewCategoryBtn_Click(object sender, RoutedEventArgs e)
    {
        var catName = NewCategoryNameTextBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(catName))
        {
            _messaging.ShowError("اسم الفئة مطلوب");
            return;
        }

        var newCat = new Category { Name = catName };
        var result = await _categoryService.CreateAsync(newCat);
        if (result.IsSuccess)
        {
            var lookup = new CategoryLookup(result.Value!.Id, result.Value.Name);
            _categories.Add(lookup);
            
            // Auto-select the newly added category
            var product = (Product)DataContext;
            if (product != null)
            {
                product.CategoryId = lookup.Id;
            }

            QuickAddCategoryGrid.Visibility = Visibility.Collapsed;
            _messaging.ShowSuccess("تم إضافة الفئة بنجاح");
        }
        else
        {
            _messaging.ShowError(result.Error!);
        }
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var product = (Product)DataContext;

        var validation = _validator.Validate(product);
        if (!validation.IsSuccess)
        {
            _messaging.ShowError(validation.Error!);
            return;
        }

        DialogHost.Close("RootDialog", true);
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogHost.Close("RootDialog", false);
    }
}

/// <summary>فئة مبسطة لعرض الفئات في الـ ComboBox</summary>
public record CategoryLookup(int Id, string Name);