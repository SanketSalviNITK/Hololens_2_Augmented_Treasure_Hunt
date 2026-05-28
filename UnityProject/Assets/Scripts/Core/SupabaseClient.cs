using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace ARTHunt.Core
{
    /// <summary>
    /// Lightweight Supabase REST API client for HoloLens 2.
    /// Uses UnityWebRequest — no Supabase SDK required.
    /// Supports GET (events, leaderboard) and POST (telemetry).
    /// </summary>
    public class SupabaseClient : MonoBehaviour
    {
        public static SupabaseClient Instance { get; private set; }

        [SerializeField] private NetworkConfig _config;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ─────────────────────────────────────────────────────────────────────
        // Generic GET
        // ─────────────────────────────────────────────────────────────────────
        public async Task<T> GetAsync<T>(string url)
        {
            using var uwr = UnityWebRequest.Get(url);
            ApplyHeaders(uwr);

            var op = uwr.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (uwr.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[SupabaseClient] GET failed: {uwr.error}\nURL: {url}");
                return default;
            }

            try
            {
                return JsonConvert.DeserializeObject<T>(uwr.downloadHandler.text);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SupabaseClient] JSON parse error: {ex.Message}");
                return default;
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // Generic POST
        // ─────────────────────────────────────────────────────────────────────
        public async Task<bool> PostAsync(string url, object payload)
        {
            string json  = JsonConvert.SerializeObject(payload);
            byte[] bytes = Encoding.UTF8.GetBytes(json);

            using var uwr = new UnityWebRequest(url, "POST");
            uwr.uploadHandler   = new UploadHandlerRaw(bytes);
            uwr.downloadHandler = new DownloadHandlerBuffer();
            ApplyHeaders(uwr);

            var op = uwr.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (uwr.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[SupabaseClient] POST failed: {uwr.error}\nURL: {url}\nBody: {json}");
                return false;
            }

            Debug.Log($"[SupabaseClient] POST OK → {url}");
            return true;
        }

        // ─────────────────────────────────────────────────────────────────────
        // Domain-specific helpers
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>Fetches all active hunt events from Supabase.</summary>
        public Task<List<HuntEvent>> GetActiveEventsAsync()
            => GetAsync<List<HuntEvent>>(_config.EventsUrl);

        /// <summary>Fetches the live leaderboard for a specific event.</summary>
        public Task<List<LeaderboardEntry>> GetLeaderboardAsync(string eventId)
            => GetAsync<List<LeaderboardEntry>>(_config.LeaderboardUrl(eventId));

        /// <summary>Posts a single telemetry row to Supabase.</summary>
        public Task<bool> PostTelemetryAsync(TelemetryRow row)
            => PostAsync(_config.TelemetryInsertUrl, row);

        // ─────────────────────────────────────────────────────────────────────
        // Header helper
        // ─────────────────────────────────────────────────────────────────────
        private void ApplyHeaders(UnityWebRequest uwr)
        {
            foreach (var kv in _config.GetHeaders())
                uwr.SetRequestHeader(kv.Key, kv.Value);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Data Models — mirrors the Supabase schema
    // ─────────────────────────────────────────────────────────────────────────

    [Serializable]
    public class HuntEvent
    {
        [JsonProperty("id")]         public string          Id         { get; set; }
        [JsonProperty("event_name")] public string          EventName  { get; set; }
        [JsonProperty("markers")]    public List<MarkerDef> Markers    { get; set; }
        [JsonProperty("is_active")]  public bool            IsActive   { get; set; }
        [JsonProperty("created_at")] public string          CreatedAt  { get; set; }
    }

    [Serializable]
    public class MarkerDef
    {
        [JsonProperty("id")]          public string Id         { get; set; }
        [JsonProperty("name")]        public string Name       { get; set; }
        [JsonProperty("clue")]        public string Clue       { get; set; }
        [JsonProperty("target_url")]  public string TargetUrl  { get; set; }
        [JsonProperty("model_url")]   public string ModelUrl   { get; set; }
        [JsonProperty("qr_data")]     public string QrData     { get; set; }  // e.g. "arthunt:marker:UUID"
        [JsonProperty("model_scale")] public float  ModelScale { get; set; } = 0.3f;
    }

    [Serializable]
    public class TelemetryRow
    {
        [JsonProperty("event_id")]       public string event_id       { get; set; }
        [JsonProperty("participant_id")] public string participant_id { get; set; }
        [JsonProperty("marker_id")]      public string marker_id      { get; set; }
        [JsonProperty("delta_t_seconds")]public double delta_t_seconds{ get; set; }
        [JsonProperty("hint_used")]      public bool   hint_used      { get; set; }
        [JsonProperty("qr_confirmed")]   public bool   qr_confirmed   { get; set; } = true;
        [JsonProperty("platform")]       public string platform       { get; set; } = "hololens2";
        [JsonProperty("device_info")]    public object device_info    { get; set; }
    }

    [Serializable]
    public class LeaderboardEntry
    {
        [JsonProperty("participant_id")]     public string participant_id     { get; set; }
        [JsonProperty("markers_found")]      public int    markers_found      { get; set; }
        [JsonProperty("total_time_seconds")] public double total_time_seconds { get; set; }
        [JsonProperty("hints_used")]         public int    hints_used         { get; set; }
        [JsonProperty("platform")]           public string platform           { get; set; }
    }
}
