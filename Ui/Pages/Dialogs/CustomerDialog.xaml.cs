using System.Windows.Controls;
using Domain.Models;
using MaterialDesignThemes.Wpf;
using Service.Validation;
using Ui.Services;

namespace Ui.Pages.Dialogs;

/// <summary>نافذة إضافة أو تعديل عميل — الـ DataContext هو كيان Customer مع Fody Binding</summary>
public partial class CustomerDialog : UserControl
{
    private readonly IValidator<Customer> _validator;
    private readonly IMessagingService _messaging;

    public CustomerDialog(IValidator<Customer> validator, IMessagingService messaging)
    {
        InitializeComponent();
        _validator = validator;
        _messaging = messaging;
    }

    private void SaveBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var entity = (Customer)DataContext;

        // التحقق من صحة البيانات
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