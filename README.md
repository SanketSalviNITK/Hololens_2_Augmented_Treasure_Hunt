# AR Treasure Hunt — HoloLens 2

> **A HoloLens 2 native Unity application that brings the ARTHunt Web platform to holographic mixed reality.**  
> Reuses the same Supabase backend as the original [ARTHunt Web App](https://github.com/SanketSalviNITK/Augmented-Reality-Treasure-Hunt).

---

## 🏗️ Architecture

```
┌────────────────────────────┐     ┌───────────────────────────────────┐
│  Web Creator Studio        │────▶│  Supabase (Cloud or Local)        │
│  (Original Web App)        │     │  - events table                   │
└────────────────────────────┘     │  - player_telemetry table         │
                                   │  - leaderboard view               │
┌────────────────────────────┐     └──────────────────┬────────────────┘
│  HoloLens 2 Hunter App     │◀─────────────────────────┘
│  Unity 2022.3 + MRTK 3.3.0 │
│  OpenXR + QR Code Tracking  │
└────────────────────────────┘
```

## 🔑 Key Features

| Feature | Web App | HoloLens 2 App |
|---|---|---|
| Marker Detection | MindAR (image) | QR Code (WinRT API) |
| 3D Overlay | Three.js canvas | GLTFast holographic |
| Backend | Supabase JS SDK | UnityWebRequest REST |
| Telemetry | Silent dashcam | Timestamp logging |
| Leaderboard | ✅ | ✅ (live polling) |
| Local server | ❌ | ✅ Node.js |

---

## 🚀 Quick Start

### Prerequisites
- **Unity 2022.3 LTS** with UWP + IL2CPP modules
- **Visual Studio 2022** with UWP workload + C++ build tools
- **HoloLens 2** (or Windows Mixed Reality simulator)
- **Supabase account** (or use the local server for offline testing)

### 1. Clone & Open
```bash
git clone https://github.com/YOUR_USERNAME/HoloLens-TreasureHunt.git
cd HoloLens-TreasureHunt
# Open UnityProject/ in Unity Hub
```

### 2. Configure Supabase
```bash
cp UnityProject/Assets/StreamingAssets/config.json.example \
   UnityProject/Assets/StreamingAssets/config.json
# Edit config.json with your Supabase URL and anon key
```

### 3. Apply Database Extension
```sql
-- Run in your Supabase SQL editor:
-- File: schema_extension.sql
```

### 4. Install NuGet QR Package
In Unity, open **NuGet for Unity** and install:
- `Microsoft.MixedReality.QR` version `0.5.3062`

Or manually drop the DLLs from the [Mixed Reality QR NuGet](https://www.nuget.org/packages/Microsoft.MixedReality.QR) into `Assets/Plugins/`.

### 5. Build & Deploy
See [docs/setup_guide.md](docs/setup_guide.md) for full build steps.

---

## 🖨️ QR Codes for Researchers

Each marker in your Creator Studio needs a corresponding printed QR code.

**QR Code Data Format:** `arthunt:marker:{MARKER_UUID}`

You can get the marker UUID from your Supabase `events` table → `markers` JSONB array.

**Free QR generators:**
- [qr-code-generator.com](https://www.qr-code-generator.com/)
- [qrcode.com](https://www.qrcode.com/)

Print at **minimum A5 size** for reliable HoloLens 2 detection at 1–2m distance.

---

## 🌐 Local Network Testing

Run the local server on your PC (no internet required):
```bash
cd local-server
npm install
npm start
```

Then update `config.json` on HoloLens:
```json
{
  "useLocalServer": true,
  "localServerUrl": "http://192.168.1.100:3000"
}
```
> Replace `192.168.1.100` with your PC's local IP (`ipconfig` → IPv4 Address).

---

## 📁 Project Structure
```
HoloLens-TreasureHunt/
├── UnityProject/
│   ├── Assets/Scripts/
│   │   ├── Core/           AppManager, SupabaseClient, NetworkConfig
│   │   ├── Hunt/           HuntManager, MarkerDetector, TelemetryLogger
│   │   ├── UI/             EventBrowserPanel, CluePanel, TreasureOverlay, LeaderboardPanel
│   │   └── Utilities/      GLBLoader
│   ├── Packages/manifest.json
│   └── Assets/StreamingAssets/config.json  ← (gitignored, create from .example)
├── local-server/           Node.js Express mock backend
├── docs/setup_guide.md
└── schema_extension.sql    Run in Supabase to add HoloLens 2 columns
```

---

## 🤝 Credits
- Original Web Platform: [ARTHunt by Sanket Salvi](https://github.com/SanketSalviNITK/Augmented-Reality-Treasure-Hunt)
- HoloLens 2 port: Built with MRTK 3.3.0 + GLTFast + Microsoft QR WinRT API
