using System.Windows;

namespace SoldierFinance.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        while (new LoginWindow().ShowDialog() == true)
        {
            var workspace = new MainWindow();
            MainWindow = workspace;
            workspace.ShowDialog();
            if (!workspace.LogoutRequested)
                break;
        }
        Shutdown();
    }
}
