using Domain.Dtos;
using Domain.Models;
using Service.Interfaces;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Ui.Pages.Dialogs;
using Ui.Services;

namespace Ui.Pages;

/// <summary>
/// صفحة إدارة فواتير المبيعات — هذه هي الصفحة المسؤولة عن تسجيل ومتابعة جميع عمليات البيع في النظام.
/// تعرض قائمة بجميع فواتير البيع المسجلة في جدول مرتب مع إمكانية البحث برقم الفاتورة أو اسم العميل.
/// الميزات الرئيسية للصفحة:
/// - إضافة فاتورة بيع جديدة: فتح نافذة لاختيار العميل والمنتجات وطريقة الدفع وحساب الإجمالي تلقائياً.
/// - تعديل فاتورة موجودة: تحديث بيانات أي فاتورة (إضافة/إزالة منتجات، تغيير العميل، إلخ).
/// - حذف فاتورة: إلغاء فاتورة بالكامل مع التراجع التلقائي عن حركات المخزون والديون المرتبطة بها.
/// أهم ما يميز هذه الصفحة: عند إضافة فاتورة أو تعديلها أو حذفها، يتم تحديث المخزون (زيادة/نقصان)
/// ورصيد ديون العميل تلقائياً — بدون أي تدخل يدوي من المستخدم.
/// تعتمد على ISaleService لعمليات الفواتير، IProductService لتحديث المخزون،
/// ICustomerService لتحديث ديون العملاء، IPaymentMethodService لاختيار طريقة الدفع،
/// و IMessagingService لعرض الرسائل.
/// </summary>
public partial class SalesPage : UserControl
{
    private readonly ISaleService _saleService;
    private readonly IProductService _productService;
    private readonly ICustomerService _customerService;
    private readonly IPaymentMethodService _paymentMethodService;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    /// <summary>
    /// المُنشئ (Constructor) - يتم استدعاؤه تلقائياً عند فتح صفحة المبيعات.
    /// يستقبل خمس خدمات أساسية: ISaleService للمبيعات، IProductService للمنتجات (للمخزون)،
    /// ICustomerService للعملاء (للديون)، IPaymentMethodService لطرق الدفع،
    /// و IMessagingService لعرض الرسائل.
    /// يقوم بتسجيل معالج لحدث IsVisibleChanged لتحديث قائمة الفواتير تلقائياً
    /// كلما أصبحت الصفحة مرئية للمستخدم، مما يضمن أن البيانات المعروضة حديثة دائماً.
    /// </summary>
    public SalesPage(ISaleService saleService, IProductService productService, ICustomerService customerService, IPaymentMethodService paymentMethodService, IMessagingService messaging)
    {
        InitializeComponent();
        _saleService = saleService;
        _productService = productService;
        _customerService = customerService;
        _paymentMethodService = paymentMethodService;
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
    /// تحميل جميع فواتير البيع من قاعدة البيانات بشكل غير متزامن.
    /// بعد نجاح التحميل، تقوم بإنشاء ListCollectionView لإتاحة التصفية الديناميكية،
    /// وتربط مصدر البيانات بجدول العرض (MainGrid).
    /// آلية فلتر البحث: يتم تعيين دالة FilterSale التي تبحث في رقم الفاتورة (Id) أو اسم العميل (CustomerName)
    /// عن النص الذي أدخله المستخدم. إذا كان البحث فارغاً، تظهر جميع الفواتير.
    /// التعامل مع الأخطاء: إذا فشلت عملية التحميل من الخدمة، يتم عرض رسالة الخطأ للمستخدم.
    /// </summary>
    private async Task LoadDataAsync()
    {
        var result = await _saleService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterSale;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    /// <summary>
    /// دالة فلتر فواتير البيع — تستدعى تلقائياً لكل فاتورة في القائمة لتقرر إظهارها أو إخفاؤها.
    /// آلية الفلتر: تتحقق مما إذا كان نص البحث فارغاً — في هذه الحالة تعرض جميع الفواتير.
    /// إذا كان هناك نص بحث، تبحث عن تطابق في:
    /// - رقم الفاتورة (Id): تحويل الرقم إلى نص والبحث فيه.
    /// - اسم العميل (CustomerName): بحث مع تجاهل حالة الأحرف.
    /// إذا تطابق أي من الحقلين مع نص البحث، تظهر الفاتورة.
    /// </summary>
    private bool FilterSale(object item)
    {
        var dto = (SaleDto)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            dto.Id.ToString().Contains(_searchTerm) ||
            dto.CustomerName.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// معالج حدث تغيير النص في صندوق البحث — يستدعى مع كل حرف يكتبه أو يمسحه المستخدم.
    /// يقوم بتحديث متغير _searchTerm بقيمة النص الحالي وإعادة تطبيق الفلتر على القائمة
    /// عن طريق _view.Refresh(). هذا يتيح البحث الفوري: تظهر الفواتير المطابقة فوراً
    /// مع كل حرف يكتبه المستخدم دون الحاجة للضغط على أي زر بحث.
    /// </summary>
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة فاتورة بيع جديدة".
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الإضافة (+) في شريط الأدوات.
    /// ماذا يفعل بالتفصيل:
    /// 1. يقوم بتحميل ثلاث قوائم أساسية من قاعدة البيانات بشكل متوازي:
    ///    - قائمة المنتجات (لاختيار المنتجات المراد بيعها).
    ///    - قائمة العملاء (لاختيار العميل المشتري).
    ///    - قائمة طرق الدفع (لاختيار طريقة الدفع: نقدي، بطاقة، تحويل، إلخ).
    /// 2. التحقق من نجاح كل عملية تحميل — إذا فشل أي منها، يعرض رسالة خطأ ويتوقف فوراً.
    /// 3. يبحث عن طريقة الدفع الافتراضية "نقدي" لتعيينها كخيار مبدئي في الفاتورة.
    /// 4. ينشئ نافذة حوار (SaleDialog) ويمرر لها المنتجات والعملاء وطرق الدفع.
    /// 5. يضع كائن Sale جديد مع تاريخ اليوم (SaleDate = DateTime.Now) وطريقة الدفع الافتراضية في DataContext.
    /// 6. يفتح الديالوج — يمكن للمستخدم اختيار العميل، إضافة منتجات، تحديد الكميات والأسعار، واختيار طريقة الدفع.
    /// 7. إذا ضغط المستخدم "حفظ":
    ///    - يستدعي _saleService.CreateAsync() لحفظ الفاتورة في قاعدة البيانات.
    ///    - الخدمة تقوم تلقائياً بخصم المنتجات من المخزون وإضافة المبلغ إلى ديون العميل (إذا لم تكن مدفوعة بالكامل).
    ///    - في حالة النجاح: يعرض رسالة "تم حفظ الفاتورة بنجاح" ويعيد تحميل قائمة الفواتير.
    ///    - في حالة الفشل: يعرض رسالة الخطأ التي أعادتها الخدمة.
    /// </summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var productsResult = await _productService.GetAllAsync();
        if (!productsResult.IsSuccess) { _messaging.ShowError(productsResult.Error!); return; }

        var customersResult = await _customerService.GetAllAsync();
        if (!customersResult.IsSuccess) { _messaging.ShowError(customersResult.Error!); return; }

        var pmResult = await _paymentMethodService.GetAllAsync();
        if (!pmResult.IsSuccess) { _messaging.ShowError(pmResult.Error!); return; }

        var defaultPm = pmResult.Value!.FirstOrDefault(pm => pm.Name == "نقدي");
        var defaultPmId = defaultPm?.Id ?? 0;

        var dialog = new SaleDialog(productsResult.Value!, customersResult.Value!, pmResult.Value!);
        dialog.DataContext = new Sale { SaleDate = DateTime.Now, PaymentMethodId = defaultPmId };
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _saleService.CreateAsync((Sale)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حفظ الفاتورة بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تعديل" الخاص بفاتورة بيع.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر التعديل (قلم) في صف أي فاتورة.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف الفاتورة من Tag الزر ويجلب بيانات الفاتورة الكاملة من قاعدة البيانات.
    /// 2. التحقق من وجود الفاتورة — إذا فشل الجلب أو كانت الفاتورة غير موجودة، يعرض رسالة خطأ ويتوقف.
    /// 3. يجلب ثلاث قوائم محدثة: المنتجات، العملاء، وطرق الدفع.
    ///    - إذا فشل أي تحميل، يعرض رسالة خطأ ويتوقف — لا يمكن تعديل الفاتورة بدون هذه البيانات.
    /// 4. ينشئ نافذة حوار (SaleDialog) ويعرض بيانات الفاتورة الحالية للتعديل.
    /// 5. يفتح الديالوج كنافذة مشروطة — يمكن للمستخدم تغيير المنتجات، الكميات، الأسعار، العميل، طريقة الدفع، إلخ.
    /// 6. إذا ضغط المستخدم "حفظ":
    ///    - يستدعي _saleService.UpdateAsync() لتحديث الفاتورة في قاعدة البيانات.
    ///    - الخدمة تقوم تلقائياً بالتراجع عن حركات المخزون والديون القديمة، ثم إعادة تطبيق الحركات الجديدة.
    ///    - في حالة النجاح: يعرض رسالة "تم تحديث الفاتورة بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ.
    /// ملاحظة: تعديل الفاتورة يؤثر على المخزون وديون العميل — لذا يجب استخدام هذه الميزة بحذر.
    /// </summary>
    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _saleService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        if (entityResult.Value is null) { _messaging.ShowError("الفاتورة غير موجودة"); return; }

        var productsResult = await _productService.GetAllAsync();
        if (!productsResult.IsSuccess) { _messaging.ShowError(productsResult.Error!); return; }

        var customersResult = await _customerService.GetAllAsync();
        if (!customersResult.IsSuccess) { _messaging.ShowError(customersResult.Error!); return; }

        var pmResult = await _paymentMethodService.GetAllAsync();
        if (!pmResult.IsSuccess) { _messaging.ShowError(pmResult.Error!); return; }

        var dialog = new SaleDialog(productsResult.Value!, customersResult.Value!, pmResult.Value!);
        dialog.DataContext = entityResult.Value;
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _saleService.UpdateAsync(entityResult.Value);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تحديث الفاتورة بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حذف" الخاص بفاتورة بيع.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الحذف (سلة المهملات) في صف أي فاتورة.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف الفاتورة من Tag الزر.
    /// 2. آلية التأكيد: يعرض نافذة تأكيد مع تحذير واضح:
    ///    "هل أنت متأكد من حذف هذه الفاتورة؟ سيتم التراجع عن حركات المخزون والديون المرتبطة."
    ///    هذا التحذير مهم جداً لأن الحذف لا يمسح الفاتورة فقط، بل يعيد المخزون إلى حالته قبل البيع
    ///    ويلغي أي ديون تم تسجيلها على العميل بخصوص هذه الفاتورة.
    /// 3. إذا وافق المستخدم على التأكيد:
    ///    - يستدعي _saleService.DeleteAsync() لحذف الفاتورة.
    ///    - الخدمة تقوم تلقائياً بإعادة المخزون (زيادة الكميات المحجوزة) وإلغاء الديون المرتبطة.
    ///    - في حالة النجاح: يعرض رسالة "تم حذف الفاتورة وتحديث المخزون والديون" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ.
    /// 4. إذا رفض التأكيد، لا يحدث أي تغيير.
    /// ملاحظة: حذف فاتورة قديمة سيؤثر على تقارير المبيعات والمخزون — يُنصح بالحذر عند استخدام هذه الميزة.
    /// </summary>
    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف هذه الفاتورة؟ سيتم التراجع عن حركات المخزون والديون المرتبطة.");
        confirm.Owner = Window.GetWindow(this);
        var result = confirm.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _saleService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف الفاتورة وتحديث المخزون والديون");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }
}
