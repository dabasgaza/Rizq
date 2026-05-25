using System.Windows;
using Domain.Models;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نافذة إضافة وحدة قياس جديدة أو تعديل وحدة قياس موجودة في النظام.
/// تُستخدم في صفحة إعدادات النظام (الوحدات) عند النقر على زر "إضافة" أو "تعديل" بجانب وحدة قياس.
/// الـ DataContext هو كائن من نوع UnitOfMeasure يحتوي على اسم وحدة القياس (مثل: كجم، لتر، حبة، قطعة).
/// لا تحتاج لخدمة Validation خارجية — التحقق بسيط ويتأكد فقط من أن الاسم غير فارغ.
/// تتواصل مع الصفحة الأم عبر DialogResult: true = حفظ، false = إلغاء.
/// </summary>
public partial class UnitOfMeasureDialog : Window
{
    /// <summary>
    /// تهيئة نافذة إضافة/تعديل وحدة القياس. لا تحتاج لمعاملات إضافية لأن التحقق بسيط.
    /// يتم عرض الـ Overlay عند فتح النافذة لمنع التفاعل مع الخلفية.
    /// يتم تعيين الـ DataContext من الصفحة الأم بحسب العملية: وحدة جديدة أو موجودة.
    /// </summary>
    public UnitOfMeasureDialog()
    {
        InitializeComponent();
        Loaded += (s, e) => { if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay(); };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
    }

    /// <summary>
    /// يسمح بسحب النافذة عبر الشاشة عند الضغط بالزر الأيسر للفأرة على شريط العنوان العلوي.
    /// النافذة بدون شريط عنوان Windows تقليدي، لذلك يتم تفعيل السحب عبر DragMove().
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
    /// معالج حدث الضغط على زر "حفظ". يقوم بالتحقق من أن اسم وحدة القياس غير فارغ.
    /// يستخرج كيان UnitOfMeasure من DataContext ويتحقق من أن خاصية Name تحتوي على نص.
    /// إذا كان الاسم فارغاً يعرض رسالة تحذير عبر MessageBox ولا يغلق النافذة.
    /// إذا كان الاسم صحيحاً يعيّن DialogResult = true ليخبر الصفحة الأم بأن البيانات صالحة للحفظ.
    /// </summary>
    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var uom = (UnitOfMeasure)DataContext;
        if (string.IsNullOrWhiteSpace(uom.Name))
        {
            MessageBox.Show("اسم وحدة القياس مطلوب", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
    }

    /// <summary>
    /// معالج حدث الضغط على زر "إلغاء". يقوم بإرجاع DialogResult = false وإغلاق النافذة.
    /// تخبر الصفحة الأم بأن المستخدم ألغى العملية ولا يجب إضافة أو تعديل وحدة القياس.
    /// يتم إخفاء الـ Overlay تلقائياً عبر حدث Closed المربوط في المُنشئ.
    /// </summary>
    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
