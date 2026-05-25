using System.Windows;
using Domain.Models;
using Service.Validation;
using Ui.Services;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نافذة إضافة مورد جديد أو تعديل مورد حالي في نظام إدارة الموردين.
/// تُستخدم في صفحة الموردين عند النقر على زر "إضافة مورد" أو زر "تعديل" بجانب مورد موجود.
/// الـ DataContext الخاص بالنافذة هو كائن من نوع Supplier يتم ربط حقوله تلقائياً مع واجهة المستخدم عبر Fody PropertyChanged.
/// تتلقى خدمة التحقق من صحة البيانات (IValidator) للتحقق من صحة إدخالات المستخدم قبل الحفظ.
/// تتواصل مع الصفحة الأم عبر DialogResult: true = حفظ، false = إلغاء.
/// </summary>
public partial class SupplierDialog : Window
{
    private readonly IValidator<Supplier> _validator;
    private readonly IMessagingService _messaging;

    /// <summary>
    /// تهيئة النافذة وإعدادها لاستقبال بيانات المورد الجديد أو تعديل بيانات مورد موجود.
    /// تستقبل خدمة التحقق من صحة البيانات (IValidator) للتحقق من الحقول مثل الاسم ورقم الهاتف والعنوان.
    /// تستقبل خدمة عرض الرسائل (IMessagingService) لعرض أخطاء التحقق في حال وجودها.
    /// يتم عرض الـ Overlay عند فتح النافذة وإخفائه عند الإغلاق لمنع التفاعل مع الخلفية.
    /// </summary>
    /// <param name="validator">خدمة التحقق من صحة بيانات كيان المورد — تتحقق من الحقول المطلوبة مثل الاسم ورقم الهاتف</param>
    /// <param name="messaging">خدمة عرض رسائل الخطأ — تُستخدم عند فشل التحقق من صحة البيانات</param>
    public SupplierDialog(IValidator<Supplier> validator, IMessagingService messaging)
    {
        InitializeComponent();
        Loaded += (s, e) => { if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay(); };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
        _validator = validator;
        _messaging = messaging;
    }

    /// <summary>
    /// يسمح بسحب النافذة عبر الشاشة عند الضغط بالزر الأيسر للفأرة على شريط العنوان العلوي.
    /// النافذة بدون شريط عنوان Windows تقليدي، لذلك يتم تفعيل السحب يدوياً عبر DragMove().
    /// يتم ربط الحدث من XAML عبر خاصية MouseDown على Border رأس النافذة.
    /// </summary>
    private void Header_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            this.DragMove();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حفظ". يقوم باستخراج كيان المورد من DataContext والتحقق من صحته.
    /// يستخدم خدمة IValidator للتحقق من أن جميع الحقول المطلوبة مدخلة وصحيحة (الاسم، الهاتف، العنوان، إلخ).
    /// إذا فشل التحقق يعرض رسالة الخطأ عبر IMessagingService ولا يغلق النافذة.
    /// إذا نجح التحقق يعيّن DialogResult = true مما يغلق النافذة ويخبر الصفحة الأم بأن البيانات صالحة للحفظ.
    /// </summary>
    private void SaveBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var entity = (Supplier)DataContext;

        // التحقق من صحة البيانات
        var validation = _validator.Validate(entity);
        if (!validation.IsSuccess)
        {
            _messaging.ShowError(validation.Error!);
            return;
        }

        DialogResult = true;
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء". يقوم بإغلاق النافذة وإرجاع DialogResult = false.
    /// بهذا تخبر الصفحة الأم بأن المستخدم ألغى العملية ولا يجب حفظ أي بيانات.
    /// يتم إخفاء الـ Overlay تلقائياً عبر حدث Closed المربوط في المُنشئ.
    /// </summary>
    private void CancelBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
