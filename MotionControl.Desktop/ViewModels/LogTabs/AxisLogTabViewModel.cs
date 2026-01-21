using CommunityToolkit.Mvvm.ComponentModel;

namespace MotionControl.Desktop.ViewModels.LogTabs
{
    public partial class AxisLogTabViewModel : LogTabBaseViewModel
    {
        public MotorViewModel Motor { get; }

        public AxisLogTabViewModel(MotorViewModel motor)
        {
            Motor = motor;
            Header = $"📋 {motor.AxisName}";
        }
    }
}
