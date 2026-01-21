using ClientsInterfaces;
using Microsoft.Extensions.Logging;
using MotionControl.Core.Models;
using MotionControl.Core.ProprietaryMocks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;


namespace MotionControl.Core.Services
{
    public class MotionServiceController : IDisposable
    {
        private readonly ILogger<MotionServiceController>? _logger;
        private ClientsManager.ClientsManager? _clientsManager;
        private IMotionClient? _motionClient;
        private ModuleConfig? _moduleConfig;
        private MotorsConfig? _motorsConfig;
        private readonly string _configPath;
        private readonly HashSet<string> _activeMotors = new();
        private bool _isInitialized = false;
        private MqttSnifferService? _mqttSniffer;

        public event EventHandler<List<AxisStatusItem>>? OnMotionStatusUpdated;
        public event EventHandler<string>? OnError;

        public IReadOnlyCollection<string> ActiveMotors => _activeMotors;
        public bool IsSimulationMode { get; private set; }

        public MotionServiceController(ILogger<MotionServiceController>? logger = null, string? configPath = null)
        {
            _logger = logger;
            _configPath = configPath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SupportedModules.json");
        }

        public async Task<bool> InitializeAsync()
        {
            try
            {
                _logger?.LogInformation("Initializing Motion Service Controller...");

                if (!await LoadConfigurationAsync())
                {
                    var msg = "Failed to load configuration";
                    _logger?.LogError(msg);
                    OnError?.Invoke(this, msg);
                    return false;
                }

                try
                {
                    _clientsManager = new ClientsManager.ClientsManager("MotionApp");
                }
                catch (Exception ex)
                {
                    var msg = $"Failed to instantiate ClientsManager: {ex.Message}";
                    _logger?.LogError(ex, msg);
                    OnError?.Invoke(this, msg);
                    return false;
                }
                
                // Load motors configuration to check simulation mode
                LoadMotorsConfiguration();
                
                // Check if simulation mode is enabled
                bool simulationMode = _motorsConfig?.SimulationMode ?? true;
                IsSimulationMode = simulationMode;
                
                if (simulationMode)
                {
                    _logger?.LogInformation("Running in SIMULATION mode (MockMotionClient)");
                    _motionClient = new MockMotionClient();
                }
                else
                {
                    _logger?.LogInformation("Running in REAL HARDWARE mode");
                    try 
                    {
                        _motionClient = _clientsManager?.GetClient<IMotionClient>("PLC");
                    }
                    catch (Exception ex)
                    {
                        var msg = $"Failed to create PLC client: {ex.Message}";
                        Console.WriteLine($"[MotionServiceController] CRITICAL ERROR: {ex}");
                        _logger?.LogError(ex, msg);
                        OnError?.Invoke(this, msg);
                        return false;
                    }
                }

                if (_motionClient == null)
                {
                    var msg = "Failed to initialize Motion Client (Client is null).";
                    Console.WriteLine($"[MotionServiceController] CRITICAL ERROR: {msg}");
                    _logger?.LogError(msg);
                    OnError?.Invoke(this, msg);
                    return false;
                }

                // Subscribe to status messages
                _motionClient.AddStatusHandler( OnStatusMessageReceived);

                // Explicitly subscribe to axis topics (Reply, Status, Event)
                // This replaces the wildcard subscription in MQTTProtocol
                if (_motionClient.GetClientProtocol() is MQTTClient.MQTTProtocol mqttProtocol && _motorsConfig?.Motors != null)
                {
                    foreach (var motor in _motorsConfig.Motors)
                    {
                        if (!string.IsNullOrEmpty(motor.AxisName))
                        {
                            mqttProtocol.Subscribe($"{motor.AxisName}/Reply");
                            mqttProtocol.Subscribe($"{motor.AxisName}/Status");
                            mqttProtocol.Subscribe($"{motor.AxisName}/Event");
                            _logger?.LogInformation($"Subscribed to topics for axis: {motor.AxisName}");
                        }
                    }
                }
                
                // Start MQTT Sniffer
                try 
                {
                    _mqttSniffer = new MqttSnifferService();
                    
                    // Forwarding logic removed: MQTTProtocol now handles wildcard replies (+/Reply) natively.


                    _mqttSniffer.OnMessageReceived += (s, e) => 
                    {
                        try 
                        {
                            // Handle Status messages directly from Sniffer to ensure we get full payload
                            // This is crucial when the JSON structure doesn't match what MotionClient expects
                            if (e.Topic.EndsWith("Status", StringComparison.OrdinalIgnoreCase))
                            {
                                ProcessStatusJson(e.Payload);
                                return;
                            }

                            // Filter out event messages to reduce noise
                            if (e.Topic.EndsWith("Event", StringComparison.OrdinalIgnoreCase))
                            {
                                return;
                            }

                            // Parse payload to check content
                            JObject? json = null;
                            try 
                            { 
                                json = JObject.Parse(e.Payload); 
                            }
                            catch 
                            { 
                                // If not JSON, ignore
                                return; 
                            }

                            // Filter by MsgType or Content
                            // We only want messages related to Motion Control
                            string? msgType = json["MsgType"]?.ToString();
                            bool isMotion = false;

                            if (!string.IsNullOrEmpty(msgType) && msgType.Contains("Motion", StringComparison.OrdinalIgnoreCase))
                            {
                                isMotion = true;
                            }
                            else if (json["Motion"] != null)
                            {
                                isMotion = true;
                            }

                            if (!isMotion)
                            {
                                return;
                            }

                            var logEntry = new 
                            {
                                MsgType = "Sniffer",
                                Topic = e.Topic,
                                Payload = json,
                                Timestamp = DateTime.Now
                            };
                            OnMqttMessageReceived?.Invoke(this, JsonConvert.SerializeObject(logEntry));
                        }
                        catch { /* ignore sniffer errors */ }
                    };
                    _mqttSniffer.OnLog += (s, msg) => _logger?.LogInformation($"[Sniffer] {msg}");
                    await _mqttSniffer.StartAsync(); // Default to localhost:1883
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning($"Failed to start MQTT Sniffer: {ex.Message}");
                }

                _isInitialized = true;
                _logger?.LogInformation("Motion Service Controller initialized successfully");
                _logger?.LogInformation("Subscribed to status message events");
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error initializing Motion Service Controller");
                OnError?.Invoke(this, $"Initialization error: {ex.Message}");
                return false;
            }
        }

        private async Task<bool> LoadConfigurationAsync()
        {
            try
            {
                if (!File.Exists(_configPath))
                {
                    _logger?.LogWarning($"Configuration file not found at {_configPath}, creating default");
                    await CreateDefaultConfigurationAsync();
                }

                var json = await File.ReadAllTextAsync(_configPath);
                var rawConfig = JsonConvert.DeserializeObject<Dictionary<string, List<ModuleConnectionSettings>>>(json);
                
                if (rawConfig != null)
                {
                    _moduleConfig = new ModuleConfig { Modules = rawConfig };
                    _logger?.LogInformation($"Loaded configuration with {_moduleConfig.Modules.Count} modules");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error loading configuration");
                return false;
            }
        }

        private async Task CreateDefaultConfigurationAsync()
        {
            var defaultConfig = new Dictionary<string, List<ModuleConnectionSettings>>
            {
                ["PLC"] = new List<ModuleConnectionSettings>
                {
                    new ModuleConnectionSettings
                    {
                        ClientType = "IOClient.IOClient,IOClient",
                        Protocol = "MQTTClient.MQTTProtocol, MQTTClient",
                        ConnectionInfo = new List<object> { "localhost", 1883, "Piezo" },
                        Mode = "Slave",
                        Maintenance = "MaintenanceClient.MaintenanceClient,MaintenanceClient"
                    },
                    new ModuleConnectionSettings
                    {
                        ClientType = "MotionClient.MotionClient,MotionClient",
                        Protocol = "MQTTClient.MQTTProtocol, MQTTClient",
                        ConnectionInfo = new List<object> { "localhost", 1883, "PLC" },
                        Mode = "Slave"
                    }
                }
            };

            var directory = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonConvert.SerializeObject(defaultConfig, Formatting.Indented);
            await File.WriteAllTextAsync(_configPath, json);
        }

        public async Task<bool> SaveConfigurationAsync()
        {
            try
            {
                if (_moduleConfig == null)
                    return false;

                var json = JsonConvert.SerializeObject(_moduleConfig.Modules, Formatting.Indented);
                await File.WriteAllTextAsync(_configPath, json);
                _logger?.LogInformation("Configuration saved successfully");
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error saving configuration");
                OnError?.Invoke(this, $"Failed to save configuration: {ex.Message}");
                return false;
            }
        }

        public bool AddMotor(string axisName)
        {
            if (string.IsNullOrWhiteSpace(axisName))
                return false;

            var added = _activeMotors.Add(axisName);
            if (added)
            {
                _logger?.LogInformation($"Motor {axisName} added to active motors");
            }
            return added;
        }

        public bool RemoveMotor(string axisName)
        {
            var removed = _activeMotors.Remove(axisName);
            if (removed)
            {
                _logger?.LogInformation($"Motor {axisName} removed from active motors");
            }
            return removed;
        }

        public event EventHandler<string>? OnMqttMessageReceived;

        private void ProcessStatusJson(string jsonMessage)
        {
            try
            {
                // Parse as JObject to check MsgType before full deserialization
                var jObject = JObject.Parse(jsonMessage);
                string? msgType = jObject["MsgType"]?.ToString();

                // Only process MotionStatusMessage
                if (string.Equals(msgType, "MotionStatusMessage", StringComparison.OrdinalIgnoreCase))
                {
                    List<AxisStatusItem> statusList = new List<AxisStatusItem>();
                    var payload = jObject.ToObject<MotionStatusPayload>();
                    
                    if (payload?.Status != null && payload.Status.Count > 0)
                    {
                        statusList = payload.Status;
                    }
                    else
                    {
                        // Handle "nameless dictionary" structure where axes are at the root
                        // Example: { "Axis1": { ... }, "Axis2": { ... }, "MsgType": "MotionStatusMessage" }
                        foreach (var property in jObject.Properties())
                        {
                            // Skip metadata properties
                            if (string.Equals(property.Name, "MsgType", StringComparison.OrdinalIgnoreCase) || 
                                string.Equals(property.Name, "Ack", StringComparison.OrdinalIgnoreCase) || 
                                string.Equals(property.Name, "MsgId", StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }
                            
                            try 
                            {
                                // Check if the property value looks like an axis status (is an object)
                                if (property.Value.Type == JTokenType.Object)
                                {
                                    var axisItem = property.Value.ToObject<AxisStatusItem>();
                                    if (axisItem != null)
                                    {
                                        // If AxisName is missing in the item, use the property name
                                        if (string.IsNullOrEmpty(axisItem.AxisName))
                                        {
                                            axisItem.AxisName = property.Name;
                                        }
                                        statusList.Add(axisItem);
                                    }
                                }
                            }
                            catch { /* Ignore properties that are not axis status items */ }
                        }
                    }

                    if (statusList.Count > 0)
                    {
                        // Check for errors in status
                        foreach (var axis in statusList)
                        {
                            if (axis.Error && axis.ErrorID != 0)
                            {
                                _logger?.LogWarning($"Axis {axis.AxisName} reports ErrorID: {axis.ErrorID}. This may prevent motion commands.");
                            }
                        }

                        // Auto-discover motors from status messages (for real hardware)
                        if (_activeMotors.Count == 0)
                        {
                            _logger?.LogInformation($"Auto-discovering motors from PLC status message...");
                            foreach (var axis in statusList)
                            {
                                if (!string.IsNullOrEmpty(axis.AxisName))
                                {
                                    _activeMotors.Add(axis.AxisName);
                                    _logger?.LogInformation($"Auto-discovered motor: {axis.AxisName}");
                                }
                            }
                        }

                        var filteredStatus = statusList
                            .Where(axis => _activeMotors.Count == 0 || _activeMotors.Contains(axis.AxisName))
                            .ToList();

                        if (filteredStatus.Count > 0)
                        {
                            OnMotionStatusUpdated?.Invoke(this, filteredStatus);
                        }
                    }
                    else
                    {
                        _logger?.LogWarning("Received MotionStatusMessage but could not extract any axis status.");
                    }
                }
                else if (string.Equals(msgType, "IOStatusMessage", StringComparison.OrdinalIgnoreCase))
                {
                    // Handle IO Status Message if needed in the future
                }
                else
                {
                    // Fallback for legacy or unknown message types
                    // Try to deserialize as MotionStatusPayload anyway if it looks like one
                    if (jObject["Status"] != null)
                    {
                        var payload = jObject.ToObject<MotionStatusPayload>();
                        if (payload?.Status != null && payload.Status.Count > 0)
                        {
                             var filteredStatus = payload.Status
                                .Where(axis => _activeMotors.Count == 0 || _activeMotors.Contains(axis.AxisName))
                                .ToList();
                             OnMotionStatusUpdated?.Invoke(this, filteredStatus);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error parsing status message");
                OnError?.Invoke(this, $"Status parsing error: {ex.Message}");
            }
        }

        private void OnStatusMessageReceived(object? sender, StatusMessage statusMessage)
        {
            try
            {
                // Forward MQTT message for monitoring
                string jsonMessage = JsonConvert.SerializeObject(statusMessage);
                // OnMqttMessageReceived?.Invoke(this, jsonMessage); // Uncomment if needed

                ProcessStatusJson(jsonMessage);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error handling status message event");
            }
        }

        private void LogCommand(string command, string axis, object? parameters)
        {
            try
            {
                var payload = new
                {
                    MsgId = Guid.NewGuid().ToString(),
                    MsgType = "Command",
                    value = parameters ?? new { Execute = true }
                };
                var json = JsonConvert.SerializeObject(payload);
                OnMqttMessageReceived?.Invoke(this, json);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error logging command");
            }
        }

        public async Task<bool> MoveAbsoluteAsync(List<string> axisNames, double position, double velocity, double acceleration, double deceleration)
        {
            if (_motionClient == null || !_isInitialized)
            {
                _logger?.LogWarning("Motion client not initialized");
                return false;
            }

            return await Task.Run(() =>
            {
                try
                {
                    foreach (var axis in axisNames)
                    {
                        LogCommand("MoveAbsolute", axis, new { Execute = true, Position = position, Velocity = velocity, Acc = acceleration, Dec = deceleration });
                        var result = _motionClient.MoveAbsolute(true, position, velocity, acceleration, deceleration, axis, 0, 0, 5000, false, false, 0, false, false);
                        if (result.Ack != 0)
                        {
                            _logger?.LogError($"MoveAbsolute failed for {axis}: {result.Error}");
                            OnError?.Invoke(this, $"Move failed for {axis}: {result.Error}");
                            return false;
                        }
                    }
                    _logger?.LogInformation($"MoveAbsolute executed for {string.Join(", ", axisNames)}");
                    return true;
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error executing MoveAbsolute");
                    OnError?.Invoke(this, $"Move error: {ex.Message}");
                    return false;
                }
            });
        }

        public async Task<bool> MoveRelativeAsync(List<string> axisNames, double distance, double velocity, double acceleration, double deceleration)
        {
            if (_motionClient == null || !_isInitialized)
            {
                _logger?.LogWarning("Motion client not initialized");
                return false;
            }

            return await Task.Run(() =>
            {
                try
                {
                    foreach (var axis in axisNames)
                    {
                        LogCommand("MoveRelative", axis, new { Execute = true, Distance = distance, Velocity = velocity, Acc = acceleration, Dec = deceleration });
                        var result = _motionClient.MoveRelative(true, distance, velocity, acceleration, deceleration, axis, 0, 0, 5000, false, false, 0, false, false);
                        if (result.Ack != 0)
                        {
                            _logger?.LogError($"MoveRelative failed for {axis}: {result.Error}");
                            OnError?.Invoke(this, $"Move failed for {axis}: {result.Error}");
                            return false;
                        }
                    }
                    _logger?.LogInformation($"MoveRelative executed for {string.Join(", ", axisNames)}");
                    return true;
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error executing MoveRelative");
                    OnError?.Invoke(this, $"Move error: {ex.Message}");
                    return false;
                }
            });
        }

        public async Task<bool> HomeAsync(List<string> axisNames, double position = 0, int homingMode = 0)
        {
            if (_motionClient == null || !_isInitialized)
            {
                _logger?.LogWarning("Motion client not initialized");
                return false;
            }

            return await Task.Run(() =>
            {
                try
                {
                    foreach (var axis in axisNames)
                    {
                        LogCommand("Home", axis, new { Execute = true, Position = position, Mode = homingMode });
                        var result = _motionClient.Home(true, axis, position, homingMode, 0, false, 30000, false, false);
                        if (result.Ack != 0)
                        {
                            _logger?.LogError($"Home failed for {axis}: {result.Error}");
                            OnError?.Invoke(this, $"Home failed for {axis}: {result.Error}");
                            return false;
                        }
                    }
                    _logger?.LogInformation($"Home executed for {string.Join(", ", axisNames)}");
                    return true;
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error executing Home");
                    OnError?.Invoke(this, $"Home error: {ex.Message}");
                    return false;
                }
            });
        }

        public async Task<bool> EnableAsync(List<string> axisNames)
        {
            if (_motionClient == null || !_isInitialized)
            {
                _logger?.LogWarning("Motion client not initialized");
                return false;
            }

            return await Task.Run(() =>
            {
                try
                {
                    foreach (var axis in axisNames)
                    {
                        LogCommand("Enable", axis, new { Execute = true, Enable = true });
                        var result = _motionClient.PowerIn(true, axis, true, true, 100, 0, 5000);
                        if (result.Ack != 0)
                        {
                            _logger?.LogError($"Enable failed for {axis}: {result.Error}");
                            OnError?.Invoke(this, $"Enable failed for {axis}: {result.Error}");
                            return false;
                        }
                    }
                    _logger?.LogInformation($"Enable executed for {string.Join(", ", axisNames)}");
                    return true;
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error executing Enable");
                    OnError?.Invoke(this, $"Enable error: {ex.Message}");
                    return false;
                }
            });
        }

        public async Task<bool> DisableAsync(List<string> axisNames)
        {
            if (_motionClient == null || !_isInitialized)
            {
                _logger?.LogWarning("Motion client not initialized");
                return false;
            }

            return await Task.Run(() =>
            {
                try
                {
                    foreach (var axis in axisNames)
                    {
                        LogCommand("Disable", axis, new { Execute = true, Enable = false });
                        var result = _motionClient.PowerIn(false, axis, false, false, 0, 0, 5000);
                        if (result.Ack != 0)
                        {
                            _logger?.LogError($"Disable failed for {axis}: {result.Error}");
                            OnError?.Invoke(this, $"Disable failed for {axis}: {result.Error}");
                            return false;
                        }
                    }
                    _logger?.LogInformation($"Disable executed for {string.Join(", ", axisNames)}");
                    return true;
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error executing Disable");
                    OnError?.Invoke(this, $"Disable error: {ex.Message}");
                    return false;
                }
            });
        }

        public async Task<bool> ResetAsync(List<string> axisNames)
        {
            if (_motionClient == null || !_isInitialized)
            {
                _logger?.LogWarning("Motion client not initialized");
                return false;
            }

            return await Task.Run(() =>
            {
                try
                {
                    foreach (var axis in axisNames)
                    {
                        LogCommand("Reset", axis, new { Execute = true });
                        var result = _motionClient.Reset(true, axis, 5000);
                        if (result.Ack != 0)
                        {
                            _logger?.LogError($"Reset failed for {axis}: {result.Error}");
                            OnError?.Invoke(this, $"Reset failed for {axis}: {result.Error}");
                            return false;
                        }
                    }
                    _logger?.LogInformation($"Reset executed for {string.Join(", ", axisNames)}");
                    return true;
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error executing Reset");
                    OnError?.Invoke(this, $"Reset error: {ex.Message}");
                    return false;
                }
            });
        }

        public async Task<bool> StopAsync(List<string> axisNames)
        {
            if (_motionClient == null || !_isInitialized)
            {
                _logger?.LogWarning("Motion client not initialized");
                return false;
            }

            return await Task.Run(() =>
            {
                try
                {
                    foreach (var axis in axisNames)
                    {
                        LogCommand("Stop", axis, new { Execute = true });
                        var result = _motionClient.Stop(true, 500, 0, axis, 5000, false, false, 0, false, false);
                        if (result.Ack != 0)
                        {
                            _logger?.LogError($"Stop failed for {axis}: {result.Error}");
                            OnError?.Invoke(this, $"Stop failed for {axis}: {result.Error}");
                            return false;
                        }
                    }
                    _logger?.LogInformation($"Stop executed for {string.Join(", ", axisNames)}");
                    return true;
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error executing Stop");
                    OnError?.Invoke(this, $"Stop error: {ex.Message}");
                    return false;
                }
            });
        }

        private void LoadMotorsConfiguration()
        {
            try
            {
                var motorsConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Configuration", "Motors.json");
                if (File.Exists(motorsConfigPath))
                {
                    var json = File.ReadAllText(motorsConfigPath);
                    _motorsConfig = JsonConvert.DeserializeObject<MotorsConfig>(json);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error loading motors configuration");
            }
        }

        public ModuleConfig? GetConfiguration() => _moduleConfig;

        public void Dispose()
        {
            _mqttSniffer?.Dispose();
            if (_motionClient != null)
            {
                _motionClient.RemoveStatusHandler(OnStatusMessageReceived);
                
                try 
                {
                    _motionClient.Close();
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning($"Error closing motion client: {ex.Message}");
                }

                if (_motionClient is IDisposable disposableClient)
                {
                    disposableClient.Dispose();
                }
            }

            if (_clientsManager != null)
            {
                _clientsManager.Close();
            }

            _logger?.LogInformation("Motion Service Controller disposed");
        }
    }
}
