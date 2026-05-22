using System.Windows;
using System.Windows.Controls;
using MaterialDesignThemes.Wpf;
using Ui.Services;

namespace Ui.Pages.Dialogs;

public class DebtPaymentModel
{
    public string CustomerName { get; set; } = "";
    public decimal CurrentDebt { get; set; }
    public decimal Amount { get; set; }
    public string Notes { get; set; } = "";
}

public partial class DebtPaymentDialog : UserControl
{
    private readonly IMessagingService _messaging;

    public DebtPaymentDialog(IMessagingService messaging)
    {
        InitializeComponent();
        _messaging = messaging;
    }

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

        DialogHost.Close("RootDialog", true);
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogHost.Close("RootDialog", false);
    }
}
