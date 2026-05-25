using System.Windows;
using Domain.Models;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نافذة إضافة فئة جديدة أو تعديل فئة موجودة في النظام.
/// </summary>
public partial class CategoryDialog : Window
{
    public CategoryDialog()
    {
        InitializeComponent();
        Loaded += (s, e) => { if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay(); };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
    }

    private void Header_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            this.DragMove();
        }
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var category = (Category)DataContext;
        if (string.IsNullOrWhiteSpace(category.Name))
        {
            MessageBox.Show("اسم الفئة مطلوب", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
