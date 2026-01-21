# Industrial Motion Control Solution

[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/WPF-Windows-blue)](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

A complete .NET 8 multi-project solution for Industrial Motion Control Dashboard with strict separation between backend logic and UI presentation layers.

**Repository**: [https://github.com/AmitJoYo/PLCMotionControl](https://github.com/AmitJoYo/PLCMotionControl)

## 🏗️ Architecture

### Project Structure

```
MotionControl.sln
├── MotionControl.Core (Class Library - .NET 8)
│   ├── ProprietaryMocks/          # Mock implementations of proprietary DLLs
│   │   ├── Interfaces.cs          # IMotionClient, IBaseClient, ClientsManager mocks
│   │   └── MockMotionClient.cs    # Functional mock for testing without hardware
│   ├── Models/                    # Data Transfer Objects
│   │   ├── AxisStatusItem.cs      # Axis status data model
│   │   ├── MotionStatusPayload.cs # Status response wrapper
│   │   └── ModuleConfig.cs        # Configuration model
│   ├── Services/                  # Business Logic Layer
│   │   └── MotionServiceController.cs  # Main service API
│   └── Configuration/
│       └── SupportedModules.json  # Module configuration
│
└── MotionControl.Desktop (WPF Application - .NET 8)
    ├── ViewModels/                # MVVM ViewModels
    │   ├── MainViewModel.cs       # Main window logic
    │   └── MotorViewModel.cs      # Individual motor card logic
    ├── Views/                     # XAML Views
    │   └── ConfigurationWindow.xaml  # Module configuration editor
    ├── Styles/                    # UI Styling
    │   └── MotorCardStyles.xaml   # Reusable styles
    ├── MainWindow.xaml            # Main dashboard UI
    └── App.xaml                   # Application startup & DI
```

## 🎯 Features

### Backend (MotionControl.Core)

- **Proprietary DLL Abstraction**: Mock interfaces for `IMotionClient` and `ClientsManager`
- **Event-Driven Updates**: Subscribes to hardware status message events
- **Event-Driven Architecture**: Status updates via events for loose coupling
- **Motor Management**: Add/Remove motors dynamically
- **Configuration Management**: JSON-based module configuration with hot-reload support
- **Simulation Mode**: Toggle between Mock Client and Real Hardware via `Motors.json`
- **Bulk Operations**: Multi-axis commands (Enable, Disable, Home, Reset, Move, Stop)
- **Error Handling**: Comprehensive logging and error propagation

### Frontend (MotionControl.Desktop)

- **MVVM Pattern**: Using `CommunityToolkit.Mvvm` with source generators
- **Dependency Injection**: Microsoft.Extensions.DependencyInjection
- **Visual Feedback**:
  - 🟢 **Green Border**: Motor is homed and ready
  - 🔵 **Blue Border**: Motor is moving
  - 🔴 **Red Background**: Motor has an error
  - 🔘 **Highlight**: Motor is selected
- **Real-time Dashboard**: Live position, velocity, and state updates
- **MQTT Logging**: View raw MQTT messages from the PLC in real-time
- **Click-to-Select**: Interactive motor cards with checkbox selection
- **Control Panel**: 
  - Target parameters (Position, Velocity, Acceleration, Deceleration)
  - Power control (Enable/Disable)
  - Motion commands (Home, Move Absolute, Move Relative, Stop, Reset)
- **Configuration Editor**: Form-based JSON editor for module configuration
- **Motor Configuration**: Manage motor list and simulation mode

## 🚀 Getting Started

### Prerequisites

- .NET 8 SDK
- Visual Studio 2022 or later (or any IDE supporting .NET 8)
- Windows OS (for WPF)
- Mosquitto MQTT Broker (for Real Hardware Mode)

### Building the Solution

```powershell
# Restore dependencies
dotnet restore MotionControl.sln

# Build the solution
dotnet build MotionControl.sln --configuration Release

# Run the desktop application
dotnet run --project MotionControl.Desktop
```

### Running from Visual Studio

1. Open `MotionControl.sln` in Visual Studio
2. Set `MotionControl.Desktop` as the startup project
3. Press F5 to run

## 📊 Usage

### 1. Initialize the Application

On startup, the application:
- Loads configuration from `Configuration/SupportedModules.json`
- Checks `Configuration/Motors.json` for Simulation Mode
- Initializes the motion service controller
- If in Simulation Mode: Adds configured motors or defaults
- If in Real Hardware Mode: Connects to MQTT and waits for auto-discovery
- Subscribes to status message events from hardware

### 2. Select Motors

- Click on motor cards to select them (or use checkboxes)
- Use "Select All" / "Deselect All" buttons in the left panel
- Selected motors will be highlighted in blue

### 3. Control Motors

**Power Control:**
- **Enable**: Power on the selected motors
- **Disable**: Power off the selected motors

**Motion Commands:**
- **Home**: Execute homing sequence
- **Move Absolute**: Move to target position
- **Move Relative**: Move by relative distance
- **Stop**: Emergency stop
- **Reset**: Clear error states

### 4. Configure Modules & Motors

- Click "Configure Modules" to edit connection settings
- Click "Configure Motors" to manage the motor list and toggle Simulation Mode
- See [MQTT_SETUP.md](MQTT_SETUP.md) for detailed Real Hardware setup instructions

## 🔧 Configuration

### SupportedModules.json Structure

```json
{
  "PLC": [
    {
      "ClientType": "MotionClient.MotionClient,MotionClient",
      "Protocol": "MQTTClient.MQTTProtocol, MQTTClient",
      "ConnectionInfo": [
        "localhost",
        1883,
        "PLC"
      ],
      "Mode": "Slave"
    }
  ]
}
```

### Motors.json Structure

```json
{
  "SimulationMode": true,
  "Motors": [
    {
      "AxisName": "Axis1",
      "Enabled": true
    }
  ]
}
```

## 🧪 Testing with Mock Client

The solution includes a `MockMotionClient` that simulates axis behavior:
- Responds to all motion commands
- Simulates movement with position interpolation
- Tracks axis states (Homed, Moving, Error, Operational)
- Returns realistic status updates

This allows full UI testing without physical hardware.

## 🔌 Integrating Real Hardware

To use real proprietary DLLs and MQTT:

1. Install and configure Mosquitto (see [MQTT_SETUP.md](MQTT_SETUP.md))
2. Set `SimulationMode` to `false` in `Configuration/Motors.json` (or via UI)
3. Ensure `SupportedModules.json` points to your MQTT broker
4. Run the application - motors will be auto-discovered from PLC status messages

## 📦 NuGet Packages

### MotionControl.Core
- `Microsoft.Extensions.Logging.Abstractions` (8.0.0)
- `Newtonsoft.Json` (13.0.3)

### MotionControl.Desktop
- `CommunityToolkit.Mvvm` (8.2.2)
- `Microsoft.Extensions.DependencyInjection` (8.0.0)
- `Microsoft.Extensions.Logging` (8.0.0)
- `Microsoft.Extensions.Logging.Debug` (8.0.0)

## 📝 Key Design Decisions

1. **Separation of Concerns**: Core library has zero UI dependencies
2. **Async/Await**: All service methods are async for non-blocking UI
3. **Event-Driven Updates**: Polling results pushed via events to avoid tight coupling
4. **Mock First**: Complete mock implementation for development without hardware
5. **MVVM Pattern**: Clean separation between UI and business logic
6. **Bulk Operations**: Multi-axis commands accept `List<string>` for flexibility

## 🛠️ Future Enhancements

- [ ] Add real-time charting for position/velocity trends
- [ ] Implement axis configuration persistence (per-motor settings)
- [ ] Add user authentication and access control
- [ ] Implement command history and replay
- [ ] Add support for custom motion profiles
- [ ] Export status logs to CSV/Excel

## 📄 License

This is a proprietary solution for industrial motion control applications.

## 👥 Support

For questions or issues, please contact the development team.
