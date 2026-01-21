# Simulation Mode Control

## 🎮 How to Enable/Disable the Simulator

### **Quick Toggle:**

Edit the file: `Configuration/Motors.json`

```json
{
  "SimulationMode": true,    ← Change this!
  "Motors": [...]
}
```

- **`true`** = Simulation Mode (MockMotionClient) ✅ Default
- **`false`** = Real Hardware Mode (connects to PLC)

---

## 🔧 **Simulation Mode (Default)**

**When:** `"SimulationMode": true`

**What happens:**
- Uses `MockMotionClient` (built-in simulator)
- Creates virtual motors with physics
- No real hardware needed
- Perfect for testing, training, development

**Features:**
- ✅ Realistic motion physics (acceleration/deceleration)
- ✅ Position updates every 200ms
- ✅ Error simulation (can't move without Enable/Home)
- ✅ Works 100% offline

---

## 🏭 **Real Hardware Mode**

**When:** `"SimulationMode": false`

**What happens:**
- Uses `ClientsManager.GetClient<IMotionClient>("PLC")`
- Connects to real PLC/motion controller
- Reads from `SupportedModules.json` for connection info
- Requires actual hardware to be connected

**Requirements:**
1. ✅ Real proprietary DLL files in place (not mocks)
2. ✅ `SupportedModules.json` configured with correct connection parameters
3. ✅ PLC/hardware powered on and accessible
4. ✅ Network connection (if using MQTT/TCP)

---

## 📋 **Step-by-Step: Switch to Real Hardware**

### **1. Update Motors.json**

File: `Configuration/Motors.json`

```json
{
  "SimulationMode": false,    ← Set to false
  "Motors": [
    {
      "AxisName": "RealAxis1",
      "Description": "Physical X-Axis",
      "Enabled": true
    }
  ]
}
```

### **2. Configure SupportedModules.json**

File: `Configuration/SupportedModules.json`

```json
{
  "PLC": [
    {
      "ClientType": "MotionClient.MotionClient,MotionClient",
      "Protocol": "MQTTClient.MQTTProtocol, MQTTClient",
      "ConnectionInfo": [
        "192.168.1.100",    ← Your PLC IP
        1883,               ← MQTT Port
        "PLC"               ← Client Name
      ],
      "Mode": "Slave"
    }
  ]
}
```

### **3. Replace Mock DLLs with Real Ones**

Copy your actual proprietary DLLs to the output directory:
- `MotionClient.dll`
- `MQTTClient.dll`
- `IOClient.dll`
- etc.

### **4. Restart Application**

The app will now connect to real hardware!

---

## 🔍 **How to Check Which Mode is Active**

### **Check the Logs:**

When the app starts, look for this message:

**Simulation Mode:**
```
Running in SIMULATION mode (MockMotionClient)
```

**Real Hardware Mode:**
```
Running in REAL HARDWARE mode
```

### **In the UI:**

You can add a status indicator by checking if motors respond differently:
- **Simulation**: Instant response, smooth physics
- **Real Hardware**: May have network latency, actual motor behavior

---

## ⚙️ **Configuration Files Summary**

| File | Purpose | Key Setting |
|------|---------|-------------|
| `Motors.json` | Motor list + Mode toggle | `"SimulationMode": true/false` |
| `SupportedModules.json` | Hardware connection settings | PLC IP, port, protocol |

---

## 🐛 **Troubleshooting**

### **Issue: App crashes when SimulationMode = false**

**Cause:** Real DLLs not found or PLC not accessible

**Solution:**
1. Check that real DLLs are in the output folder
2. Verify `SupportedModules.json` has correct connection info
3. Test PLC connectivity (ping, MQTT broker running)
4. Check logs for detailed error messages

### **Issue: Motors don't appear**

**Cause:** Motor names in `Motors.json` don't match PLC configuration

**Solution:**
1. Ensure `AxisName` matches actual PLC axis names
2. Check that motors are enabled in `Motors.json`
3. Verify PLC is sending status messages

### **Issue: Want to go back to simulation**

**Solution:**
```json
{
  "SimulationMode": true    ← Just change back to true
}
```
Restart the app!

---

## 💡 **Best Practices**

### **Development:**
- Keep `SimulationMode: true` during development
- Test all features with simulator first
- No hardware needed for UI/logic testing

### **Testing:**
- Switch to `false` when ready for hardware integration
- Test with one motor first before adding all
- Keep a backup of `Motors.json` with `SimulationMode: true`

### **Production:**
- Set `SimulationMode: false` for deployment
- Lock down configuration files (read-only)
- Add monitoring for connection health

---

## 🎯 **Quick Reference**

```json
// Configuration/Motors.json

{
  "SimulationMode": true,     // ← THE SWITCH
  "Motors": [
    { "AxisName": "Axis1", "Description": "Test Motor", "Enabled": true }
  ]
}
```

**`true`** = Simulator (no hardware)  
**`false`** = Real hardware (requires PLC)

---

**Current Status:** Application is in **SIMULATION MODE** by default. Change the setting in `Motors.json` to switch! 🎮
