# Deployment Guide

## Overview
This guide explains how to deploy the MotionControl application to a production environment.

## Prerequisites
- **Target Machine OS**: Windows x64
- **Runtime**: .NET 8.0 Desktop Runtime must be installed on the target machine.
  - Download: [https://dotnet.microsoft.com/en-us/download/dotnet/8.0](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)

## Deployment Steps

1. **Locate the Publish Folder**
   The deployment package has been generated at:
   `d:\DEV\PLCMotionControl\Publish`

2. **Copy Files**
   Copy the **entire contents** of the `Publish` folder to the target machine (e.g., `C:\Program Files\MotionControl`).
   > **Do not** just copy the `bin` folder. The `Publish` folder contains all necessary dependencies and flattened structure optimized for deployment.

3. **Configuration**
   Before running, verify the configuration files on the target machine:

   - **Network Connection**:
     Edit `SupportedModules.json` (in the root folder).
     Ensure the IP address matches your MQTT Broker (PLC) address.
     ```json
     "ConnectionInfo": [
       "127.0.0.1",  <-- Change this to PLC IP if not localhost
       1883,
       "PLC"
     ]
     ```

   - **Simulation Mode**:
     Edit `Configuration\Motors.json`.
     Ensure `SimulationMode` is set to `false` for real hardware.
     ```json
     "SimulationMode": false
     ```

4. **Run the Application**
   Execute `MotionControl.Desktop.exe`.

## Troubleshooting
- **"Fails Init" or Crash on Startup**:
  - Ensure .NET 8 Desktop Runtime is installed.
  - Check `logs` folder (if created) or Windows Event Viewer for details.
  - Verify `SupportedModules.json` is valid JSON and the IP is reachable.
