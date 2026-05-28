using UnityEngine;
using System;

namespace ARTHunt.Core
{
    /// <summary>
    /// Central application state machine for the HoloLens 2 AR Treasure Hunt.
    /// Manages top-level transitions and global event broadcasting.
    /// </summary>
    public class AppManager : MonoBehaviour
    {
        public static AppManager Instance { get; private set; }

        // ── App States ───────────────────────────────────────────────────────
        public enum AppState
        {
            Initializing,   // Loading config, connecting to Supabase
            MainMenu,       // Player sees welcome + event browser
            EventSelected,  // A hunt event has been chosen
            QuestActive,    // Player is actively hunting markers
            MarkerFound,    // A QR code was successfully decoded
            QuestComplete,  // All markers found
            Error           // Unrecoverable error state
        }

        // ── Events ───────────────────────────────────────────────────────────
        public event Action<AppState> OnStateChanged;
        public event Action<string>   OnErrorOccurred;

        // ── State ────────────────────────────────────────────────────────────
        public AppState CurrentState { get; private set; } = AppState.Initializing;

        [Header("Player Info")]
        [SerializeField, Tooltip("Set at runtime when player enters their name.")]
        private string _playerName = "Hunter";
        public  string PlayerName => _playerName;

        [Header("References")]
        [SerializeField] private NetworkConfig _networkConfig;

        // ── Lifecycle ────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private async void Start()
        {
            Debug.Log("[AppManager] Initializing...");
            await _networkConfig.LoadConfigAsync();

            if (_networkConfig.IsConfigValid)
            {
                TransitionTo(AppState.MainMenu);
                Debug.Log("[AppManager] Config loaded. Ready.");
            }
            else
            {
                HandleError("Configuration is missing or invalid. Please add config.json to StreamingAssets.");
            }
        }

        // ── State Machine ────────────────────────────────────────────────────
        public void TransitionTo(AppState newState)
        {
            if (newState == CurrentState) return;

            Debug.Log($"[AppManager] State: {CurrentState} → {newState}");
            CurrentState = newState;
            OnStateChanged?.Invoke(newState);
        }

        public void SetPlayerName(string name)
        {
            _playerName = string.IsNullOrWhiteSpace(name) ? "Hunter" : name.Trim();
            Debug.Log($"[AppManager] Player name set: {_playerName}");
        }

        public void HandleError(string message)
        {
            Debug.LogError($"[AppManager] ERROR: {message}");
            CurrentState = AppState.Error;
            OnErrorOccurred?.Invoke(message);
            OnStateChanged?.Invoke(AppState.Error);
        }

        public void ReturnToMainMenu()
        {
            TransitionTo(AppState.MainMenu);
        }
    }
}
