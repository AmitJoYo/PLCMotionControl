namespace MotionControl.Core.Models
{
    public class MotionStatusPayload
    {
        public List<AxisStatusItem> Status { get; set; } = new();
        public string Ack { get; set; } = string.Empty;
        public string MsgType { get; set; } = string.Empty;
    }
}
