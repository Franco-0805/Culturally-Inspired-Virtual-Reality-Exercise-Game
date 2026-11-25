using System.IO;
using CulturalRoaming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class TestFancyPortal {
    const string request = "Library/CulturalRoaming/test-fancy-portal.request";
    const string result = "Library/CulturalRoaming/test-fancy-portal.result";
    static int step;
    static double start;
    static string report;
    static CulturalRoamingModule m;
    static TestFancyPortal() { EditorApplication.update += Run; }
    static void Run() {
        if (!File.Exists(request) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        if (step == 0) {
            m = Object.FindObjectOfType<CulturalRoamingModule>();
            if (!m || !m.origin || !m.gateThreshold) { File.WriteAllText(result, "Missing module, origin or threshold."); File.Delete(request); return; }
            var b = m.hubArea.transform.Find("Malay Selection").GetComponentInChildren<Button>(true);
            report = "Before selection gate active=" + m.malayGate.activeSelf + "\n";
            b.onClick.Invoke();
            report += "Button onClick invoked; gate active=" + m.malayGate.activeSelf + "\n";
            start = EditorApplication.timeSinceStartup; step = 1; return;
        }
        if (step == 1 && EditorApplication.timeSinceStartup - start > 1) {
            var visual = m.malayGate.transform.Find("Fancy Archway Visual");
            var r = visual ? visual.GetComponentInChildren<Renderer>() : null;
            report += "Arch visible=" + (r && r.isVisible) + "; bounds=" + (r ? r.bounds.ToString() : "missing") + "; threshold=" + m.gateThreshold.position + "\n";
            ScreenCapture.CaptureScreenshot("Library/CulturalRoaming/test-fancy-portal-before.png");
            var cameraPos = m.origin.Camera.transform.position;
            var dest = m.gateThreshold.position + Vector3.up * cameraPos.y;
            var controller = m.origin.GetComponent<CharacterController>();
            if (controller) controller.enabled = false;
            m.origin.transform.position += dest - cameraPos;
            if (controller) controller.enabled = true;
            Physics.SyncTransforms();
            start = EditorApplication.timeSinceStartup; step = 2; return;
        }
        if (step == 2 && EditorApplication.timeSinceStartup - start > 3) {
            report += "After reaching threshold: InMalay=" + m.InMalay + "; hub=" + m.hubArea.activeSelf + "; malay=" + m.malayArea.activeSelf + "; camera=" + m.origin.Camera.transform.position + "\n";
            ScreenCapture.CaptureScreenshot("Library/CulturalRoaming/test-fancy-portal-after.png");
            File.WriteAllText(result, report);
            File.Delete(request);
            step = 3;
        }
    }
}
