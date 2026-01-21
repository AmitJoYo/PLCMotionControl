using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MotionControl.Core.Services;
using MotionControl.Desktop.ViewModels;
using System.Windows;

namespace MotionControl.Desktop
{
    public partial class App : Application
    {
        public ServiceProvider? ServiceProvider { get; private set; }

        public App()
        {
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                System.IO.File.AppendAllText("startup_log.txt", $"Unhandled AppDomain Exception: {e.ExceptionObject}\n");
            };

            DispatcherUnhandledException += (s, e) =>
            {
                System.IO.File.AppendAllText("startup_log.txt", $"Unhandled Dispatcher Exception: {e.Exception}\n");
                e.Handled = true;
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                System.IO.File.WriteAllText("startup_log.txt", "Application starting...\n");
                base.OnStartup(e);

                var services = new ServiceCollection();
                ConfigureServices(services);
                ServiceProvider = services.BuildServiceProvider();

                var mainWindow = new MainWindow();
                mainWindow.Show();
                System.IO.File.WriteAllText("startup_log.txt", "Application started successfully.\n");
            }
            catch (Exception ex)
            {
                System.IO.File.WriteAllText("startup_log.txt", $"Application crashed: {ex}\n");
                MessageBox.Show($"Crash: {ex.Message}");
                Shutdown();
            }
        }

        private void ConfigureServices(IServiceCollection services)
        {
            services.AddLogging(builder =>
            {
                builder.AddDebug();
                builder.SetMinimumLevel(LogLevel.Information);
            });

            services.AddSingleton<MotionServiceController>();
            services.AddSingleton<MainViewModel>();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                ServiceProvider?.Dispose();
            }
            catch (Exception ex)
            {
                System.IO.File.AppendAllText("startup_log.txt", $"Error during shutdown: {ex}\n");
            }
            
            base.OnExit(e);

            // Force process termination to ensure all background threads (especially from drivers/MQTT) are killed
            System.Environment.Exit(0);
        }
    }
}
