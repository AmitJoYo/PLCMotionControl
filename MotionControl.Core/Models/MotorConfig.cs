namespace MotionControl.Core.Models
{
    public class MotorConfigItem
    {
        public string AxisName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool Enabled { get; set; } = true;
    }

    public class MotorsConfig
    {
        public bool SimulationMode { get; set; } = true;
        public List<MotorConfigItem> Motors { get; set; } = new();
    }
}
