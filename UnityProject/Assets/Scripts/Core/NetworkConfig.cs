using UnityEngine;
using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace ARTHunt.Core
{
    /// <summary>
    /// Loads and exposes the runtime configuration from StreamingAssets/config.json.
    /// Supports both cloud Supabase and a local network fallback server.
    /// </summary>
    public class NetworkConfig : MonoBehaviour
    {
        // ── Serialized Config ─────────────────────────────────────────────────
        [Serializable]
        private class ConfigData
        {
            public string supabaseUrl        = "";
            public string supabaseAnonKey    = "";
            public string adminPassword      = "";
            public bool   useLocalServer     = false;
            public string localServerUrl     = "http://192.168.1.100:3000";
            public string appVersion         = "1.0.0";
        }

        // ── Public Properties ─────────────────────────────────────────────────
        public bool   IsConfigValid    { get; private set; }
        public string BaseUrl          { get; private set; }   // Active base URL
        public string SupabaseAnonKey  { get; private set; }
        public string AdminPassword    { get; private set; }
        public bool   UseLocalServer   { get; private set; }
        public string AppVersion       { get; private set; }

        // ── Supabase Headers Helper ───────────────────────────────────────────
        /// <summary>Returns required Supabase REST API headers.</summary>
        public System.Collections.Generic.Dictionary<string, string> GetHeaders()
        {
            return new System.Collections.Generic.Dictionary<string, string>
            {
                { "apikey",        SupabaseAnonKey },
                { "Authorization", $"Bearer {SupabaseAnonKey}" },
                { "Content-Type",  "application/json" },
                { "Prefer",        "return=representation" }
            };
        }

        // ── Config Loading ────────────────────────────────────────────────────
        public async Task LoadConfigAsync()
        {
            string configPath = Path.Combine(Application.streamingAssetsPath, "config.json");

            try
            {
                string json;

#if UNITY_ANDROID
                // Android requires UnityWebRequest to read StreamingAssets
                using var uwr = UnityEngine.Networking.UnityWebRequest.Get(configPath);
                var op = uwr.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                json = uwr.downloadHandler.text;
#else
                json = await File.ReadAllTextAsync(configPath);
#endif

                var cfg       = JsonConvert.DeserializeObject<ConfigData>(json);
                SupabaseAnonKey = cfg.supabaseAnonKey;
                AdminPassword   = cfg.adminPassword;
                UseLocalServer  = cfg.useLocalServer;
                AppVersion      = cfg.appVersion;

                // Resolve active base URL
                BaseUrl = cfg.useLocalServer && !string.IsNullOrEmpty(cfg.localServerUrl)
                    ? cfg.localServerUrl.TrimEnd('/')
                    : cfg.supabaseUrl.TrimEnd('/');

                IsConfigValid = !string.IsNullOrEmpty(BaseUrl) && !string.IsNullOrEmpty(SupabaseAnonKey);
                Debug.Log($"[NetworkConfig] Loaded. BaseUrl={BaseUrl}, LocalServer={UseLocalServer}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NetworkConfig] Failed to load config.json: {ex.Message}");
                IsConfigValid = false;
            }
        }

        // ── URL Builders ──────────────────────────────────────────────────────
        public string EventsUrl          => $"{BaseUrl}/rest/v1/events?is_active=eq.true&select=*";
        public string TelemetryInsertUrl => $"{BaseUrl}/rest/v1/player_telemetry";
        public string LeaderboardUrl(string eventId)
            => $"{BaseUrl}/rest/v1/leaderboard?event_id=eq.{eventId}&select=*";
    }
}
