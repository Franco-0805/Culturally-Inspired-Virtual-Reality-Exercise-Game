#if UNITY_EDITOR
using System;
using System.IO;
using System.Threading.Tasks;
using MCPForUnity.Editor.Services;
using MCPForUnity.Editor.Services.Transport;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FYP2.Editor
{
    [InitializeOnLoad]
    public static class UnityMcpPreparation
    {
        static bool running;
        const string Request = "Library/FYP2/mcp-connect.request";
        static UnityMcpPreparation()
        {
            EditorApplication.delayCall += () => {
                if (File.Exists(Request)) { File.Delete(Request); Connect(); }
            };
        }
        [MenuItem("Tools/FYP2/Connect Local Unity MCP")]
        public static async void Connect()
        {
            if (running) return;
            running = true;
            try
            {
                var server = MCPServiceLocator.Server;
                var bridge = MCPServiceLocator.Bridge;
                if (bridge.ActiveMode != TransportMode.Http)
                    throw new InvalidOperationException("Unity is using stdio. Select HTTP Local in MCP for Unity to match the existing Codex URL.");
                Report("starting", false, "Checking the local HTTP server.");
                if (!server.IsLocalHttpServerReachable() && !server.IsManagedServerLaunchProcessAlive())
                {
                    if (!server.StartLocalHttpServer(quiet: true))
                        throw new InvalidOperationException("Unity MCP could not launch its local server. Check the plugin launch log.");
                }
                double deadline = EditorApplication.timeSinceStartup + 55;
                while (!server.IsLocalHttpServerReachable() && EditorApplication.timeSinceStartup < deadline)
                    await Task.Delay(500);
                if (!server.IsLocalHttpServerReachable())
                    throw new TimeoutException("Local server startup is still not reachable. Launch log: " + server.GetLocalHttpServerLaunchLogPath());
                Report("connecting", false, "Local server is running; connecting this Unity editor session.");
                if (!bridge.IsRunning && !await bridge.StartAsync())
                    throw new InvalidOperationException("Local server started, but the Unity session did not connect.");
                var verified = await bridge.VerifyAsync();
                Report("finished", verified.Success, verified.Message);
            }
            catch (Exception e) { Report("failed", false, e.GetType().Name + ": " + e.Message); }
            finally { running = false; }
        }
        static void Report(string phase, bool connected, string message)
        {
            Directory.CreateDirectory("Library/FYP2");
            File.WriteAllText("Library/FYP2/mcp-connection.json", JsonUtility.ToJson(new ReportData {
                phase = phase, connected = connected, message = message,
                project = Directory.GetCurrentDirectory(), scene = EditorSceneManager.GetActiveScene().path
            }, true));
        }
        [Serializable] class ReportData { public string phase, message, project, scene; public bool connected; }
    }
}
#endif
