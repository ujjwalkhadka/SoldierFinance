using System.Windows;
using System.Windows.Controls;

namespace SoldierFinance.Desktop;

internal sealed class LoginWindow : Window
{
    public LoginWindow()
    {
        Title = "Soldier Finance sign-in";
        Width = 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var panel = new StackPanel { Margin = new Thickness(24) };
        var username = new TextBox { Margin = new Thickness(0, 0, 0, 8) };
        var password = new PasswordBox { Margin = new Thickness(0, 0, 0, 12) };
        var signIn = new Button { Content = "Sign in", IsDefault = true, Padding = new Thickness(10, 6, 10, 6) };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        panel.Children.Add(new Label { Content = "Username", Target = username });
        panel.Children.Add(username);
        panel.Children.Add(new Label { Content = "Password", Target = password });
        panel.Children.Add(password);
        panel.Children.Add(signIn);
        panel.Children.Add(status);
        Content = panel;

        Loaded += (_, _) => username.Focus();
        signIn.Click += (_, _) =>
        {
            if (username.Text.Trim() == "Soldier" && password.Password == "Password")
            {
                password.Clear();
                DialogResult = true;
                return;
            }
            status.Text = "Incorrect username or password.";
            password.Clear();
            password.Focus();
        };
    }
}
