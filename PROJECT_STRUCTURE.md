# Project Structure Documentation

## Complete File Tree

```
D:\DEV\PLCMotionControl\
│
├── MotionControl.sln                          # Visual Studio Solution File
├── README.md                                   # User documentation
├── PROJECT_STRUCTURE.md                        # This file - structure documentation
├── MasterPrompt.md                             # Original requirements specification
│
├── MotionControl.Core\                         # Backend Service Library (.NET 8)
│   ├── MotionControl.Core.csproj              # Project file with NuGet references
│   │
│   ├── ProprietaryMocks\                      # Mock implementations of proprietary DLLs
│   │   ├── Interfaces.cs                      # Mock interfaces (IMotionClient, IBaseClient, ClientsManager)
│   │   └── MockMotionClient.cs                # Functional mock client for testing
│   │
│   ├── Models\                                # Data Transfer Objects (DTOs)
│   │   ├── AxisStatusItem.cs                  # Axis status data model
│   │   ├── MotionStatusPayload.cs             # Status response wrapper
│   │   └── ModuleConfig.cs                    # Configuration models
│   │
│   ├── Services\                              # Business Logic Layer
│   │   └── MotionServiceController.cs         # Main service API & controller
│   │
│   └── Configuration\                         # Configuration files
│       └── SupportedModules.json              # Module configuration (auto-copied to output)
│
└── MotionControl.Desktop\                     # WPF Application (.NET 8)
    ├── MotionControl.Desktop.csproj           # Project file with WPF & MVVM packages
    │
    ├── App.xaml                               # Application definition
    ├── App.xaml.cs                            # Application startup & DI configuration
    ├── MainWindow.xaml                        # Main dashboard UI
    ├── MainWindow.xaml.cs                     # Main window code-behind
    │
    ├── ViewModels\                            # MVVM ViewModels
    │   ├── MainViewModel.cs                   # Main window business logic
    │   └── MotorViewModel.cs                  # Individual motor card logic
    │
    ├── Views\                                 # Additional XAML Views
    │   ├── ConfigurationWindow.xaml           # Module configuration editor UI
    │   └── ConfigurationWindow.xaml.cs        # Configuration editor logic
    │
    └── Styles\                                # UI Styling Resources
        └── MotorCardStyles.xaml               # Reusable styles for motor cards & controls
```

## File Descriptions

### Root Level

| File | Purpose |
|------|---------|
| `MotionControl.sln` | Visual Studio solution file containing both projects |
| `README.md` | User-facing documentation with usage instructions |
| `PROJECT_STRUCTURE.md` | This file - technical structure documentation |
| `MQTT_SETUP.md` | Instructions for setting up MQTT broker and real hardware connection |
| `MasterPrompt.md` | Original requirements specification |

### MotionControl.Core (Backend Library)

#### Project Configuration
- **MotionControl.Core.csproj**: .NET 8 class library
  - `Microsoft.Extensions.Logging.Abstractions` - Logging infrastructure
  - `Newtonsoft.Json` - JSON serialization

#### ProprietaryMocks/
Mock implementations of proprietary DLLs to enable development without physical hardware.

| File | Contents | Purpose |
|------|----------|---------|
| `Interfaces.cs` | `IBaseClient`, `IMotionClient`, `AckReply`, `MotionGetResponse<T>`, `ClientsManager` | Mock interfaces matching proprietary API signatures |
| `MockMotionClient.cs` | `MockMotionClient` class | Functional mock with simulated axis behavior for testing |

#### Simulator/
Simulation logic for testing without hardware.

| File | Contents | Purpose |
|------|----------|---------|
| `MotorSimulator.cs` | `MotorSimulator` class | Simulates physics and state for a single motor |

#### Models/
Data Transfer Objects (DTOs) for API communication.

| File | Contents | Purpose |
|------|----------|---------|
| `AxisStatusItem.cs` | Motor status properties | Individual axis state (position, velocity, errors, etc.) |
| `MotionStatusPayload.cs` | Status response wrapper | Container for multiple axis statuses |
| `ModuleConfig.cs` | Configuration models | Structure for SupportedModules.json |
| `MotorConfig.cs` | Motor configuration models | Structure for Motors.json |

#### Services/
Business logic layer - the main API surface.

| File | Contents | Purpose |
|------|----------|---------|
| `MotionServiceController.cs` | Service controller class | Main API: initialization, polling, motor management, motion commands |

**Key Responsibilities:**
- Load/save configuration from JSON
- Initialize ClientsManager and IMotionClient
- Handle Simulation vs Real Hardware modes
- Fire events for status updates and MQTT messages
- Execute motion commands (Enable, Disable, Home, Move, Stop, Reset)
- Support bulk operations on multiple axes

#### Configuration/
Runtime configuration files.

| File | Format | Purpose |
|------|--------|---------|
| `SupportedModules.json` | JSON | Module connection settings (automatically copied to output directory) |
| `Motors.json` | JSON | Motor configuration and Simulation Mode setting |

### MotionControl.Desktop (WPF Application)

#### Project Configuration
- **MotionControl.Desktop.csproj**: .NET 8 WPF application
  - `CommunityToolkit.Mvvm` - MVVM framework with source generators
  - `Microsoft.Extensions.DependencyInjection` - Dependency injection
  - `Microsoft.Extensions.Logging` - Logging infrastructure
  - References `MotionControl.Core` project

#### Application Root
| File | Purpose |
|------|---------|
| `App.xaml` | Application resources and startup configuration |
| `App.xaml.cs` | DI container setup, service registration, application lifecycle |
| `MainWindow.xaml` | Main dashboard layout with 3-column design |
| `MainWindow.xaml.cs` | Minimal code-behind (DI injection only) |

#### ViewModels/
MVVM ViewModels using CommunityToolkit.Mvvm source generators.

| File | Contents | Purpose |
|------|----------|---------|
| `MainViewModel.cs` | Dashboard logic | Manages motor collection, commands, status updates, MQTT logging |
| `MotorViewModel.cs` | Individual motor state | Represents single axis with UI bindings |

**MainViewModel Responsibilities:**
- Subscribe to service events
- Update ObservableCollection on UI thread
- Relay commands to service layer
- Handle multi-selection logic
- Manage application logs and MQTT message logs

#### Views/
Additional windows and dialogs.

| File | Purpose |
|------|---------|
| `ConfigurationWindow.xaml` | JSON configuration editor UI |
| `ConfigurationWindow.xaml.cs` | Load/save configuration logic with validation |
| `MotorsConfigWindow.xaml` | Motor configuration editor UI |
| `MotorsConfigWindow.xaml.cs` | Logic for managing motor list and simulation mode |
| `AddMotorDialog.xaml` | Dialog for adding a new motor |
| `AddMotorDialog.xaml.cs` | Logic for adding a new motor |

#### Styles/
Reusable XAML styling resources.

| File | Contents | Purpose |
|------|----------|---------|
| `MotorCardStyles.xaml` | Motor card, button, input styles | Visual feedback rules (colors, borders) based on motor state |

## Data Flow

### 1. Initialization Flow
```
App.xaml.cs (Startup)
  ↓
Configure DI Services
  ↓
Create MainViewModel
  ↓
Inject MotionServiceController
  ↓
MotionServiceController.InitializeAsync()
  ↓
Load SupportedModules.json
  ↓
Initialize ClientsManager
  ↓
Get IMotionClient (MockMotionClient)
  ↓
Start 200ms Polling Timer
```

### 2. Status Update Flow
```
Hardware/PLC Sends Status Message
  ↓
IMotionClient.OnStatusMessageReceived Event
  ↓
MotionServiceController.OnStatusMessageReceived()
  ↓
Parse JSON to MotionStatusPayload
  ↓
Filter by Active Motors
  ↓
Fire OnMotionStatusUpdated Event
  ↓
MainViewModel.OnMotionStatusUpdated()
  ↓
Application.Current.Dispatcher.Invoke()
  ↓
Update ObservableCollection<MotorViewModel>
  ↓
WPF Data Binding Updates UI
```

### 3. Command Execution Flow
```
User Clicks Button
  ↓
RelayCommand (e.g., MoveAbsoluteCommand)
  ↓
MainViewModel.MoveAbsoluteAsync()
  ↓
Get Selected Axis Names
  ↓
MotionServiceController.MoveAbsoluteAsync(List<string>)
  ↓
Loop Through Axes
  ↓
IMotionClient.MoveAbsolute() for Each
  ↓
Return Success/Failure
  ↓
Update Status Message in UI
```

## Design Patterns Used

### 1. **MVVM (Model-View-ViewModel)**
- **Model**: `MotionControl.Core.Models.*`
- **View**: `*.xaml` files
- **ViewModel**: `*ViewModel.cs` files
- **Benefits**: Testability, separation of concerns, data binding

### 2. **Dependency Injection**
- **Container**: `Microsoft.Extensions.DependencyInjection`
- **Registered Services**: 
  - `MotionServiceController` (Singleton)
  - `MainViewModel` (Singleton)
  - `MainWindow` (Transient)

### 3. **Event-Driven Architecture**
- **Service Events**: `OnMotionStatusUpdated`, `OnError`
- **Benefits**: Loose coupling, reactive updates

### 4. **Repository Pattern (Configuration)**
- **Service**: `MotionServiceController`
- **Data Source**: `SupportedModules.json`
- **Methods**: `LoadConfigurationAsync()`, `SaveConfigurationAsync()`

### 5. **Mock Object Pattern**
- **Interface**: `IMotionClient`
- **Real Implementation**: (Proprietary DLL - not included)
- **Mock Implementation**: `MockMotionClient`
- **Benefits**: Development without hardware, automated testing

## Build Output Structure

After building, the output directory structure:

```
MotionControl.Desktop\bin\Debug\net8.0-windows\
├── MotionControl.Desktop.exe
├── MotionControl.Desktop.dll
├── MotionControl.Core.dll
├── Configuration\
│   └── SupportedModules.json      # Auto-copied from Core project
└── [NuGet package DLLs]
```

## Extension Points

### Adding New Motor Commands
1. Add method to `IMotionClient` interface in `Interfaces.cs`
2. Implement in `MockMotionClient.cs`
3. Add public async method in `MotionServiceController.cs`
4. Add `RelayCommand` in `MainViewModel.cs`
5. Add button in `MainWindow.xaml`

### Adding New Status Fields
1. Add property to `AxisStatusItem.cs`
2. Add property to `MotorViewModel.cs`
3. Update UI binding in `MainWindow.xaml`

### Custom Motor Card Styling
1. Add/modify styles in `MotorCardStyles.xaml`
2. Use DataTriggers for conditional formatting

## Configuration Schema

### SupportedModules.json
```json
{
  "ModuleName": [
    {
      "ClientType": "string",      // Client implementation class
      "Protocol": "string",         // Protocol implementation
      "ConnectionInfo": [           // Array of connection parameters
        "string | number"
      ],
      "Mode": "string",             // Operation mode
      "Maintenance": "string?"      // Optional maintenance client
    }
  ]
}
```

## Testing Strategy

### Without Hardware
- Use `MockMotionClient` (default configuration)
- Simulates realistic axis behavior
- No external dependencies required

### With Real Hardware
1. Replace `MockMotionClient` instantiation in `MotionServiceController.cs`
2. Use `_clientsManager.GetClient<IMotionClient>("ModuleName")`
3. Update `SupportedModules.json` with real connection parameters
4. Reference actual proprietary DLLs instead of mocks

## Performance Considerations

- **Status Updates**: Event-driven (no polling timer)
- **UI Thread Marshaling**: `Application.Current.Dispatcher.Invoke()` for thread safety
- **Bulk Operations**: Commands accept `List<string>` to minimize round-trips
- **Event Throttling**: Status updates are filtered by active motors to reduce noise

## Security Considerations

- Configuration file is plain JSON (no encryption)
- No authentication/authorization implemented (single-user desktop app)
- Add security layer for multi-user or networked deployments

## Future Integration Notes

### Replacing Mocks with Real DLLs
Location: `MotionControl.Core\ProprietaryMocks\`

**Current (Mock)**:
```csharp
_motionClient = new MockMotionClient();
```

**Production (Real)**:
```csharp
_motionClient = _clientsManager?.GetClient<IMotionClient>("PLC");
```

Update references:
- Remove/exclude `ProprietaryMocks` folder
- Add references to real DLLs in `.csproj`
- Update namespaces as needed
