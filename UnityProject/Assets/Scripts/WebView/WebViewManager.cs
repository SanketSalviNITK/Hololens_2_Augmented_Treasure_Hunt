using UnityEngine;
using System;
using System.IO;
using System.Threading.Tasks;

#if WINDOWS_UWP || UNITY_EDITOR
using Microsoft.MixedReality.WebView;
#endif

namespace ARTHunt.WebView
{
    /// <summary>
    /// Manages the WebView2 control that hosts the ARTHunt web app.
    /// Handles initialization, URL loading, and permission requests (camera/mic).
    /// </summary>
    public class WebViewManager : MonoBehaviour
    {
#if WINDOWS_UWP || UNITY_EDITOR
        [Header("References")]
        [SerializeField] private WebView _webView; // The Microsoft.MixedReality.WebView component

        [Header("Settings")]
        [SerializeField] private string _defaultUrl = "https://augmented-reality-treasure-hunt.vercel.app";

        private async void Start()
        {
            if (_webView == null)
            {
                _webView = GetComponentInChildren<WebView>();
                if (_webView == null)
                {
                    Debug.LogError("[WebViewManager] No WebView component found!");
                    return;
                }
            }

            // Load config
            string urlToLoad = _defaultUrl;
            string configPath = Path.Combine(Application.streamingAssetsPath, "config.json");
            
            try
            {
                if (File.Exists(configPath))
                {
                    string json = await File.ReadAllTextAsync(configPath);
                    var config = JsonUtility.FromJson<WebViewConfig>(json);
                    
                    if (config.useLocalServer && !string.IsNullOrEmpty(config.localServerUrl))
                    {
                        urlToLoad = config.localServerUrl;
                    }
                    else if (!string.IsNullOrEmpty(config.webAppUrl))
                    {
                        urlToLoad = config.webAppUrl;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[WebViewManager] Failed to read config.json, using default URL. Error: {e.Message}");
            }

            Debug.Log($"[WebViewManager] Initializing WebView with URL: {urlToLoad}");

            // Subscribe to events
            _webView.NavigationStarting += OnNavigationStarting;
            _webView.NavigationCompleted += OnNavigationCompleted;
            
            // Critical for WebAR: Auto-grant permissions
            _webView.PermissionRequested += OnPermissionRequested;

            // Load the URL
            _webView.Load(new Uri(urlToLoad));
        }

        private void OnNavigationStarting(WebView sender, WebViewNavigationStartingEventArgs args)
        {
            Debug.Log($"[WebViewManager] Navigating to: {args.Uri}");
        }

        private async void OnNavigationCompleted(WebView sender, WebViewNavigationCompletedEventArgs args)
        {
            Debug.Log($"[WebViewManager] Navigation completed. Success: {args.IsSuccess}");
            
            if (args.IsSuccess)
            {
                await InjectHoloLensShims();
            }
        }

        private void OnPermissionRequested(WebView sender, WebViewPermissionRequestedEventArgs args)
        {
            Debug.Log($"[WebViewManager] Permission requested: {args.PermissionKind}");
            
            // Auto-grant camera and microphone permissions so MindAR can work
            if (args.PermissionKind == WebViewPermissionKind.Camera || 
                args.PermissionKind == WebViewPermissionKind.Microphone)
            {
                args.State = WebViewPermissionState.Allow;
                Debug.Log($"[WebViewManager] Auto-granted {args.PermissionKind} permission.");
            }
        }

        private async Task InjectHoloLensShims()
        {
            try
            {
                // Inject CSS
                string cssPath = Path.Combine(Application.streamingAssetsPath, "hololens_shim.css");
                if (File.Exists(cssPath))
                {
                    string css = await File.ReadAllTextAsync(cssPath);
                    // Create a script that injects the CSS
                    string injectCssScript = $@"
                        var style = document.createElement('style');
                        style.innerHTML = `{css}`;
                        document.head.appendChild(style);
                    ";
                    _webView.ExecuteScript(injectCssScript);
                    Debug.Log("[WebViewManager] Injected hololens_shim.css");
                }

                // Inject JS
                string jsPath = Path.Combine(Application.streamingAssetsPath, "hololens_shim.js");
                if (File.Exists(jsPath))
                {
                    string js = await File.ReadAllTextAsync(jsPath);
                    _webView.ExecuteScript(js);
                    Debug.Log("[WebViewManager] Injected hololens_shim.js");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[WebViewManager] Error injecting shims: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            if (_webView != null)
            {
                _webView.NavigationStarting -= OnNavigationStarting;
                _webView.NavigationCompleted -= OnNavigationCompleted;
                _webView.PermissionRequested -= OnPermissionRequested;
            }
        }

        [Serializable]
        private class WebViewConfig
        {
            public string webAppUrl;
            public bool useLocalServer;
            public string localServerUrl;
            public float panelWidth;
            public float panelHeight;
            public float panelDistance;
            public bool enableCameraFallback;
        }
#else
        private void Start()
        {
            Debug.LogError("[WebViewManager] Microsoft.MixedReality.WebView is only supported on UWP or in Editor with the package installed.");
        }
#endif
    }
}
