using System.Windows;
using Domain.Models;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نافذة إضافة طريقة دفع جديدة أو تعديل طريقة دفع موجودة في النظام.
/// تُستخدم في صفحة طرق الدفع (إعدادات النظام) عند النقر على زر "إضافة" أو "تعديل".
/// الـ DataContext هو كائن من نوع PaymentMethod يحتوي على اسم طريقة الدفع.
/// لا تحتاج لخدمة Validation خارجية — التحقق بسيط ويتأكد فقط من أن الاسم غير فارغ.
/// تتواصل مع الصفحة الأم عبر DialogResult: true = حفظ، false = إلغاء.
/// </summary>
public partial class PaymentMethodDialog : Window
{
    /// <summary>
    /// تهيئة نافذة إضافة/تعديل طريقة الدفع. لا تحتاج لمعاملات إضافية لأن التحقق بسيط.
    /// يتم عرض الـ Overlay عند فتح النافذة لمنع التفاعل مع الخلفية.
    /// يتم تعيين الـ DataContext من الصفحة الأم بحسب العملية: جديد أو موجود.
    /// </summary>
    public PaymentMethodDialog()
    {
        InitializeComponent();
        Loaded += (s, e) => { if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay(); };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
    }

    /// <summary>
    /// يسمح بسحب النافذة وتحريكها عند الضغط بالزر الأيسر على منطقة الرأس العلوية.
    /// النافذة لا تحتوي على شريط عنوان Windows، لذا يتم تفعيل السحب عبر DragMove().
    /// يتم ربط الحدث من XAML عبر MouseDown على Border رأس النافذة.
    /// </summary>
    private void Header_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            this.DragMove();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "حفظ". يقوم بالتحقق من أن اسم طريقة الدفع غير فارغ.
    /// يستخرج كيان PaymentMethod من DataContext ويتحقق من أن خاصية Name تحتوي على نص.
    /// إذا كان الاسم فارغاً يعرض رسالة تحذير عبر MessageBox ولا يغلق النافذة.
    /// إذا كان الاسم صحيحاً يعيّن DialogResult = true ليخبر الصفحة الأم بأن البيانات صالحة للحفظ.
    /// </summary>
    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var pm = (PaymentMethod)DataContext;
        if (string.IsNullOrWhiteSpace(pm.Name))
        {
            MessageBox.Show("اسم طريقة الدفع مطلوب", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء". يقوم بإرجاع DialogResult = false وإغلاق النافذة.
    /// تخبر الصفحة الأم بأن المستخدم ألغى العملية ولا يجب إضافة أو تعديل طريقة الدفع.
    /// يتم إخفاء الـ Overlay تلقائياً عبر حدث Closed المربوط في المُنشئ.
    /// </summary>
    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
