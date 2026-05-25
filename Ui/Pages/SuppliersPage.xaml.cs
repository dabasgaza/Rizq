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
/// صفحة إدارة الموردين — هذه الصفحة مسؤولة عن إدارة جميع الموردين (الجهات التي نشتري منها البضائع).
/// تعرض قائمة بجميع الموردين المسجلين مع إمكانية البحث بالاسم أو رقم الهاتف.
/// الميزات الرئيسية للصفحة:
/// - إضافة مورد جديد: تسجيل مورد جديد (الاسم، رقم الهاتف، العنوان، إلخ).
/// - تعديل بيانات مورد: تحديث معلومات أي مورد موجود.
/// - حذف مورد: إزالة مورد من النظام بعد التأكيد.
/// - تسديد دفعة مستحقة: دفع جزء من المبلغ المستحق لمورد معين وتحديث حسابه تلقائياً.
/// - عرض كشف حساب: تقرير مفصل يظهر جميع فواتير الشراء والمدفوعات الخاصة بمورد معين.
/// تعتمد على ISupplierService لعمليات CRUD وإدارة المستحقات،
/// و IValidator<Supplier> للتحقق من صحة البيانات المدخلة عند الإضافة أو التعديل،
/// و IMessagingService لعرض رسائل النجاح والخطأ للمستخدم.
/// </summary>
public partial class SuppliersPage : UserControl
{
    private readonly ISupplierService _supplierService;
    private readonly IValidator<Supplier> _validator;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    /// <summary>
    /// المُنشئ (Constructor) - يتم استدعاؤه تلقائياً عند فتح صفحة الموردين.
    /// يستقبل ثلاث خدمات: ISupplierService للتعامل مع بيانات الموردين،
    /// IValidator<Supplier> للتحقق من صحة البيانات، و IMessagingService لعرض الرسائل.
    /// يقوم بتسجيل معالج لحدث IsVisibleChanged بحيث يتم تحميل قائمة الموردين المحدثة
    /// من قاعدة البيانات تلقائياً كلما أصبحت الصفحة مرئية للمستخدم.
    /// </summary>
    public SuppliersPage(ISupplierService supplierService, IValidator<Supplier> validator, IMessagingService messaging)
    {
        InitializeComponent();
        _supplierService = supplierService;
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
    /// تحميل جميع الموردين من قاعدة البيانات بشكل غير متزامن.
    /// بعد نجاح التحميل، تقوم بإنشاء ListCollectionView لتفعيل التصفية الديناميكية،
    /// وتعيين دالة FilterSupplier كآلية فلتر، ثم ربط مصدر البيانات بجدول العرض (MainGrid).
    /// آلية الفلتر: تبحث في اسم المورد أو رقم هاتفه عن النص الذي أدخله المستخدم.
    /// التعامل مع الأخطاء: إذا فشل التحميل، يتم عرض رسالة الخطأ للمستخدم عبر IMessagingService.
    /// </summary>
    private async Task LoadDataAsync()
    {
        var result = await _supplierService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterSupplier;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    /// <summary>
    /// دالة فلتر الموردين — تستدعى تلقائياً لكل مورد في القائمة لتقرر إظهاره أو إخفاؤه.
    /// إذا كان نص البحث فارغاً، تظهر جميع الموردين.
    /// إذا كان هناك نص بحث، تبحث عن تطابق مع تجاهل حالة الأحرف في:
    /// - اسم المورد (Name)
    /// - رقم الهاتف (Phone) — مع التعامل مع الحالة التي يكون فيها الهاتف فارغاً (null).
    /// ملاحظة: تستخدم Contains للبحث الجزئي — يمكن البحث بأي جزء من الاسم أو الرقم.
    /// </summary>
    private bool FilterSupplier(object item)
    {
        var dto = (SupplierDto)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            dto.Name.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ||
            (dto.Phone?.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    /// <summary>
    /// معالج حدث تغيير النص في صندوق البحث — يستدعى مع كل حرف يكتبه المستخدم في صندوق البحث.
    /// يقوم بتحديث متغير _searchTerm بقيمة النص الحالي وإعادة تطبيق الفلتر
    /// على قائمة الموردين عن طريق _view.Refresh(). يتيح البحث الفوري — تظهر النتائج
    /// محدثة فوراً مع كل حرف يكتبه المستخدم.
    /// </summary>
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة مورد جديد".
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الإضافة (+) في شريط الأدوات.
    /// ماذا يفعل بالتفصيل:
    /// 1. ينشئ نافذة حوار (SupplierDialog) ويمرر لها IValidator للتحقق من صحة البيانات
    ///    (مثل التأكد من إدخال الاسم ورقم الهاتف) و IMessagingService لعرض الرسائل.
    /// 2. يضع كائن Supplier جديد وفارغ في DataContext الخاص بالديالوج.
    /// 3. يفتح الديالوج كنافذة مشروطة — يمكن للمستخدم إدخال بيانات المورد الجديد.
    /// 4. إذا ضغط المستخدم "حفظ" ونجح التحقق من البيانات:
    ///    - يستدعي _supplierService.CreateAsync() لحفظ المورد الجديد في قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم إضافة المورد بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ (مثل رقم هاتف مكرر).
    /// </summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SupplierDialog(_validator, _messaging);
        dialog.DataContext = new Supplier();
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _supplierService.CreateAsync((Supplier)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم إضافة المورد بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تعديل" الخاص بأحد الموردين.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر التعديل (قلم) في صف أي مورد.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف المورد من Tag الزر ويجلب بيانات المورد الكاملة من قاعدة البيانات.
    /// 2. التحقق من صحة البيانات — إذا فشل الجلب أو كان المورد غير موجود، يعرض رسالة خطأ ويتوقف.
    /// 3. ينشئ نافذة حوار (SupplierDialog) ويعرض بيانات المورد الحالية في النموذج للتعديل.
    /// 4. يفتح الديالوج كنافذة مشروطة — يمكن تعديل الاسم، رقم الهاتف، العنوان، إلخ.
    /// 5. إذا ضغط المستخدم "حفظ" ونجح التحقق من البيانات المعدلة:
    ///    - يستدعي _supplierService.UpdateAsync() لحفظ التعديلات في قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم تحديث بيانات المورد" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ.
    /// </summary>
    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _supplierService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        if (entityResult.Value is null) { _messaging.ShowError("المورد غير موجود"); return; }

        var dialog = new SupplierDialog(_validator, _messaging);
        dialog.DataContext = entityResult.Value;
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _supplierService.UpdateAsync(entityResult.Value);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تحديث بيانات المورد");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حذف" الخاص بأحد الموردين.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الحذف (سلة المهملات) في صف أي مورد.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف المورد من Tag الزر.
    /// 2. آلية التأكيد: يعرض نافذة تأكيد (ConfirmDialog) "هل أنت متأكد من حذف هذا المورد؟"
    ///    لمنع الحذف غير المقصود.
    /// 3. إذا وافق المستخدم:
    ///    - يستدعي _supplierService.DeleteAsync() لحذف المورد من قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم حذف المورد" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ (مثلاً إذا كان المورد مرتبطاً بفواتير شراء).
    /// 4. إذا رفض التأكيد، لا يحدث أي تغيير.
    /// </summary>
    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف هذا المورد؟");
        confirm.Owner = Window.GetWindow(this);
        var result = confirm.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _supplierService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف المورد");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تسديد دفعة" الخاص بأحد الموردين.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الدفع (عملة نقدية) في صف مورد لديه مستحقات مالية.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف المورد من Tag الزر ويجلب بيانات المورد الكاملة من قاعدة البيانات.
    /// 2. التحقق من صحة البيانات وتحقق من وجود المستحقات (Balance > 0):
    ///    - إذا فشل الجلب: يعرض رسالة خطأ ويتوقف.
    ///    - إذا كان المورد غير موجود: يعرض رسالة "المورد غير موجود" ويتوقف.
    ///    - إذا كان الرصيد (Balance) صفراً أو أقل: يعرض رسالة
    ///      "هذا المورد ليس لديه مستحقات (رصيد) مسجلة لسدادها" ويتوقف.
    /// 3. ينشئ نافذة حوار (SupplierPaymentDialog) تعرض:
    ///    - اسم المورد
    ///    - الرصيد الحالي المستحق
    ///    - حقل لإدخال مبلغ الدفع
    ///    - حقل اختياري للملاحظات
    /// 4. يفتح الديالوج كنافذة مشروطة.
    /// 5. إذا ضغط المستخدم "حفظ":
    ///    - يتم التحقق من أن المبلغ > 0 وأنه <= الرصيد المتبقي.
    ///    - إذا نجح التحقق، يستدعي _supplierService.RecordSupplierPaymentAsync() لتسجيل الدفعة.
    ///    - في حالة النجاح: يعرض رسالة "تم تسجيل دفعة السداد للمورد بنجاح وتحديث حسابه"
    ///      ويعيد تحميل القائمة لتعكس الرصيد المحدث.
    ///    - في حالة الفشل: يعرض رسالة الخطأ.
    /// </summary>
    private async void PayBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _supplierService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        var supplier = entityResult.Value;
        if (supplier is null) { _messaging.ShowError("المورد غير موجود"); return; }

        if (supplier.Balance <= 0)
        {
            _messaging.ShowError("هذا المورد ليس لديه مستحقات (رصيد) مسجلة لسدادها");
            return;
        }

        var dialog = new SupplierPaymentDialog(_messaging);
        var model = new SupplierPaymentModel
        {
            SupplierName = supplier.Name,
            CurrentBalance = supplier.Balance,
            Amount = 0,
            Notes = ""
        };
        dialog.DataContext = model;
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _supplierService.RecordSupplierPaymentAsync(id, model.Amount, model.Notes);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تسجيل دفعة السداد للمورد بنجاح وتحديث حسابه");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "كشف حساب" الخاص بأحد الموردين.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر كشف الحساب (بيان) في صف أي مورد.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف المورد من Tag الزر ويجلب بيانات المورد من قاعدة البيانات.
    /// 2. التحقق من صحة البيانات — إذا فشل الجلب أو كان المورد غير موجود، يعرض رسالة خطأ ويتوقف.
    /// 3. ينشئ نافذة حوار (AccountStatementDialog) ويمرر لها:
    ///    - معرف المورد
    ///    - نوع الحساب: "Supplier" (مورد)
    ///    - اسم المورد لعرضه في عنوان النافذة
    ///    - خدمة العملاء (null لأن هذا كشف حساب مورد وليس عميل)
    ///    - خدمة الموردين (ISupplierService) لجلب حركات المورد
    ///    - خدمة الرسائل
    /// 4. يفتح الديالوج كنافذة مشروطة تعرض جميع فواتير الشراء والمدفوعات
    ///    الخاصة بهذا المورد في تقرير مفصل مع الأرصدة والتواريخ.
    /// ملاحظة: هذه نافذة عرض فقط — لا يمكن تعديل أي شيء من خلالها.
    /// </summary>
    private async void StatementBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _supplierService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        var supplier = entityResult.Value;
        if (supplier is null) { _messaging.ShowError("المورد غير موجود"); return; }

        var dialog = new AccountStatementDialog(id, "Supplier", supplier.Name, null, _supplierService, _messaging);
        dialog.Owner = Window.GetWindow(this);
        dialog.ShowDialog();
    }
}
