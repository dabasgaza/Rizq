using System.Windows;
using Ui.Services;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نموذج (Model) يحمل بيانات دفع مستحقات المورد ويُستخدم كـ DataContext لنافذة SupplierPaymentDialog.
/// يحتوي على اسم المورد والرصيد الحالي المستحق له والمبلغ الذي يريد المستخدم دفعه.
/// يتم ربط خصائص هذا النموذج مع عناصر واجهة المستخدم في XAML عبر Binding ثنائي الاتجاه.
/// بعد موافقة المستخدم على الدفع، تقرأ الصفحة الأم قيم Amount و Notes لتنفيذ عملية الدفع.
/// </summary>
public class SupplierPaymentModel
{
    /// <summary>
    /// اسم المورد الذي سيتم دفع مستحقاته. يُعرض في واجهة النافذة لتأكيد هوية المورد.
    /// يتم تعبئته تلقائياً من الصفحة الأم قبل فتح النافذة ولا يمكن تعديله من المستخدم.
    /// </summary>
    public string SupplierName { get; set; } = "";

    /// <summary>
    /// قيمة الرصيد الحالي المستحق للمورد والذي يمثل إجمالي المبالغ غير المسددة له.
    /// يتم تعبئته تلقائياً من الصفحة الأم. يُستخدم للتحقق من أن مبلغ الدفع لا يتجاوز الرصيد الحالي.
    /// </summary>
    public decimal CurrentBalance { get; set; }

    /// <summary>
    /// المبلغ الذي يدخله المستخدم لدفعه للمورد. يجب أن يكون أكبر من صفر.
    /// يتم التحقق من صحته في SupplierPaymentDialog.SaveBtn_Click قبل إغلاق النافذة.
    /// يرتبط مع حقل إدخال رقمي في واجهة المستخدم عبر Binding ثنائي الاتجاه.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// ملاحظات إضافية يكتبها المستخدم عن عملية الدفع (مثل رقم الشيك، تاريخ التحويل، ملاحظة خاصة).
    /// حقل اختياري يمكن تركه فارغاً إذا لم تكن هناك ملاحظات.
    /// يتم ربطه مع TextBox في واجهة المستخدم عبر Binding ثنائي الاتجاه.
    /// تخزن الملاحظات مع عملية الدفع في قاعدة البيانات للرجوع إليها مستقبلاً.
    /// </summary>
    public string Notes { get; set; } = "";
}

/// <summary>
/// نافذة دفع مستحقات المورد. تفتح من صفحة الموردين عند النقر على زر "دفع مستحقات" بجانب مورد له رصيد مستحق.
/// تحتوي على حقل إدخال لمبلغ الدفع وحقل اختياري للملاحظات.
/// تقوم بالتحقق من أن المبلغ المدخل أكبر من صفر ولا يتجاوز الرصيد الحالي المستحق للمورد.
/// تتواصل مع الصفحة الأم عبر DialogResult: true = تم تأكيد الدفع، false = إلغاء.
/// بعد التأكيد تقوم الصفحة الأم بتسجيل عملية الدفع وتحديث رصيد المورد في النظام.
/// </summary>
public partial class SupplierPaymentDialog : Window
{
    private readonly IMessagingService _messaging;

    /// <summary>
    /// تهيئة نافذة دفع مستحقات المورد. تتلقى خدمة الرسائل لعرض أخطاء التحقق من صحة المبلغ.
    /// يتم تعيين SupplierPaymentModel كـ DataContext ويتم ربط خصائصه مع عناصر واجهة المستخدم.
    /// يتم عرض الـ Overlay عند الفتح لإخفائه عند الإغلاق لمنع التفاعل مع النافذة الأم.
    /// </summary>
    /// <param name="messaging">خدمة عرض رسائل الخطأ — تُستخدم لعرض رسائل التحقق مثل "مبلغ السداد يجب أن يكون أكبر من صفر"</param>
    public SupplierPaymentDialog(IMessagingService messaging)
    {
        InitializeComponent();
        Loaded += (s, e) => { if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay(); };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
        _messaging = messaging;
    }

    /// <summary>
    /// يسمح بسحب النافذة وتحريكها عند الضغط بالزر الأيسر للفأرة على شريط العنوان العلوي.
    /// النافذة بدون شريط عنوان Windows تقليدي، لذا يتم استخدام DragMove() يدوياً.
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
    /// معالج حدث الضغط على زر "حفظ". يقوم بالتحقق من صحة مبلغ الدفع قبل إغلاق النافذة.
    /// يتحقق من أن المبلغ أكبر من صفر — إذا كان أقل أو يساوي صفر يعرض رسالة خطأ ولا يغلق.
    /// يتحقق من أن المبلغ لا يتجاوز قيمة الرصيد الحالي للمورد — إذا كان أكبر يعرض رسالة خطأ.
    /// عند نجاح التحقق يعيّن DialogResult = true ليخبر الصفحة الأم بأن الدفع مقبول ويجب تنفيذه.
    /// </summary>
    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var model = (SupplierPaymentModel)DataContext;

        if (model.Amount <= 0)
        {
            _messaging.ShowError("مبلغ السداد يجب أن يكون أكبر من صفر");
            return;
        }

        if (model.Amount > model.CurrentBalance)
        {
            _messaging.ShowError("مبلغ السداد لا يمكن أن يتجاوز قيمة رصيد المورد الحالي");
            return;
        }

        DialogResult = true;
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء". يقوم بإرجاع DialogResult = false وإغلاق النافذة.
    /// بهذا تخبر الصفحة الأم بأن المستخدم ألغى عملية الدفع ولا يجب إجراء أي تغيير على رصيد المورد.
    /// يتم إخفاء الـ Overlay تلقائياً عبر حدث Closed المربوط في المُنشئ.
    /// </summary>
    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
