using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Domain.Dtos;
using Domain.Models;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نافذة إنشاء فاتورة بيع جديدة متعددة الأسطر. تفتح من صفحة المبيعات عند النقر على زر "فاتورة بيع جديدة".
/// تسمح بإضافة عدة أصناف مع تحديد العميل وطريقة الدفع وحساب الإجمالي والخصم تلقائياً.
/// تحتوي على جدول تفاعلي يتيح إضافة/حذف الأصناف وتعديل الكميات والأسعار مع حساب المجموع الفرعي والإجمالي.
/// تدعم الإضافة السريعة للكميات عبر أزرار +/- واختصارات لوحة المفاتيح (+ و -).
/// عند اختيار منتج يتم تعبئة سعر البيع تلقائياً من سجل المنتج.
/// تتواصل مع الصفحة الأم عبر DialogResult: true = حفظ الفاتورة، false = إلغاء.
/// </summary>
public partial class SaleDialog : Window
{
    /// <summary>
    /// قائمة المنتجات المتاحة للبيع في النظام. يتم تمريرها من الصفحة الأم (صفحة المبيعات).
    /// تظهر في ComboBox لكل سطر في الجدول لاختيار المنتج المراد بيعه.
    /// عند اختيار منتج يتم تعبئة سعر البيع تلقائياً من خاصية SellPrice في ProductDto.
    /// </summary>
    public List<ProductDto> Products { get; }

    /// <summary>
    /// قائمة العملاء في النظام لعرضها في ComboBox اختيار العميل في رأس النافذة.
    /// يتم تمريرها من الصفحة الأم ويتم اختيار العميل الذي سيتم البيع له.
    /// </summary>
    public List<CustomerDto> Customers { get; }

    /// <summary>
    /// قائمة طرق الدفع المتاحة في النظام (نقداً، بطاقة ائتمان، شيك، تحويل بنكي، إلخ).
    /// يتم عرضها في ComboBox اختيار طريقة الدفع ضمن تفاصيل الفاتورة.
    /// </summary>
    public List<PaymentMethod> PaymentMethods { get; }

    /// <summary>
    /// مجموعة ObservableCollection تحتوي على أصناف فاتورة البيع (أسطر الفاتورة).
    /// تستخدم ObservableCollection لضمان تحديث DataGrid فوراً عند إضافة أو حذف أي صنف.
    /// كل عنصر هو كائن من نوع SaleItem يحتوي على المنتج المبيع والكمية وسعر الوحدة.
    /// </summary>
    public ObservableCollection<SaleItem> Items { get; } = new();

    /// <summary>
    /// تهيئة نافذة فاتورة البيع مع قوائم المنتجات والعملاء وطرق الدفع لعرضها في خيارات الاختيار.
    /// تقوم بربط مصفوفة Items بمصدر بيانات DataGrid لعرض الأصناف المضافة في الفاتورة.
    /// تشترك في أحداث PropertyChanged لكل صنف لإعادة حساب الإجمالي تلقائياً عند تغيير الكمية أو السعر.
    /// تشترك في حدث CollectionChanged للمجموعة وحدث DataContextChanged لتحميل الأصناف عند تعديل فاتورة موجودة.
    /// </summary>
    /// <param name="products">قائمة المنتجات المتاحة — تستخدم في ComboBox اختيار المنتج لكل سطر</param>
    /// <param name="customers">قائمة العملاء — تستخدم في ComboBox اختيار عميل الفاتورة</param>
    /// <param name="paymentMethods">قائمة طرق الدفع — تستخدم في ComboBox اختيار طريقة الدفع</param>
    public SaleDialog(List<ProductDto> products, List<CustomerDto> customers, List<PaymentMethod> paymentMethods)
    {
        Products = products;
        Customers = customers;
        PaymentMethods = paymentMethods;
        InitializeComponent();
        Loaded += (s, e) => { if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay(); };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
        ItemsGrid.ItemsSource = Items;

        foreach (var item in Items)
        {
            item.PropertyChanged += Item_PropertyChanged;
        }
        Items.CollectionChanged += Items_CollectionChanged;

        DataContextChanged += SaleDialog_DataContextChanged;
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
    /// معالج حدث تغيير DataContext للنافذة. يُستدعى عند تعيين كيان Sale جديد (مثلاً عند تعديل فاتورة موجودة).
    /// يقوم بفك ربط أحداث PropertyChanged من الأصناف القديمة لتجنب تسرب الذاكرة.
    /// ينظف قائمة Items الحالية ويضيف الأصناف الجديدة من كيان Sale الذي تم تحميله.
    /// بعد تحميل الأصناف يعيد حساب الإجماليات لتعكس حالة الفاتورة المحملة.
    /// </summary>
    private void SaleDialog_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is Sale sale)
        {
            // Disconnect old items event handlers
            foreach (var item in Items)
            {
                item.PropertyChanged -= Item_PropertyChanged;
            }

            Items.Clear();
            if (sale.Items != null)
            {
                foreach (var item in sale.Items)
                {
                    Items.Add(item);
                }
            }
            RecalculateTotals();
        }
    }

    /// <summary>
    /// معالج حدث تغيير مجموعة Items (إضافة أو حذف صنف). يُستدعى تلقائياً عند التعديل على القائمة.
    /// عند إضافة عنصر جديد يقوم بربط حدث PropertyChanged لمراقبة تغييرات الكمية والسعر.
    /// عند إزالة عنصر يقوم بفك ربط الحدث لتجنب تسرب الذاكرة (memory leak).
    /// في كلتا الحالتين يقوم بإعادة حساب إجمالي الفاتورة ليعكس التغيير.
    /// </summary>
    private void Items_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems != null)
        {
            foreach (SaleItem item in e.NewItems)
            {
                item.PropertyChanged += Item_PropertyChanged;
            }
        }
        if (e.OldItems != null)
        {
            foreach (SaleItem item in e.OldItems)
            {
                item.PropertyChanged -= Item_PropertyChanged;
            }
        }
        RecalculateTotals();
    }

    /// <summary>
    /// معالج حدث تغيير خاصية في أحد أصناف الفاتورة. يُستدعى عند تعديل الكمية أو سعر الوحدة.
    /// يتحقق من أن الخاصية المتغيرة هي Quantity أو UnitPrice قبل إعادة الحساب لتجنب الحساب غير الضروري.
    /// يقوم بإعادة حساب المجموع الفرعي والإجمالي النهائي وعرضهما في واجهة المستخدم فوراً.
    /// </summary>
    private void Item_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SaleItem.Quantity) || e.PropertyName == nameof(SaleItem.UnitPrice))
        {
            RecalculateTotals();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة صنف". يقوم بإضافة سطر جديد فارغ إلى جدول أصناف الفاتورة.
    /// يتم إضافة كائن SaleItem جديد بالقيم الافتراضية (الكمية = 0، السعر = 0).
    /// المستخدم يقوم بتحديد المنتج من القائمة وسيتم تعبئة السعر تلقائياً بعد الاختيار.
    /// </summary>
    private void AddItemBtn_Click(object sender, RoutedEventArgs e)
    {
        Items.Add(new SaleItem());
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حذف صنف" (سلة المهملات). يقوم بإزالة السطر المحدد من قائمة الأصناف.
    /// يتم تحديد الصنف المحذوف عبر خاصية Tag المربوطة في زر الحذف (Button.Tag = SaleItem).
    /// بعد الحذف يعيد حساب الإجمالي ليعكس التغيير في إجمالي الفاتورة فوراً.
    /// </summary>
    private void RemoveItemBtn_Click(object sender, RoutedEventArgs e)
    {
        var item = (SaleItem)((Button)sender).Tag;
        Items.Remove(item);
        RecalculateTotals();
    }

    /// <summary>
    /// معالج حدث الضغط على زر إنقاص الكمية (-). يقلل كمية الصنف المحدد بمقدار واحد.
    /// إذا كانت الكمية أكبر من 1 يخفضها بمقدار 1. إذا كانت الكمية 1 يجعلها 0 (لا ينزل تحت الصفر).
    /// يتم تحديد الصنف المستهدف عبر خاصية Tag في Button (Button.Tag = SaleItem).
    /// بعد التغيير يعيد حساب الإجمالي ليعكس التحديث في الواجهة.
    /// </summary>
    private void DecreaseQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SaleItem item)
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
    /// يتم تحديد الصنف المستهدف عبر خاصية Tag في Button (Button.Tag = SaleItem).
    /// بعد الزيادة يعيد حساب الإجمالي ليعكس التحديث فوراً في واجهة المستخدم.
    /// </summary>
    private void IncreaseQuantity_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SaleItem item)
        {
            item.Quantity += 1;
            RecalculateTotals();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على لوحة المفاتيح أثناء التركيز على DataGrid الأصناف.
    /// عند الضغط على + أو = يزيد كمية الصنف المحدد بمقدار واحد (اختصار سريع للوحة المفاتيح).
    /// عند الضغط على - أو _ يقلل كمية الصنف المحدد بمقدار واحد مع منع النزول تحت الصفر.
    /// يمنع معالجة الحدث بشكل افتراضي (e.Handled = true) لتجنب سلوك غير متوقع.
    /// هذا الاختصار يسهل إدخال الكميات بسرعة دون الحاجة لاستخدام الفأرة.
    /// </summary>
    private void ItemsGrid_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (ItemsGrid.SelectedItem is SaleItem selectedItem)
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
    /// عند اختيار منتج جديد يبحث عنه في قائمة المنتجات ويعين سعر البيع (SellPrice) تلقائياً.
    /// هذا يسهل إدخال الفاتورة حيث يتم تعبئة السعر تلقائياً دون حاجة لكتابته يدوياً.
    /// بعد تعيين السعر يعيد حساب إجمالي الفاتورة ليشمل السعر الجديد.
    /// </summary>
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

    /// <summary>
    /// معالج حدث تغيير النص في حقل الخصم. يُستدعى عند كل تغيير في قيمة الخصم الذي يدخله المستخدم.
    /// يقوم بإعادة حساب الإجمالي النهائي للفاتورة (المجموع الفرعي - الخصم) بشكل فوري.
    /// هذا يتيح للمستخدم رؤية أثر الخصم على الفاتورة مباشرة أثناء الكتابة.
    /// </summary>
    private void Discount_TextChanged(object sender, TextChangedEventArgs e)
    {
        RecalculateTotals();
    }

    /// <summary>
    /// تقوم بحساب المجموع الفرعي والإجمالي النهائي لفاتورة البيع.
    /// المجموع الفرعي = مجموع (الكمية × سعر الوحدة) لكل الأصناف في الفاتورة.
    /// الإجمالي النهائي = المجموع الفرعي - قيمة الخصم المدخلة.
    /// تخزن النتائج في خصائص SubTotal و Total لكيان Sale وتعرضها في TextBlocks بتنسيق رقمي.
    /// تُستدعى تلقائياً بعد أي تغيير في الكميات أو الأسعار أو الخصم أو عند إضافة/حذف صنف.
    /// </summary>
    private void RecalculateTotals()
    {
        var sale = (Sale?)DataContext;
        if (sale == null) return;

        sale.SubTotal = Items.Sum(i => i.Quantity * i.UnitPrice);
        sale.Total = sale.SubTotal - sale.Discount;

        SubTotalText.Text = sale.SubTotal.ToString("N2");
        TotalText.Text = sale.Total.ToString("N2");
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حفظ". يقوم بالتحقق من صحة بيانات فاتورة البيع بشكل كامل.
    /// يتحقق من (1) وجود صنف واحد على الأقل في الفاتورة، (2) اختيار منتج لكل صنف،
    /// (3) أن الكمية أكبر من صفر لكل صنف.
    /// إذا فشل أي شرط يعرض رسالة تحذير عبر MessageBox ولا يغلق النافذة.
    /// عند نجاح جميع التحققات يقوم بربط الأصناف بالفاتورة وحساب الإجماليات وتعيين الحالة "مكتمل".
    /// يعيّن DialogResult = true لتخبر الصفحة الأم بأن الفاتورة صالحة للحفظ.
    /// </summary>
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

        DialogResult = true;
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء". يقوم بإرجاع DialogResult = false وإغلاق النافذة.
    /// تخبر الصفحة الأم بأن المستخدم ألغى إنشاء الفاتورة ولا يجب حفظ أي بيانات.
    /// يتم إخفاء الـ Overlay تلقائياً عبر حدث Closed المربوط في المُنشئ.
    /// </summary>
    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
