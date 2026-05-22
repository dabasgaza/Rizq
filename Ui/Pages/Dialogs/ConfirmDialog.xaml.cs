using System.Windows.Controls;
using MaterialDesignThemes.Wpf;

namespace Ui.Pages.Dialogs;

/// <summary>نافذة تأكيد عامة — تستخدم لتأكيد عمليات الحذف</summary>
public partial class ConfirmDialog : UserControl
{
    public ConfirmDialog(string message)
    {
        InitializeComponent();
        MessageText.Text = message;
    }

    private void ConfirmBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        DialogHost.Close("RootDialog", true);
    }

    private void CancelBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        DialogHost.Close("RootDialog", false);
    }
}