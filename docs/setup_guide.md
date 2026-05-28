# HoloLens 2 AR Treasure Hunt — Setup & Deployment Guide

## System Requirements

| Tool | Version |
|---|---|
| Unity Hub | 3.x or later |
| Unity | 2022.3 LTS |
| Visual Studio | 2022 (Community or higher) |
| Windows 11 SDK | 10.0.22621 |
| HoloLens 2 OS | Windows Holographic 22H2+ |

---

## Step 1: Unity Installation

1. Install **Unity 2022.3 LTS** via Unity Hub.
2. During installation, add these **modules**:
   - ✅ Universal Windows Platform Build Support
   - ✅ Windows Build Support (IL2CPP)

---

## Step 2: Open the Project

1. In Unity Hub → **Add project from disk** → select the `UnityProject/` folder.
2. Unity will resolve packages from `manifest.json`. Wait for package resolution (~5 min first time).

---

## Step 3: Install QR Code Tracking (NuGet)

The QR detector requires Microsoft's WinRT library:

### Option A — NuGet for Unity (Recommended)
1. Install **NuGet for Unity** from the Asset Store or [GitHub](https://github.com/GlitchEnzo/NuGetForUnity).
2. In Unity: `NuGet → Manage NuGet Packages`.
3. Search for `Microsoft.MixedReality.QR` → Install version `0.5.3062`.

### Option B — Manual DLL Import
1. Download [Microsoft.MixedReality.QR NuGet package](https://www.nuget.org/packages/Microsoft.MixedReality.QR/).
2. Rename `.nupkg` to `.zip`, extract it.
3. Copy DLLs from `lib/uap10.0.18362/` into `UnityProject/Assets/Plugins/WSA/`.
4. In Unity Inspector for each DLL, set:
   - Platform: `WSA`
   - CPU: `ARM64`
   - SDK: `UWP`

---

## Step 4: Configure OpenXR

1. `Edit → Project Settings → XR Plug-in Management`.
2. Select the **UWP tab** (Windows icon).
3. Check **OpenXR**.
4. Under OpenXR Feature Groups:
   - ✅ Microsoft HoloLens
5. Under Interaction Profiles:
   - ✅ Eye Gaze Interaction Profile
   - ✅ Microsoft Hand Interaction Profile
6. Fix any validation errors shown (click the ⚠️ icons).

---

## Step 5: Player Settings (UWP)

`Edit → Project Settings → Player → UWP tab`:

| Setting | Value |
|---|---|
| Scripting Backend | IL2CPP |
| Api Compatibility Level | .NET Standard 2.1 |
| Architecture | ARM64 |
| Target Device | HoloLens |

**Publishing Settings → Capabilities** — check:
- ✅ WebCam
- ✅ Microphone
- ✅ SpatialPerception
- ✅ InternetClient
- ✅ PrivateNetworkClientServer (for local server testing)

---

## Step 6: Configure the App

1. Copy `UnityProject/Assets/StreamingAssets/config.json.example` → `config.json`.
2. Fill in your Supabase credentials:

```json
{
  "supabaseUrl": "https://YOUR_REF.supabase.co",
  "supabaseAnonKey": "eyJ...",
  "adminPassword": "your_password",
  "useLocalServer": false
}
```

3. For **local network testing**:
```json
{
  "useLocalServer": true,
  "localServerUrl": "http://192.168.X.X:3000"
}
```

---

## Step 7: Scene Setup

Create a new scene `Assets/Scenes/MainScene.unity`:

### Required GameObjects
```
Scene
├── MRTK XR Rig          ← MRTK3 prefab (drag from Packages)
├── Managers
│   ├── [AppManager]      ← AppManager.cs + NetworkConfig.cs + SupabaseClient.cs
│   ├── [HuntManager]     ← HuntManager.cs
│   ├── [MarkerDetector]  ← MarkerDetector.cs
│   ├── [TelemetryLogger] ← TelemetryLogger.cs
│   └── [TreasureOverlay] ← TreasureOverlay.cs
├── UI
│   ├── EventBrowserPanel ← World-space Canvas + EventBrowserPanel.cs
│   ├── CluePanel         ← World-space Canvas + MRTK Follow solver + CluePanel.cs
│   └── LeaderboardPanel  ← World-space Canvas + MRTK Billboard + LeaderboardPanel.cs
└── AudioManager          ← AudioSource for sound effects
```

### Wire Inspector References
- `AppManager._networkConfig` → NetworkConfig component
- `SupabaseClient._config` → NetworkConfig component
- `HuntManager._supabase` → SupabaseClient component
- `TelemetryLogger._supabase` → SupabaseClient component
- `LeaderboardPanel._supabase` → SupabaseClient component
- All UI panels → their respective TMP labels and buttons

---

## Step 8: Build

1. `File → Build Settings`
2. Switch Platform → **Universal Windows Platform**
3. Settings:
   - Target Device: `HoloLens`
   - Architecture: `ARM64`
   - Build Configuration: `Release`
   - Build Type: `D3D Project`
4. Click **Build** → choose an empty folder (e.g. `Builds/HoloLens/`)

---

## Step 9: Deploy to HoloLens 2

### Via WiFi (Recommended)

1. On HoloLens: `Settings → Update & Security → For developers → Enable Device Portal`.
2. Open the generated `.sln` from your Builds folder in **Visual Studio 2022**.
3. Set: **Release | ARM64 | Remote Machine**
4. `Project → Properties → Debugging` → enter your HoloLens IP.
5. `Debug → Start Without Debugging (Ctrl+F5)`.

### Via USB
1. Connect HoloLens via USB-C.
2. Set: **Release | ARM64 | Device**
3. `Debug → Start Without Debugging`.

---

## Step 10: Local Server (for offline testing)

```bash
cd local-server
npm install
npm start
```

Open `http://localhost:3000/admin/status` to verify it's running.

**Finding your PC's IP address:**
```powershell
ipconfig
# Look for: IPv4 Address . . . . . : 192.168.x.x
```

Update `config.json` with `"useLocalServer": true` and `"localServerUrl": "http://<your-ip>:3000"`.

---

## Printing QR Codes

Each treasure location needs a printed QR code encoding:
```
arthunt:marker:{MARKER_UUID}
```

Get UUIDs from your Supabase `events` table → `markers` JSONB column.

**Recommended QR code size:** A5 (148 × 210 mm) minimum for reliable HoloLens 2 detection at 1–2m.

---

## Troubleshooting

| Issue | Solution |
|---|---|
| QR not detected | Ensure WebCam capability is enabled. Stand 0.5–2m from code. |
| Config not loaded | Ensure `config.json` (not `.example`) is in StreamingAssets. |
| Supabase 401 error | Check anon key is correct and RLS policies allow SELECT. |
| GLB model not loading | Verify model URL is a public Supabase storage URL. Check GLTFast logs. |
| Local server unreachable | PC and HoloLens must be on same WiFi. Check Windows Firewall allows port 3000. |
| Build fails (ARM64) | Ensure Visual Studio has `C++ UWP tools for ARM64` installed. |
