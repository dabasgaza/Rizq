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
/// صفحة إدارة المصروفات — هذه الصفحة مسؤولة عن تسجيل وتتبع جميع المصروفات في النظام.
/// تعرض قائمة بجميع المصروفات المسجلة في جدول مع إمكانية البحث السريع في وصف المصروف أو التصنيف.
/// الميزات الرئيسية للصفحة:
/// - إضافة مصروف جديد: تسجيل أي دفعة نقدية خارجة (إيجار، فواتير، رواتب، مشتريات صغيرة، إلخ).
/// - تعديل مصروف موجود: تحديث وصف أو تصنيف أو قيمة أي مصروف.
/// - حذف مصروف: إزالة مصروف مسجل بعد التأكيد.
/// تعتمد على IExpenseService لجميع عمليات CRUD،
/// و IValidator<Expense> للتحقق من صحة البيانات المدخلة (مثل التأكد من إدخال المبلغ والوصف)،
/// و IMessagingService لعرض رسائل النجاح والخطأ للمستخدم.
/// </summary>
public partial class ExpensesPage : UserControl
{
    private readonly IExpenseService _expenseService;
    private readonly IValidator<Expense> _validator;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    /// <summary>
    /// المُنشئ (Constructor) - يتم استدعاؤه تلقائياً عند فتح صفحة المصروفات.
    /// يستقبل ثلاث خدمات: IExpenseService للتعامل مع بيانات المصروفات،
    /// IValidator<Expense> للتحقق من صحة بيانات المصروف، و IMessagingService لعرض الرسائل.
    /// يقوم بتسجيل معالج لحدث IsVisibleChanged بحيث يتم تحميل قائمة المصروفات المحدثة
    /// من قاعدة البيانات تلقائياً كلما أصبحت الصفحة مرئية للمستخدم.
    /// </summary>
    public ExpensesPage(IExpenseService expenseService, IValidator<Expense> validator, IMessagingService messaging)
    {
        InitializeComponent();
        _expenseService = expenseService;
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
    /// تحميل جميع المصروفات من قاعدة البيانات بشكل غير متزامن.
    /// بعد نجاح التحميل، تقوم بإنشاء ListCollectionView مع تعيين دالة FilterExpense كآلية فلتر،
    /// ثم ربط مصدر البيانات بجدول العرض (MainGrid).
    /// آلية الفلتر: تسمح بالبحث في حقل الوصف (Description) والتصنيف (Category) لكل مصروف.
    /// التعامل مع الأخطاء: إذا فشلت عملية التحميل من الخدمة، يتم عرض رسالة الخطأ للمستخدم عبر IMessagingService.
    /// </summary>
    private async Task LoadDataAsync()
    {
        var result = await _expenseService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterExpense;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    /// <summary>
    /// دالة فلتر المصروفات — تستدعى تلقائياً لكل مصروف في القائمة لتقرر إظهاره أو إخفاؤه.
    /// آلية الفلتر: تتحقق أولاً إذا كان نص البحث فارغاً — في هذه الحالة تظهر جميع المصروفات.
    /// إذا كان هناك نص بحث، تبحث عن تطابق مع تجاهل حالة الأحرف في:
    /// - حقل الوصف (Description): وصف المصروف (مثلاً "فاتورة كهرباء").
    /// - حقل التصنيف (Category): تصنيف المصروف (مثلاً "فواتير" أو "إيجار").
    /// إذا تطابق أي من الحقلين مع نص البحث، يظهر المصروف في القائمة.
    /// </summary>
    private bool FilterExpense(object item)
    {
        var dto = (ExpenseDto)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            dto.Description.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase) ||
            dto.Category.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// معالج حدث تغيير النص في صندوق البحث — يستدعى مع كل حرف يكتبه المستخدم.
    /// يقوم بتحديث متغير _searchTerm بقيمة النص الحالي وإعادة تطبيق دالة الفلتر
    /// على جميع المصروفات عن طريق _view.Refresh().
    /// النتيجة: تظهر المصروفات المطابقة فوراً بدون تأخير أو الحاجة للضغط على زر.
    /// </summary>
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة مصروف جديد".
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الإضافة (+) في شريط الأدوات.
    /// ماذا يفعل بالتفصيل:
    /// 1. ينشئ نافذة حوار (ExpenseDialog) ويمرر لها IValidator للتحقق من صحة البيانات
    ///    و IMessagingService لعرض رسائل التنبيه.
    /// 2. يضع كائن Expense جديد مع تاريخ اليوم (DateTime.Now) في DataContext.
    ///    تعيين التاريخ تلقائياً يوفر على المستخدم عناء إدخال التاريخ يدوياً.
    /// 3. يفتح الديالوج كنافذة مشروطة — يمكن للمستخدم إدخال:
    ///    - المبلغ (رقم إجباري)
    ///    - الوصف (نص إجباري)
    ///    - التصنيف (اختياري — يمكن اختياره من قائمة أو كتابته يدوياً)
    ///    - التاريخ (يمكن تغييره إذا لزم الأمر)
    ///    - ملاحظات إضافية (اختياري)
    /// 4. إذا ضغط المستخدم "حفظ":
    ///    - يتم التحقق من أن المبلغ أكبر من صفر والوصف غير فارغ.
    ///    - إذا نجح التحقق، يستدعي _expenseService.CreateAsync() لحفظ المصروف.
    ///    - في حالة النجاح: يعرض رسالة "تم إضافة المصروف بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ المحددة من الخدمة.
    /// </summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ExpenseDialog(_validator, _messaging);
        dialog.DataContext = new Expense { Date = DateTime.Now };
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _expenseService.CreateAsync((Expense)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم إضافة المصروف بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تعديل" الخاص بأحد المصروفات.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر التعديل (قلم) في صف أي مصروف.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف المصروف من Tag الزر ويجلب بيانات المصروف الكاملة من قاعدة البيانات.
    /// 2. التحقق من صحة البيانات — إذا فشل الجلب أو كان المصروف غير موجود، يعرض رسالة خطأ ويتوقف.
    /// 3. ينشئ نافذة حوار (ExpenseDialog) ويعرض بيانات المصروف الحالية في النموذج للتعديل.
    /// 4. يفتح الديالوج كنافذة مشروطة — المستخدم حر في تعديل أي حقل.
    /// 5. إذا ضغط المستخدم "حفظ" ونجح التحقق من البيانات:
    ///    - يستدعي _expenseService.UpdateAsync() لحفظ التعديلات في قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم تحديث المصروف" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ.
    /// </summary>
    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var entityResult = await _expenseService.GetEntityByIdAsync(id);
        if (!entityResult.IsSuccess) { _messaging.ShowError(entityResult.Error!); return; }
        if (entityResult.Value is null) { _messaging.ShowError("المصروف غير موجود"); return; }

        var dialog = new ExpenseDialog(_validator, _messaging);
        dialog.DataContext = entityResult.Value;
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _expenseService.UpdateAsync(entityResult.Value);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تحديث المصروف");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حذف" الخاص بأحد المصروفات.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الحذف (سلة المهملات) في صف أي مصروف.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف المصروف من Tag الزر.
    /// 2. آلية التأكيد: يعرض نافذة تأكيد (ConfirmDialog) تسأل المستخدم "هل أنت متأكد من حذف هذا المصروف؟"
    ///    لمنع الحذف غير المقصود.
    /// 3. إذا وافق المستخدم:
    ///    - يستدعي _expenseService.DeleteAsync() لحذف المصروف من قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم حذف المصروف" ويعيد تحميل القائمة المحدثة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ (مثلاً إذا كان المصروف مرتبطاً بتقارير مالية لا تسمح بالحذف).
    /// 4. إذا رفض التأكيد، لا يحدث أي تغيير في البيانات.
    /// </summary>
    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف هذا المصروف؟");
        confirm.Owner = Window.GetWindow(this);
        var result = confirm.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _expenseService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف المصروف");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }
}
