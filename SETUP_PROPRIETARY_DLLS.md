# Setting Up Proprietary DLL References

## 🎯 **The Issue**

The project currently uses **mock implementations** because the real proprietary DLLs are not referenced. You need to add the actual DLL files to the project.

---

## 📦 **Required Proprietary DLLs**

You need these DLL files from your vendor/system:

1. **Framework.ClientsInterfaces.dll** (or similar name)
   - Contains: `IBaseClient`, `ClientsManager`, etc.
   
2. **MotionClient.dll**
   - Contains: Real `IMotionClient` implementation
   
3. **MQTTClient.dll**
   - Contains: MQTT protocol implementation
   
4. **IOClient.dll** (if needed)
   - Contains: I/O client implementation

5. Any other dependencies these DLLs require

---

## 🔧 **Setup Steps**

### **Option 1: Add DLL References to Project (Recommended)**

1. **Create a `lib` folder in your project:**
   ```
   D:\DEV\PLCMotionControl\lib\
   ```

2. **Copy all proprietary DLL files to this folder:**
   ```
   D:\DEV\PLCMotionControl\lib\
   ├── Framework.ClientsInterfaces.dll
   ├── MotionClient.dll
   ├── MQTTClient.dll
   └── IOClient.dll
   ```

3. **Edit `MotionControl.Core.csproj`:**
   
   Add this section:
   ```xml
   <ItemGroup>
     <Reference Include="Framework.ClientsInterfaces">
       <HintPath>..\lib\Framework.ClientsInterfaces.dll</HintPath>
       <Private>true</Private>
     </Reference>
     <Reference Include="MotionClient">
       <HintPath>..\lib\MotionClient.dll</HintPath>
       <Private>true</Private>
     </Reference>
     <Reference Include="MQTTClient">
       <HintPath>..\lib\MQTTClient.dll</HintPath>
       <Private>true</Private>
     </Reference>
     <Reference Include="IOClient">
       <HintPath>..\lib\IOClient.dll</HintPath>
       <Private>true</Private>
     </Reference>
   </ItemGroup>
   ```

4. **Remove the mock files:**
   - Delete: `ProprietaryMocks/MockClientsManager.cs`
   - Delete: `ProprietaryMocks/MockMotionClient.cs`
   - Keep: `ProprietaryMocks/Interfaces.cs` (if real DLLs don't have them)

5. **Update `MotionServiceController.cs`:**
   
   Change the using statement:
   ```csharp
   // OLD (mock):
   using MotionControl.Core.ProprietaryMocks;
   
   // NEW (real):
   using Framework.ClientsInterfaces.net20; // or whatever namespace
   using MotionClient;
   ```

6. **Rebuild:**
   ```bash
   dotnet restore
   dotnet build
   ```

---

### **Option 2: Copy DLLs to Output Directory**

If you don't want to add references, just copy DLLs to the build output:

1. **Copy all DLL files to:**
   ```
   D:\DEV\PLCMotionControl\MotionControl.Desktop\bin\Debug\net8.0-windows\
   ```

2. **Keep using the mocks** (they won't be used when real DLLs are present)

3. **Set SimulationMode: false** in Motors.json

**Note:** This is temporary and DLLs will be deleted on clean build.

---

### **Option 3: NuGet Package (If Available)**

If your vendor provides NuGet packages:

1. **Add NuGet source** (if private):
   ```bash
   dotnet nuget add source https://your-vendor-nuget-feed.com/nuget -n VendorFeed
   ```

2. **Install packages:**
   ```bash
   dotnet add package Framework.ClientsInterfaces
   dotnet add package MotionClient
   dotnet add package MQTTClient
   ```

---

## 🔍 **How to Find the DLL Files**

### **Common Locations:**

1. **Installation Directory:**
   - `C:\Program Files\[Vendor Name]\`
   - `C:\Program Files (x86)\[Vendor Name]\`

2. **SDK Directory:**
   - Vendor SDK folder
   - Development tools folder

3. **Sample Projects:**
   - Check vendor-provided sample code
   - Look in `bin` or `lib` folders

4. **Documentation:**
   - Check vendor documentation for DLL names
   - API reference guides

### **Ask Vendor For:**
- SDK download link
- NuGet package access
- DLL files and dependencies
- API documentation
- Sample projects

---

## 📝 **After Adding Real DLLs**

### **Update Code References:**

1. **Check namespace imports:**
   ```csharp
   // Replace mock namespaces with real ones
   using Framework.ClientsInterfaces;
   using MotionClient;
   ```

2. **Verify interface compatibility:**
   - The real DLLs should have `IBaseClient`, `IMotionClient`, etc.
   - If names differ, update `Interfaces.cs`

3. **Update ClientsManager usage:**
   ```csharp
   _clientsManager = new ClientsManager("MotionApp");
   _motionClient = _clientsManager.GetClient<IMotionClient>("PLC");
   ```

### **Test Connection:**

1. Set `SimulationMode: false`
2. Configure `SupportedModules.json` with PLC connection
3. Run application
4. Check logs for: "Running in REAL HARDWARE mode"
5. Verify motors auto-discover from PLC

---

## 🐛 **Troubleshooting**

### **Issue: "Could not load file or assembly"**

**Cause:** Missing DLL dependencies

**Solution:**
1. Check if DLLs have dependencies (use Dependency Walker)
2. Copy all required DLLs to output folder
3. Ensure correct .NET version compatibility

### **Issue: "Method not found" or "Type not found"**

**Cause:** Interface mismatch

**Solution:**
1. Check if vendor DLLs have same interface signatures
2. Update `Interfaces.cs` to match real DLL interfaces
3. Rebuild mocks if needed for simulation mode

### **Issue: Build succeeds but runtime error**

**Cause:** DLLs not copied to output

**Solution:**
1. Add `<Private>true</Private>` to DLL references
2. Or manually copy to bin\Debug\net8.0-windows\

---

## ✅ **Verification Checklist**

After setup, verify:

- [ ] All proprietary DLLs are in `lib` folder
- [ ] Project references added to `.csproj`
- [ ] Project builds without errors
- [ ] DLLs appear in output folder (bin/Debug)
- [ ] SimulationMode: false in Motors.json
- [ ] SupportedModules.json configured
- [ ] Application starts without "Init Failed"
- [ ] Real hardware mode logs appear

---

## 🎯 **Current Project Structure**

```
PLCMotionControl/
├── lib/                          ← Create this folder
│   ├── Framework.ClientsInterfaces.dll
│   ├── MotionClient.dll
│   └── MQTTClient.dll
├── MotionControl.Core/
│   ├── ProprietaryMocks/         ← Keep for simulation mode
│   │   ├── MockMotionClient.cs   ← Used when SimulationMode: true
│   │   └── Interfaces.cs
│   └── MotionControl.Core.csproj ← Add DLL references here
├── MotionControl.Desktop/
└── Configuration/
    ├── Motors.json               ← SimulationMode: true/false
    └── SupportedModules.json     ← PLC connection settings
```

---

## 📞 **Next Steps**

1. **Get the DLL files** from your vendor/installation
2. **Copy them to `lib` folder**
3. **Add references to `.csproj`**
4. **Rebuild the project**
5. **Test with real hardware**

Once you have the DLL files, I can help you:
- Add the proper references
- Update the code if needed
- Configure the connection settings
- Test the real hardware connection

---

## 💡 **For Now: Keep Using Simulation Mode**

Until you get the real DLLs:
- Keep `SimulationMode: true`
- Use built-in MockMotionClient
- Develop and test UI/functionality
- Everything works without hardware!

When real DLLs are available:
- Add DLL references
- Set `SimulationMode: false`
- Connect to real PLC
- Motors auto-discover!
