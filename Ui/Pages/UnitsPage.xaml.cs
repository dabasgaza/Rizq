using Domain.Models;
using Service.Interfaces;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Ui.Pages.Dialogs;
using Ui.Services;

namespace Ui.Pages;

/// <summary>
/// صفحة إدارة وحدات القياس — هذه الصفحة مسؤولة عن إدارة وحدات القياس المستخدمة
/// عند تعريف المنتجات في النظام. على سبيل المثال: قطعة، كيلو، علبة، صندوق، لتر، إلخ.
/// كل منتج في النظام يستخدم وحدة قياس واحدة لتعريف كيفية بيعه أو شراؤه.
/// الميزات الرئيسية للصفحة:
/// - إضافة وحدة قياس جديدة: تسجيل وحدة جديدة (مثلاً "كرتون" إذا احتجناها).
/// - تعديل اسم وحدة قياس موجودة: تغيير تسمية الوحدة.
/// - حذف وحدة قياس: إزالة وحدة من النظام بعد التأكيد.
/// تعتمد على IUnitOfMeasureService لجميع عمليات CRUD
/// و IMessagingService لعرض رسائل النجاح والخطأ.
/// ملاحظة: لا يمكن حذف وحدة قياس إذا كانت مستخدمة في أي منتج — قاعدة البيانات تمنع ذلك.
/// </summary>
public partial class UnitsPage : UserControl
{
    private readonly IUnitOfMeasureService _uomService;
    private readonly IMessagingService _messaging;
    private ListCollectionView? _view;
    private string _searchTerm = "";

    /// <summary>
    /// المُنشئ (Constructor) - يتم استدعاؤه تلقائياً عند فتح صفحة وحدات القياس.
    /// يستقبل خدمتين: IUnitOfMeasureService للتعامل مع وحدات القياس،
    /// و IMessagingService لعرض الرسائل.
    /// يقوم بتسجيل معالج لحدث IsVisibleChanged بحيث يتم تحميل قائمة وحدات القياس
    /// المحدثة من قاعدة البيانات تلقائياً كلما أصبحت الصفحة مرئية للمستخدم.
    /// </summary>
    public UnitsPage(IUnitOfMeasureService uomService, IMessagingService messaging)
    {
        InitializeComponent();
        _uomService = uomService;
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
    /// تحميل جميع وحدات القياس من قاعدة البيانات بشكل غير متزامن.
    /// بعد نجاح التحميل، تقوم بإنشاء ListCollectionView مع تعيين دالة FilterUom كآلية فلتر،
    /// ثم ربط مصدر البيانات بجدول العرض (MainGrid).
    /// آلية الفلتر: تبحث في اسم وحدة القياس عن النص الذي أدخله المستخدم.
    /// التعامل مع الأخطاء: إذا فشلت عملية التحميل، يتم عرض رسالة الخطأ للمستخدم عبر IMessagingService.
    /// </summary>
    private async Task LoadDataAsync()
    {
        var result = await _uomService.GetAllAsync();
        if (result.IsSuccess)
        {
            _view = new ListCollectionView(result.Value);
            _view.Filter = FilterUom;
            MainGrid.ItemsSource = _view;
        }
        else
            _messaging.ShowError(result.Error!);
    }

    /// <summary>
    /// دالة فلتر وحدات القياس — تستدعى تلقائياً لكل وحدة قياس في القائمة.
    /// إذا كان نص البحث فارغاً، تظهر جميع الوحدات.
    /// إذا كان هناك نص بحث، تبحث عن تطابق في اسم وحدة القياس (Name) مع تجاهل حالة الأحرف.
    /// تستخدم Contains للبحث الجزئي — مثلاً كتابة "كل" تجد "كيلو" و "كيلوغرام".
    /// </summary>
    private bool FilterUom(object item)
    {
        var uom = (UnitOfMeasure)item;
        return string.IsNullOrEmpty(_searchTerm) ||
            uom.Name.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// معالج حدث تغيير النص في صندوق البحث — يستدعى مع كل حرف يكتبه المستخدم.
    /// يقوم بتحديث متغير _searchTerm بقيمة النص الحالي وإعادة تطبيق الفلتر
    /// على قائمة وحدات القياس عن طريق _view.Refresh().
    /// يتيح البحث الفوري — تظهر الوحدات المطابقة فوراً مع كل حرف.
    /// </summary>
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTerm = SearchBox.Text;
        _view?.Refresh();
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إضافة وحدة قياس جديدة".
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الإضافة (+) في شريط الأدوات.
    /// ماذا يفعل بالتفصيل:
    /// 1. ينشئ نافذة حوار (UnitOfMeasureDialog) لإدخال اسم وحدة القياس الجديدة.
    /// 2. يضع كائن UnitOfMeasure جديد وفارغ في DataContext.
    /// 3. يفتح الديالوج كنافذة مشروطة — يمكن للمستخدم إدخال الاسم فقط (مثلاً "كرتونة").
    /// 4. إذا ضغط المستخدم "حفظ":
    ///    - يستدعي _uomService.CreateAsync() لحفظ وحدة القياس في قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم إضافة وحدة القياس بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ (مثل اسم مكرر).
    /// </summary>
    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new UnitOfMeasureDialog();
        dialog.DataContext = new UnitOfMeasure();
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _uomService.CreateAsync((UnitOfMeasure)dialog.DataContext);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم إضافة وحدة القياس بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تعديل" الخاص بوحدة قياس معينة.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر التعديل (قلم) في صف أي وحدة قياس.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف وحدة القياس من Tag الزر.
    /// 2. يجلب جميع وحدات القياس من قاعدة البيانات ثم يبحث في القائمة عن العنصر المطلوب
    ///    باستخدام FirstOrDefault.
    ///    - إذا فشل التحميل: يعرض رسالة خطأ ويتوقف.
    ///    - إذا لم يتم العثور على الوحدة: يعرض رسالة "وحدة القياس غير موجودة" ويتوقف.
    /// 3. ينشئ نافذة حوار (UnitOfMeasureDialog) مع تعبئة بيانات الوحدة الحالية
    ///    (يتم إنشاء كائن جديد بنفس المعرف والاسم لتجنب مشاكل تتبع الكائنات).
    /// 4. يفتح الديالوج كنافذة مشروطة — يمكن تعديل الاسم فقط.
    /// 5. إذا ضغط المستخدم "حفظ":
    ///    - يستدعي _uomService.UpdateAsync() لحفظ التعديلات.
    ///    - في حالة النجاح: يعرض رسالة "تم تعديل وحدة القياس بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ.
    /// </summary>
    private async void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var listResult = await _uomService.GetAllAsync();
        if (!listResult.IsSuccess) { _messaging.ShowError(listResult.Error!); return; }

        var entity = listResult.Value!.FirstOrDefault(u => u.Id == id);
        if (entity is null) { _messaging.ShowError("وحدة القياس غير موجودة"); return; }

        var dialog = new UnitOfMeasureDialog();
        dialog.DataContext = new UnitOfMeasure { Id = entity.Id, Name = entity.Name };
        dialog.Owner = Window.GetWindow(this);
        var result = dialog.ShowDialog();

        if (result is true)
        {
            var updatedUom = (UnitOfMeasure)dialog.DataContext;
            var serviceResult = await _uomService.UpdateAsync(updatedUom);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم تعديل وحدة القياس بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حذف" الخاص بوحدة قياس معينة.
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر الحذف (سلة المهملات) في صف أي وحدة قياس.
    /// ماذا يفعل بالتفصيل:
    /// 1. يستخرج معرف وحدة القياس من Tag الزر.
    /// 2. آلية التأكيد: يعرض نافذة تأكيد (ConfirmDialog) "هل أنت متأكد من حذف وحدة القياس هذه؟".
    /// 3. إذا وافق المستخدم:
    ///    - يستدعي _uomService.DeleteAsync() لحذف وحدة القياس من قاعدة البيانات.
    ///    - في حالة النجاح: يعرض رسالة "تم حذف وحدة القياس بنجاح" ويعيد تحميل القائمة.
    ///    - في حالة الفشل: يعرض رسالة الخطأ (مثلاً إذا كانت وحدة القياس مستخدمة في أي منتج
    ///      ولا يمكن حذفها — قاعدة البيانات تمنع ذلك تلقائياً لحماية سلامة البيانات).
    /// </summary>
    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var id = (int)((Button)sender).Tag;
        var confirm = new ConfirmDialog("هل أنت متأكد من حذف وحدة القياس هذه؟");
        confirm.Owner = Window.GetWindow(this);
        var result = confirm.ShowDialog();

        if (result is true)
        {
            var serviceResult = await _uomService.DeleteAsync(id);
            if (serviceResult.IsSuccess)
            {
                _messaging.ShowSuccess("تم حذف وحدة القياس بنجاح");
                await LoadDataAsync();
            }
            else
                _messaging.ShowError(serviceResult.Error!);
        }
    }
}
