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

public partial class PurchaseOrderDialog : UserControl
{
    public List<ProductDto> Products { get; }
    public List<SupplierDto> Suppliers { get; }
    public ObservableCollection<PurchaseOrderItem> Items { get; } = new();

    public PurchaseOrderDialog(List<ProductDto> products, List<SupplierDto> suppliers)
    {
        Products = products;
        Suppliers = suppliers;
        InitializeComponent();
        ItemsGrid.ItemsSource = Items;
    }

    private void AddItemBtn_Click(object sender, RoutedEventArgs e)
    {
        var item = new PurchaseOrderItem
        {
            Quantity = 1,
            UnitPrice = 0,
            BatchNo = $"B-{DateTime.Today:yyyyMMdd}-{Items.Count + 1}",
            ProductionDate = DateTime.Today
        };
        Items.Add(item);
    }

    private void RemoveItemBtn_Click(object sender, RoutedEventArgs e)
    {
        var item = (PurchaseOrderItem)((Button)sender).Tag;
        Items.Remove(item);
        RecalculateTotals();
    }

    private void ProductCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var combo = (ComboBox)sender;
        var item = (PurchaseOrderItem)combo.DataContext;
        if (combo.SelectedValue is int productId)
        {
            var product = Products.FirstOrDefault(p => p.Id == productId);
            if (product != null)
            {
                item.UnitPrice = product.CostPrice;
            }
        }
        RecalculateTotals();
    }

    private void RecalculateTotals()
    {
        var po = (PurchaseOrder?)DataContext;
        if (po == null) return;

        po.Total = Items.Sum(i => i.Quantity * i.UnitPrice);
        TotalText.Text = po.Total.ToString("N2");
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var po = (PurchaseOrder)DataContext;

        if (Items.Count == 0)
        {
            MessageBox.Show("يجب إضافة صنف واحد على الأقل", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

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
            if (item.UnitPrice < 0)
            {
                MessageBox.Show("سعر الشراء لا يمكن أن يكون سالباً", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(item.BatchNo))
            {
                MessageBox.Show("يرجى إدخال رقم التشغيلة لكل الأصناف", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        po.Items = Items.ToList();
        po.Total = Items.Sum(i => i.Quantity * i.UnitPrice);

        DialogHost.Close("RootDialog", true);
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogHost.Close("RootDialog", false);
    }
}
