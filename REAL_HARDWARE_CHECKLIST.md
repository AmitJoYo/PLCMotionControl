# Real Hardware Connection Checklist

## ✅ **Quick Checklist**

When `SimulationMode: false` and motors don't appear:

### **1. Check Motors.json**
```json
{
  "SimulationMode": false,    ← Must be false
  "Motors": [...]              ← Motor list not used in real mode
}
```

### **2. Check SupportedModules.json**
```json
{
  "PLC": [
    {
      "ClientType": "MotionClient.MotionClient,MotionClient",
      "Protocol": "MQTTClient.MQTTProtocol, MQTTClient",
      "ConnectionInfo": [
        "192.168.1.100",    ← Your PLC IP address
        1883,               ← MQTT broker port
        "PLC"               ← Client identifier
      ],
      "Mode": "Slave"
    }
  ]
}
```

**Verify:**
- ✅ PLC IP address is correct
- ✅ MQTT port is correct (usually 1883)
- ✅ Client name matches your PLC configuration

### **3. Check PLC Connection**

**Test network connectivity:**
```powershell
# Ping the PLC
ping 192.168.1.100

# Test MQTT port
Test-NetConnection -ComputerName 192.168.1.100 -Port 1883
```

### **4. Check MQTT Broker**

**Is the MQTT broker running?**
- Mosquitto, HiveMQ, or built-in PLC broker
- Should be accessible at the IP:port in config

**Test with MQTT client:**
- Use MQTT Explorer or mosquitto_sub
- Connect to broker
- Subscribe to topic: `#` (all topics)
- You should see status messages

### **5. Check PLC is Publishing**

**Expected MQTT message format:**
```json
{
  "Status": [
    {
      "AxisName": "Axis1",
      "Position": 0.0,
      "Velocity": 0.0,
      "Homed": false,
      "Enabled": false,
      ...
    }
  ],
  "Ack": "0",
  "MsgType": "Status"
}
```

**PLC should publish:**
- Topic: Usually something like `PLC/Status` or configured topic
- Frequency: Every 200ms or as configured
- Format: JSON matching MotionStatusPayload structure

### **6. Check Real DLL Files**

**Required DLLs (not mocks):**
- `MotionClient.dll`
- `MQTTClient.dll`  
- `IOClient.dll`
- Any other proprietary DLLs

**Location:** Same folder as MotionControl.Desktop.exe

### **7. Check Application Status**

**When you run the app:**
- Status bar should say: "Waiting for PLC connection..."
- Not: "Initialization Failed"

**Check logs for:**
```
Running in REAL HARDWARE mode
Subscribed to status message events
Auto-discovering motors from PLC status message...
Auto-discovered motor: Axis1
```

---

## 🔍 **How Motor Discovery Works**

### **In Real Hardware Mode:**

```
1. App starts with SimulationMode: false
   ↓
2. ClientsManager connects to PLC via MQTT
   ↓
3. PLC publishes status messages (every 200ms)
   ↓
4. OnStatusMessageReceived event fires
   ↓
5. App AUTO-DISCOVERS motor names from status
   ↓
6. Motors appear in UI!
```

**Key Point:** Motors appear **only after first status message arrives** from PLC.

---

## 🐛 **Common Issues**

### **Issue 1: Status bar says "Initialization Failed"**

**Causes:**
- PLC not reachable
- MQTT broker not running
- Wrong connection settings
- Real DLL files missing

**Debug:**
1. Check if MockMotionClient.dll still exists (remove it!)
2. Verify SupportedModules.json
3. Test network connectivity
4. Check application logs

### **Issue 2: App starts but no motors appear**

**Causes:**
- PLC not sending status messages
- Wrong MQTT topic subscription
- Status message format mismatch

**Debug:**
1. Use MQTT Explorer to verify messages
2. Check PLC configuration
3. Verify status message format matches MotionStatusPayload

### **Issue 3: Connection timeout**

**Causes:**
- Firewall blocking MQTT port
- PLC IP changed
- Network issues

**Debug:**
1. Disable firewall temporarily
2. Verify PLC IP with ping
3. Check MQTT broker is running

---

## 📊 **Verification Steps**

### **Test 1: Network Connectivity**
```powershell
ping 192.168.1.100
# Should get replies
```

### **Test 2: MQTT Port Open**
```powershell
Test-NetConnection -ComputerName 192.168.1.100 -Port 1883
# TcpTestSucceeded should be True
```

### **Test 3: MQTT Messages**
Using MQTT Explorer:
1. Connect to broker (IP:1883)
2. Subscribe to `#` (all topics)
3. Should see periodic status messages
4. Verify JSON format

### **Test 4: DLL Files**
```powershell
Get-ChildItem *.dll | Select-Object Name
# Should see real DLL files, not mock versions
```

---

## ✅ **Success Indicators**

**When everything works:**
1. ✅ App starts without errors
2. ✅ Status: "Waiting for PLC connection..." then "System Ready"
3. ✅ Motors appear within 1 second
4. ✅ Position/velocity updates every 200ms
5. ✅ Commands (Enable, Home, Move) work
6. ✅ Real motor movement observed

---

## 🔧 **Quick Fixes**

### **Reset to Simulation Mode:**
```json
// Motors.json
{
  "SimulationMode": true    ← Change back to test
}
```

### **Test MQTT Connection:**
```bash
# Subscribe to all topics
mosquitto_sub -h 192.168.1.100 -p 1883 -t "#" -v

# Publish test message
mosquitto_pub -h 192.168.1.100 -p 1883 -t "test" -m "hello"
```

### **Check Application Logs:**
Location: Debug output or log files (if configured)
Look for:
- "Running in REAL HARDWARE mode"
- "Auto-discovered motor: [name]"
- Any error messages

---

## 📞 **Need Help?**

**Information to provide:**
1. Motors.json content
2. SupportedModules.json content
3. PLC IP and MQTT broker details
4. Error messages from app
5. MQTT Explorer screenshot (if available)

---

## 🎯 **Summary**

**Real Hardware Mode:**
- SimulationMode: **false**
- Motors auto-discovered from PLC status messages
- Requires working MQTT connection
- PLC must publish status periodically

**If motors don't appear:**
1. Check PLC is sending MQTT status messages
2. Verify connection settings
3. Test MQTT broker connectivity
4. Check real DLL files are present
5. Review application logs

**Working setup shows:**
```
Status: "System Ready"
Motors: Auto-discovered from PLC
Updates: Real-time from hardware
```
