# MQTT Setup with Mosquitto (localhost)

## ✅ **Current Status**

- ✅ Mosquitto MQTT Broker running on localhost:1883
- ✅ Framework NuGet packages installed
- ✅ SupportedModules.json configured for localhost
- ✅ Application ready for real hardware mode

---

## 🔍 **Testing MQTT Connection**

### **Monitor All MQTT Messages:**

```bash
mosquitto_sub -h localhost -t "#" -v
```

This subscribes to **all topics** (`#`) and shows messages in real-time.

### **Monitor Specific Topic:**

```bash
# If PLC publishes to "PLC/Status"
mosquitto_sub -h localhost -t "PLC/Status" -v

# Or with pattern
mosquitto_sub -h localhost -t "PLC/#" -v
```

### **Publish Test Message:**

```bash
# Test if broker is working
mosquitto_pub -h localhost -t "test/topic" -m "Hello MQTT"
```

---

## 📋 **Expected PLC Message Format**

Your PLC should publish JSON messages like this:

```json
{
  "Status": [
    {
      "AxisName": "Axis1",
      "Position": 0.0,
      "Velocity": 0.0,
      "Acceleration": 0.0,
      "Deceleration": 0.0,
      "Homed": false,
      "Enabled": false,
      "Error": false,
      "Moving": false,
      "ErrorCode": 0,
      "ErrorMessage": ""
    },
    {
      "AxisName": "Axis2",
      "Position": 0.0,
      "Velocity": 0.0,
      "Acceleration": 0.0,
      "Deceleration": 0.0,
      "Homed": false,
      "Enabled": false,
      "Error": false,
      "Moving": false,
      "ErrorCode": 0,
      "ErrorMessage": ""
    }
  ],
  "Ack": "0",
  "MsgType": "Status"
}
```

**Key Requirements:**
- Topic: Configured in SupportedModules.json (typically `PLC/Status`)
- Frequency: Every 200ms or as configured
- Format: JSON matching `MotionStatusPayload` structure

---

## ⚙️ **Configuration Files**

### **1. Motors.json**
Location: `Configuration/Motors.json`

```json
{
  "SimulationMode": false,    ← Set to false for real hardware
  "Motors": [
    // Motor list not used in real mode - auto-discovered from PLC
  ]
}
```

### **2. SupportedModules.json**
Location: `Configuration/SupportedModules.json`

```json
{
  "PLC": [
    {
      "ClientType": "Framework.MotionClient.net20.MotionClient,Framework.MotionClient.net20",
      "Protocol": "Framework.MQTTClient.MQTTProtocol,Framework.MQTTClient",
      "ConnectionInfo": [
        "localhost",    ← MQTT broker address
        1883,           ← MQTT port
        "PLC"           ← Client ID
      ],
      "Mode": "Slave"
    }
  ]
}
```

**ConnectionInfo Parameters:**
1. **Broker Address**: `"localhost"` or IP address
2. **Port**: `1883` (default MQTT port)
3. **Client ID**: `"PLC"` (identifies this client to broker)

---

## 🚀 **How to Use Real Hardware Mode**

### **Step 1: Verify PLC is Publishing**

Open a terminal and run:
```bash
mosquitto_sub -h localhost -t "#" -v
```

You should see periodic messages from your PLC.

### **Step 2: Set Simulation Mode to False**

Edit `Configuration/Motors.json`:
```json
{
  "SimulationMode": false
}
```

### **Step 3: Run the Application**

```bash
# From project root
dotnet run --project MotionControl.Desktop

# Or double-click
MotionControl.Desktop\bin\Debug\net8.0-windows\MotionControl.Desktop.exe
```

### **Step 4: Watch for Auto-Discovery**

The app will:
1. Connect to MQTT broker (localhost:1883)
2. Subscribe to status messages
3. Receive first status message from PLC
4. Auto-discover motor names
5. Display motor cards in UI!

**Status bar should show:**
- Initial: "Waiting for PLC connection..."
- After connection: "System Ready"
- If failed: "Initialization Failed"

---

## 🐛 **Troubleshooting**

### **Issue: "Initialization Failed"**

**Check:**
1. Is Mosquitto running?
   ```powershell
   Get-Process -Name "mosquitto"
   ```

2. Is port 1883 accessible?
   ```powershell
   Test-NetConnection -ComputerName localhost -Port 1883
   ```

3. Is PLC publishing messages?
   ```bash
   mosquitto_sub -h localhost -t "#" -v
   ```

### **Issue: No Motors Appear**

**Check:**
1. PLC is sending status messages
2. Message format matches expected JSON structure
3. Topic matches configuration
4. Check application logs for errors

### **Issue: "Connection Refused"**

**Possible causes:**
- Mosquitto not running
- Firewall blocking port 1883
- Wrong broker address in config

**Solutions:**
1. Start Mosquitto:
   ```bash
   net start mosquitto
   # Or run manually
   mosquitto -v
   ```

2. Check firewall settings

3. Verify broker address in SupportedModules.json

---

## 📊 **Monitoring & Debugging**

### **View MQTT Traffic:**

```bash
# All messages
mosquitto_sub -h localhost -t "#" -v

# Status messages only
mosquitto_sub -h localhost -t "PLC/Status" -v

# With timestamp
mosquitto_sub -h localhost -t "#" -v -F "%I %t %p"
```

### **Publish Test Status Message:**

```bash
mosquitto_pub -h localhost -t "PLC/Status" -m '{
  "Status": [
    {
      "AxisName": "TestAxis",
      "Position": 10.5,
      "Velocity": 0.0,
      "Homed": true,
      "Enabled": true,
      "Error": false,
      "Moving": false
    }
  ],
  "Ack": "0",
  "MsgType": "Status"
}'
```

This simulates a PLC message - the app should display "TestAxis" motor!

---

## 🎯 **Quick Reference**

| Task | Command |
|------|---------|
| Monitor all MQTT | `mosquitto_sub -h localhost -t "#" -v` |
| Test publish | `mosquitto_pub -h localhost -t "test" -m "hello"` |
| Check Mosquitto | `Get-Process -Name "mosquitto"` |
| Test port | `Test-NetConnection -ComputerName localhost -Port 1883` |
| Start Mosquitto | `net start mosquitto` |
| Stop Mosquitto | `net stop mosquitto` |

---

## 💡 **Current Setup Summary**

**✅ Working:**
- Mosquitto MQTT broker on localhost:1883
- Framework NuGet packages installed
- SupportedModules.json configured
- Application builds successfully

**📋 To Enable Real Hardware:**
1. Ensure PLC is publishing MQTT messages
2. Set `SimulationMode: false` in Motors.json
3. Run application
4. Motors auto-discover!

**🎮 To Continue with Simulator:**
1. Keep `SimulationMode: true` in Motors.json
2. Run application
3. Works without PLC!

---

## 🔗 **Useful Links**

- **Mosquitto Documentation**: https://mosquitto.org/documentation/
- **MQTT Protocol**: https://mqtt.org/
- **MQTT Explorer** (GUI tool): http://mqtt-explorer.com/

---

## ✅ **Verification Checklist**

Before running in real hardware mode:

- [ ] Mosquitto is running
- [ ] Port 1883 is accessible
- [ ] PLC is publishing status messages
- [ ] Message format matches expected JSON
- [ ] SimulationMode set to `false`
- [ ] SupportedModules.json configured correctly
- [ ] Application builds without errors

**All green? You're ready to connect to real hardware!** 🚀
