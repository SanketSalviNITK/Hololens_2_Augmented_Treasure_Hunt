# HoloLens 2 WebView Bridge — Setup & Deployment Guide

This guide explains how to build the Unity "shell" app that runs the ARTHunt web app inside a privileged HoloLens 2 WebView. This approach bypasses the camera restrictions of the standard Edge browser.

---

## Prerequisites

1. Unity 2022.3 LTS with UWP Build Support
2. Visual Studio 2022 with UWP workload
3. A HoloLens 2 device

---

## Step 1: Unity Scene Setup

1. Open the project in Unity.
2. Create a new scene `Assets/Scenes/WebViewScene.unity`.
3. Drag the **MRTK XR Rig** prefab into the scene.
4. Create an empty GameObject named `WebViewManager` and attach these scripts:
   - `WebViewManager.cs`
   - `CameraFallback.cs` (check "Enable Fallback" if you want the MJPEG stream ready)
   - `WebViewInputForwarder.cs`
5. **The WebView Quad**:
   - The Microsoft MR WebView requires a specific setup to render to a texture.
   - Typically, you create a 3D Quad, scale it to something like `1.2` x `0.9` meters, and position it about `1.5` meters in front of the camera.
   - Attach the `Microsoft.MixedReality.WebView` component to this quad (this component becomes available *after* adding the NuGet package in VS, so for now, you can leave the `_webView` reference in `WebViewManager` empty; it will try to find it at runtime, or you can add it later).

> **Note**: Because the Microsoft MR WebView is distributed as a NuGet package for UWP, it is notoriously tricky to preview in the Unity Editor. It is highly recommended to test on the device.

---

## Step 2: Configuration

1. Copy `Assets/StreamingAssets/config.json.example` to `Assets/StreamingAssets/config.json`.
2. Edit `config.json`:
   ```json
   {
     "webAppUrl": "https://augmented-reality-treasure-hunt.vercel.app",
     "useLocalServer": false,
     "enableCameraFallback": false
   }
   ```
   *If you are testing the web app locally, set `useLocalServer` to true and provide your PC's IP.*

---

## Step 3: Unity Build

1. Go to `File -> Build Settings`.
2. Switch to **Universal Windows Platform**.
   - Architecture: ARM64
   - Build Type: D3D Project
3. Click **Build** and choose a folder (e.g., `Builds/WSABuild`).
4. **Important**: The `PostBuildProcessor.cs` script will automatically add the `WebCam` and `Microphone` capabilities to the generated `Package.appxmanifest`.

---

## Step 4: Visual Studio & NuGet (CRITICAL)

The WebView2 runtime component for Unity UWP is distributed via NuGet, not the Unity Package Manager.

1. Open the generated `.sln` file in Visual Studio 2022.
2. Right-click the main project in Solution Explorer -> **Manage NuGet Packages**.
3. Search for: `Microsoft.MixedReality.WebView`
4. **Install it**.
5. Wait for NuGet to resolve the dependencies.

---

## Step 5: Deploy to HoloLens 2

1. In Visual Studio, set the build configuration to **Release**, **ARM64**.
2. Select **Remote Machine** (or **Device** if connected via USB).
3. If using Remote Machine, enter your HoloLens IP address in `Project -> Properties -> Debugging`.
4. Press `Ctrl+F5` (Start Without Debugging) to deploy.

---

## Troubleshooting

- **White Screen / Nothing Loads**: Check if HoloLens is connected to the internet. If using a local server, ensure the HoloLens and PC are on the same WiFi, and the Windows Firewall is allowing traffic on the server port.
- **"Camera Permission Denied" in Web App**: 
  - Verify that `WebCam` is listed in the `Package.appxmanifest` Capabilities in Visual Studio.
  - If the native WebView2 continues to block `getUserMedia`, enable `enableCameraFallback: true` in `config.json`.
- **Can't click buttons**: Ensure `WebViewInputForwarder` is correctly passing pointer events to the WebView component. MRTK3's Canvas interactions usually handle this if the WebView renders to a Canvas-backed texture.
