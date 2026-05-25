using Domain.Models;
using Service.Interfaces;
using Service.Validation;
using System.Collections.ObjectModel;
using System.Windows;
using Ui.Services;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نافذة إضافة منتج جديد أو تعديل منتج حالي في نظام إدارة المخزون والمبيعات.
/// تُستخدم في صفحة المنتجات عند النقر على زر "إضافة منتج" أو زر "تعديل" بجانب منتج موجود.
/// الـ DataContext هو كائن من نوع Product ويتم ربط حقوله مع واجهة المستخدم تلقائياً عبر Fody PropertyChanged.
/// تحتوي على ميزة الإضافة السريعة لفئة جديدة دون الحاجة للخروج من النافذة.
/// تتلقى خدمة التحقق من صحة البيانات (IValidator) وقائمة الفئات المتاحة للاختيار من بينها.
/// تتواصل مع الصفحة الأم عبر DialogResult: true = حفظ المنتج، false = إلغاء.
/// </summary>
public partial class ProductDialog : Window
{
    private readonly IValidator<Product> _validator;
    private readonly IMessagingService _messaging;
    private readonly ICategoryService _categoryService;
    private readonly ObservableCollection<CategoryLookup> _categories = new();

    /// <summary>
    /// تهيئة النافذة وإعدادها لإضافة أو تعديل منتج. تستقبل خدمة التحقق وخدمة الرسائل وخدمة الفئات وقائمة الفئات.
    /// تقوم بملء ComboBox الفئات بقائمة الفئات المتاحة لاختيار الفئة المناسبة للمنتج.
    /// تستخدم IValidator للتحقق من صحة بيانات المنتج (الاسم، سعر البيع، سعر الشراء، الكمية، إلخ).
    /// تستخدم ICategoryService لإضافة فئة جديدة بسرعة من داخل النافذة دون الحاجة للعودة للصفحة الرئيسية.
    /// يتم عرض الـ Overlay عند الفتح وإخفائه عند الإغلاق.
    /// </summary>
    /// <param name="validator">خدمة التحقق من صحة بيانات كيان المنتج — تتحقق من الحقول الإلزامية</param>
    /// <param name="messaging">خدمة عرض رسائل الخطأ والنجاح — لعرض أخطاء التحقق أو رسائل النجاح عند إضافة فئة</param>
    /// <param name="categoryService">خدمة إدارة الفئات — تستخدم لإضافة فئة جديدة بسرعة (إضافة سريعة)</param>
    /// <param name="categories">قائمة الفئات المتاحة — تمرر من الصفحة الأم لعرضها في ComboBox الفئات</param>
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
        Loaded += (s, e) => { if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay(); };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
        CategoryCombo.ItemsSource = _categories;
    }

    /// <summary>
    /// يسمح بسحب النافذة عبر الشاشة عند الضغط بالزر الأيسر للفأرة على شريط العنوان العلوي.
    /// النافذة بدون شريط عنوان Windows تقليدي، لذلك يتم تفعيل السحب عبر DragMove().
    /// يتم ربط الحدث من XAML عبر خاصية MouseDown على عنصر Border رأس النافذة.
    /// </summary>
    private void Header_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            this.DragMove();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة فئة". يقوم بإظهار حقل إدخال اسم الفئة الجديدة.
    /// يظهر Grid الإضافة السريعة (QuickAddCategoryGrid) ليصبح مرئياً للمستخدم.
    /// يقوم بتنظيف حقل النص (NewCategoryNameTextBox) ووضع التركيز عليه لكتابة الاسم مباشرة.
    /// هذا يسمح بإضافة فئة جديدة دون الحاجة لإغلاق النافذة والذهاب لصفحة الفئات.
    /// </summary>
    private void AddCategoryBtn_Click(object sender, RoutedEventArgs e)
    {
        QuickAddCategoryGrid.Visibility = Visibility.Visible;
        NewCategoryNameTextBox.Text = "";
        NewCategoryNameTextBox.Focus();
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء" في منطقة إضافة الفئة السريعة.
    /// يقوم بإخفاء Grid الإضافة السريعة (QuickAddCategoryGrid) وتنظيف حقل النص.
    /// هذا يلغي عملية إضافة الفئة الجديدة ويعيد النافذة لحالتها الطبيعية.
    /// </summary>
    private void CancelNewCategoryBtn_Click(object sender, RoutedEventArgs e)
    {
        QuickAddCategoryGrid.Visibility = Visibility.Collapsed;
        NewCategoryNameTextBox.Text = "";
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حفظ" في منطقة إضافة الفئة السريعة.
    /// يتحقق أولاً من أن اسم الفئة الجديدة غير فارغ — إذا كان فارغاً يعرض رسالة خطأ.
    /// ينشئ كيان Category جديد ويرسله إلى ICategoryService.CreateAsync للإضافة في قاعدة البيانات.
    /// عند نجاح الإضافة يضيف الفئة الجديدة إلى قائمة الفئات (ObservableCollection) ليتم تحديث ComboBox فوراً.
    /// يقوم بتحديد الفئة الجديدة تلقائياً كفئة للمنتج الحالي ويخفي Grid الإضافة السريعة.
    /// إذا فشلت العملية يعرض رسالة الخطأ من الخدمة للمستخدم.
    /// </summary>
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

    /// <summary>
    /// معالج حدث الضغط على زر "حفظ". يقوم باستخراج كيان المنتج من DataContext والتحقق من صحته.
    /// يستخدم IValidator للتحقق من الحقول الإلزامية (الاسم، سعر البيع، سعر الشراء، الفئة، إلخ).
    /// إذا فشل التحقق يعرض رسالة الخطأ عبر IMessagingService ويبقي النافذة مفتوحة للتصحيح.
    /// إذا نجح التحقق يعيّن DialogResult = true ليخبر الصفحة الأم بأن المنتج صالح ويجب حفظه.
    /// </summary>
    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var product = (Product)DataContext;

        var validation = _validator.Validate(product);
        if (!validation.IsSuccess)
        {
            _messaging.ShowError(validation.Error!);
            return;
        }

        DialogResult = true;
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء". يقوم بإرجاع DialogResult = false وإغلاق النافذة.
    /// تخبر الصفحة الأم بأن المستخدم ألغى العملية ولا يجب حفظ بيانات المنتج.
    /// يتم إخفاء الـ Overlay تلقائياً عبر حدث Closed المربوط في المُنشئ.
    /// </summary>
    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}

/// <summary>
/// فئة مبسطة (Record) تستخدم لعرض الفئات في ComboBox داخل نافذة المنتج.
/// تحتوي على خاصيتين فقط: Id (رقم الفئة) و Name (اسم الفئة) لعرضها في القائمة المنسدلة.
/// تستخدم بدلاً من كيان Category الكامل لتجنب تحميل بيانات غير ضرورية في واجهة المستخدم.
/// يتم إنشاؤها من بيانات الفئات الموجودة في قاعدة البيانات عند فتح نافذة المنتج.
/// </summary>
public record CategoryLookup(int Id, string Name);
