using System.Collections.ObjectModel;
using System.Windows.Media;

namespace MotionControl.Desktop.ViewModels
{
    public class DashboardViewModel
    {
        public MainViewModel MainViewModel { get; }
        public string Header => "Dashboard";
        public Brush StatusColor => Brushes.Transparent;

        public DashboardViewModel(MainViewModel mainViewModel)
        {
            MainViewModel = mainViewModel;
        }
    }
}
