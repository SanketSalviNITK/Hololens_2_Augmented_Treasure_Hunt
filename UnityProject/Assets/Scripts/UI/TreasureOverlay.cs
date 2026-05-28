using UnityEngine;
using System;
using System.Collections;
using System.Threading.Tasks;
using GLTFast;
using ARTHunt.Core;
using ARTHunt.Hunt;

namespace ARTHunt.UI
{
    /// <summary>
    /// Spawns a holographic 3D treasure overlay anchored at the detected QR code's
    /// world position. Downloads the GLB model from the Supabase storage URL at runtime.
    ///
    /// Dependencies:
    ///   - GLTFast (com.unity.cloud.gltfast 6.6.0) for runtime GLB loading
    ///   - ParticleSystems attached to _celebrationEffect prefab
    ///
    /// Scene Setup:
    ///   - Place this on a manager GameObject in the scene.
    ///   - Assign _celebrationEffect, _anchorPrefab, _revealAudio.
    ///   - Ensure GLTFast is in manifest.json.
    /// </summary>
    public class TreasureOverlay : MonoBehaviour
    {
        public static TreasureOverlay Instance { get; private set; }

        [Header("Prefabs & Effects")]
        [SerializeField] private GameObject  _anchorPrefab;        // World-locked parent
        [SerializeField] private GameObject  _celebrationEffect;   // Particle burst prefab
        [SerializeField] private AudioClip   _revealSound;
        [SerializeField] private AudioSource _audioSource;

        [Header("Fallback")]
        [SerializeField] private GameObject  _fallbackModel;       // Simple cube shown if GLB fails
        [SerializeField] private float       _defaultModelScale = 0.3f;

        // ── State ─────────────────────────────────────────────────────────────
        private GameObject _currentOverlay;

        // ── Lifecycle ─────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            if (MarkerDetector.Instance != null)
                MarkerDetector.Instance.OnQRCodeDetected += OnQRCodeDetected;

            if (HuntManager.Instance != null)
                HuntManager.Instance.OnMarkerDetected += OnMarkerDetected;
        }

        private void OnDestroy()
        {
            if (MarkerDetector.Instance != null)
                MarkerDetector.Instance.OnQRCodeDetected -= OnQRCodeDetected;
            if (HuntManager.Instance != null)
                HuntManager.Instance.OnMarkerDetected -= OnMarkerDetected;
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private Vector3 _pendingWorldPos;

        private void OnQRCodeDetected(string qrData, Vector3 worldPosition)
        {
            // Cache world position — MarkerDetected fires after HuntManager validates it
            _pendingWorldPos = worldPosition;
        }

        private void OnMarkerDetected(MarkerDef marker)
        {
            _ = SpawnOverlayAsync(marker, _pendingWorldPos);
        }

        // ── Overlay Spawning ──────────────────────────────────────────────────

        private async Task SpawnOverlayAsync(MarkerDef marker, Vector3 worldPosition)
        {
            // Remove previous overlay if still present
            DespawnCurrentOverlay();

            // Create world-locked anchor at QR position
            _currentOverlay = _anchorPrefab != null
                ? Instantiate(_anchorPrefab, worldPosition, Quaternion.identity)
                : new GameObject("TreasureAnchor");
            _currentOverlay.transform.position = worldPosition;

            float scale = marker.ModelScale > 0 ? marker.ModelScale : _defaultModelScale;

            // Try loading GLB from URL
            if (!string.IsNullOrEmpty(marker.ModelUrl))
            {
                bool loaded = await LoadGLBAsync(marker.ModelUrl, _currentOverlay.transform, scale);
                if (!loaded) SpawnFallback(_currentOverlay.transform, scale);
            }
            else
            {
                SpawnFallback(_currentOverlay.transform, scale);
            }

            // Play celebration effects
            PlayCelebration(worldPosition);

            Debug.Log($"[TreasureOverlay] ✨ Treasure revealed for: {marker.Name}");
        }

        // ── GLB Loading via GLTFast ───────────────────────────────────────────

        private async Task<bool> LoadGLBAsync(string url, Transform parent, float scale)
        {
            try
            {
                var gltf = new GltfImport();
                bool success = await gltf.Load(url);

                if (!success)
                {
                    Debug.LogWarning($"[TreasureOverlay] GLTFast failed to load: {url}");
                    return false;
                }

                var go = new GameObject("GLBModel");
                go.transform.SetParent(parent, false);
                go.transform.localScale    = Vector3.one * scale;
                go.transform.localPosition = Vector3.up * 0.1f; // Float slightly above QR

                success = await gltf.InstantiateMainSceneAsync(go.transform);
                if (!success)
                {
                    Destroy(go);
                    Debug.LogWarning("[TreasureOverlay] GLTFast instantiation failed.");
                    return false;
                }

                // Add gentle rotation animation
                go.AddComponent<OverlayRotator>();
                Debug.Log($"[TreasureOverlay] ✅ GLB loaded from: {url}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[TreasureOverlay] GLB load exception: {ex.Message}");
                return false;
            }
        }

        // ── Fallback ──────────────────────────────────────────────────────────

        private void SpawnFallback(Transform parent, float scale)
        {
            GameObject fb = _fallbackModel != null
                ? Instantiate(_fallbackModel, parent)
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);

            fb.transform.SetParent(parent, false);
            fb.transform.localScale    = Vector3.one * scale;
            fb.transform.localPosition = Vector3.up * 0.1f;
            fb.AddComponent<OverlayRotator>();
            Debug.Log("[TreasureOverlay] Fallback model spawned.");
        }

        // ── Celebration ───────────────────────────────────────────────────────

        private void PlayCelebration(Vector3 position)
        {
            if (_celebrationEffect != null)
            {
                var fx = Instantiate(_celebrationEffect, position, Quaternion.identity);
                Destroy(fx, 5f);
            }

            if (_audioSource != null && _revealSound != null)
                _audioSource.PlayOneShot(_revealSound);
        }

        // ── Cleanup ───────────────────────────────────────────────────────────

        public void DespawnCurrentOverlay()
        {
            if (_currentOverlay != null)
            {
                Destroy(_currentOverlay);
                _currentOverlay = null;
            }
        }
    }

    /// <summary>Simple rotate-in-place animation for spawned treasure models.</summary>
    internal class OverlayRotator : MonoBehaviour
    {
        [SerializeField] private float _speed = 30f;
        private void Update() => transform.Rotate(Vector3.up, _speed * Time.deltaTime);
    }
}
