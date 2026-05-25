using System.Windows;
using Ui.Services;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نموذج (Model) يحمل بيانات سداد ديون العميل ويُستخدم كـ DataContext لنافذة DebtPaymentDialog.
/// يحتوي على اسم العميل وقيمة الدين الحالي المستحق عليه والمبلغ الذي يريد المستخدم سداده.
/// يتم ربط خصائص هذا النموذج مع عناصر واجهة المستخدم في XAML عبر Binding ثنائي الاتجاه.
/// بعد موافقة المستخدم على السداد، تقرأ الصفحة الأم قيم Amount و Notes لتنفيذ عملية السداد.
/// </summary>
public class DebtPaymentModel
{
    /// <summary>
    /// اسم العميل الذي سيتم سداد ديونه. يُعرض في واجهة النافذة لتأكيد هوية العميل.
    /// يتم تعبئته تلقائياً من الصفحة الأم قبل فتح النافذة ولا يمكن تعديله من المستخدم.
    /// </summary>
    public string CustomerName { get; set; } = "";

    /// <summary>
    /// قيمة إجمالي الدين الحالي المستحق على العميل والذي لم يتم سداده بعد.
    /// يتم تعبئته تلقائياً من الصفحة الأم. يُستخدم للتحقق من أن مبلغ السداد لا يتجاوز الدين الحالي.
    /// </summary>
    public decimal CurrentDebt { get; set; }

    /// <summary>
    /// المبلغ الذي يدخله المستخدم لسداده من دين العميل. يجب أن يكون أكبر من صفر.
    /// يتم التحقق من صحته في DebtPaymentDialog.SaveBtn_Click قبل إغلاق النافذة.
    /// يرتبط مع حقل إدخال رقمي في واجهة المستخدم عبر Binding ثنائي الاتجاه.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// ملاحظات إضافية يكتبها المستخدم عن عملية السداد (مثل رقم الإيصال، طريقة الدفع، ملاحظة خاصة).
    /// حقل اختياري يمكن تركه فارغاً. يتم ربطه مع TextBox في واجهة المستخدم.
    /// تخزن الملاحظات مع عملية السداد في قاعدة البيانات للرجوع إليها لاحقاً.
    /// </summary>
    public string Notes { get; set; } = "";
}

/// <summary>
/// نافذة سداد ديون العميل. تفتح من صفحة العملاء عند النقر على زر "سداد دين" بجانب عميل عليه دين.
/// تحتوي على حقل إدخال لمبلغ السداد وحقل اختياري للملاحظات.
/// تقوم بالتحقق من أن المبلغ المدخل أكبر من صفر ولا يتجاوز إجمالي الدين الحالي للعميل.
/// تتواصل مع الصفحة الأم عبر DialogResult: true = تم تأكيد السداد، false = إلغاء.
/// بعد التأكيد تقوم الصفحة الأم بتسجيل عملية السداد وتحديث رصيد العميل.
/// </summary>
public partial class DebtPaymentDialog : Window
{
    private readonly IMessagingService _messaging;

    /// <summary>
    /// تهيئة نافذة سداد الدين. تتلقى خدمة الرسائل لعرض أخطاء التحقق من صحة المبلغ.
    /// يتم تعيين DebtPaymentModel كـ DataContext ويتم ربط خصائصه مع واجهة المستخدم.
    /// يتم عرض الـ Overlay عند الفتح وإخفائه عند الإغلاق لمنع التفاعل مع الخلفية.
    /// </summary>
    /// <param name="messaging">خدمة عرض رسائل الخطأ — تُستخدم لعرض رسائل التحقق مثل "مبلغ السداد يجب أن يكون أكبر من صفر"</param>
    public DebtPaymentDialog(IMessagingService messaging)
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
    /// معالج حدث الضغط على زر "حفظ". يقوم بالتحقق من صحة مبلغ السداد قبل إغلاق النافذة.
    /// يتحقق من أن المبلغ أكبر من صفر — إذا كان أقل أو يساوي صفر يعرض رسالة خطأ.
    /// يتحقق من أن المبلغ لا يتجاوز قيمة الدين الحالي للعميل — إذا كان أكبر يعرض رسالة خطأ ويوقف الحفظ.
    /// عند نجاح التحقق يعيّن DialogResult = true لتخبر الصفحة الأم بأن السداد مقبول ويجب تنفيذه.
    /// </summary>
    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var model = (DebtPaymentModel)DataContext;

        if (model.Amount <= 0)
        {
            _messaging.ShowError("مبلغ السداد يجب أن يكون أكبر من صفر");
            return;
        }

        if (model.Amount > model.CurrentDebt)
        {
            _messaging.ShowError("مبلغ السداد لا يمكن أن يتجاوز قيمة الدين الحالي للعميل");
            return;
        }

        DialogResult = true;
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء". يقوم بإرجاع DialogResult = false وإغلاق النافذة.
    /// بهذا تخبر الصفحة الأم بأن المستخدم ألغى عملية السداد ولا يجب إجراء أي تغيير على رصيد العميل.
    /// يتم إخفاء الـ Overlay تلقائياً عبر حدث Closed المربوط في المُنشئ.
    /// </summary>
    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
