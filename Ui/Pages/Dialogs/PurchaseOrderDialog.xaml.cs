using Domain.Dtos;
using Domain.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نافذة إنشاء أمر شراء (فاتورة مشتريات) جديدة. تفتح من صفحة المشتريات عند النقر على زر "أمر شراء جديد".
/// تسمح بإضافة عدة أصناف مشتراة مع تحديد المورد ورقم التشغيلة وتاريخ الإنتاج لكل صنف.
/// تحتوي على جدول تفاعلي يتيح إضافة/حذف الأصناف وتعديل الكميات والأسعار مع حساب الإجمالي تلقائياً.
/// تدعم الإضافة السريعة للكميات عبر أزرار +/- واختصارات لوحة المفاتيح (+ و -).
/// عند اختيار منتج من القائمة يتم تعبئة سعر الشراء تلقائياً من سجل المنتج.
/// تتواصل مع الصفحة الأم عبر DialogResult: true = حفظ أمر الشراء، false = إلغاء.
/// </summary>
public partial class PurchaseOrderDialog : Window
{
    /// <summary>
    /// قائمة المنتجات المتاحة في النظام والتي يمكن إضافتها لأمر الشراء.
    /// يتم تمريرها من الصفحة الأم (صفحة المشتريات) ويتم عرضها في ComboBox لكل سطر في الجدول.
    /// عند اختيار منتج يتم تعبئة سعر الشراء تلقائياً من خاصية CostPrice في ProductDto.
    /// </summary>
    public List<ProductDto> Products { get; }

    /// <summary>
    /// قائمة الموردين في النظام لعرضها في ComboBox اختيار المورد في رأس النافذة.
    /// يتم تمريرها من الصفحة الأم ويتم اختيار المورد الذي سيتم الشراء منه.
    /// </summary>
    public List<SupplierDto> Suppliers { get; }

    /// <summary>
    /// مجموعة ObservableCollection تحتوي على أصناف أمر الشراء (أسطر الفاتورة).
    /// تستخدم ObservableCollection لضمان تحديث DataGrid فوراً عند إضافة أو حذف أي صنف.
    /// كل عنصر هو كائن من نوع PurchaseOrderItem يحتوي على المنتج والكمية والسعر ورقم التشغيلة.
    /// </summary>
    public ObservableCollection<PurchaseOrderItem> Items { get; } = new();

    /// <summary>
    /// تهيئة نافذة أمر الشراء مع قوائم المنتجات والموردين لعرضها في خيارات الاختيار.
    /// تقوم بربط مصفوفة Items بمصدر بيانات DataGrid لعرض الأصناف المضافة.
    /// تشترك في أحداث PropertyChanged لكل صنف لإعادة حساب الإجمالي تلقائياً عند تغيير الكمية أو السعر.
    /// تشترك في حدث CollectionChanged للمجموعة لربط/فك الأحداث عند إضافة/حذف الأصناف.
    /// </summary>
    /// <param name="products">قائمة المنتجات المتاحة — تستخدم في ComboBox اختيار المنتج لكل سطر</param>
    /// <param name="suppliers">قائمة الموردين — تستخدم في ComboBox اختيار المورد لأمر الشراء</param>
    public PurchaseOrderDialog(List<ProductDto> products, List<SupplierDto> suppliers)
    {
        Products = products;
        Suppliers = suppliers;
        InitializeComponent();
        Loaded += (s, e) => {
            if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay();
            
            // Check if we are in edit mode
            if (DataContext is PurchaseOrder po && po.Id > 0)
            {
                DialogTitle.Text = $"تعديل فاتورة شراء #{po.Id}";
            }
        };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
        ItemsGrid.ItemsSource = Items;

        foreach (var item in Items)
        {
            item.PropertyChanged += Item_PropertyChanged;
        }
        Items.CollectionChanged += Items_CollectionChanged;
    }

    /// <summary>
    /// يسمح بسحب النافذة عبر الشاشة عند الضغط بالزر الأيسر للفأرة على شريط العنوان العلوي.
    /// النافذة بدون شريط عنوان Windows تقليدي، لذا يتم تفعيل السحب يدوياً عبر DragMove().
    /// يتم ربط الحدث من XAML عبر خاصية MouseDown على Border رأس النافذة.
    /// </summary>
    private void Header_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            this.DragMove();
        }
    }

    /// <summary>
    /// معالج حدث تغيير مجموعة Items (إضافة أو حذف صنف). يُستدعى تلقائياً عند إضافة عنصر جديد أو إزالة عنصر.
    /// عند إضافة عنصر جديد يقوم بربط حدث PropertyChanged به لمراقبة تغييرات الكمية والسعر.
    /// عند إزالة عنصر يقوم بفك ربط حدث PropertyChanged لتجنب تسرب الذاكرة (memory leak).
    /// في كلتا الحالتين يقوم بإعادة حساب إجمالي أمر الشراء عبر RecalculateTotals().
    /// </summary>
    private void Items_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems != null)
        {
            foreach (PurchaseOrderItem item in e.NewItems)
            {
                item.PropertyChanged += Item_PropertyChanged;
            }
        }
        if (e.OldItems != null)
        {
            foreach (PurchaseOrderItem item in e.OldItems)
            {
                item.PropertyChanged -= Item_PropertyChanged;
            }
        }
        RecalculateTotals();
    }

    /// <summary>
    /// معالج حدث تغيير خاصية في أحد أصناف أمر الشراء. يُستدعى عندما يغير المستخدم الكمية أو سعر الوحدة.
    /// يتحقق من أن الخاصية التي تغيرت هي Quantity أو UnitPrice لضمان إعادة الحساب فقط عند الحاجة.
    /// يقوم بإعادة حساب إجمالي أمر الشراء وإظهاره في TextBlock الإجمالي بشكل فوري.
    /// </summary>
    private void Item_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PurchaseOrderItem.Quantity) || e.PropertyName == nameof(PurchaseOrderItem.UnitPrice))
        {
            RecalculateTotals();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة صنف" (+). يقوم بإضافة سطر جديد إلى جدول الأصناف.
    /// يعين القيم الافتراضية: الكمية = 1، السعر = 0، ورقم التشغيلة = B-YYYYMMDD-رقم.
    /// تاريخ الإنتاج الافتراضي هو تاريخ اليوم. يمكن للمستخدم تعديل هذه القيم لاحقاً.
    /// </summary>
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

    /// <summary>
    /// معالج حدث الضغط على زر "حذف صنف" (سلة المهملات). يقوم بإزالة السطر المحدد من قائمة الأصناف.
    /// يتم تحديد الصنف المراد حذفه عبر خاصية Tag المربوطة في الزر (Button.Tag = PurchaseOrderItem).
    /// بعد الحذف يقوم بإعادة حساب الإجمالي ليعكس التغيير في إجمالي الفاتورة.
    /// </summary>
    private void RemoveItemBtn_Click(object sender, RoutedEventArgs e)
    {
        var item = (PurchaseOrderItem)((Button)sender).Tag;
        Items.Remove(item);
        RecalculateTotals();
    }

    /// <summary>
    /// معالج حدث الضغط على زر إنقاص الكمية (-). يقلل كمية الصنف المحدد بمقدار واحد.
    /// إذا كانت الكمية أكبر من 1 يخفضها بمقدار 1. إذا كانت الكمية 1 يجعلها 0 (وليس أقل من صفر).
    /// يتم تحديد الصنف المستهدف عبر خاصية Tag في Button (Button.Tag = PurchaseOrderItem).
    /// بعد التغيير يعيد حساب إجمالي أمر الشراء ليعكس التحديث.
    /// </summary>
    private void DecreaseQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is PurchaseOrderItem item)
        {
            if (item.Quantity > 1)
            {
                item.Quantity -= 1;
            }
            else if (item.Quantity > 0)
            {
                item.Quantity = 0;
            }
            RecalculateTotals();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر زيادة الكمية (+). يزيد كمية الصنف المحدد بمقدار واحد.
    /// يتم تحديد الصنف المستهدف عبر خاصية Tag في Button (Button.Tag = PurchaseOrderItem).
    /// بعد الزيادة يعيد حساب إجمالي أمر الشراء ليعكس التحديث في الواجهة فوراً.
    /// </summary>
    private void IncreaseQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is PurchaseOrderItem item)
        {
            item.Quantity += 1;
            RecalculateTotals();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على لوحة المفاتيح أثناء التركيز على DataGrid الأصناف.
    /// عند الضغط على مفتاح + أو = يزيد كمية الصنف المحدد بمقدار واحد (اختصار سريع).
    /// عند الضغط على مفتاح - أو _ يقلل كمية الصنف المحدد بمقدار واحد مع منع النزول تحت الصفر.
    /// يمنع الحدث من الاستمرار (e.Handled = true) بعد تنفيذ الاختصار.
    /// هذا يسهل إدخال الكميات بسرعة دون الحاجة لاستخدام الفأرة.
    /// </summary>
    private void ItemsGrid_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (ItemsGrid.SelectedItem is PurchaseOrderItem selectedItem)
        {
            if (e.Key == System.Windows.Input.Key.Add || e.Key == System.Windows.Input.Key.OemPlus)
            {
                selectedItem.Quantity += 1;
                RecalculateTotals();
                e.Handled = true;
            }
            else if (e.Key == System.Windows.Input.Key.Subtract || e.Key == System.Windows.Input.Key.OemMinus)
            {
                if (selectedItem.Quantity > 1)
                {
                    selectedItem.Quantity -= 1;
                }
                else if (selectedItem.Quantity > 0)
                {
                    selectedItem.Quantity = 0;
                }
                RecalculateTotals();
                e.Handled = true;
            }
        }
    }

    /// <summary>
    /// معالج حدث تغيير اختيار المنتج في ComboBox داخل أحد أسطر الجدول.
    /// عند اختيار منتج جديد يبحث عنه في قائمة المنتجات ويعين سعر الشراء (CostPrice) تلقائياً.
    /// هذا يسهل إدخال الفاتورة حيث لا يحتاج المستخدم لكتابة السعر يدوياً في معظم الحالات.
    /// بعد تعيين السعر يعيد حساب إجمالي أمر الشراء ليشمل السعر الجديد.
    /// </summary>
    private void ProductCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var combo = (ComboBox)sender;
        var item = (PurchaseOrderItem)combo.DataContext;
        if (item == null) return;

        if (combo.SelectedValue is int productId && productId > 0)
        {
            item.ProductId = productId;
            var product = Products.FirstOrDefault(p => p.Id == productId);
            if (product != null)
            {
                item.UnitPrice = product.CostPrice;
            }
        }
        RecalculateTotals();
    }

    /// <summary>
    /// تقوم بحساب إجمالي أمر الشراء بجمع (الكمية × سعر الوحدة) لكل الأصناف المضافة.
    /// تخزن النتيجة في خاصية Total لكيان PurchaseOrder وتعرضها في TextBlock الإجمالي بتنسيق رقمي.
    /// تُستدعى تلقائياً بعد أي تغيير في الكميات أو الأسعار أو عند إضافة/حذف صنف.
    /// إذا كان DataContext غير معرف (null) تتوقف عن العمل لتجنب أخطاء المؤشر الفارغ.
    /// </summary>
    private void RecalculateTotals()
    {
        var po = (PurchaseOrder?)DataContext;
        if (po == null) return;

        po.Total = Items.Sum(i => i.Quantity * i.UnitPrice);
        TotalText.Text = po.Total.ToString("N2");

        if (po.PaymentStatus == "Paid")
        {
            po.PaidAmount = po.Total;
        }
        else if (po.PaymentStatus == "Unpaid")
        {
            po.PaidAmount = 0;
        }
    }

    /// <summary>
    /// معالج حدث تغيير حالة الدفع. يقوم بإظهار/إخفاء حقل "المبلغ المدفوع" بحسب الحالة المختارة،
    /// ويقوم بتعيين القيمة الافتراضية للمدفوع: كامل القيمة لـ "مدفوعة"، أو صفر لـ "غير مدفوعة".
    /// </summary>
    private void PaymentStatusComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        string? status = null;
        if (PaymentStatusComboBox.SelectedItem is ComboBoxItem item)
        {
            status = item.Tag?.ToString();
        }
        else
        {
            status = PaymentStatusComboBox.SelectedValue?.ToString();
        }

        if (PaidAmountTextBox != null)
        {
            if (status == "Partial")
            {
                PaidAmountTextBox.Visibility = Visibility.Visible;
            }
            else
            {
                PaidAmountTextBox.Visibility = Visibility.Collapsed;
            }
        }

        var po = (PurchaseOrder?)DataContext;
        if (po == null) return;

        if (status == "Paid")
        {
            po.PaidAmount = po.Total;
        }
        else if (status == "Unpaid")
        {
            po.PaidAmount = 0;
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حفظ". يقوم بالتحقق من صحة بيانات أمر الشراء بشكل كامل.
    /// يتحقق من: (1) وجود صنف واحد على الأقل في الفاتورة، (2) اختيار منتج لكل صنف،
    /// (3) أن الكمية أكبر من صفر لكل صنف، (4) أن سعر الشراء ليس سالباً،
    /// (5) إدخال رقم تشغيلة لكل صنف.
    /// إذا فشل أي من هذه الشروط يعرض رسالة تحذير للمستخدم عبر MessageBox ولا يغلق النافذة.
    /// عند نجاح جميع التحققات يقوم بربط الأصناف بأمر الشراء وحساب الإجمالي وتعيين DialogResult = true.
    /// </summary>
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

        // تحقق من صحة المبلغ المدفوع بناءً على حالة الدفع
        if (po.PaymentStatus == "Partial")
        {
            if (po.PaidAmount <= 0)
            {
                MessageBox.Show("المبلغ المدفوع يجب أن يكون أكبر من صفر في حالة الدفع الجزئي", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (po.PaidAmount >= po.Total)
            {
                MessageBox.Show("المبلغ المدفوع يجب أن يكون أقل من إجمالي الفاتورة في حالة الدفع الجزئي", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }
        else if (po.PaymentStatus == "Paid")
        {
            po.PaidAmount = po.Total;
        }
        else if (po.PaymentStatus == "Unpaid")
        {
            po.PaidAmount = 0;
        }

        po.Items = Items.ToList();
        po.Total = Items.Sum(i => i.Quantity * i.UnitPrice);

        DialogResult = true;
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء". يقوم بإرجاع DialogResult = false وإغلاق النافذة.
    /// تخبر الصفحة الأم بأن المستخدم ألغى عملية إنشاء أمر الشراء ولا يجب حفظ أي بيانات.
    /// يتم إخفاء الـ Overlay تلقائياً عبر حدث Closed المربوط في المُنشئ.
    /// </summary>
    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
