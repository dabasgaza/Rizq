using Domain.Dtos;
using Domain.Models;
using Service.Interfaces;
using Service.Validation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Ui.Pages.Dialogs;
using Ui.Services;

namespace Ui.Pages;

/// <summary>
/// صفحة إدارة المنتجات — هذه الصفحة مسؤولة عن إدارة جميع المنتجات في النظام.
/// تعرض قائمة كاملة بالمنتجات المسجلة في جدول مع إمكانيات متقدمة:
/// - البحث السريع: يمكن البحث باسم المنتج أو الرمز الشريطي (باركود).
/// - الفلترة حسب التصنيف: يمكن تصفية المنتجات لعرض منتجات تصنيف معين فقط.
/// - إضافة منتج جديد: فتح نافذة لإدخال بيانات المنتج (الاسم، السعر، المخزون، التصنيف، إلخ).
/// - تعديل منتج موجود: تحديث بيانات أي منتج.
/// - حذف منتج: إزالة منتج من النظام بعد التأكيد.
/// تعتمد على IProductService لجميع عمليات CRUD الخاصة بالمنتجات،
/// و ICategoryService لجلب قائمة التصنيفات لاستخدامها في الفلتر ونافذة الإضافة/التعديل،
/// و IValidator<Product> للتحقق من صحة بيانات المنتج (مثل التأكد من إدخال اسم وسعر صحيحين)،
/// و IMessagingService لعرض رسائل النجاح أو الخطأ للمستخدم.
/// </summary>
public partial class ProductsPage : UserControl
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly IValidator<Product> _validator;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    /// <summary>
    /// المُنشئ (Constructor) - يتم استدعاؤه تلقائياً عند فتح صفحة المنتجات.
    /// يستقبل أربع خدمات: IProductService للتعامل مع المنتجات، ICategoryService لجلب التصنيفات،
    /// IValidator<Product> للتحقق من صحة بيانات المنتج، و IMessagingService لعرض الرسائل.
    /// يقوم بتسجيل معالج لحدث IsVisibleChanged بحيث يتم تحميل قائمة المنتجات المحدثة
    /// تلقائياً من قاعدة البيانات كلما أصبحت الصفحة مرئية للمستخدم.
    /// </summary>
    public ProductsPage(IProductService productService, ICategoryService categoryService, IValidator<Product> validator, IMessagingService messaging)
    {
        InitializeComponent();
        _productService = productService;
        _categoryService = categoryService;
        _validator = validator;
        _messaging = messaging;
        IsVisibleChanged += async (s, e) =>
        {
            if ((bool)e.NewValue)
            {
                await LoadDataAsync();
            }
        };
    }

    /// <summary>
    /// تحميل قائمة المنتجات من قاعدة البيانات بشكل غير متزامن.
    /// بعد نجاح التحميل تقوم بالآتي:
    /// 1. إنشاء ListCollectionView لإتاحة التصفية الديناميكية (بحث + تصنيف).
    /// 2. ربط مصدر البيانات بجدول العرض (MainGrid).
    /// 3. استخراج قائمة التصنيفات الفريدة (Distinct) من المنتجات لإعداد قائمة منسدلة (ComboBox)
    ///    للفلترة حسب التصنيف. تضاف قيمة "الكل" في بداية القائمة لتكون الخيار الافتراضي.
    /// آلية الفلتر: تستخدم دالة FilterProduct التي تفحص كلاً من نص البحث والتصنيف المحدد.
    /// التعامل مع الأخطاء: إذا فشلت عملية التحميل، يتم عرض رسالة الخطأ الحقيقية للمستخدم عبر IMessagingService.
    /// </summary>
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

    /// <summary>
    /// دالة الفلتر الخاصة بالمنتجات — تُستدعى تلقائياً لكل منتج في القائمة لتقرر إظهاره أو إخفاؤه.
    /// آلية الفلتر المزدوجة:
    /// 1. فلتر البحث (Search): يتحقق من أن اسم المنتج (Name) أو الرمز الشريطي (Barcode) يحتوي على نص البحث.
    ///    إذا كان البحث فارغاً، يتم تجاوز هذا الشرط (أي جميع المنتجات تطابقه).
    /// 2. فلتر التصنيف (Category): يتحقق من أن تصنيف المنتج يطابق التصنيف المحدد في القائمة المنسدلة.
    ///    إذا كان المحدد هو "الكل" أو لم يتم تحديد أي تصنيف، يتم تجاوز هذا الشرط.
    /// 3. النتيجة النهائية: يظهر المنتج فقط إذا تحقق كلا الشرطين معاً (و matchesSearch && matchesCategory).
    /// ملاحظة: المقارنة في البحث تتم مع تجاهل حالة الأحرف (حرف كبير/صغير) لإعطاء مرونة أكبر في البحث.
    /// </summary>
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

    /// <summary>
    /// معالج حدث تغيير النص في صندوق البحث — يستدعى في كل مرة يكتب فيها المستخدم في صندوق البحث.
    /// يقوم بتحديث متغير _searchTerm بقيمة النص الحالي ويعيد تطبيق الفلتر على القائمة عن طريق _view.Refresh().
    /// هذا يتيح البحث الفوري: تظهر النتائج محدثة مع كل حرف يكتبه المستخدم.
    /// </summary>
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>
    /// معالج حدث تغيير التصنيف المحدد في القائمة المنسدلة للفلترة.
    /// يستدعى عندما يختار المستخدم تصنيفاً معيناً من ComboBox.
    /// يقوم بإعادة تطبيق الفلتر على القائمة عن طريق _view.Refresh()،
    /// مما يخفي المنتجات التي لا تنتمي للتصنيف المحدد ويبقي فقط المنتجات التابعة له.
    /// إذا اختار المستخدم "الكل"، تظهر جميع المنتجات بدون استثناء.
    /// </summary>
    private void CategoryFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _view?.Refresh();
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة منتج جديد".
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الإضافة (+) في شريط الأدوات.
    /// ماذا يفعل بالتفصيل:
    /// 1. أولاً: يجلب قائمة التصنيفات من قاعدة البيانات عبر _categoryService.GetAllAsync().
    ///    - إذا فشل تحميل التصنيفات، يعرض رسالة خطأ ويتوقف — لا يمكن إضافة منتج بدون تصنيفات.
    /// 2. يحول التصنيفات إلى كائنات CategoryLookup (معرف + اسم) لاستخدامها في القائمة المنسدلة.
    /// 3. ينشئ نافذة حوار (ProductDialog) ويمرر لها:
    ///    - IValidator للتحقق من صحة البيانات (الاسم، السعر، المخزون، إلخ).
    ///    - IMessagingService لعرض رسائل الخطأ أثناء الإدخال.
    ///    - ICategoryService لإدارة التصنيفات (يمكن إضافة تصنيف جديد من داخل الديالوج).
    ///    - قائمة التصنيفات المتاحة.
    /// 4. يضع كائن Product جديد في DataContext ويفتح الديالوج كنافذة مشروطة.
    /// 5. إذا ضغط المستخدم "حفظ" ونجح التحقق من البيانات:
    ///    - يستدعي _productService.CreateAsync() لحفظ المنتج الجديد.
    ///    - في حالة النجاح: يعرض رسالة "تم إضافة المنتج بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ (مثل رمز باركود مكرر).
    /// ملاحظة: يتم تعيين تاريخ ووقت الحفظ تلقائياً من قبل الخدمة وليس من المستخدم.
    /// </summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var catResult = await _categoryService.GetAllAsync();
        if (!catResult.IsSuccess) { _messaging.ShowError(catResult.Error!); return; }

        var categories = catResult.Value!.Select(c => new CategoryLookup(c.Id, c.Name));
        var dialog = new ProductDialog(_validator, _messaging, _categoryService, categories);
        dialog.DataContext = new Product();
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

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

    /// <summary>
    /// معالج حدث الضغط على زر "تعديل" الخاص بأحد المنتجات.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر التعديل (قلم) في صف أي منتج.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف المنتج من خاصية Tag الخاصة بالزر.
    /// 2. يجلب بيانات المنتج الكاملة من قاعدة البيانات عبر _productService.GetEntityByIdAsync().
    ///    - إذا فشل الجلب أو كان المنتج غير موجود، يعرض رسالة خطأ ويتوقف.
    /// 3. يجلب قائمة التصنيفات المحدثة من _categoryService.GetAllAsync().
    ///    - إذا فشل تحميل التصنيفات، يعرض رسالة خطأ ويتوقف.
    /// 4. يحول التصنيفات إلى كائنات CategoryLookup وينشئ ProductDialog مع وضع بيانات المنتج الحالية في النموذج.
    /// 5. يفتح الديالوج كنافذة مشروطة — يمكن للمستخدم تعديل أي حقل من حقول المنتج.
    /// 6. إذا ضغط المستخدم "حفظ":
    ///    - يتم التحقق من صحة البيانات المعدلة عبر IValidator.
    ///    - إذا نجح التحقق، يستدعي _productService.UpdateAsync() لحفظ التعديلات.
    ///    - في حالة النجاح: يعرض رسالة "تم تحديث المنتج" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ.
    /// ملاحظة: الهوية (Id) والطوابع الزمنية تبقى كما هي ولا يمكن تغييرها.
    /// </summary>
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
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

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

    /// <summary>
    /// معالج حدث الضغط على زر "حذف" الخاص بأحد المنتجات.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الحذف (سلة المهملات) في صف أي منتج.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف المنتج من خاصية Tag الخاصة بالزر.
    /// 2. آلية التأكيد: يعرض نافذة تأكيد (ConfirmDialog) تسأل المستخدم "هل أنت متأكد من حذف هذا المنتج؟".
    ///    - هذا يمنع الحذف غير المقصود الذي قد يؤدي لفقدان بيانات مهمة.
    /// 3. إذا وافق المستخدم على التأكيد:
    ///    - يستدعي _productService.DeleteAsync() لحذف المنتج من قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم حذف المنتج" ويعيد تحميل قائمة المنتجات المحدثة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ (مثل عدم القدرة على حذف منتج مرتبط بفواتير بيع).
    /// 4. إذا رفض التأكيد، لا يحدث أي تغيير في البيانات.
    /// </summary>
    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف هذا المنتج؟");
        confirm.Owner = Window.GetWindow(this);
        var result = confirm.ShowDialog();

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
