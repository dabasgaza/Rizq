using System.Windows;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نافذة تأكيد عامة تُستخدم في جميع أنحاء التطبيق لتأكيد العمليات الحساسة قبل تنفيذها.
/// تظهر عند محاولة حذف سجل (عميل، مورد، منتج، فاتورة، وغيرها) أو عند تنفيذ إجراء مهم.
/// تستقبل رسالة نصية مخصصة لكل حالة توضح العملية التي سيتم تأكيدها.
/// تحتوي على زرين: تأكيم (نعم) وإلغاء (لا). يعود DialogResult = true عند التأكيد أو false عند الإلغاء.
/// الصفحة الأم تفحص قيمة DialogResult لتقرر ما إذا كانت ستكمل العملية أم لا.
/// </summary>
public partial class ConfirmDialog : Window
{
    /// <summary>
    /// تهيئة نافذة التأكيد مع الرسالة المطلوب عرضها للمستخدم.
    /// تستقبل نص الرسالة الذي يصف العملية الحساسة التي سيتم تأكيدها (مثل: "هل أنت متأكد من حذف العميل؟").
    /// يتم تعيين النص في عنصر TextBlock المسمى MessageText لعرضه في واجهة النافذة.
    /// يتم عرض الـ Overlay لمنع التفاعل مع النافذة الأم أثناء ظهور نافذة التأكيد.
    /// </summary>
    /// <param name="message">نص رسالة التأكيد الذي يظهر للمستخدم ويشرح العملية المطلوب تأكيدها</param>
    public ConfirmDialog(string message)
    {
        InitializeComponent();
        Loaded += (s, e) => { if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay(); };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
        MessageText.Text = message;
    }

    /// <summary>
    /// يسمح بسحب النافذة وتحريكها عبر الشاشة عند الضغط بالزر الأيسر على منطقة الرأس العلوية.
    /// النافذة مبرمجة بدون شريط عنوان تقليدي (WindowStyle=None)، لذلك يتم تفعيل السحب يدوياً.
    /// يتم ربط هذا الحدث من XAML عبر MouseDown على الـ Border العلوي للنافذة.
    /// </summary>
    private void Header_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            this.DragMove();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تأكيد" أو "نعم". يقوم بإرجاع DialogResult = true.
    /// هذه القيمة تخبر الصفحة الأم بأن المستخدم وافق على العملية (حذف، تعطيل، إلخ).
    /// بعد تعيين DialogResult تغلق النافذة تلقائياً ويعود التحكم للصفحة الأم لتنفيذ العملية.
    /// </summary>
    private void ConfirmBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        DialogResult = true;
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء" أو "لا". يقوم بإرجاع DialogResult = false.
    /// تخبر هذه القيمة الصفحة الأم بأن المستخدم رفض العملية ولا يجب تنفيذها.
    /// تغلق النافذة مباشرة بعد تعيين القيمة ويعود التحكم إلى الصفحة الأم دون تنفيذ أي إجراء.
    /// </summary>
    private void CancelBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
