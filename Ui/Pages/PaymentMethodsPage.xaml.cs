using Domain.Models;
using Service.Interfaces;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Ui.Pages.Dialogs;
using Ui.Services;

namespace Ui.Pages;

/// <summary>
/// صفحة إدارة طرق الدفع — هذه الصفحة مسؤولة عن إدارة طرق الدفع المتاحة في النظام
/// والتي يتم استخدامها عند تسجيل فواتير البيع وفواتير الشراء.
/// أمثلة على طرق الدفع: نقدي، بطاقة ائتمان، تحويل بنكي، شبكة، شيك، إلخ.
/// الميزات الرئيسية للصفحة:
/// - إضافة طريقة دفع جديدة: تسجيل طريقة دفع جديدة (مثلاً عند إضافة محفظة إلكترونية جديدة).
/// - تعديل اسم طريقة دفع موجودة: تحديث تسمية طريقة الدفع.
/// - حذف طريقة دفع: إزالة طريقة دفع من النظام (مع التأكيد).
/// تعتمد على IPaymentMethodService لجميع عمليات CRUD
/// و IMessagingService لعرض رسائل النجاح والخطأ.
/// ملاحظة: لا يمكن حذف طريقة الدفع إذا كانت مستخدمة في فواتير سابقة (قاعدة البيانات تمنع ذلك).
/// </summary>
public partial class PaymentMethodsPage : UserControl
{
    private readonly IPaymentMethodService _pmService;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    /// <summary>
    /// المُنشئ (Constructor) - يتم استدعاؤه تلقائياً عند فتح صفحة طرق الدفع.
    /// يستقبل خدمتين: IPaymentMethodService للتعامل مع طرق الدفع،
    /// و IMessagingService لعرض الرسائل.
    /// يقوم بتسجيل معالج لحدث IsVisibleChanged بحيث يتم تحميل قائمة طرق الدفع
    /// المحدثة من قاعدة البيانات تلقائياً كلما أصبحت الصفحة مرئية للمستخدم.
    /// </summary>
    public PaymentMethodsPage(IPaymentMethodService pmService, IMessagingService messaging)
    {
        InitializeComponent();
        _pmService = pmService;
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
    /// تحميل جميع طرق الدفع من قاعدة البيانات بشكل غير متزامن.
    /// بعد نجاح التحميل، تقوم بإنشاء ListCollectionView مع تعيين دالة FilterPm كآلية فلتر،
    /// ثم ربط مصدر البيانات بجدول العرض (MainGrid).
    /// آلية الفلتر: تبحث في اسم طريقة الدفع عن النص الذي أدخله المستخدم.
    /// التعامل مع الأخطاء: إذا فشلت عملية التحميل، يتم عرض رسالة الخطأ للمستخدم.
    /// </summary>
    private async Task LoadDataAsync()
    {
        var result = await _pmService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterPm;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    /// <summary>
    /// دالة فلتر طرق الدفع — تستدعى تلقائياً لكل طريقة دفع في القائمة.
    /// إذا كان نص البحث فارغاً، تظهر جميع طرق الدفع.
    /// إذا كان هناك نص بحث، تبحث عن تطابق في اسم طريقة الدفع (Name) مع تجاهل حالة الأحرف.
    /// تستخدم Contains للبحث الجزئي — يمكن البحث بأي جزء من الاسم (مثلاً كتابة "نقد" تجد "نقدي").
    /// </summary>
    private bool FilterPm(object item)
    {
        var pm = (PaymentMethod)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            pm.Name.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// معالج حدث تغيير النص في صندوق البحث — يستدعى مع كل حرف يكتبه المستخدم.
    /// يقوم بتحديث متغير _searchTerm بقيمة النص الحالي وإعادة تطبيق الفلتر
    /// على قائمة طرق الدفع عن طريق _view.Refresh().
    /// يتيح البحث الفوري — تظهر طرق الدفع المطابقة فوراً مع كل حرف.
    /// </summary>
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة طريقة دفع جديدة".
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الإضافة (+) في شريط الأدوات.
    /// ماذا يفعل بالتفصيل:
    /// 1. ينشئ نافذة حوار (PaymentMethodDialog) لإدخال اسم طريقة الدفع الجديدة.
    /// 2. يضع كائن PaymentMethod جديد وفارغ في DataContext.
    /// 3. يفتح الديالوج كنافذة مشروطة — يمكن للمستخدم إدخال الاسم فقط (مثلاً "محفظة إلكترونية").
    /// 4. إذا ضغط المستخدم "حفظ":
    ///    - يستدعي _pmService.CreateAsync() لحفظ طريقة الدفع الجديدة في قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم إضافة طريقة الدفع بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ (مثل اسم مكرر).
    /// </summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new PaymentMethodDialog();
        dialog.DataContext = new PaymentMethod();
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _pmService.CreateAsync((PaymentMethod)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم إضافة طريقة الدفع بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تعديل" الخاص بطريقة دفع معينة.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر التعديل (قلم) في صف أي طريقة دفع.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف طريقة الدفع من Tag الزر.
    /// 2. يجلب جميع طرق الدفع من قاعدة البيانات (بدلاً من جلب كائن واحد) ثم يبحث
    ///    في القائمة عن العنصر المطلوب باستخدام FirstOrDefault.
    ///    - إذا فشل التحميل: يعرض رسالة خطأ ويتوقف.
    ///    - إذا لم يتم العثور على طريقة الدفع: يعرض رسالة "طريقة الدفع غير موجودة" ويتوقف.
    /// 3. ينشئ نافذة حوار (PaymentMethodDialog) مع تعبئة بيانات طريقة الدفع الحالية.
    ///    ملاحظة: يتم إنشاء كائن جديد مع نفس Id واسم لتجنب مشاكل تتبع الكائنات.
    /// 4. يفتح الديالوج كنافذة مشروطة — يمكن تعديل الاسم فقط.
    /// 5. إذا ضغط المستخدم "حفظ":
    ///    - يستدعي _pmService.UpdateAsync() لحفظ التعديلات.
    ///    - في حالة النجاح: يعرض رسالة "تم تعديل طريقة الدفع بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ.
    /// </summary>
    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var listResult = await _pmService.GetAllAsync();
        if (!listResult.IsSuccess) { _messaging.ShowError(listResult.Error!); return; }

        var entity = listResult.Value!.FirstOrDefault(p => p.Id == id);
        if (entity is null) { _messaging.ShowError("طريقة الدفع غير موجودة"); return; }

        var dialog = new PaymentMethodDialog();
        dialog.DataContext = new PaymentMethod { Id = entity.Id, Name = entity.Name };
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var updatedPm = (PaymentMethod)dialog.DataContext;
            var serviceResult = await _pmService.UpdateAsync(updatedPm);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تعديل طريقة الدفع بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حذف" الخاص بطريقة دفع معينة.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الحذف (سلة المهملات) في صف أي طريقة دفع.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف طريقة الدفع من Tag الزر.
    /// 2. آلية التأكيد: يعرض نافذة تأكيد (ConfirmDialog) "هل أنت متأكد من حذف طريقة الدفع هذه؟".
    /// 3. إذا وافق المستخدم:
    ///    - يستدعي _pmService.DeleteAsync() لحذف طريقة الدفع من قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم حذف طريقة الدفع بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ (مثلاً إذا كانت طريقة الدفع مستخدمة في فواتير
    ///      ولا يمكن حذفها — قاعدة البيانات تمنع ذلك تلقائياً).
    /// </summary>
    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف طريقة الدفع هذه؟");
        confirm.Owner = Window.GetWindow(this);
        var result = confirm.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _pmService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف طريقة الدفع بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }
}
