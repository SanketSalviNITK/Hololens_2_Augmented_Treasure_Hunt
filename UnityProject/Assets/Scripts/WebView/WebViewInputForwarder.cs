using UnityEngine;
using System.Collections;

#if WINDOWS_UWP || UNITY_EDITOR
using Microsoft.MixedReality.WebView;
#endif

namespace ARTHunt.WebView
{
    /// <summary>
    /// Forwards MRTK input events (pointers/clicks) to the WebView.
    /// Note: MRTK3 usually handles basic UI interaction on Canvases automatically, 
    /// but WebView might need specific event forwarding depending on how it's integrated.
    /// This is a placeholder for custom input forwarding if the default MRTK WebView integration needs tweaks.
    /// </summary>
    public class WebViewInputForwarder : MonoBehaviour
    {
#if WINDOWS_UWP || UNITY_EDITOR
        [SerializeField] private Microsoft.MixedReality.WebView.WebView _webView;

        private void Start()
        {
            if (_webView == null)
            {
                _webView = GetComponent<Microsoft.MixedReality.WebView.WebView>();
            }
            
            // The Microsoft.MixedReality.WebView component usually has its own input 
            // handling scripts (like WebViewNativeInput) that should be attached to the 
            // same GameObject.
            // If custom pointer forwarding is needed (e.g. converting MRTK ray hits to WebView clicks),
            // it would be implemented here using _webView.InvokeMouseEvent etc.
        }
#endif
    }
}
