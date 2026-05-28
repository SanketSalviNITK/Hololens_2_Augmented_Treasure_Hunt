using UnityEngine;
using System;
using System.Threading.Tasks;
using ARTHunt.Core;
using ARTHunt.Hunt;

namespace ARTHunt.Hunt
{
    /// <summary>
    /// Records player behavior metrics and POSTs them to the Supabase
    /// player_telemetry table in real-time.
    ///
    /// Equivalent to the web app's "silent dashcam" mechanism, adapted for HoloLens 2.
    /// Tracks:
    ///   - Detection timestamps per marker
    ///   - Time delta between consecutive marker finds
    ///   - Hint usage count
    ///   - Platform (always "hololens2")
    /// </summary>
    public class TelemetryLogger : MonoBehaviour
    {
        public static TelemetryLogger Instance { get; private set; }

        [Header("References")]
        [SerializeField] private SupabaseClient _supabase;

        // ── State ─────────────────────────────────────────────────────────────
        private string _currentEventId;
        private float  _sessionStartTime;
        private float  _lastMarkerTime;
        private int    _hintCount;

        // ── Lifecycle ─────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            // Wire up to HuntManager events
            if (HuntManager.Instance != null)
            {
                HuntManager.Instance.OnEventStarted   += OnEventStarted;
                HuntManager.Instance.OnMarkerDetected += OnMarkerDetected;
            }
            else
            {
                Debug.LogWarning("[TelemetryLogger] HuntManager not found — telemetry disabled.");
            }
        }

        private void OnDestroy()
        {
            if (HuntManager.Instance != null)
            {
                HuntManager.Instance.OnEventStarted   -= OnEventStarted;
                HuntManager.Instance.OnMarkerDetected -= OnMarkerDetected;
            }
        }

        // ── Session Control ───────────────────────────────────────────────────

        public void RegisterHintUsed()
        {
            _hintCount++;
            Debug.Log($"[TelemetryLogger] Hint used. Total: {_hintCount}");
        }

        // ── HuntManager Callbacks ─────────────────────────────────────────────

        private void OnEventStarted(HuntEvent evt)
        {
            _currentEventId  = evt.Id;
            _sessionStartTime = Time.realtimeSinceStartup;
            _lastMarkerTime   = _sessionStartTime;
            _hintCount        = 0;
            Debug.Log($"[TelemetryLogger] Session started for event: {evt.EventName}");
        }

        private void OnMarkerDetected(MarkerDef marker)
        {
            _ = LogMarkerAsync(marker);
        }

        // ── Async POST ────────────────────────────────────────────────────────

        private async Task LogMarkerAsync(MarkerDef marker)
        {
            float now      = Time.realtimeSinceStartup;
            double deltaT  = now - _lastMarkerTime;
            _lastMarkerTime = now;

            bool hintWasUsed = _hintCount > 0;
            _hintCount = 0; // Reset hint counter after each marker

            var row = new TelemetryRow
            {
                event_id        = _currentEventId,
                participant_id  = AppManager.Instance?.PlayerName ?? "unknown",
                marker_id       = marker.Id,
                delta_t_seconds = deltaT,
                hint_used       = hintWasUsed,
                qr_confirmed    = true,
                platform        = "hololens2",
                device_info     = BuildDeviceInfo()
            };

            bool success = await _supabase.PostTelemetryAsync(row);
            if (success)
                Debug.Log($"[TelemetryLogger] ✅ Telemetry logged for marker: {marker.Name}, Δt={deltaT:F2}s");
            else
                Debug.LogWarning($"[TelemetryLogger] ⚠️ Failed to log telemetry for marker: {marker.Name}");
        }

        // ── Device Info ───────────────────────────────────────────────────────

        private object BuildDeviceInfo()
        {
            return new
            {
                platform       = Application.platform.ToString(),
                unity_version  = Application.unityVersion,
                device_model   = SystemInfo.deviceModel,
                device_name    = SystemInfo.deviceName,
                os             = SystemInfo.operatingSystem,
                memory_mb      = SystemInfo.systemMemorySize,
                app_version    = Application.version
            };
        }
    }
}
