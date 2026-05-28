using UnityEngine;
using TMPro;
using ARTHunt.Core;
using ARTHunt.Hunt;

namespace ARTHunt.UI
{
    /// <summary>
    /// Holographic HUD panel that displays the current riddle/clue and quest progress.
    /// Follows the user's gaze via MRTK's SolverHandler + Follow solver (tag-along).
    ///
    /// Scene Setup:
    ///   - Attach to a Canvas with MRTK Follow solver for tag-along behavior.
    ///   - Assign all TMP Text fields.
    ///   - Wire _hintButton's OnClick to OnHintButtonPressed().
    ///   - Wire _abandonButton's OnClick to OnAbandonButtonPressed().
    /// </summary>
    public class CluePanel : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text  _eventNameLabel;
        [SerializeField] private TMP_Text  _progressLabel;    // e.g. "Clue 2 of 5"
        [SerializeField] private TMP_Text  _clueLabel;        // The riddle text
        [SerializeField] private TMP_Text  _markerNameLabel;  // e.g. "Find: The Red Door"
        [SerializeField] private TMP_Text  _hintButtonLabel;
        [SerializeField] private GameObject _hintRevealArea;  // Hidden until hint used
        [SerializeField] private TMP_Text  _hintRevealText;
        [SerializeField] private UnityEngine.UI.Button _hintButton;
        [SerializeField] private UnityEngine.UI.Button _abandonButton;

        [Header("State")]
        [SerializeField] private bool _hintRevealed = false;

        // ── Lifecycle ─────────────────────────────────────────────────────────
        private void Start()
        {
            if (HuntManager.Instance != null)
            {
                HuntManager.Instance.OnEventStarted    += OnEventStarted;
                HuntManager.Instance.OnMarkerUnlocked  += OnMarkerUnlocked;
                HuntManager.Instance.OnMarkerDetected  += OnMarkerDetected;
                HuntManager.Instance.OnQuestComplete   += OnQuestComplete;
            }

            if (AppManager.Instance != null)
                AppManager.Instance.OnStateChanged += OnAppStateChanged;

            gameObject.SetActive(false); // Hidden until quest starts
        }

        private void OnDestroy()
        {
            if (HuntManager.Instance != null)
            {
                HuntManager.Instance.OnEventStarted    -= OnEventStarted;
                HuntManager.Instance.OnMarkerUnlocked  -= OnMarkerUnlocked;
                HuntManager.Instance.OnMarkerDetected  -= OnMarkerDetected;
                HuntManager.Instance.OnQuestComplete   -= OnQuestComplete;
            }
            if (AppManager.Instance != null)
                AppManager.Instance.OnStateChanged -= OnAppStateChanged;
        }

        // ── HuntManager Callbacks ─────────────────────────────────────────────

        private void OnEventStarted(HuntEvent evt)
        {
            if (_eventNameLabel != null) _eventNameLabel.text = evt.EventName;
            gameObject.SetActive(true);
            Debug.Log("[CluePanel] Panel activated for event: " + evt.EventName);
        }

        private void OnMarkerUnlocked(MarkerDef marker, int index)
        {
            _hintRevealed = false;

            int total = HuntManager.Instance.ActiveEvent?.Markers?.Count ?? 0;

            if (_progressLabel  != null) _progressLabel.text  = $"Clue {index + 1} of {total}";
            if (_markerNameLabel!= null) _markerNameLabel.text = $"Seeking: {marker.Name}";
            if (_clueLabel      != null) _clueLabel.text       = string.IsNullOrEmpty(marker.Clue)
                                                                    ? "Find the marker and scan its QR code!"
                                                                    : marker.Clue;

            // Reset hint area
            if (_hintRevealArea != null) _hintRevealArea.SetActive(false);
            if (_hintRevealText != null) _hintRevealText.text = "";
            if (_hintButton     != null) _hintButton.interactable = true;

            Debug.Log($"[CluePanel] Updated for marker [{index + 1}]: {marker.Name}");
        }

        private void OnMarkerDetected(MarkerDef marker)
        {
            if (_clueLabel != null)
                _clueLabel.text = $"✅ Found: {marker.Name}!\nMoving to next clue...";
            if (_hintButton != null)
                _hintButton.interactable = false;
        }

        private void OnQuestComplete()
        {
            if (_clueLabel      != null) _clueLabel.text       = "🏆 All clues found! Quest complete!";
            if (_progressLabel  != null) _progressLabel.text   = "Complete!";
            if (_markerNameLabel!= null) _markerNameLabel.text = "";
            if (_hintButton     != null) _hintButton.interactable = false;
        }

        // ── Button Handlers ───────────────────────────────────────────────────

        public void OnHintButtonPressed()
        {
            if (_hintRevealed) return;

            var current = HuntManager.Instance?.CurrentMarker;
            if (current == null) return;

            _hintRevealed = true;

            // Register hint usage for telemetry
            TelemetryLogger.Instance?.RegisterHintUsed();

            // Reveal hint (using marker name as a secondary hint)
            if (_hintRevealArea != null) _hintRevealArea.SetActive(true);
            if (_hintRevealText != null)
                _hintRevealText.text = $"💡 Hint: Look for something called '{current.Name}'";
            if (_hintButton     != null) _hintButton.interactable = false;

            Debug.Log($"[CluePanel] Hint revealed for: {current.Name}");
        }

        public void OnAbandonButtonPressed()
        {
            HuntManager.Instance?.AbandonQuest();
            gameObject.SetActive(false);
        }

        // ── App State ─────────────────────────────────────────────────────────

        private void OnAppStateChanged(AppManager.AppState state)
        {
            bool show = state == AppManager.AppState.QuestActive
                     || state == AppManager.AppState.MarkerFound;
            gameObject.SetActive(show);
        }
    }
}
