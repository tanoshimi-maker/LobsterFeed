using System;
using System.Windows;
using System.Diagnostics;

namespace LobsterFeed.Visualization;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        AppDomain.CurrentDomain.UnhandledException += (s, ex) =>
        {
            var exception = ex.ExceptionObject as Exception;
            ShowExceptionDetails(exception, "Unhandled Exception");
        };

        DispatcherUnhandledException += (s, ex) =>
        {
            ShowExceptionDetails(ex.Exception, "Dispatcher Exception");
            ex.Handled = true;
        };
    }

    private void ShowExceptionDetails(Exception? ex, string title)
    {
        if (ex == null) return;

        var message = ex.Message;
        var stackTrace = ex.StackTrace;
        var innerEx = ex.InnerException;

        while (innerEx != null)
        {
            message += $"\n\n--- Inner Exception ---\n{innerEx.Message}";
            if (!string.IsNullOrEmpty(innerEx.StackTrace))
            {
                message += $"\n{innerEx.StackTrace}";
            }
            innerEx = innerEx.InnerException;
        }

        message += $"\n\n--- Original Stack Trace ---\n{stackTrace}";

        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
