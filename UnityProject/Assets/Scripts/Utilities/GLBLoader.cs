// =============================================================================
// NOTICE: GLBLoader.cs is a standalone utility kept for reference.
// The primary GLB loading path is in TreasureOverlay.cs using GLTFast directly.
// Use this class if you need to pre-load or cache a GLB asset independently.
// =============================================================================

using UnityEngine;
using UnityEngine.Networking;
using System;
using System.IO;
using System.Threading.Tasks;
using GLTFast;

namespace ARTHunt.Utilities
{
    /// <summary>
    /// Standalone GLB downloader and runtime instantiator using GLTFast.
    ///
    /// Features:
    ///   - Downloads .glb from any HTTP/HTTPS URL
    ///   - Caches downloaded bytes to Application.temporaryCachePath
    ///   - Instantiates into any parent Transform
    ///   - Thread-safe via async/await
    ///
    /// Usage:
    ///   var go = await GLBLoader.LoadAsync("https://…/model.glb", parentTransform);
    /// </summary>
    public static class GLBLoader
    {
        // ── Cache Control ──────────────────────────────────────────────────────
        private static readonly System.Collections.Generic.Dictionary<string, byte[]> _cache = new();

        /// <summary>
        /// Downloads a GLB from the given URL and instantiates it under parent.
        /// Returns the root GameObject, or null on failure.
        /// </summary>
        public static async Task<GameObject> LoadAsync(
            string url,
            Transform parent,
            float scale = 0.3f,
            bool useCache = true)
        {
            if (string.IsNullOrEmpty(url))
            {
                Debug.LogWarning("[GLBLoader] URL is null or empty.");
                return null;
            }

            byte[] bytes = await FetchBytesAsync(url, useCache);
            if (bytes == null || bytes.Length == 0)
            {
                Debug.LogWarning($"[GLBLoader] No data received from: {url}");
                return null;
            }

            return await InstantiateFromBytesAsync(bytes, url, parent, scale);
        }

        // ── Download ──────────────────────────────────────────────────────────

        private static async Task<byte[]> FetchBytesAsync(string url, bool useCache)
        {
            if (useCache && _cache.TryGetValue(url, out byte[] cached))
            {
                Debug.Log($"[GLBLoader] Cache hit for: {url}");
                return cached;
            }

            // Try disk cache
            string cacheFile = Path.Combine(Application.temporaryCachePath, UrlToFileName(url));
            if (useCache && File.Exists(cacheFile))
            {
                Debug.Log($"[GLBLoader] Disk cache hit for: {url}");
                var data = await File.ReadAllBytesAsync(cacheFile);
                _cache[url] = data;
                return data;
            }

            // Download from network
            Debug.Log($"[GLBLoader] Downloading: {url}");
            using var uwr = UnityWebRequest.Get(url);
            uwr.downloadHandler = new DownloadHandlerBuffer();
            var op = uwr.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (uwr.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[GLBLoader] Download failed: {uwr.error}");
                return null;
            }

            byte[] bytes = uwr.downloadHandler.data;
            _cache[url] = bytes;

            // Write to disk cache
            try { await File.WriteAllBytesAsync(cacheFile, bytes); }
            catch (Exception e) { Debug.LogWarning($"[GLBLoader] Disk cache write failed: {e.Message}"); }

            Debug.Log($"[GLBLoader] Downloaded {bytes.Length / 1024f:F1} KB from {url}");
            return bytes;
        }

        // ── Instantiation ──────────────────────────────────────────────────────

        private static async Task<GameObject> InstantiateFromBytesAsync(
            byte[] bytes, string sourceUrl, Transform parent, float scale)
        {
            try
            {
                var gltf    = new GltfImport();
                bool success = await gltf.LoadGltfBinary(bytes, new Uri(sourceUrl));
                if (!success)
                {
                    Debug.LogWarning("[GLBLoader] GltfImport.LoadGltfBinary returned false.");
                    return null;
                }

                var root = new GameObject("GLBRoot");
                root.transform.SetParent(parent, false);
                root.transform.localScale    = Vector3.one * scale;
                root.transform.localPosition = Vector3.up * 0.1f;

                success = await gltf.InstantiateMainSceneAsync(root.transform);
                if (!success)
                {
                    UnityEngine.Object.Destroy(root);
                    Debug.LogWarning("[GLBLoader] InstantiateMainSceneAsync failed.");
                    return null;
                }

                return root;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GLBLoader] Instantiation exception: {ex.Message}");
                return null;
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>Converts a URL to a safe filename for disk caching.</summary>
        private static string UrlToFileName(string url)
        {
            string hash = url.GetHashCode().ToString("X8");
            return $"glb_{hash}.glb";
        }

        /// <summary>Clears the in-memory cache (disk cache is retained).</summary>
        public static void ClearMemoryCache() => _cache.Clear();
    }
}
