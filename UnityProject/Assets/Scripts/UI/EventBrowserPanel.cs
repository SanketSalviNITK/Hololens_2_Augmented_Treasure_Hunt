using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Threading.Tasks;
using ARTHunt.Core;
using ARTHunt.Hunt;

namespace ARTHunt.UI
{
    /// <summary>
    /// Holographic panel that lists available hunt events fetched from Supabase.
    /// Uses MRTK world-space Canvas.
    ///
    /// Scene Setup:
    ///   - Attach to a MRTK Canvas GameObject positioned ~1.5m in front of the user.
    ///   - Assign _eventCardTemplate (a prefab with TMP labels for name/date).
    ///   - Assign _contentRoot (the ScrollView content RectTransform).
    ///   - Assign _statusLabel, _playerNameInput, _joinButton.
    /// </summary>
    public class EventBrowserPanel : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text          _statusLabel;
        [SerializeField] private TMP_InputField    _playerNameInput;
        [SerializeField] private Transform         _contentRoot;
        [SerializeField] private GameObject        _eventCardTemplate;
        [SerializeField] private UnityEngine.UI.Button _refreshButton;

        [Header("Settings")]
        [SerializeField] private float _autoRefreshInterval = 30f;

        // ── State ─────────────────────────────────────────────────────────────
        private List<HuntEvent> _events   = new();
        private HuntEvent       _selected;
        private float           _nextRefresh;

        // ── Lifecycle ─────────────────────────────────────────────────────────
        private void OnEnable()
        {
            AppManager.Instance.OnStateChanged += OnAppStateChanged;
            _ = RefreshAsync();
        }

        private void OnDisable()
        {
            if (AppManager.Instance != null)
                AppManager.Instance.OnStateChanged -= OnAppStateChanged;
        }

        private void Update()
        {
            if (Time.time >= _nextRefresh)
            {
                _nextRefresh = Time.time + _autoRefreshInterval;
                _ = RefreshAsync();
            }
        }

        // ── Refresh ───────────────────────────────────────────────────────────

        public async Task RefreshAsync()
        {
            SetStatus("Loading events...");
            ClearCards();

            await HuntManager.Instance.LoadEventsAsync();
            _events = HuntManager.Instance.AvailableEvents;

            if (_events == null || _events.Count == 0)
            {
                SetStatus("No active events found. Ask your researcher to start an event!");
                return;
            }

            SetStatus($"{_events.Count} event(s) available. Point your gaze at one to select it.");

            foreach (var evt in _events)
                CreateEventCard(evt);
        }

        // ── Card Factory ──────────────────────────────────────────────────────

        private void CreateEventCard(HuntEvent evt)
        {
            if (_eventCardTemplate == null || _contentRoot == null) return;

            var card = Instantiate(_eventCardTemplate, _contentRoot);
            card.SetActive(true);

            // Find labels by name convention (set in prefab)
            var nameLabel = card.transform.Find("NameLabel")?.GetComponent<TMP_Text>();
            var infoLabel = card.transform.Find("InfoLabel")?.GetComponent<TMP_Text>();

            if (nameLabel != null)
                nameLabel.text = evt.EventName;
            if (infoLabel != null)
                infoLabel.text = $"{evt.Markers?.Count ?? 0} clues  •  Created {FormatDate(evt.CreatedAt)}";

            // Wire up the card's join button
            var btn = card.GetComponentInChildren<UnityEngine.UI.Button>();
            if (btn != null)
                btn.onClick.AddListener(() => OnEventCardPressed(evt));
        }

        // ── Join Flow ─────────────────────────────────────────────────────────

        private void OnEventCardPressed(HuntEvent evt)
        {
            _selected = evt;
            SetStatus($"Selected: {evt.EventName}\nEnter your name and tap JOIN.");

            if (_playerNameInput != null)
                _playerNameInput.Select();
        }

        public void OnJoinButtonPressed()
        {
            if (_selected == null)
            {
                SetStatus("Please select an event first.");
                return;
            }

            string playerName = _playerNameInput != null
                ? _playerNameInput.text.Trim()
                : "Hunter";

            if (string.IsNullOrEmpty(playerName)) playerName = "Hunter";

            AppManager.Instance.SetPlayerName(playerName);
            HuntManager.Instance.StartEvent(_selected);
            gameObject.SetActive(false); // Hide the browser panel
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void ClearCards()
        {
            if (_contentRoot == null) return;
            for (int i = _contentRoot.childCount - 1; i >= 0; i--)
                Destroy(_contentRoot.GetChild(i).gameObject);
        }

        private void SetStatus(string msg)
        {
            if (_statusLabel != null)
                _statusLabel.text = msg;
            Debug.Log($"[EventBrowserPanel] {msg}");
        }

        private void OnAppStateChanged(AppManager.AppState state)
        {
            // Show browser only in MainMenu state
            gameObject.SetActive(state == AppManager.AppState.MainMenu);
        }

        private static string FormatDate(string iso)
        {
            if (System.DateTime.TryParse(iso, out var dt))
                return dt.ToString("MMM d");
            return "—";
        }
    }
}
