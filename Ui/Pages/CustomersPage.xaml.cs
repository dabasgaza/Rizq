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
/// صفحة إدارة العملاء — هذه هي الصفحة المسؤولة عن كل ما يتعلق بالعملاء في النظام.
/// تعرض قائمة بجميع العملاء المسجلين في جدول مع خيارات متعددة مثل:
/// - إضافة عميل جديد بالضغط على زر "إضافة"
/// - تعديل بيانات عميل موجود (الاسم، رقم الهاتف، العنوان، إلخ)
/// - حذف عميل بعد التأكيد
/// - تسديد دفعة من دين العميل (إذا كان عليه ديون مستحقة)
/// - عرض كشف حساب مفصل للعميل يوضح جميع الفواتير والمدفوعات
/// تتضمن الصفحة أيضاً صندوق بحث للتصفية السريعة بالاسم أو رقم الهاتف.
/// تستخدم ICustomerService لعمليات الإضافة والتعديل والحذف والاستعلام،
/// و IValidator للتحقق من صحة بيانات العميل قبل حفظها،
/// و IMessagingService لعرض رسائل النجاح أو الخطأ للمستخدم.
/// </summary>
public partial class CustomersPage : UserControl
{
    private readonly ICustomerService _customerService;
    private readonly IValidator<Customer> _validator;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    /// <summary>
    /// المُنشئ (Constructor) - يتم استدعاؤه تلقائياً عند فتح صفحة العملاء.
    /// يستقبل ثلاث خدمات رئيسية: ICustomerService للتعامل مع بيانات العملاء،
    /// IValidator للتحقق من صحة البيانات المدخلة، و IMessagingService لعرض الرسائل.
    /// يقوم بتسجيل معالج لحدث IsVisibleChanged بحيث كلما ظهرت الصفحة للمستخدم
    /// يتم تحميل قائمة العملاء المحدثة تلقائياً من قاعدة البيانات.
    /// </summary>
    public CustomersPage(ICustomerService customerService, IValidator<Customer> validator, IMessagingService messaging)
    {
        InitializeComponent();
        _customerService = customerService;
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
    /// تحميل قائمة العملاء من قاعدة البيانات عبر ICustomerService بشكل غير متزامن.
    /// بعد نجاح التحميل، تقوم بإنشاء ListCollectionView لإتاحة خاصية التصفية (Filter)
    /// الديناميكية على القائمة، وتربط مصدر البيانات بجدول العرض (MainGrid).
    /// آلية الفلتر: يتم تعيين دالة FilterCustomer التي تتحقق من تطابق اسم العميل أو رقم هاتفه
    /// مع النص الذي يكتبه المستخدم في صندوق البحث.
    /// التعامل مع الأخطاء: إذا فشلت عملية التحميل، يتم عرض رسالة الخطأ للمستخدم عبر IMessagingService.
    /// </summary>
    private async Task LoadDataAsync()
    {
        var result = await _customerService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterCustomer;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    /// <summary>
    /// دالة الفلتر الخاصة بالعملاء — تُستدعى تلقائياً بواسطة ListCollectionView لكل عميل في القائمة
    /// لتقرر ما إذا كان يجب إظهاره أو إخفاؤه بناءً على نص البحث الحالي.
    /// آلية الفلتر: تتحقق أولاً إذا كان نص البحث فارغاً — في هذه الحالة يتم عرض جميع العملاء.
    /// إذا كان هناك نص بحث، تبحث عن تطابق في حقل الاسم (Name) أو رقم الهاتف (Phone)
    /// مع تجاهل حالة الأحرف (حرف كبير/صغير).
    /// طبيعة المقارنة: تستخدم Contains وليس StartsWith، لذا يمكن البحث بأي جزء من الاسم أو الرقم.
    /// </summary>
    private bool FilterCustomer(object item)
    {
        var dto = (CustomerDto)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            dto.Name.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ||
            (dto.Phone?.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    /// <summary>
    /// معالج حدث تغيير النص في صندوق البحث — يتم استدعاؤه في كل مرة يكتب أو يمسح فيها المستخدم حرفاً في صندوق البحث.
    /// يقوم بتحديث المتغير _searchTerm بقيمة النص الحالي في الصندوق،
    /// ثم يستدعي _view.Refresh() لإعادة تطبيق دالة FilterCustomer على جميع عناصر القائمة.
    /// النتيجة: تظهر القائمة محدثة فوراً مع كل حرف يكتبه المستخدم، مما يعطي تجربة بحث سلسة وفورية.
    /// </summary>
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة عميل جديد".
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الإضافة (+) في شريط الأدوات.
    /// ماذا يفعل بالتفصيل:
    /// 1. يقوم بإنشاء نافذة حوار (CustomerDialog) لعرض نموذج إدخال بيانات العميل الجديد.
    /// 2. يمرر للديالوج خدمة IValidator للتحقق من صحة البيانات (مثل التأكد من عدم ترك الاسم فارغاً)
    ///    و IMessagingService لعرض أي رسائل خطأ أثناء الإدخال.
    /// 3. يضع كائن Customer جديد وفارغ في DataContext الخاص بالديالوج.
    /// 4. يفتح الديالوج كنافذة مشروطة (Modal) — أي يجب على المستخدم إما الحفظ أو الإلغاء قبل العودة.
    /// 5. إذا ضغط المستخدم "حفظ" وتم التحقق من صحة البيانات بنجاح:
    ///    - يستدعي _customerService.CreateAsync() لحفظ العميل الجديد في قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم إضافة العميل بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ التي أعادتها الخدمة (مثل رقم هاتف مكرر).
    /// 6. إذا ضغط المستخدم "إلغاء" أو أغلق النافذة، لا يحدث أي تغيير.
    /// </summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CustomerDialog(_validator, _messaging);
        dialog.DataContext = new Customer();
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _customerService.CreateAsync((Customer)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم إضافة العميل بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تعديل" الخاص بأحد العملاء في الجدول.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر التعديل (قلم) في صف أي عميل.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف العميل (Id) من خاصية Tag الخاصة بالزر الذي تم ضغطه.
    /// 2. يستدعي _customerService.GetEntityByIdAsync() لجلب كائن العميل الكامل من قاعدة البيانات.
    /// 3. التحقق من صحة النتيجة:
    ///    - إذا فشلت عملية الجلب: يعرض رسالة الخطأ ويتوقف.
    ///    - إذا كان العميل غير موجود (null): يعرض رسالة "العميل غير موجود" ويتوقف.
    /// 4. ينشئ نافذة حوار (CustomerDialog) ويعرض بيانات العميل الحالية في النموذج للتعديل.
    /// 5. يفتح الديالوج كنافذة مشروطة.
    /// 6. إذا ضغط المستخدم "حفظ":
    ///    - يستدعي _customerService.UpdateAsync() لحفظ التعديلات في قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم تحديث بيانات العميل" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ.
    /// ملاحظة: يتم استخدام نفس CustomerDialog المستخدم في الإضافة، لكنه يعرض البيانات الحالية للتعديل.
    /// </summary>
    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _customerService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        if (entityResult.Value is null) { _messaging.ShowError("العميل غير موجود"); return; }

        var dialog = new CustomerDialog(_validator, _messaging);
        dialog.DataContext = entityResult.Value;
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _customerService.UpdateAsync(entityResult.Value);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تحديث بيانات العميل");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حذف" الخاص بأحد العملاء.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الحذف (سلة المهملات) في صف أي عميل.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف العميل من خاصية Tag الخاصة بالزر.
    /// 2. آلية التأكيد: يعرض نافذة تأكيد (ConfirmDialog) تسأل المستخدم "هل أنت متأكد من حذف هذا العميل؟"
    ///    وذلك لتجنب الحذف غير المقصود. لا يتم الحذف إلا بعد موافقة المستخدم الصريحة.
    /// 3. إذا وافق المستخدم:
    ///    - يستدعي _customerService.DeleteAsync() لحذف العميل من قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم حذف العميل" ويعيد تحميل القائمة المحدثة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ (مثل عدم القدرة على حذف عميل له فواتير مرتبطة به).
    /// 4. إذا رفض المستخدم التأكيد، لا يحدث أي شيء.
    /// </summary>
    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف هذا العميل؟");
        confirm.Owner = Window.GetWindow(this);
        var result = confirm.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _customerService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف العميل");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تسديد دفعة" الخاص بأحد العملاء.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الدفع (عملة نقدية) في صف عميل لديه ديون.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف العميل من Tag الزر ويجلب بيانات العميل الكاملة من قاعدة البيانات.
    /// 2. التحقق من وجود العميل: إذا فشل الجلب أو كان العميل غير موجود، يعرض رسالة خطأ ويتوقف.
    /// 3. التحقق من وجود ديون مستحقة: إذا كان رصيد الديون (TotalDebt) صفراً أو أقل،
    ///    يعرض رسالة "هذا العميل ليس لديه أي ديون مسجلة لسدادها" ويتوقف — لا يمكن تسديد دفعة بدون دين.
    /// 4. ينشئ نافذة حوار (DebtPaymentDialog) تعرض:
    ///    - اسم العميل
    ///    - قيمة الدين الحالي
    ///    - حقل لإدخال المبلغ المدفوع
    ///    - حقل اختياري للملاحظات
    /// 5. يفتح الديالوج كنافذة مشروطة.
    /// 6. إذا ضغط المستخدم "حفظ":
    ///    - يتحقق الديالوج من أن المبلغ المدخل أكبر من صفر وأقل من أو يساوي الدين المتبقي.
    ///    - إذا نجح التحقق، يستدعي _customerService.RecordDebtPaymentAsync() لتسجيل الدفعة.
    ///    - في حالة النجاح: يعرض رسالة "تم تسجيل دفعة السداد بنجاح وتحديث حساب العميل" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ.
    /// ملاحظة: تسجيل الدفعة يقلل من رصيد دين العميل تلقائياً في قاعدة البيانات.
    /// </summary>
    private async void PayDebtBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _customerService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        var customer = entityResult.Value;
        if (customer is null) { _messaging.ShowError("العميل غير موجود"); return; }

        if (customer.TotalDebt <= 0)
        {
            _messaging.ShowError("هذا العميل ليس لديه أي ديون مسجلة لسدادها");
            return;
        }

        var dialog = new DebtPaymentDialog(_messaging);
        var model = new DebtPaymentModel
        {
            CustomerName = customer.Name,
            CurrentDebt = customer.TotalDebt,
            Amount = 0,
            Notes = ""
        };
        dialog.DataContext = model;
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _customerService.RecordDebtPaymentAsync(id, model.Amount, model.Notes);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تسجيل دفعة السداد بنجاح وتحديث حساب العميل");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "كشف حساب" الخاص بأحد العملاء.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر كشف الحساب (بيان) في صف أي عميل.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف العميل من Tag الزر ويجلب بيانات العميل من قاعدة البيانات.
    /// 2. التحقق من صحة البيانات قبل فتح كشف الحساب.
    /// 3. ينشئ نافذة حوار (AccountStatementDialog) ويمرر لها:
    ///    - معرف العميل (id)
    ///    - نوع الحساب: "Customer" (عميل)
    ///    - اسم العميل لعرضه في عنوان النافذة
    ///    - خدمة العملاء (ICustomerService) لجلب حركات العميل
    ///    - خدمة الموردين (null لأن هذا كشف حساب عميل وليس مورد)
    ///    - خدمة الرسائل
    /// 4. يفتح الديالوج كنافذة مشروطة تعرض جميع فواتير البيع والمدفوعات الخاصة بهذا العميل
    ///    في تقرير مفصل مع الأرصدة والتواريخ.
    /// ملاحظة: هذه نافذة عرض فقط — لا يمكن تعديل أي شيء من خلالها.
    /// </summary>
    private async void StatementBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _customerService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        var customer = entityResult.Value;
        if (customer is null) { _messaging.ShowError("العميل غير موجود"); return; }

        var dialog = new AccountStatementDialog(id, "Customer", customer.Name, _customerService, null, _messaging);
        dialog.Owner = Window.GetWindow(this);
        dialog.ShowDialog();
    }
}
