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
/// صفحة إدارة فواتير الشراء (أوامر الشراء) — هذه الصفحة مسؤولة عن تسجيل ومتابعة
/// فواتير الشراء التي نقوم بها من الموردين (عندما نشتري بضائع لتخزينها).
/// تعرض قائمة بجميع فواتير الشراء المسجلة مع إمكانية البحث برقم الفاتورة أو اسم المورد.
/// الميزات الرئيسية للصفحة:
/// - إضافة فاتورة شراء جديدة: تسجيل عملية شراء من مورد معين مع تحديد المنتجات والكميات والأسعار.
/// ملاحظة مهمة: هذه الصفحة تدعم إضافة فواتير شراء جديدة فقط. تعديل أو حذف فواتير الشراء
/// يتم حالياً عبر صفحة الموردين (كشف الحساب) أو مباشرة من قاعدة البيانات.
/// عند إضافة فاتورة شراء جديدة، يتم تحديث المخزون تلقائياً (زيادة الكميات المشتراة)
/// وتسجيل المبلغ المستحق في حساب المورد.
/// تعتمد على IPurchaseOrderService لإدارة فواتير الشراء،
/// IProductService لجلب قائمة المنتجات، ISupplierService لجلب قائمة الموردين،
/// و IMessagingService لعرض الرسائل.
/// </summary>
public partial class PurchaseOrdersPage : UserControl
{
    private readonly IPurchaseOrderService _purchaseOrderService;
    private readonly IProductService _productService;
    private readonly ISupplierService _supplierService;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    /// <summary>
    /// المُنشئ (Constructor) - يتم استدعاؤه تلقائياً عند فتح صفحة فواتير الشراء.
    /// يستقبل أربع خدمات: IPurchaseOrderService لإدارة فواتير الشراء،
    /// IProductService لجلب المنتجات، ISupplierService لجلب الموردين،
    /// و IMessagingService لعرض الرسائل.
    /// يقوم بتسجيل معالج لحدث IsVisibleChanged بحيث يتم تحميل قائمة فواتير الشراء
    /// المحدثة من قاعدة البيانات تلقائياً كلما أصبحت الصفحة مرئية للمستخدم.
    /// </summary>
    public PurchaseOrdersPage(
        IPurchaseOrderService purchaseOrderService,
        IProductService productService,
        ISupplierService supplierService,
        IMessagingService messaging)
    {
        InitializeComponent();
        _purchaseOrderService = purchaseOrderService;
        _productService = productService;
        _supplierService = supplierService;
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
    /// تحميل جميع فواتير الشراء من قاعدة البيانات بشكل غير متزامن.
    /// بعد نجاح التحميل، تقوم بإنشاء ListCollectionView لتفعيل التصفية الديناميكية،
    /// وتعيين دالة FilterPurchaseOrder كآلية فلتر، ثم ربط مصدر البيانات بجدول العرض (MainGrid).
    /// آلية الفلتر: تبحث في رقم الفاتورة أو اسم المورد عن النص الذي أدخله المستخدم.
    /// التعامل مع الأخطاء: إذا فشلت عملية التحميل، يتم عرض رسالة الخطأ مع رسالة افتراضية
    /// "خطأ في تحميل فواتير الشراء" إذا كان الخطأ فارغاً.
    /// </summary>
    private async Task LoadDataAsync()
    {
        var result = await _purchaseOrderService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterPurchaseOrder;
            MainGrid.ItemsSource = _view;
        }
        else
        {
            _messaging.ShowError(result.Error ?? "خطأ في تحميل فواتير الشراء");
        }
    }

    /// <summary>
    /// دالة فلتر فواتير الشراء — تستدعى تلقائياً لكل فاتورة شراء في القائمة لتقرر إظهارها أو إخفاؤها.
    /// آلية الفلتر: إذا كان نص البحث فارغاً، تظهر جميع الفواتير.
    /// إذا كان هناك نص بحث، تبحث عن تطابق في:
    /// - رقم الفاتورة (Id): تحويل الرقم إلى نص.
    /// - اسم المورد (SupplierName): بحث مع تجاهل حالة الأحرف.
    /// ملاحظة: تستخدم Contains للبحث الجزئي — يمكن البحث برقم جزئي أو جزء من اسم المورد.
    /// </summary>
    private bool FilterPurchaseOrder(object item)
    {
        var dto = (PurchaseOrderDto)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            dto.Id.ToString().Contains(_searchTerm) ||
            dto.SupplierName.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// معالج حدث تغيير النص في صندوق البحث — يستدعى مع كل حرف يكتبه المستخدم.
    /// يقوم بتحديث متغير _searchTerm بقيمة النص الحالي وإعادة تطبيق الفلتر
    /// على قائمة الفواتير عن طريق _view.Refresh(). يتيح البحث الفوري — تظهر
    /// الفواتير المطابقة فوراً مع كل حرف دون الحاجة للضغط على زر.
    /// </summary>
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة فاتورة شراء جديدة".
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الإضافة (+) في شريط الأدوات.
    /// ماذا يفعل بالتفصيل:
    /// 1. يقوم بتحميل قائمتين أساسيتين من قاعدة البيانات:
    ///    - قائمة المنتجات النشطة (لاختيار المنتجات المشتراة).
    ///    - قائمة الموردين (لاختيار المورد الذي تم الشراء منه).
    /// 2. التحقق من نجاح كل عملية تحميل — إذا فشل أي منها، يعرض رسالة خطأ بوضوح
    ///    (مثلاً "فشل تحميل المنتجات" أو "فشل تحميل الموردين") ويتوقف فوراً.
    /// 3. ينشئ نافذة حوار (PurchaseOrderDialog) ويمرر لها قوائم المنتجات والموردين.
    /// 4. يضع كائن PurchaseOrder جديد مع:
    ///    - تاريخ اليوم (OrderDate = DateTime.Now)
    ///    - حالة الدفع: مدفوعة مبدئياً (IsPaid = true)
    ///    في DataContext.
    /// 5. يفتح الديالوج كنافذة مشروطة — يمكن للمستخدم اختيار المورد، إضافة منتجات،
    ///    تحديد الكميات والأسعار، وإدخال أي ملاحظات.
    /// 6. إذا ضغط المستخدم "حفظ":
    ///    - يستدعي _purchaseOrderService.CreateAsync() لحفظ فاتورة الشراء في قاعدة البيانات.
    ///    - الخدمة تقوم تلقائياً بزيادة المخزون (الكميات المشتراة) وتسجيل المبلغ المستحق
    ///      في حساب المورد.
    ///    - في حالة النجاح: يعرض رسالة "تم تسجيل فاتورة الشراء بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ مع رسالة افتراضية "فشل حفظ فاتورة الشراء".
    /// </summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var productsResult = await _productService.GetAllAsync();
        if (!productsResult.IsSuccess)
        {
            _messaging.ShowError(productsResult.Error ?? "فشل تحميل المنتجات");
            return;
        }

        var suppliersResult = await _supplierService.GetAllAsync();
        if (!suppliersResult.IsSuccess)
        {
            _messaging.ShowError(suppliersResult.Error ?? "فشل تحميل الموردين");
            return;
        }

        var dialog = new PurchaseOrderDialog(productsResult.Value!, suppliersResult.Value!);
        dialog.DataContext = new PurchaseOrder 
        { 
            OrderDate = DateTime.Now, 
            PaymentStatus = "Paid" 
        };

        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();
        if (result is true)
        {
            var serviceResult = await _purchaseOrderService.CreateAsync((PurchaseOrder)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تسجيل فاتورة الشراء بنجاح");
                await LoadDataAsync();
            }
            else
            {
                _messaging.ShowError(serviceResult.Error ?? "فشل حفظ فاتورة الشراء");
            }
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تعديل" لفاتورة الشراء.
    /// يفتح نافذة الديالوج مع تحميل الأصناف والبيانات للتعديل.
    /// </summary>
    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _purchaseOrderService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        if (entityResult.Value is null) { _messaging.ShowError("فاتورة الشراء غير موجودة"); return; }

        var productsResult = await _productService.GetAllAsync();
        if (!productsResult.IsSuccess) { _messaging.ShowError(productsResult.Error!); return; }

        var suppliersResult = await _supplierService.GetAllAsync();
        if (!suppliersResult.IsSuccess) { _messaging.ShowError(suppliersResult.Error!); return; }

        var dialog = new PurchaseOrderDialog(productsResult.Value!, suppliersResult.Value!);
        dialog.DataContext = entityResult.Value;

        // نسخ الأصناف إلى مجموعة الديالوج مع تعبئة الخصائص غير المخططة (NotMapped) من التشغيلة
        dialog.Items.Clear();
        foreach (var item in entityResult.Value.Items)
        {
            if (item.ProductBatch != null)
            {
                item.BatchNo = item.ProductBatch.BatchNo;
                item.ProductionDate = item.ProductBatch.ProductionDate;
                item.ExpiryDate = item.ProductBatch.ExpiryDate;
            }
            dialog.Items.Add(item);
        }

        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _purchaseOrderService.UpdateAsync(entityResult.Value);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تعديل فاتورة الشراء بنجاح");
                await LoadDataAsync();
            }
            else
            {
                _messaging.ShowError(serviceResult.Error ?? "فشل تعديل فاتورة الشراء");
            }
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حذف" لفاتورة الشراء.
    /// يعرض ديالوج تأكيد، وإذا تم التأكيد يحذف الفاتورة ويلغي تأثيراتها على المخزون والمورد.
    /// </summary>
    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف فاتورة الشراء هذه؟ سيتم التراجع عن حركات المخزون ورصيد المورد المرتبط.");
        confirm.Owner = Window.GetWindow(this);
        var result = confirm.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _purchaseOrderService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف فاتورة الشراء بنجاح وتحديث المخزون ورصيد المورد");
                await LoadDataAsync();
            }
            else
            {
                _messaging.ShowError(serviceResult.Error ?? "فشل حذف فاتورة الشراء");
            }
        }
    }
}
