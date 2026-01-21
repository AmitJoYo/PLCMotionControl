namespace MotionControl.Core.Models
{
    public class ModuleConnectionSettings
    {
        public string ClientType { get; set; } = string.Empty;
        public string Protocol { get; set; } = string.Empty;
        public List<object> ConnectionInfo { get; set; } = new();
        public string Mode { get; set; } = string.Empty;
        public string? Maintenance { get; set; }
    }

    public class ModuleConfig
    {
        public Dictionary<string, List<ModuleConnectionSettings>> Modules { get; set; } = new();
    }
}
