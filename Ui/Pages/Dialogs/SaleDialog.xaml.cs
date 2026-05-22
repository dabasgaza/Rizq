using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Domain.Dtos;
using Domain.Models;
using MaterialDesignThemes.Wpf;

namespace Ui.Pages.Dialogs;

/// <summary>فاتورة بيع متعددة الأسطر — إضافة أصناف مع حساب الإجمالي آلياً</summary>
public partial class SaleDialog : UserControl
{
    /// <summary>قائمة المنتجات المتاحة لاختيار الصنف (تمرر من الصفحة)</summary>
    public List<ProductDto> Products { get; }

    /// <summary>قائمة العملاء لاختيار العميل (تمرر من الصفحة)</summary>
    public List<CustomerDto> Customers { get; }

    /// <summary>أصناف الفاتورة — ObservableCollection للتحديث الفوري في DataGrid</summary>
    public ObservableCollection<SaleItem> Items { get; } = new();

    public SaleDialog(List<ProductDto> products, List<CustomerDto> customers)
    {
        Products = products;
        Customers = customers;
        InitializeComponent();
        ItemsGrid.ItemsSource = Items;
    }

    /// <summary>إضافة سطر فارغ جديد للفاتورة</summary>
    private void AddItemBtn_Click(object sender, RoutedEventArgs e)
    {
        Items.Add(new SaleItem());
    }

    /// <summary>حذف سطر من الفاتورة</summary>
    private void RemoveItemBtn_Click(object sender, RoutedEventArgs e)
    {
        var item = (SaleItem)((Button)sender).Tag;
        Items.Remove(item);
        RecalculateTotals();
    }

    /// <summary>عند اختيار منتج — تعبئة سعر الوحدة تلقائياً</summary>
    private void ProductCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var combo = (ComboBox)sender;
        var item = (SaleItem)combo.DataContext;
        if (combo.SelectedValue is int productId)
        {
            var product = Products.FirstOrDefault(p => p.Id == productId);
            if (product != null)
                item.UnitPrice = product.SellPrice;
        }
        RecalculateTotals();
    }

    /// <summary>عند تغيير الخصم — إعادة حساب الإجمالي</summary>
    private void Discount_TextChanged(object sender, TextChangedEventArgs e)
    {
        RecalculateTotals();
    }

    /// <summary>إعادة حساب المجموع الفرعي والإجمالي النهائي</summary>
    private void RecalculateTotals()
    {
        var sale = (Sale?)DataContext;
        if (sale == null) return;

        sale.SubTotal = Items.Sum(i => i.Quantity * i.UnitPrice);
        sale.Total = sale.SubTotal - sale.Discount;

        SubTotalText.Text = sale.SubTotal.ToString("N2");
        TotalText.Text = sale.Total.ToString("N2");
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var sale = (Sale)DataContext;

        // التحقق من وجود أصناف
        if (Items.Count == 0)
        {
            MessageBox.Show("يجب إضافة صنف واحد على الأقل", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // التحقق من تعبئة جميع الحقول
        foreach (var item in Items)
        {
            if (item.ProductId == 0)
            {
                MessageBox.Show("يرجى اختيار المنتج لكل الأصناف", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (item.Quantity <= 0)
            {
                MessageBox.Show("الكمية يجب أن تكون أكبر من صفر", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        // ربط الأصناف بالفاتورة
        sale.Items = Items.ToList();
        sale.SubTotal = Items.Sum(i => i.Quantity * i.UnitPrice);
        sale.Total = sale.SubTotal - sale.Discount;
        sale.Status = "مكتمل";

        DialogHost.Close("RootDialog", true);
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogHost.Close("RootDialog", false);
    }
}