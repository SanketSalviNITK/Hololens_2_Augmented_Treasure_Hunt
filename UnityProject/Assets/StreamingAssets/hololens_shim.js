// Injected into the ARTHunt web app when running inside the HoloLens WebView2

console.log("[HoloLens Shim] Injecting HoloLens specific behaviors...");

// 1. Tag the body so CSS can apply specific styling
document.body.classList.add('hololens-mode');
window.__HOLOLENS__ = true;

// 2. Intercept alerts/confirms to ensure they don't break the WebView flow
const originalAlert = window.alert;
window.alert = function(msg) {
    console.log("[HoloLens Alert]: " + msg);
    // In a real app, you might want to render a custom HTML modal here
    // instead of a native alert, which might block the WebView UI thread
    // depending on the exact UWP WebView2 implementation.
    originalAlert(msg); 
};

// 3. Fallback mechanism for getUserMedia if WebView still blocks it
// Note: This relies on the CameraFallback.cs running a local MJPEG server
function setupCameraFallback() {
    if (!navigator.mediaDevices) navigator.mediaDevices = {};
    
    const originalGetUserMedia = navigator.mediaDevices.getUserMedia ? 
                                 navigator.mediaDevices.getUserMedia.bind(navigator.mediaDevices) : null;

    navigator.mediaDevices.getUserMedia = async function(constraints) {
        console.log("[HoloLens Shim] Intercepted getUserMedia request", constraints);
        
        try {
            // Try the native one first
            if (originalGetUserMedia) {
                const stream = await originalGetUserMedia(constraints);
                console.log("[HoloLens Shim] Native getUserMedia succeeded.");
                return stream;
            }
        } catch (e) {
            console.warn("[HoloLens Shim] Native getUserMedia failed or blocked, attempting MJPEG fallback...", e);
        }

        // If native fails or doesn't exist, we spoof it using the local Unity MJPEG server
        console.log("[HoloLens Shim] Constructing MJPEG mock stream...");
        
        return new Promise((resolve, reject) => {
            // We can't return a real MediaStream from an MJPEG URL directly to getUserMedia.
            // However, MindAR usually assigns the resulting stream to a <video> element's srcObject.
            // The shim approach here would require intercepting the video element assignment 
            // and setting its .src = 'http://localhost:8765/camera/' instead of .srcObject.
            
            // This is complex to do generically. 
            // If the WebView's auto-grant works (it should with UWP capabilities), this fallback won't be needed.
            reject(new Error("MJPEG Fallback requires intercepting HTMLVideoElement.srcObject"));
        });
    };
}

// setupCameraFallback(); // Uncomment if native permission fails
