using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace SupremeCommander2D
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
        }

        void TaskScheduler_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            try
            {
                LogException("UnobservedTaskException", e.Exception);
                MessageBox.Show(e.Exception.ToString(), "Unhandled task exception", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch { }
            e.SetObserved();
        }

        void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            try
            {
                var ex = e.ExceptionObject as Exception;
                LogException("UnhandledException", ex);
                MessageBox.Show((ex ?? new Exception("Unknown exception")).ToString(), "Unhandled exception", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch { }
        }

        void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            try
            {
                LogException("DispatcherUnhandledException", e.Exception);
                MessageBox.Show(e.Exception.ToString(), "Unhandled UI exception", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch { }
            e.Handled = true;
        }

        void LogException(string kind, Exception ex)
        {
            try
            {
                var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
                File.AppendAllText(path,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + kind + Environment.NewLine +
                    (ex?.ToString() ?? "null") + Environment.NewLine + Environment.NewLine);
            }
            catch { }
        }
    }
}
