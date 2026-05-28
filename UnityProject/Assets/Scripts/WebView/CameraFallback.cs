using UnityEngine;
using System.Net;
using System.Threading;
using System.IO;

namespace ARTHunt.WebView
{
    /// <summary>
    /// Fallback mechanism if WebView2 strictly denies getUserMedia even with UWP capabilities.
    /// Captures WebCamTexture frames and serves them over a local HTTP MJPEG stream.
    /// A JS shim can then override getUserMedia to read this stream.
    /// </summary>
    public class CameraFallback : MonoBehaviour
    {
        [SerializeField] private bool _enableFallback = false;
        [SerializeField] private int _port = 8765;
        [SerializeField] private int _targetFPS = 15;

        private WebCamTexture _webcam;
        private HttpListener _listener;
        private Thread _serverThread;
        private bool _isRunning = false;

        private Texture2D _frameTexture;
        private byte[] _latestJpeg;
        private readonly object _jpegLock = new object();

        private void Start()
        {
            if (!_enableFallback) return;

            StartWebcam();
            StartServer();
        }

        private void StartWebcam()
        {
            WebCamDevice[] devices = WebCamTexture.devices;
            if (devices.Length == 0)
            {
                Debug.LogWarning("[CameraFallback] No webcams found!");
                return;
            }

            // Prefer back-facing camera if available
            string deviceName = devices[0].name;
            foreach (var d in devices)
            {
                if (!d.isFrontFacing)
                {
                    deviceName = d.name;
                    break;
                }
            }

            _webcam = new WebCamTexture(deviceName, 640, 480, _targetFPS);
            _webcam.Play();
            
            _frameTexture = new Texture2D(_webcam.width, _webcam.height, TextureFormat.RGB24, false);
            
            StartCoroutine(CaptureFrames());
        }

        private IEnumerator CaptureFrames()
        {
            while (_enableFallback)
            {
                yield return new WaitForEndOfFrame(); // Ensure frame is fully rendered

                if (_webcam != null && _webcam.didUpdateThisFrame)
                {
                    // Copy pixels
                    _frameTexture.SetPixels(_webcam.GetPixels());
                    _frameTexture.Apply();

                    // Encode to JPEG
                    byte[] jpeg = _frameTexture.EncodeToJPG(60); // 60% quality

                    lock (_jpegLock)
                    {
                        _latestJpeg = jpeg;
                    }
                }
                
                // Throttle
                yield return new WaitForSeconds(1f / _targetFPS);
            }
        }

        private void StartServer()
        {
            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add($"http://localhost:{_port}/camera/");
                _listener.Start();

                _isRunning = true;
                _serverThread = new Thread(ServerLoop);
                _serverThread.IsBackground = true;
                _serverThread.Start();
                
                Debug.Log($"[CameraFallback] MJPEG Server started on http://localhost:{_port}/camera/");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[CameraFallback] Failed to start server: {e.Message}");
            }
        }

        private void ServerLoop()
        {
            while (_isRunning)
            {
                try
                {
                    HttpListenerContext context = _listener.GetContext();
                    ThreadPool.QueueUserWorkItem((c) => HandleClient(context));
                }
                catch (HttpListenerException)
                {
                    // Listener stopped
                }
            }
        }

        private void HandleClient(HttpListenerContext context)
        {
            HttpListenerResponse response = context.Response;
            response.ContentType = "multipart/x-mixed-replace; boundary=--myboundary";
            
            try
            {
                Stream output = response.OutputStream;
                
                while (_isRunning)
                {
                    byte[] jpegData = null;
                    lock (_jpegLock)
                    {
                        if (_latestJpeg != null)
                        {
                            jpegData = new byte[_latestJpeg.Length];
                            System.Buffer.BlockCopy(_latestJpeg, 0, jpegData, 0, _latestJpeg.Length);
                        }
                    }

                    if (jpegData != null)
                    {
                        byte[] header = System.Text.Encoding.ASCII.GetBytes(
                            "\r\n--myboundary\r\n" +
                            "Content-Type: image/jpeg\r\n" +
                            $"Content-Length: {jpegData.Length}\r\n\r\n"
                        );

                        output.Write(header, 0, header.Length);
                        output.Write(jpegData, 0, jpegData.Length);
                        output.Flush();
                    }

                    Thread.Sleep(1000 / _targetFPS);
                }
            }
            catch
            {
                // Client disconnected
            }
            finally
            {
                response.Close();
            }
        }

        private void OnDestroy()
        {
            _isRunning = false;
            
            if (_listener != null && _listener.IsListening)
            {
                _listener.Stop();
                _listener.Close();
            }

            if (_serverThread != null && _serverThread.IsAlive)
            {
                _serverThread.Join(500);
            }

            if (_webcam != null)
            {
                _webcam.Stop();
                Destroy(_frameTexture);
            }
        }
    }
}
