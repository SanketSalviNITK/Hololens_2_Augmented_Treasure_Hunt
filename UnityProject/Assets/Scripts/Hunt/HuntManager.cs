using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ARTHunt.Core;

namespace ARTHunt.Hunt
{
    /// <summary>
    /// Central quest state machine.
    /// Controls event loading, marker progression, and quest completion.
    /// Subscribe to its events to drive UI and overlays.
    /// </summary>
    public class HuntManager : MonoBehaviour
    {
        public static HuntManager Instance { get; private set; }

        // ── Inspector ─────────────────────────────────────────────────────────
        [Header("References")]
        [SerializeField] private SupabaseClient _supabase;

        // ── Events ────────────────────────────────────────────────────────────
        public event Action<List<HuntEvent>>    OnEventsLoaded;
        public event Action<HuntEvent>          OnEventStarted;
        public event Action<MarkerDef, int>     OnMarkerUnlocked;   // (marker, indexInSequence)
        public event Action<MarkerDef>          OnMarkerDetected;   // QR scanned + confirmed
        public event Action                     OnQuestComplete;

        // ── State ─────────────────────────────────────────────────────────────
        public HuntEvent          ActiveEvent      { get; private set; }
        public List<HuntEvent>    AvailableEvents  { get; private set; } = new();
        public int                CurrentMarkerIdx { get; private set; } = 0;
        public MarkerDef          CurrentMarker    => ActiveEvent?.Markers?[CurrentMarkerIdx];
        public List<string>       FoundMarkerIds   { get; private set; } = new();
        public bool               IsQuestActive    => ActiveEvent != null;

        /// <summary>QR data strings → MarkerDef for fast lookup during scanning.</summary>
        private Dictionary<string, MarkerDef> _qrLookup = new();

        // ── Lifecycle ─────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>Fetch active events from Supabase and broadcast them.</summary>
        public async Task LoadEventsAsync()
        {
            Debug.Log("[HuntManager] Fetching events...");
            AvailableEvents = await _supabase.GetActiveEventsAsync() ?? new List<HuntEvent>();
            Debug.Log($"[HuntManager] {AvailableEvents.Count} event(s) loaded.");
            OnEventsLoaded?.Invoke(AvailableEvents);
        }

        /// <summary>Player selects an event to join.</summary>
        public void StartEvent(HuntEvent evt)
        {
            ActiveEvent      = evt;
            CurrentMarkerIdx = 0;
            FoundMarkerIds.Clear();
            _qrLookup.Clear();

            // Build QR lookup table from marker definitions
            foreach (var m in evt.Markers)
            {
                string key = string.IsNullOrEmpty(m.QrData) ? $"arthunt:marker:{m.Id}" : m.QrData;
                _qrLookup[key] = m;
                m.QrData       = key; // Ensure QrData is set
            }

            Debug.Log($"[HuntManager] Event started: {evt.EventName} | {evt.Markers.Count} markers");
            AppManager.Instance.TransitionTo(AppManager.AppState.EventSelected);
            OnEventStarted?.Invoke(evt);
            UnlockCurrentMarker();
        }

        /// <summary>
        /// Called by MarkerDetector when a QR code is decoded.
        /// Returns true if this QR matches the current expected marker.
        /// </summary>
        public bool TryRegisterQRScan(string qrData, Vector3 worldPosition)
        {
            if (!IsQuestActive) return false;

            if (!_qrLookup.TryGetValue(qrData, out MarkerDef scannedMarker))
            {
                Debug.Log($"[HuntManager] QR '{qrData}' not in this event.");
                return false;
            }

            if (FoundMarkerIds.Contains(scannedMarker.Id))
            {
                Debug.Log($"[HuntManager] Marker '{scannedMarker.Name}' already found.");
                return false;
            }

            // Sequential: must be the current marker
            if (scannedMarker.Id != CurrentMarker?.Id)
            {
                Debug.Log($"[HuntManager] Marker '{scannedMarker.Name}' is not the current target.");
                return false;
            }

            // ✅ Valid scan!
            FoundMarkerIds.Add(scannedMarker.Id);
            AppManager.Instance.TransitionTo(AppManager.AppState.MarkerFound);
            OnMarkerDetected?.Invoke(scannedMarker);
            Debug.Log($"[HuntManager] ✅ Marker found: {scannedMarker.Name}");

            // Advance to next marker after a short delay (let overlay appear)
            _ = AdvanceAfterDelayAsync(scannedMarker, 3f);
            return true;
        }

        // ── Private ───────────────────────────────────────────────────────────

        private void UnlockCurrentMarker()
        {
            if (CurrentMarker == null) return;
            AppManager.Instance.TransitionTo(AppManager.AppState.QuestActive);
            OnMarkerUnlocked?.Invoke(CurrentMarker, CurrentMarkerIdx);
            Debug.Log($"[HuntManager] 🔓 Seeking marker {CurrentMarkerIdx + 1}: {CurrentMarker.Name}");
        }

        private async Task AdvanceAfterDelayAsync(MarkerDef found, float delaySeconds)
        {
            await Task.Delay(TimeSpan.FromSeconds(delaySeconds));

            CurrentMarkerIdx++;

            if (CurrentMarkerIdx >= ActiveEvent.Markers.Count)
            {
                // All markers found!
                AppManager.Instance.TransitionTo(AppManager.AppState.QuestComplete);
                OnQuestComplete?.Invoke();
                Debug.Log("[HuntManager] 🏆 Quest complete!");
            }
            else
            {
                UnlockCurrentMarker();
            }
        }

        public void AbandonQuest()
        {
            ActiveEvent      = null;
            CurrentMarkerIdx = 0;
            FoundMarkerIds.Clear();
            _qrLookup.Clear();
            AppManager.Instance.ReturnToMainMenu();
        }
    }
}
