# Quick Start Guide

## 🚀 Running the Application

### Option 1: Using dotnet CLI
```powershell
dotnet run --project MotionControl.Desktop
```

### Option 2: Using Visual Studio
1. Open `MotionControl.sln`
2. Press `F5` or click "Start"

### Option 3: Running the Executable
```powershell
.\MotionControl.Desktop\bin\Debug\net8.0-windows\MotionControl.Desktop.exe
```

## 📋 First Time Setup

No additional setup required! The application:
- ✅ Automatically creates default configuration
- ✅ Uses mock motors (Axis1, Axis2, Axis3) for testing
- ✅ Starts polling immediately

## 🎮 Basic Operations

### 1️⃣ Select a Motor
- Click on a motor card in the center panel
- Check the checkbox in the top-right corner
- The card will highlight in **blue** when selected

### 2️⃣ Enable a Motor
1. Select one or more motors
2. Click **"Enable"** in the right control panel
3. Wait for status to change to "Ready"

### 3️⃣ Home a Motor
1. Ensure motor is enabled
2. Click **"Home"** button
3. Card border turns **green** when homed

### 4️⃣ Move to Position
1. Select homed motor(s)
2. Enter target position (e.g., `100`)
3. Set velocity (e.g., `50`)
4. Click **"Move Absolute"**
5. Watch position update in real-time

### 5️⃣ Stop Motion
- Click **"Stop"** button anytime to halt motion

## 🎨 Visual Indicators

| Indicator | Meaning |
|-----------|---------|
| 🟢 Green Border | Motor is homed and ready |
| 🔵 Blue Border | Motor is currently moving |
| 🔴 Red Background | Motor has an error |
| 🔘 Blue Highlight | Motor is selected |
| ⚫ Gray | Motor is disabled |

## 🔧 Testing Without Hardware

The application includes a **fully functional mock client**:
- ✅ Simulates realistic motion
- ✅ Responds to all commands
- ✅ Updates position/velocity
- ✅ No external dependencies

Perfect for:
- Learning the interface
- Testing workflows
- Development without hardware access

## ⚡ Common Workflows

### Quick Test Cycle
```
1. Start Application
2. Click "Enable" with all motors selected
3. Click "Home" with all motors selected
4. Enter position "50" and click "Move Absolute"
5. Watch motors move to target
6. Enter distance "10" and click "Move Relative"
7. Click "Stop" to halt motion
```

### Bulk Operations
```
1. Click "Select All" in left panel
2. Click "Enable" - enables all motors at once
3. Click "Home" - homes all motors simultaneously
4. Enter position and "Move Absolute" - coordinated motion
```

### Error Recovery
```
1. If motor shows error (red background):
2. Select the motor
3. Click "Reset"
4. Click "Enable"
5. Resume operations
```

## 🔄 Updating Configuration

### Method 1: Via UI
1. Click **"Configure Modules"** in top menu
2. Edit JSON in the dialog
3. Click **"Save"**
4. Restart application

### Method 2: Manual Edit
1. Navigate to: `MotionControl.Desktop\bin\Debug\net8.0-windows\Configuration\`
2. Edit `SupportedModules.json`
3. Restart application

## 📊 Understanding the UI

### Left Panel - Motor Selection
- Shows total motor count
- Quick select/deselect all buttons
- Selection counter

### Center Panel - Motor Dashboard
- Live motor status cards
- Position (large display)
- Velocity, target, state
- Color-coded status indicators

### Right Panel - Control Panel
**Target Parameters Section:**
- Position: Absolute target position
- Velocity: Movement speed
- Acceleration/Deceleration: Ramp rates
- Relative Distance: For incremental moves

**Power Control Section:**
- Enable: Power on motors
- Disable: Power off motors

**Motion Commands Section:**
- Home: Execute homing sequence
- Move Absolute: Move to target position
- Move Relative: Move by distance
- Stop: Emergency stop
- Reset: Clear errors

### Bottom Status Bar
- Shows current system status
- Displays command feedback
- Error messages appear here

## 🐛 Troubleshooting

### Application won't start
```powershell
# Check .NET 8 is installed
dotnet --version

# Should show 8.x.x
```

### Configuration error
```powershell
# Delete configuration and restart (will regenerate)
Remove-Item "MotionControl.Desktop\bin\Debug\net8.0-windows\Configuration\SupportedModules.json"
```

### Motor not responding
1. Check motor is selected (checkbox)
2. Verify motor is enabled (not gray)
3. Check status message for errors
4. Try Reset command

### Can't move motor
- Ensure motor is **Enabled** first
- Ensure motor is **Homed** (green border)
- Check for error state (red background)

## 🎯 Next Steps

1. **Learn the Mock Behavior**: Experiment with all commands
2. **Test Bulk Operations**: Select multiple motors
3. **Explore Configuration**: Open the module editor
4. **Read Documentation**: Check `README.md` for details
5. **Review Architecture**: See `PROJECT_STRUCTURE.md`

## 💡 Tips & Tricks

- **Keyboard Focus**: Tab through input fields for quick parameter changes
- **Multi-Select**: Use checkboxes or click motor cards to select multiple
- **Live Updates**: Position updates in real-time (event-driven)
- **Relative Moves**: Useful for incremental adjustments
- **Status Bar**: Always check bottom status bar for command feedback

## 🔗 Additional Resources

- **Full Documentation**: `README.md`
- **Architecture Details**: `PROJECT_STRUCTURE.md`
- **Original Requirements**: `MasterPrompt.md`

## 📞 Getting Help

If you encounter issues:
1. Check the status bar message
2. Review the troubleshooting section above
3. Verify configuration JSON is valid
4. Check application logs (if logging enabled)

---

**Ready to start?** Run the application and click "Enable" then "Home" on Axis1! 🚀
