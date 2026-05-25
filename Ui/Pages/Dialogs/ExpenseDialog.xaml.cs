using System.Windows;
using Domain.Models;
using Service.Validation;
using Ui.Services;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نافذة إضافة مصروف جديد أو تعديل مصروف حالي في نظام إدارة المصروفات.
/// تُستخدم في صفحة المصروفات عند النقر على زر "إضافة مصروف" أو زر "تعديل" بجانب مصروف موجود.
/// الـ DataContext هو كائن من نوع Expense ويتم ربط حقوله مع واجهة المستخدم تلقائياً عبر Fody PropertyChanged.
/// تتلقى خدمة التحقق من صحة البيانات للتحقق من الحقول المطلوبة (الاسم، المبلغ، التاريخ، إلخ).
/// تتواصل مع الصفحة الأم عبر DialogResult: true = حفظ، false = إلغاء.
/// </summary>
public partial class ExpenseDialog : Window
{
    private readonly IValidator<Expense> _validator;
    private readonly IMessagingService _messaging;

    /// <summary>
    /// تهيئة النافذة وإعدادها لإضافة أو تعديل مصروف. تستقبل خدمة التحقق من الصحة وخدمة الرسائل.
    /// خدمة IValidator تتحقق من صحة الحقول مثل اسم المصروف والمبلغ قبل السماح بالحفظ.
    /// خدمة IMessagingService تعرض رسائل الخطأ في حال فشل التحقق من صحة البيانات.
    /// يتم عرض الـ Overlay عند الفتح لمنع التفاعل مع النافذة الأم أثناء تحرير المصروف.
    /// </summary>
    /// <param name="validator">خدمة التحقق من صحة بيانات كيان المصروف — تتحقق من الحقول الإلزامية</param>
    /// <param name="messaging">خدمة عرض رسائل الخطأ — تُستخدم عند فشل التحقق لإعلام المستخدم بالحقول الخاطئة</param>
    public ExpenseDialog(IValidator<Expense> validator, IMessagingService messaging)
    {
        InitializeComponent();
        Loaded += (s, e) => { if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay(); };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
        _validator = validator;
        _messaging = messaging;
    }

    /// <summary>
    /// يسمح بسحب النافذة عبر الشاشة عند الضغط بالزر الأيسر للفأرة على منطقة الرأس العلوية.
    /// النافذة بدون شريط عنوان Windows، لذلك يتم تفعيل السحب يدوياً عبر DragMove().
    /// يتم ربط هذا الحدث من XAML عبر MouseDown على Border رأس النافذة.
    /// </summary>
    private void Header_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            this.DragMove();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حفظ". يستخرج كيان المصروف من DataContext ويرسله للتحقق.
    /// يستخدم خدمة IValidator للتحقق من صحة البيانات مثل المبلغ والتاريخ واسم المصروف.
    /// إذا فشل التحقق يعرض رسالة الخطأ عبر IMessagingService ويبقي النافذة مفتوحة للتصحيح.
    /// إذا نجح التحقق يعيّن DialogResult = true ليخبر الصفحة الأم بأن البيانات صالحة ويجب حفظها.
    /// </summary>
    private void SaveBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var entity = (Expense)DataContext;

        var validation = _validator.Validate(entity);
        if (!validation.IsSuccess)
        {
            _messaging.ShowError(validation.Error!);
            return;
        }

        DialogResult = true;
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء". يقوم بإرجاع DialogResult = false وإغلاق النافذة.
    /// تخبر هذه القيمة الصفحة الأم بأن المستخدم ألغى العملية ولا يجب حفظ بيانات المصروف.
    /// يتم إخفاء الـ Overlay تلقائياً عبر حدث Closed المربوط في المُنشئ.
    /// </summary>
    private void CancelBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
