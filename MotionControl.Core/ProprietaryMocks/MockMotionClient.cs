using ClientsInterfaces;
using MotionControl.Core.Models;
using MotionControl.Core.Simulator;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Timers;
using ClientsInterfaces.Model.IO;
using ClientsInterfaces.Model.Motion;

namespace MotionControl.Core.ProprietaryMocks
{
    public class MockMotionClient : IMotionClient
    {
        private readonly Dictionary<string, MotorSimulator> _motorSimulators = new();
        private System.Timers.Timer? _statusTimer;
        private readonly Stopwatch _stopwatch;
        private long _lastUpdateTicks;
        private EventHandler<StatusMessage>? _statusHandler;

        // public event EventHandler<string>? OnStatusMessageReceived; // Removed from interface

        public MockMotionClient()
        {
            _stopwatch = Stopwatch.StartNew();
            _lastUpdateTicks = _stopwatch.ElapsedTicks;
            
            InitializeSimulators();
            StartStatusBroadcast();
        }

        private void InitializeSimulators()
        {
            // Try to load motors from configuration file
            var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Configuration", "Motors.json");
            
            if (File.Exists(configPath))
            {
                try
                {
                    var json = File.ReadAllText(configPath);
                    var config = JsonConvert.DeserializeObject<MotorsConfig>(json);
                    
                    if (config?.Motors != null)
                    {
                        foreach (var motor in config.Motors.Where(m => m.Enabled))
                        {
                            _motorSimulators[motor.AxisName] = new MotorSimulator(motor.AxisName);
                        }
                    }
                }
                catch
                {
                    // If loading fails, fall back to defaults
                    LoadDefaultMotors();
                }
            }
            else
            {
                // No config file, use defaults
                LoadDefaultMotors();
            }
        }

        private void LoadDefaultMotors()
        {
            _motorSimulators["Axis1"] = new MotorSimulator("Axis1");
            _motorSimulators["Axis2"] = new MotorSimulator("Axis2");
            _motorSimulators["Axis3"] = new MotorSimulator("Axis3");
        }

        private void StartStatusBroadcast()
        {
            _statusTimer = new System.Timers.Timer(200);
            _statusTimer.Elapsed += OnStatusTimerElapsed;
            _statusTimer.AutoReset = true;
            _statusTimer.Start();
        }

        private void OnStatusTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            // Calculate delta time since last update
            long currentTicks = _stopwatch.ElapsedTicks;
            double deltaTime = (currentTicks - _lastUpdateTicks) / (double)Stopwatch.Frequency;
            _lastUpdateTicks = currentTicks;

            // Update all motor simulators
            foreach (var simulator in _motorSimulators.Values)
            {
                simulator.Update(deltaTime);
            }
            
            // Get status from all simulators
            var statusItems = _motorSimulators.Values
                .Select(sim => sim.GetStatus())
                .ToList();

            var mockMessage = new MockStatusMessage
            {
                Status = statusItems,
                Ack = "0",
                MsgType = "MotionStatusMessage"
            };

            _statusHandler?.Invoke(this, mockMessage);
        }

        public AckReply MoveAbsolute(bool execute, double position, double velocity, double acceleration, double deceleration, string axis, double jerk, int bufferMode, int timeoutInMilliseconds, bool options)
        {
            if (_motorSimulators.TryGetValue(axis, out var simulator))
            {
                simulator.MoveAbsolute(position, velocity, acceleration, deceleration);
                return new AckReply { Ack = (AckType)0, Error = string.Empty };
            }
            return new AckReply { Ack = (AckType)(-1), Error = $"Axis {axis} not found" };
        }

        public AckReply MoveRelative(bool execute, double distance, double velocity, double acceleration, double deceleration, string axis, double jerk, int bufferMode, int timeoutInMilliseconds, bool options)
        {
            if (_motorSimulators.TryGetValue(axis, out var simulator))
            {
                simulator.MoveRelative(distance, velocity, acceleration, deceleration);
                return new AckReply { Ack = (AckType)0, Error = string.Empty };
            }
            return new AckReply { Ack = (AckType)(-1), Error = $"Axis {axis} not found" };
        }

        public Task<AckReply> StopAsync(bool execute, double deceleration, double jerk, string axis, int timeoutInMilliseconds, bool options,
            bool optEnableBlendPostion, double optBlendingPosition, bool optIgnorePositionMonitoring,
            bool optEnableStopPositionMonitoring)
        {
            throw new NotImplementedException();
        }

        public AckReply Home(bool execute, string axis, double position, int homingMode, int bufferMode, bool bCalibrationCamera, int timeoutInMilliseconds, bool options, bool optClearPositionLag)
        {
            if (_motorSimulators.TryGetValue(axis, out var simulator))
            {
                simulator.Home(position);
                return new AckReply { Ack = (AckType)0, Error = string.Empty };
            }
            return new AckReply { Ack = (AckType)(-1), Error = $"Axis {axis} not found" };
        }

        public Task<AckReply> HomeAsync(bool execute, string axis, double postion, int homingMode, int bufferMode, bool bCalibrationCamera,
            int timeoutInMilliseconds, bool options, bool optClearPositionLag)
        {
            throw new NotImplementedException();
        }

        public AckReply SyncMoveAbsolute(List<SyncSlaveGearIn> slavesData, double masterPosition, double masterVelocity, double masterAcceleration,
            double masterDeceleration, string axis, double masterJerk, int bufferMode, bool gearOut, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply SyncMoveRelative(List<SyncSlaveGearIn> slavesData, double masterDistance, double masterVelocity, double masterAcceleration,
            double masterDeceleration, string axis, double masterJerk, int bufferMode, bool gearOut, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public MotionGetResponse<double[]> ReadActualPositionAndVelocity(string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply GearIn(List<SyncSlaveGearIn> slavesData, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public Task<AckReply> GearInAsync(List<SyncSlaveGearIn> slavesData, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public MotionGetResponse<double> ReadActualPosition(int timeoutInMilliseconds, string axis)
        {
            throw new NotImplementedException();
        }

        public MotionGetResponse<double> ReadActualVelocity(int timeoutInMilliseconds, string axis)
        {
            throw new NotImplementedException();
        }

        public AckReply SetBatch(List<MotionBatchData> motionCommands, List<IOBatchData> ioCommands, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public bool AddStatusHandler(EventHandler<StatusMessage> handler)
        {
            _statusHandler += handler;
            return true;
        }

        public bool RemoveStatusHandler(EventHandler<StatusMessage> handler)
        {
            _statusHandler -= handler;
            return true;
        }

        public AckReply UpdateSendingStatus(uint frequency, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply StartDetectorTrigger(string axis, double step, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply AbortDetectorTrigger(int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply SetHomeOffset(double homeOffset, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply SetPositiveSWLimit(double value, bool disable, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply SetNegativeSWLimit(double value, bool disable, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public Task<AckReply> PowerInAsync(bool enable, string axis, bool enableNegative, bool enablePositive, double overrideValue,
            int bufferMode, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply Reset(bool execute, string axis, int timeoutInMilliseconds)
        {
            if (_motorSimulators.TryGetValue(axis, out var simulator))
            {
                simulator.Reset();
                return new AckReply { Ack = (AckType)0, Error = string.Empty };
            }
            return new AckReply { Ack = (AckType)(-1), Error = $"Axis {axis} not found" };
        }

        public Task<AckReply> ResetAsync(bool execute, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply SetPosition(bool execute, string axis, double position, bool mode, bool options, bool optClearPositionLag,
            bool optSelectEncoderIndex, ushort optEncoderIndex, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public Task<AckReply> SetPositionAsync(bool execute, string axis, double position, bool mode, bool options, bool optClearPositionLag,
            bool optSelectEncoderIndex, ushort optEncoderIndex, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public MotionGetResponse<T> ReadAxisError<T>(string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public MotionGetResponse<T> GetFunction<T>(string func, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply PowerIn(bool enable, string axis, bool enableNegative, bool enablePositive, double overrideValue, int bufferMode, int timeoutInMilliseconds)
        {
            if (_motorSimulators.TryGetValue(axis, out var simulator))
            {
                if (enable)
                    simulator.Enable();
                else
                    simulator.Disable();
                return new AckReply { Ack = (AckType)0, Error = string.Empty };
            }
            return new AckReply { Ack = (AckType)(-1), Error = $"Axis {axis} not found" };
        }

        public AckReply Stop(bool execute, string axis, int timeoutInMilliseconds)
        {
            if (_motorSimulators.TryGetValue(axis, out var simulator))
            {
                simulator.Stop();
                return new AckReply { Ack = (AckType)0, Error = string.Empty };
            }
            return new AckReply { Ack = (AckType)(-1), Error = $"Axis {axis} not found" };
        }

        public MotionGetResponse<T> ReadStatus<T>(string axis, int timeoutInMilliseconds)
        {
            var statusItems = _motorSimulators.Values
                .Select(sim => sim.GetStatus())
                .ToList();

            var payload = new MotionStatusPayload
            {
                Status = statusItems,
                Ack = "0",
                MsgType = "Status"
            };

            var json = JsonConvert.SerializeObject(payload);
            var result = JsonConvert.DeserializeObject<T>(json);

            // return new MotionGetResponse<T> { Status = result }; // Status property not found
            return new MotionGetResponse<T>(); // Placeholder
        }

        public AckReply GearOut(string slave, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public Task<AckReply> GearOutAsync(string slave, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply MoveAbsolute(bool execute, double position, double velocity, double acceleration, double deceleration,
            string axis, double jerk, int bufferMode, int timeoutInMilliseconds, bool options, bool optEnableBlendPostion,
            double optBlendingPosition, bool optIgnorePositionMonitoring, bool optEnableStopPositionMonitoring)
        {
            throw new NotImplementedException();
        }

        public Task<AckReply> MoveAbsoluteAsync(bool execute, double position, double velocity, double acceleration, double deceleration,
            string axis, double jerk, int bufferMode, int timeoutInMilliseconds, bool options, bool optEnableBlendPostion,
            double optBlendingPosition, bool optIgnorePositionMonitoring, bool optEnableStopPositionMonitoring)
        {
            throw new NotImplementedException();
        }

        public AckReply MoveRelative(bool execute, double distance, double velocity, double acceleration, double deceleration,
            string axis, double jerk, int bufferMode, int timeoutInMilliseconds, bool options, bool optEnableBlendPostion,
            double optBlendingPosition, bool optIgnorePositionMonitoring, bool optEnableStopPositionMonitoring)
        {
            throw new NotImplementedException();
        }

        public Task<AckReply> MoveRelativeAsync(bool execute, double distance, double velocity, double acceleration, double deceleration,
            string axis, double jerk, int bufferMode, int timeoutInMilliseconds, bool options, bool optEnableBlendPostion,
            double optBlendingPosition, bool optIgnorePositionMonitoring, bool optEnableStopPositionMonitoring)
        {
            throw new NotImplementedException();
        }

        public AckReply MoveVelocity(bool execute, double velocity, double acceleration, double deceleration, double jerk, string axis,
            int bufferMode, int direction, int timeoutInMilliseconds, bool options, bool optEnableBlendPostion,
            double optBlendingPosition, bool optIgnorePositionMonitoring, bool optEnableStopPositionMonitoring)
        {
            throw new NotImplementedException();
        }

        public Task<AckReply> MoveVelocityAsync(bool execute, double velocity, double acceleration, double deceleration, double jerk,
            string axis, int bufferMode, int direction, int timeoutInMilliseconds, bool options, bool optEnableBlendPostion,
            double optBlendingPosition, bool optIgnorePositionMonitoring, bool optEnableStopPositionMonitoring)
        {
            throw new NotImplementedException();
        }

        public AckReply Halt(bool execute, double deceleration, double jerk, string axis, int bufferMode, int timeoutInMilliseconds,
            bool options, bool optEnableBlendPostion, double optBlendingPosition, bool optIgnorePositionMonitoring,
            bool optEnableStopPositionMonitoring)
        {
            throw new NotImplementedException();
        }

        public Task<AckReply> HaltAsync(bool execute, double deceleration, double jerk, string axis, int bufferMode, int timeoutInMilliseconds,
            bool options, bool optEnableBlendPostion, double optBlendingPosition, bool optIgnorePositionMonitoring,
            bool optEnableStopPositionMonitoring)
        {
            throw new NotImplementedException();
        }

        public AckReply Stop(bool execute, double deceleration, double jerk, string axis, int timeoutInMilliseconds, bool options,
            bool optEnableBlendPostion, double optBlendingPosition, bool optIgnorePositionMonitoring,
            bool optEnableStopPositionMonitoring)
        {
             if (_motorSimulators.TryGetValue(axis, out var simulator))
            {
                simulator.Stop();
                return new AckReply { Ack = (AckType)0, Error = string.Empty };
            }
            return new AckReply { Ack = (AckType)(-1), Error = $"Axis {axis} not found" };
        }

        public T GetCachedStatus<T>()
        {
            throw new NotImplementedException();
        }

        bool IMotionClient.Init(IClientProtocol clientProtocol, string module, ClientMode mode)
        {
            throw new NotImplementedException();
        }

        void IMotionClient.Close()
        {
            _statusTimer?.Stop();
            _statusTimer?.Dispose();
            _statusTimer = null;
        }

        IClientProtocol IMotionClient.GetClientProtocol()
        {
            throw new NotImplementedException();
        }

        public AckReply SetFunction(object value, string func, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public AckReply SetConfigFunction(object value, string func, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        public Task<AckReply> SetFunctionAsync(object value, string func, string axis, int timeoutInMilliseconds)
        {
            throw new NotImplementedException();
        }

        bool IBaseClient.Init(IClientProtocol clientProtocol, string module, ClientMode mode)
        {
            throw new NotImplementedException();
        }

        void IBaseClient.Close()
        {
            throw new NotImplementedException();
        }

        IClientProtocol IBaseClient.GetClientProtocol()
        {
            throw new NotImplementedException();
        }
    }

    public class MockStatusMessage : StatusMessage
    {
        public List<AxisStatusItem> Status { get; set; } = new();
        public string Ack { get; set; } = "0";
        public new string MsgType { get; set; } = "MotionStatusMessage";
    }
}
