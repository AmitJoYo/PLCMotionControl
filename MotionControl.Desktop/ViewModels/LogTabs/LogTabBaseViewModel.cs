using CommunityToolkit.Mvvm.ComponentModel;

namespace MotionControl.Desktop.ViewModels.LogTabs
{
    public partial class LogTabBaseViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _header = string.Empty;
    }
}
