using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Service.Interfaces;
using Ui.Services;

namespace Ui.Pages;

public partial class LoginWindow : Window
{
    private readonly IUserService _userService;
    private readonly SessionContext _session;
    private readonly IServiceProvider _services;

    public LoginWindow(IUserService userService, SessionContext session, IServiceProvider services)
    {
        InitializeComponent();
        _userService = userService;
        _session = session;
        _services = services;
    }

    private async void LoginBtn_Click(object sender, RoutedEventArgs e)
    {
        await PerformLogin();
    }

    private async void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await PerformLogin();
    }

    private async Task PerformLogin()
    {
        var username = UsernameBox.Text.Trim();
        var password = PasswordBox.Password;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            ShowError("يرجى إدخال اسم المستخدم وكلمة المرور.");
            return;
        }

        SetLoading(true);
        ErrorText.Visibility = Visibility.Collapsed;

        var result = await _userService.AuthenticateAsync(username, password);

        if (result.IsSuccess && result.Value != null)
        {
            _session.Login(result.Value);
            OpenMainWindow();
        }
        else
        {
            ShowError(result.Error ?? "اسم المستخدم أو كلمة المرور غير صحيحة.");
            SetLoading(false);
        }
    }

    private void OpenMainWindow()
    {
        var mainWindow = _services.GetRequiredService<MainWindow>();
        mainWindow.Show();
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }

    private void SetLoading(bool loading)
    {
        LoginBtn.IsEnabled = !loading;
        LoadingBar.Visibility = loading ? Visibility.Visible : Visibility.Collapsed;
        UsernameBox.IsEnabled = !loading;
        PasswordBox.IsEnabled = !loading;
    }

    private void Header_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            DragMove();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
}
