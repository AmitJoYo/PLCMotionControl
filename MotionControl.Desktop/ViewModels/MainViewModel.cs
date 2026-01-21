using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MotionControl.Core.Models;
using MotionControl.Core.Services;
using MotionControl.Desktop.ViewModels.LogTabs;
using System.Collections.ObjectModel;
using System.Windows;

namespace MotionControl.Desktop.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly MotionServiceController _motionService;
        private readonly ILogger<MainViewModel>? _logger;

        [ObservableProperty]
        private ObservableCollection<MotorViewModel> _motors = new();

        [ObservableProperty]
        private ObservableCollection<object> _tabItems = new();

        [ObservableProperty]
        private object _selectedTab;

        [ObservableProperty]
        private double _targetPosition;

        [ObservableProperty]
        private double _targetVelocity = 100;

        [ObservableProperty]
        private double _targetAcceleration = 500;

        [ObservableProperty]
        private double _targetDeceleration = 500;

        [ObservableProperty]
        private double _relativeDistance = 10;

        [ObservableProperty]
        private string _statusMessage = "Initializing...";

        [ObservableProperty]
        private bool _isInitialized;

        [ObservableProperty]
        private bool _isSimulationMode;

        [ObservableProperty]
        private string _lastStatusUpdate = "Waiting...";

        [ObservableProperty]
        private ObservableCollection<LogTabBaseViewModel> _logTabs = new();

        [ObservableProperty]
        private LogTabBaseViewModel _selectedLogTab;

        private TextLogTabViewModel _appLogTab;
        private TextLogTabViewModel _mqttLogTab;

        public MainViewModel(MotionServiceController motionService, ILogger<MainViewModel>? logger = null)
        {
            _motionService = motionService;
            _logger = logger;

            _motionService.OnMotionStatusUpdated += OnMotionStatusUpdated;
            _motionService.OnError += OnServiceError;
            _motionService.OnMqttMessageReceived += OnMqttMessageReceived;

            // Initialize Log Tabs
            _appLogTab = new TextLogTabViewModel("📋 Log Terminal", 1000);
            _mqttLogTab = new TextLogTabViewModel("📡 MQTT Monitor", 500);
            LogTabs.Add(_appLogTab);
            LogTabs.Add(_mqttLogTab);
            SelectedLogTab = _appLogTab;

            // Initialize Tabs
            TabItems.Add(new DashboardViewModel(this));
            SelectedTab = TabItems[0];

            // Sync Motors to Tabs
            Motors.CollectionChanged += (s, e) =>
            {
                if (e.NewItems != null)
                {
                    foreach (MotorViewModel motor in e.NewItems)
                    {
                        TabItems.Add(motor);
                    }
                }
                if (e.OldItems != null)
                {
                    foreach (MotorViewModel motor in e.OldItems)
                    {
                        TabItems.Remove(motor);
                    }
                }
            };

            AddLogMessage("Application started");
            AddLogMessage($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            try
            {
                AddLogMessage("🔧 Initializing Motion Control System...");
                StatusMessage = "Initializing Motion Control System...";
                IsInitialized = await _motionService.InitializeAsync();
                IsSimulationMode = _motionService.IsSimulationMode;
                
                if (IsInitialized)
                {
                    AddLogMessage("✅ System initialized successfully");
                    AddLogMessage(IsSimulationMode ? "🎮 Mode: SIMULATION" : "🏭 Mode: REAL HARDWARE");
                    // Load motors from configuration
                    LoadMotorsFromConfiguration();
                    
                    StatusMessage = "System Ready";
                }
                else
                {
                    AddLogMessage("❌ Initialization FAILED - Check configuration");
                    StatusMessage = "Initialization Failed";
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error during initialization");
                StatusMessage = $"Error: {ex.Message}";
            }
        }

        private void LoadMotorsFromConfiguration()
        {
            try
            {
                var configPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Configuration", "Motors.json");
                
                if (System.IO.File.Exists(configPath))
                {
                    var json = System.IO.File.ReadAllText(configPath);
                    var config = Newtonsoft.Json.JsonConvert.DeserializeObject<MotorsConfig>(json);
                    
                    // Check if we're in simulation mode
                    bool simulationMode = config?.SimulationMode ?? true;
                    
                    // Load motors from config regardless of mode
                    if (config?.Motors != null && config.Motors.Count > 0)
                    {
                        foreach (var motor in config.Motors.Where(m => m.Enabled))
                        {
                            _motionService.AddMotor(motor.AxisName);
                            
                            // Add to UI immediately
                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                if (!Motors.Any(m => m.AxisName == motor.AxisName))
                                {
                                    var vm = new MotorViewModel { AxisName = motor.AxisName };
                                    Motors.Add(vm);
                                    LogTabs.Add(new AxisLogTabViewModel(vm));
                                }
                            });
                        }
                        _logger?.LogInformation($"Loaded {config.Motors.Count} motors from configuration");
                        AddLogMessage($"Loaded {config.Motors.Count} motors from configuration");
                    }
                    else if (simulationMode)
                    {
                        LoadDefaultMotors();
                    }
                    else
                    {
                        // REAL HARDWARE MODE: Wait for auto-discovery from PLC status messages
                        _logger?.LogInformation("Real Hardware Mode: Waiting for motors from PLC status messages...");
                        StatusMessage = "Waiting for PLC connection...";
                    }
                }
                else
                {
                    _logger?.LogWarning("Motors.json not found, loading defaults");
                    LoadDefaultMotors();
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error loading motors configuration");
                StatusMessage = $"Error loading motors: {ex.Message}";
                LoadDefaultMotors();
            }
        }

        private void LoadDefaultMotors()
        {
            _motionService.AddMotor("Axis1");
            _motionService.AddMotor("Axis2");
            _motionService.AddMotor("Axis3");
        }

        private void OnMotionStatusUpdated(object? sender, List<AxisStatusItem> statusList)
        {
            // Update timestamp on UI thread
            Application.Current.Dispatcher.Invoke(() =>
            {
                LastStatusUpdate = DateTime.Now.ToString("HH:mm:ss.fff");
                
                foreach (var status in statusList)
                {
                    var existingMotor = Motors.FirstOrDefault(m => m.AxisName == status.AxisName);
                    if (existingMotor != null)
                    {
                        // Check for new error or changed error ID
                        if (status.Error && (!existingMotor.Error || existingMotor.ErrorID != status.ErrorID))
                        {
                            AddLogMessage($"❌ Error on {status.AxisName}: ID {status.ErrorID}");
                        }

                        existingMotor.UpdateFromStatus(status);
                    }
                    else
                    {
                        var newMotor = new MotorViewModel();
                        newMotor.UpdateFromStatus(status);
                        Motors.Add(newMotor);
                        LogTabs.Add(new AxisLogTabViewModel(newMotor));

                        if (status.Error)
                        {
                            AddLogMessage($"❌ Error on {status.AxisName}: ID {status.ErrorID}");
                        }
                    }
                }

                // Remove motors that are no longer active
                /* 
                var activeAxisNames = statusList.Select(s => s.AxisName).ToHashSet();
                var motorsToRemove = Motors.Where(m => !activeAxisNames.Contains(m.AxisName)).ToList();
                foreach (var motor in motorsToRemove)
                {
                    Motors.Remove(motor);
                }
                */
            });
        }

        private void OnServiceError(object? sender, string errorMessage)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                StatusMessage = $"Error: {errorMessage}";
                AddLogMessage($"❌ ERROR: {errorMessage}");
                _logger?.LogError("Service error: {Error}", errorMessage);
            });
        }

        private void OnMqttMessageReceived(object? sender, string jsonMessage)
        {
            try
            {
                // Parse and format the JSON for better readability
                dynamic? formatted = Newtonsoft.Json.JsonConvert.DeserializeObject(jsonMessage);
                
                string displayTitle = "📨 MQTT Message";
                string displayBody = "";

                if (formatted?.MsgType == "Sniffer")
                {
                    string mqttTopic = formatted.Topic;
                    displayTitle = $"📡 RAW: {mqttTopic}";
                    // If payload is an object, pretty print it, otherwise show string
                    displayBody = Newtonsoft.Json.JsonConvert.SerializeObject(formatted.Payload, Newtonsoft.Json.Formatting.Indented);
                }
                else if (formatted?.MsgType == "Command")
                {
                    displayTitle = "📤 Outgoing Command (Log)";
                    displayBody = Newtonsoft.Json.JsonConvert.SerializeObject(formatted, Newtonsoft.Json.Formatting.Indented);
                }
                else
                {
                    displayTitle = "📨 Incoming Status (Log)";
                    displayBody = Newtonsoft.Json.JsonConvert.SerializeObject(formatted, Newtonsoft.Json.Formatting.Indented);
                }

                AddMqttMessage(displayBody, displayTitle);
            }
            catch
            {
                // If parsing fails, just show raw message
                AddMqttMessage(jsonMessage, "📨 MQTT Message");
            }
        }

        private List<string> GetSelectedAxisNames()
        {
            return Motors.Where(m => m.IsSelected).Select(m => m.AxisName).ToList();
        }

        [RelayCommand]
        private async Task EnableAsync()
        {
            var selected = GetSelectedAxisNames();
            if (!selected.Any())
            {
                StatusMessage = "No motors selected";
                AddLogMessage("⚠️  Enable failed: No motors selected");
                return;
            }

            AddLogMessage($"▶️  Sending Enable command to: {string.Join(", ", selected)}");
            StatusMessage = $"Enabling {string.Join(", ", selected)}...";
            var success = await _motionService.EnableAsync(selected);
            StatusMessage = success ? "Enable command sent" : "Enable failed";
            AddLogMessage(success ? $"✅ Enable command sent successfully" : $"❌ Enable command failed");
        }

        [RelayCommand]
        private async Task DisableAsync()
        {
            var selected = GetSelectedAxisNames();
            if (!selected.Any())
            {
                StatusMessage = "No motors selected";
                AddLogMessage("⚠️  Disable failed: No motors selected");
                return;
            }

            AddLogMessage($"▶️  Sending Disable command to: {string.Join(", ", selected)}");
            StatusMessage = $"Disabling {string.Join(", ", selected)}...";
            var success = await _motionService.DisableAsync(selected);
            StatusMessage = success ? "Disable command sent" : "Disable failed";
            AddLogMessage(success ? $"✅ Disable command sent successfully" : $"❌ Disable command failed");
        }

        [RelayCommand]
        private async Task HomeAsync()
        {
            var selected = GetSelectedAxisNames();
            if (!selected.Any())
            {
                StatusMessage = "No motors selected";
                AddLogMessage("⚠️  Home failed: No motors selected");
                return;
            }

            AddLogMessage($"🏠 Sending Home command to: {string.Join(", ", selected)}");
            StatusMessage = $"Homing {string.Join(", ", selected)}...";
            var success = await _motionService.HomeAsync(selected);
            StatusMessage = success ? "Home command sent" : "Home failed";
            AddLogMessage(success ? $"✅ Home command sent successfully" : $"❌ Home command failed");
        }

        [RelayCommand]
        private async Task ResetAsync()
        {
            var selected = GetSelectedAxisNames();
            if (!selected.Any())
            {
                StatusMessage = "No motors selected";
                AddLogMessage("⚠️  Reset failed: No motors selected");
                return;
            }

            AddLogMessage($"🔄 Sending Reset command to: {string.Join(", ", selected)}");
            StatusMessage = $"Resetting {string.Join(", ", selected)}...";
            var success = await _motionService.ResetAsync(selected);
            StatusMessage = success ? "Reset command sent" : "Reset failed";
            AddLogMessage(success ? $"✅ Reset command sent successfully" : $"❌ Reset command failed");
        }

        [RelayCommand]
        private async Task MoveAbsoluteAsync()
        {
            var selected = GetSelectedAxisNames();
            if (!selected.Any())
            {
                StatusMessage = "No motors selected";
                AddLogMessage("⚠️  Move Absolute failed: No motors selected");
                return;
            }

            AddLogMessage($"➡️  Sending Move Absolute to: {string.Join(", ", selected)}");
            AddLogMessage($"   Position: {TargetPosition}, Vel: {TargetVelocity}, Acc: {TargetAcceleration}, Dec: {TargetDeceleration}");
            StatusMessage = $"Moving {string.Join(", ", selected)} to position {TargetPosition}...";
            var success = await _motionService.MoveAbsoluteAsync(selected, TargetPosition, TargetVelocity, TargetAcceleration, TargetDeceleration);
            StatusMessage = success ? "Move Absolute command sent" : "Move Absolute failed";
            AddLogMessage(success ? $"✅ Move Absolute command sent successfully" : $"❌ Move Absolute command failed");
        }

        [RelayCommand]
        private async Task MoveRelativeAsync()
        {
            var selected = GetSelectedAxisNames();
            if (!selected.Any())
            {
                StatusMessage = "No motors selected";
                AddLogMessage("⚠️  Move Relative failed: No motors selected");
                return;
            }

            AddLogMessage($"↔️  Sending Move Relative to: {string.Join(", ", selected)}");
            AddLogMessage($"   Distance: {RelativeDistance}, Vel: {TargetVelocity}, Acc: {TargetAcceleration}, Dec: {TargetDeceleration}");
            StatusMessage = $"Moving {string.Join(", ", selected)} by {RelativeDistance}...";
            var success = await _motionService.MoveRelativeAsync(selected, RelativeDistance, TargetVelocity, TargetAcceleration, TargetDeceleration);
            StatusMessage = success ? "Move Relative command sent" : "Move Relative failed";
            AddLogMessage(success ? $"✅ Move Relative command sent successfully" : $"❌ Move Relative command failed");
        }

        [RelayCommand]
        private async Task StopAsync()
        {
            var selected = GetSelectedAxisNames();
            if (!selected.Any())
            {
                StatusMessage = "No motors selected";
                AddLogMessage("⚠️  Stop failed: No motors selected");
                return;
            }

            AddLogMessage($"🛑 Sending Stop command to: {string.Join(", ", selected)}");
            StatusMessage = $"Stopping {string.Join(", ", selected)}...";
            var success = await _motionService.StopAsync(selected);
            StatusMessage = success ? "Stop command sent" : "Stop failed";
            AddLogMessage(success ? $"✅ Stop command sent successfully" : $"❌ Stop command failed");
        }

        [RelayCommand]
        private void ConfigureModules()
        {
            var configWindow = new Views.ConfigurationWindow(_motionService);
            configWindow.Owner = Application.Current.MainWindow;
            configWindow.ShowDialog();
        }

        [RelayCommand]
        private void ConfigureMotors()
        {
            var motorsWindow = new Views.MotorsConfigWindow();
            motorsWindow.Owner = Application.Current.MainWindow;
            motorsWindow.ShowDialog();
        }

        [RelayCommand]
        private void SelectAllMotors()
        {
            foreach (var motor in Motors)
            {
                motor.IsSelected = true;
            }
        }

        [RelayCommand]
        private void DeselectAllMotors()
        {
            foreach (var motor in Motors)
            {
                motor.IsSelected = false;
            }
        }

        [RelayCommand]
        private void ClearLog()
        {
            _appLogTab.Clear();
            AddLogMessage("Log cleared");
        }

        [RelayCommand]
        private void ClearMqtt()
        {
            _mqttLogTab.Clear();
            AddMqttMessage("MQTT log cleared");
        }

        private void AddLogMessage(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            var logLine = $"[{timestamp}] {message}\n";
            
            try 
            {
                System.IO.File.AppendAllText("app_log.txt", logLine);
            }
            catch { /* ignore file errors */ }

            _appLogTab.AppendText(logLine);
        }

        private void AddMqttMessage(string message, string? topic = null)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            var mqttLine = topic != null 
                ? $"[{timestamp}] {topic}\n{message}\n\n" 
                : $"[{timestamp}] {message}\n";
            
            _mqttLogTab.AppendText(mqttLine);
        }
    }
}
