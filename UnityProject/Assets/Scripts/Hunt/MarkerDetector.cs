using UnityEngine;
using System;
using System.Collections.Generic;
using ARTHunt.Hunt;

#if WINDOWS_UWP
using Microsoft.MixedReality.QR;
using Windows.Perception.Spatial;
using Windows.Foundation;
#endif

namespace ARTHunt.Hunt
{
    /// <summary>
    /// HoloLens 2 QR Code Detector.
    ///
    /// Uses the Microsoft.MixedReality.QR WinRT API (available natively on HoloLens 2).
    /// Decodes QR data, computes world-space anchor position, and notifies HuntManager.
    ///
    /// QR Format expected: "arthunt:marker:{MARKER_UUID}"
    ///
    /// SETUP REQUIRED:
    ///   1. Enable WebCam capability in Player Settings → Publishing Settings.
    ///   2. Ensure "com.microsoft.mixedreality.openxr" >= 1.12.1 is in manifest.json.
    ///   3. For the QR DLL: import Microsoft.MixedReality.QR via NuGet for Unity.
    ///      (NuGet package: Microsoft.MixedReality.QR, version 0.5.3062)
    /// </summary>
    public class MarkerDetector : MonoBehaviour
    {
        public static MarkerDetector Instance { get; private set; }

        // ── Events ────────────────────────────────────────────────────────────
        /// <summary>Fired when a valid QR code is freshly decoded.</summary>
        public event Action<string, Vector3> OnQRCodeDetected;

        // ── Inspector ─────────────────────────────────────────────────────────
        [Header("Settings")]
        [SerializeField, Tooltip("Minimum interval between repeated scans of the same QR code (seconds).")]
        private float _scanCooldown = 3f;

        [SerializeField, Tooltip("Prefix that valid treasure hunt QR codes must start with.")]
        private string _qrPrefix = "arthunt:marker:";

        // ── Runtime State ─────────────────────────────────────────────────────
        private bool _isRunning;
        private readonly Dictionary<string, float> _lastScanTime = new();

#if WINDOWS_UWP
        private QRCodeWatcher _watcher;
        private SpatialCoordinateSystem _rootCoordinateSystem;
#endif

        // ── Lifecycle ─────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private async void Start()
        {
#if WINDOWS_UWP
            // Request QRCodeWatcher access
            var access = await QRCodeWatcher.RequestAccessAsync();
            if (access != QRCodeWatcherAccessStatus.Allowed)
            {
                Debug.LogError("[MarkerDetector] QR camera access denied.");
                return;
            }

            _rootCoordinateSystem = Windows.Perception.Spatial.SpatialLocator
                .GetDefault()
                .CreateStationaryFrameOfReferenceAtCurrentLocation()
                .CoordinateSystem;

            _watcher         = new QRCodeWatcher();
            _watcher.Added   += OnQRAdded;
            _watcher.Updated += OnQRUpdated;
            Debug.Log("[MarkerDetector] QRCodeWatcher initialised.");
#else
            Debug.LogWarning("[MarkerDetector] QR tracking is only active on HoloLens 2 (UWP).");
#endif
        }

        private void OnDestroy()
        {
            StopDetection();
        }

        // ── Public API ────────────────────────────────────────────────────────

        public void StartDetection()
        {
            if (_isRunning) return;
            _isRunning = true;
#if WINDOWS_UWP
            _watcher?.Start();
            Debug.Log("[MarkerDetector] Detection STARTED.");
#else
            Debug.LogWarning("[MarkerDetector] StartDetection called — not on UWP, using simulation mode.");
#endif
        }

        public void StopDetection()
        {
            if (!_isRunning) return;
            _isRunning = false;
#if WINDOWS_UWP
            _watcher?.Stop();
            Debug.Log("[MarkerDetector] Detection STOPPED.");
#endif
        }

        // ── Editor / PC Simulation ────────────────────────────────────────────
        /// <summary>
        /// Call this from the Unity Editor or a debug button to simulate a QR scan.
        /// Usage: MarkerDetector.Instance.SimulateScan("arthunt:marker:YOUR_MARKER_ID");
        /// </summary>
        public void SimulateScan(string qrData)
        {
            Debug.Log($"[MarkerDetector] 🧪 Simulated scan: {qrData}");
            ProcessQRCode(qrData, Vector3.zero);
        }

        // ── Private QR Callbacks ──────────────────────────────────────────────
#if WINDOWS_UWP
        private void OnQRAdded(object sender, QRCodeAddedEventArgs args)
            => UnityEngine.WSA.Application.InvokeOnAppThread(() => HandleQR(args.Code), false);

        private void OnQRUpdated(object sender, QRCodeUpdatedEventArgs args)
            => UnityEngine.WSA.Application.InvokeOnAppThread(() => HandleQR(args.Code), false);

        private void HandleQR(QRCode code)
        {
            string data = code.Data;
            if (string.IsNullOrEmpty(data)) return;

            // Get world position from the QR code's spatial graph node
            Vector3 worldPos = Vector3.zero;
            try
            {
                var nodeId = code.SpatialGraphNodeId;
                var scs    = Microsoft.MixedReality.OpenXR.SpatialGraphNode.FromStaticNodeId(nodeId);
                if (scs != null && scs.TryLocate(UnityEngine.XR.OpenXR.Features.PerceptionTimestamp.Now, out Pose pose))
                    worldPos = pose.position;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MarkerDetector] Couldn't locate QR spatial node: {ex.Message}");
            }

            ProcessQRCode(data, worldPos);
        }
#endif

        private void ProcessQRCode(string qrData, Vector3 worldPosition)
        {
            // Only process ARTHunt QR codes
            if (!qrData.StartsWith(_qrPrefix, StringComparison.OrdinalIgnoreCase))
                return;

            // Cooldown check to avoid duplicate firings
            float now = Time.realtimeSinceStartup;
            if (_lastScanTime.TryGetValue(qrData, out float lastTime))
            {
                if (now - lastTime < _scanCooldown) return;
            }
            _lastScanTime[qrData] = now;

            Debug.Log($"[MarkerDetector] ✅ QR detected: {qrData} @ {worldPosition}");
            OnQRCodeDetected?.Invoke(qrData, worldPosition);

            // Forward to HuntManager
            if (HuntManager.Instance != null)
                HuntManager.Instance.TryRegisterQRScan(qrData, worldPosition);
        }
    }
}
