namespace MotionControl.Core.Models
{
    public class AxisStatusItem
    {
        public string AxisName { get; set; } = string.Empty;
        public bool Error { get; set; }
        public int ErrorID { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ErrorStop { get; set; }
        public double Position { get; set; }
        public double Velocity { get; set; }
        public double PositionTarget { get; set; }
        public bool Moving { get; set; }
        public bool StandStill { get; set; }
        public bool Homed { get; set; }
        public bool Disabled { get; set; }
        public bool Operational { get; set; }
        public int MotionState { get; set; }
        public double homeOffset { get; set; }
        public bool LimitPositive { get; set; }
        public bool LimitNegative { get; set; }
    }
}
