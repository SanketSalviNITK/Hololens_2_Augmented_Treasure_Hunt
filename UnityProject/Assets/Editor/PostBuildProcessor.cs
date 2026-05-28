#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Callbacks;
using System.IO;
using System.Xml;

namespace ARTHunt.Editor
{
    /// <summary>
    /// Modifies the UWP Package.appxmanifest after build to ensure required capabilities
    /// (WebCam, Microphone) are present. This allows the WebView2 to request camera access.
    /// </summary>
    public class PostBuildProcessor
    {
        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.WSAPlayer) return;

            Debug.Log("[PostBuildProcessor] Updating UWP Package.appxmanifest...");

            string manifestPath = Path.Combine(pathToBuiltProject, "Package.appxmanifest");
            if (!File.Exists(manifestPath))
            {
                Debug.LogError($"[PostBuildProcessor] Could not find {manifestPath}");
                return;
            }

            try
            {
                XmlDocument doc = new XmlDocument();
                doc.Load(manifestPath);

                XmlNamespaceManager nsmgr = new XmlNamespaceManager(doc.NameTable);
                nsmgr.AddNamespace("m", "http://schemas.microsoft.com/appx/manifest/foundation/windows10");

                XmlNode capabilitiesNode = doc.SelectSingleNode("//m:Capabilities", nsmgr);
                if (capabilitiesNode != null)
                {
                    AddDeviceCapability(doc, capabilitiesNode, "webcam");
                    AddDeviceCapability(doc, capabilitiesNode, "microphone");
                    AddCapability(doc, capabilitiesNode, "privateNetworkClientServer");
                    AddCapability(doc, capabilitiesNode, "internetClient");
                }

                doc.Save(manifestPath);
                Debug.Log("[PostBuildProcessor] Successfully updated Package.appxmanifest capabilities.");

                // Print a reminder to the developer
                Debug.LogWarning("==========================================================");
                Debug.LogWarning("IMPORTANT: MR WebView Setup Required in Visual Studio!");
                Debug.LogWarning("1. Open the generated .sln in Visual Studio");
                Debug.LogWarning("2. Right-click the project -> Manage NuGet Packages");
                Debug.LogWarning("3. Search for and install: Microsoft.MixedReality.WebView");
                Debug.LogWarning("==========================================================");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[PostBuildProcessor] Failed to modify manifest: {e.Message}");
            }
        }

        private static void AddDeviceCapability(XmlDocument doc, XmlNode parent, string capabilityName)
        {
            string xpath = $"m:DeviceCapability[@Name='{capabilityName}']";
            XmlNamespaceManager nsmgr = new XmlNamespaceManager(doc.NameTable);
            nsmgr.AddNamespace("m", "http://schemas.microsoft.com/appx/manifest/foundation/windows10");

            if (parent.SelectSingleNode(xpath, nsmgr) == null)
            {
                XmlElement newElement = doc.CreateElement("DeviceCapability", "http://schemas.microsoft.com/appx/manifest/foundation/windows10");
                newElement.SetAttribute("Name", capabilityName);
                parent.AppendChild(newElement);
                Debug.Log($"[PostBuildProcessor] Added DeviceCapability: {capabilityName}");
            }
        }

        private static void AddCapability(XmlDocument doc, XmlNode parent, string capabilityName)
        {
            string xpath = $"m:Capability[@Name='{capabilityName}']";
            XmlNamespaceManager nsmgr = new XmlNamespaceManager(doc.NameTable);
            nsmgr.AddNamespace("m", "http://schemas.microsoft.com/appx/manifest/foundation/windows10");

            if (parent.SelectSingleNode(xpath, nsmgr) == null)
            {
                XmlElement newElement = doc.CreateElement("Capability", "http://schemas.microsoft.com/appx/manifest/foundation/windows10");
                newElement.SetAttribute("Name", capabilityName);
                parent.AppendChild(newElement);
                Debug.Log($"[PostBuildProcessor] Added Capability: {capabilityName}");
            }
        }
    }
}
#endif
