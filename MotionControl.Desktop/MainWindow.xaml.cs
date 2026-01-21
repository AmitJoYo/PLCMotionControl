using Microsoft.Extensions.DependencyInjection;
using MotionControl.Desktop.ViewModels;
using System.Windows;

namespace MotionControl.Desktop
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            
            // Get ViewModel from DI container
            if (Application.Current is App app && app.ServiceProvider != null)
            {
                DataContext = app.ServiceProvider.GetRequiredService<MainViewModel>();
            }
        }
    }
}
