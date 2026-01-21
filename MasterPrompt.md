# Master Prompt: Industrial Motion Control Solution

## Role

Act as a Senior .NET Systems Architect and WPF Developer.

## Objective

Generate a complete **.NET 8 Multi-Project Solution** for an Industrial Motion Control Dashboard.
The solution must strictly separate the **Backend Logic (Service Layer)** from the **UI (Presentation Layer)** to allow the backend to be used as a standalone service DLL in the future.

## Architecture

### 1. Project Structure

Create a solution with two distinct projects:

1.  **`MotionControl.Core`** (Class Library - .NET 8 or .NET Standard 2.0 compatible):
      * Contains the "Driver" logic, Configuration management, and wrappers for the proprietary DLLs.
      * **Crucial:** This project must not have any UI dependencies.
2.  **`MotionControl.Desktop`** (WPF Application - .NET 8):
      * The User Interface using **MVVM** (CommunityToolkit.Mvvm).
      * References `MotionControl.Core`.


## Part 1: `MotionControl.Core` Requirements

### A. Proprietary Library Mocks

I do not have access to the physical proprietary DLLs yet. You must generate **Mock Interfaces and Classes** in a folder named `ProprietaryMocks`. These must mimic the signatures exactly so the code compiles.

**1. Namespace: `Framework.ClientsInterfaces.net20`**

```csharp
namespace Framework.ClientsInterfaces.net20
{
    public class AckReply { public int Ack { get; set; } public string Error { get; set; } }

    public class MotionGetResponse<T> { public T Status { get; set; } }

    public interface IBaseClient { }

    public interface IMotionClient : IBaseClient
    {
        // Exact signatures required based on API.md
        AckReply MoveAbsolute(bool execute, double position, double velocity, double acceleration, double deceleration, string axis, double jerk, int bufferMode, int timeoutInMilliseconds, bool options);
        AckReply MoveRelative(bool execute, double distance, double velocity, double acceleration, double deceleration, string axis, double jerk, int bufferMode, int timeoutInMilliseconds, bool options);
        AckReply Home(bool execute, string axis, double position, int homingMode, int bufferMode, bool bCalibrationCamera, int timeoutInMilliseconds, bool options, bool optClearPositionLag);
        AckReply Reset(bool execute, string axis, int timeoutInMilliseconds);
        AckReply PowerIn(bool enable, string axis, bool enableNegative, bool enablePositive, double overrideValue, int bufferMode, int timeoutInMilliseconds);
        
        // Polling Status: T will be replaced by our specific payload model
        MotionGetResponse<T> ReadStatus<T>(string axis, int timeoutInMilliseconds);
    }
}
```

**2. Namespace: `Framework.ClientsManager.net20`**

```csharp
namespace Framework.ClientsManager.net20
{
    public class ClientsManager
    {
        public ClientsManager(string clientName) { }
        // Mimic the factory pattern
        public virtual T GetClient<T>(string module) where T : Framework.ClientsInterfaces.net20.IBaseClient { return default(T); }
    }
}
```

### B. Data Models (DTOs)

Create a `Models` folder. Based on the JSON payloads used by the hardware, define:

**1. `MotionStatusPayload`** (Used to deserialize `ReadStatus<T>`)

  * Property: `List<AxisStatusItem> Status { get; set; }`
  * Property: `string Ack { get; set; }`
  * Property: `string MsgType { get; set; }`

**2. `AxisStatusItem`**

  * Map these specific JSON fields to C# properties:
      * `string AxisName`
      * `bool Error`, `int ErrorID`, `bool ErrorStop`
      * `double Position`, `double Velocity`, `double PositionTarget`
      * `bool Moving`, `bool StandStill`, `bool Homed`, `bool Disabled`, `bool Operational`
      * `int MotionState`
      * `double homeOffset`

**3. `ModuleConfig`**

  * Map the `SupportedModules.json` structure:
      * Key: `string ModuleName`
      * Value: `List<ModuleConnectionSettings>` (Properties: `ClientType`, `ConnectionInfo` array, etc.)

### C. Service Logic (`MotionServiceController.cs`)

Create a controller class that acts as the API surface for the UI.

1.  **Initialization:**
      * Load `SupportedModules.json`.
      * Initialize `ClientsManager("MotionApp")`.
      * Retrieve the `IMotionClient`.
2.  **Motor Management:**
      * Methods to `AddMotor` and `RemoveMotor` which update the JSON config and reload.
3.  **The Polling Loop:**
      * Implement a background timer (200ms interval).
      * Call `ReadStatus<MotionStatusPayload>` via the `IMotionClient`.
      * **Logic:** The API returns status for *all* axes. Filter this list against the user's currently configured/active motors.
      * **Events:** Fire an event `OnMotionStatusUpdated(List<AxisStatusItem>)` for the UI to consume.
4.  **Control Methods:**
      * Implement `MoveAbs`, `MoveRel`, `Home`, `Enable`, `Disable`, `Reset`, `Stop`.
      * **Signature:** These should accept a `List<string> axisNames` to support bulk operations (multi-select).

-----

## Part 2: `MotionControl.Desktop` Requirements

### A. Tech Stack

  * **Framework:** .NET 8 WPF
  * **MVVM:** `CommunityToolkit.Mvvm` (Source Generators preferred)
  * **DI:** `Microsoft.Extensions.DependencyInjection`

### B. User Interface Design

1.  **Main Window Layout:**
      * **Left (Configuration):** A list of available motors. Button to "Configure Modules" (opens a dialog to edit `SupportedModules.json` raw or via form).
      * **Center (Dashboard):** A `ItemsControl` or `DataGrid` bound to `ObservableCollection<MotorViewModel>`.
          * **Motor Card:** Visually display `AxisName`, `Position` (Large text), `Velocity`, and `State`.
          * **Visual Feedback:** Green border if `Homed`, Red background if `Error`, Blue border if `Moving`.
      * **Right (Control Panel):**
          * **Target Inputs:** `Position`, `Velocity`, `Acc/Dec`.
          * **Action Buttons:** `Enable`, `Disable`, `Home`, `Reset`, `Move Abs`, `Move Rel`, `Stop`.
          * **Logic:** These buttons only affect the motors currently **Checked/Selected** in the Center/Left panel.

### C. ViewModel Logic

1.  **`MainViewModel`:**
      * Injects `MotionServiceController`.
      * Subscribes to `OnMotionStatusUpdated` to update the `ObservableCollection` on the UI thread (`Application.Current.Dispatcher`).
      * RelayCommands for all buttons, delegating to the Service Layer.

-----

## Deliverables

Generate the code for the following files:

1.  **Solution Structure:** Explanation of folders.
2.  **`MotionControl.Core/ProprietaryMocks/Interfaces.cs`** (The mock code).
3.  **`MotionControl.Core/Models/AxisStatusItem.cs`** (The DTO).
4.  **`MotionControl.Core/Services/MotionServiceController.cs`** (The logic).
5.  **`MotionControl.Desktop/ViewModels/MainViewModel.cs`** (The UI Logic).
6.  **`MotionControl.Desktop/MainWindow.xaml`** (The UI Layout).
