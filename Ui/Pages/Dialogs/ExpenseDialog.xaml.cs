using System.Windows.Controls;
using Domain.Models;
using MaterialDesignThemes.Wpf;
using Service.Validation;
using Ui.Services;

namespace Ui.Pages.Dialogs;

/// <summary>نافذة إضافة أو تعديل مصروف — الـ DataContext هو كيان Expense مع Fody Binding</summary>
public partial class ExpenseDialog : UserControl
{
    private readonly IValidator<Expense> _validator;
    private readonly IMessagingService _messaging;

    public ExpenseDialog(IValidator<Expense> validator, IMessagingService messaging)
    {
        InitializeComponent();
        _validator = validator;
        _messaging = messaging;
    }

    private void SaveBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var entity = (Expense)DataContext;

        var validation = _validator.Validate(entity);
        if (!validation.IsSuccess)
        {
            _messaging.ShowError(validation.Error!);
            return;
        }

        DialogHost.Close("RootDialog", true);
    }

    private void CancelBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        DialogHost.Close("RootDialog", false);
    }
}