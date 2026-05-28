using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using ARTHunt.Core;
using ARTHunt.Hunt;

namespace ARTHunt.UI
{
    /// <summary>
    /// Holographic world-space leaderboard panel.
    /// Polls the Supabase leaderboard view every N seconds and updates the display.
    ///
    /// Scene Setup:
    ///   - Place on a world-space Canvas. Add MRTK Billboard so it always faces the user.
    ///   - Assign _rowTemplate (prefab with Rank/Name/Time/Hints labels).
    ///   - Assign _contentRoot, _statusLabel, _supabase reference.
    /// </summary>
    public class LeaderboardPanel : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text  _headerLabel;
        [SerializeField] private TMP_Text  _statusLabel;
        [SerializeField] private Transform _contentRoot;
        [SerializeField] private GameObject _rowTemplate;

        [Header("Settings")]
        [SerializeField] private float _pollIntervalSeconds = 10f;

        [Header("References")]
        [SerializeField] private SupabaseClient _supabase;

        // ── State ─────────────────────────────────────────────────────────────
        private string _activeEventId;
        private Coroutine _pollCoroutine;

        // ── Lifecycle ─────────────────────────────────────────────────────────
        private void Start()
        {
            if (HuntManager.Instance != null)
            {
                HuntManager.Instance.OnEventStarted  += OnEventStarted;
                HuntManager.Instance.OnQuestComplete += OnQuestComplete;
            }

            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            StopPolling();
            if (HuntManager.Instance != null)
            {
                HuntManager.Instance.OnEventStarted  -= OnEventStarted;
                HuntManager.Instance.OnQuestComplete -= OnQuestComplete;
            }
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private void OnEventStarted(HuntEvent evt)
        {
            _activeEventId = evt.Id;
            if (_headerLabel != null) _headerLabel.text = $"🏆 {evt.EventName} — Live Standings";
        }

        private void OnQuestComplete()
        {
            // Show leaderboard automatically when player completes quest
            gameObject.SetActive(true);
            StartPolling();
        }

        // ── Polling ───────────────────────────────────────────────────────────

        public void ShowAndStartPolling()
        {
            gameObject.SetActive(true);
            StartPolling();
        }

        public void HideAndStopPolling()
        {
            gameObject.SetActive(false);
            StopPolling();
        }

        private void StartPolling()
        {
            StopPolling();
            _pollCoroutine = StartCoroutine(PollRoutine());
        }

        private void StopPolling()
        {
            if (_pollCoroutine != null)
            {
                StopCoroutine(_pollCoroutine);
                _pollCoroutine = null;
            }
        }

        private IEnumerator PollRoutine()
        {
            while (true)
            {
                _ = FetchAndDisplayAsync();
                yield return new WaitForSeconds(_pollIntervalSeconds);
            }
        }

        private async System.Threading.Tasks.Task FetchAndDisplayAsync()
        {
            if (string.IsNullOrEmpty(_activeEventId))
            {
                SetStatus("No active event selected.");
                return;
            }

            SetStatus("Refreshing...");
            var entries = await _supabase.GetLeaderboardAsync(_activeEventId);

            if (entries == null || entries.Count == 0)
            {
                SetStatus("No entries yet. Be the first to find a clue!");
                return;
            }

            SetStatus("");
            ClearRows();

            for (int i = 0; i < entries.Count; i++)
                CreateRow(i + 1, entries[i]);
        }

        // ── Row Factory ───────────────────────────────────────────────────────

        private void CreateRow(int rank, LeaderboardEntry entry)
        {
            if (_rowTemplate == null || _contentRoot == null) return;

            var row = Instantiate(_rowTemplate, _contentRoot);
            row.SetActive(true);

            SetLabel(row, "RankLabel",    $"#{rank}");
            SetLabel(row, "NameLabel",    entry.participant_id ?? "—");
            SetLabel(row, "FoundLabel",   $"{entry.markers_found} clues");
            SetLabel(row, "TimeLabel",    FormatTime(entry.total_time_seconds));
            SetLabel(row, "PlatformLabel", entry.platform == "hololens2" ? "🥽 HL2" : "📱 Web");

            // Highlight current player's row
            if (entry.participant_id == AppManager.Instance?.PlayerName)
            {
                var img = row.GetComponent<UnityEngine.UI.Image>();
                if (img != null) img.color = new Color(0.2f, 0.8f, 0.4f, 0.3f);
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void SetLabel(GameObject row, string childName, string text)
        {
            var lbl = row.transform.Find(childName)?.GetComponent<TMP_Text>();
            if (lbl != null) lbl.text = text;
        }

        private void ClearRows()
        {
            if (_contentRoot == null) return;
            for (int i = _contentRoot.childCount - 1; i >= 0; i--)
                Destroy(_contentRoot.GetChild(i).gameObject);
        }

        private void SetStatus(string msg)
        {
            if (_statusLabel != null) _statusLabel.text = msg;
        }

        private static string FormatTime(double seconds)
        {
            if (seconds <= 0) return "—";
            var ts = System.TimeSpan.FromSeconds(seconds);
            return ts.TotalMinutes >= 1
                ? $"{(int)ts.TotalMinutes}m {ts.Seconds}s"
                : $"{ts.Seconds}s";
        }
    }
}
