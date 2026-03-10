using System.Windows;
using System.Windows.Threading;
using MalpracticeMD.Services;

namespace MalpracticeMD;

public partial class App : Application
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        DispatcherUnhandledException += App_DispatcherUnhandledException;

        // Register file association on first run
        if (!FileAssociationService.IsRegistered())
        {
            FileAssociationService.Register();
        }

        var mainWindow = new MainWindow();
        mainWindow.Show();

        // Handle command-line arguments (Open With / file association)
        if (e.Args.Length > 0)
        {
            var filePath = e.Args[0];
            mainWindow.OpenFileFromArgs(filePath);
        }
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"{e.Exception.GetType().Name}: {e.Exception.Message}\n\n{e.Exception.StackTrace}",
            "MalpracticeMD - Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
