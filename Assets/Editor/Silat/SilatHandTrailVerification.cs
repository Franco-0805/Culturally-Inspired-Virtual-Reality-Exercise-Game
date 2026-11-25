using System;
using System.IO;
using Silat;
using UnityEditor;
using UnityEngine;

public static class SilatHandTrailVerification
{
    static SilatActivation station;
    static SilatHandTrails trails;
    static SilatTrailVerificationMotion motion;
    static SilatDesktopPreview preview;
    static UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager modality;
    static bool savedPreview, savedDesktop, savedLeftTracking, savedRightTracking, savedModality;
    static Vector3 savedLeft, savedRight;
    static int step;
    static double since;
    static string report;
    [MenuItem("Tools/Silat/Verify Hand Trails In Play Mode")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("Enter Play mode first."); return; }
        station = UnityEngine.Object.FindObjectOfType<SilatActivation>();
        trails = station ? station.GetComponent<SilatHandTrails>() : null;
        if (!trails) return;
        EditorApplication.update -= Tick;
        preview = station.GetComponent<SilatDesktopPreview>();
        modality = UnityEngine.Object.FindObjectOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>();
        savedDesktop = station.DesktopPreview;
        savedPreview = preview && preview.enabled;
        savedLeftTracking = station.leftController.enableInputTracking;
        savedRightTracking = station.rightController.enableInputTracking;
        savedModality = modality && modality.enabled;
        savedLeft = station.leftController.transform.position;
        savedRight = station.rightController.transform.position;
        if (preview) preview.enabled = false;
        if (modality) modality.enabled = false;
        station.leftController.enableInputTracking = station.rightController.enableInputTracking = false;
        station.DesktopPreview = true;
        trails.SetActive(true);
        motion = station.gameObject.AddComponent<SilatTrailVerificationMotion>();
        motion.station = station;
        motion.trails = trails;
        motion.center = station.head.position + station.head.forward * .65f;
        step = 0; since = Time.timeAsDouble; report = "RUNNING";
        EditorApplication.isPaused = false;
        EditorApplication.update += Tick;
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
    }
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        report += "\n" + message;
        File.WriteAllText("Library/SilatHandTrailVerification.txt", report);
    }
    static void Next() { step++; since = Time.timeAsDouble; }
    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || !trails) { Finish("ABORTED"); return; }
            var elapsed = Time.timeAsDouble - since;
            if (elapsed > 8) throw new Exception("Stage timed out: " + step);
            switch (step)
            {
                case 0:
                    if (elapsed < 1.5) return;
                    Check(trails.leftTrail.positionCount > 20 && trails.rightTrail.positionCount > 20, "Moving both hands produces continuous world-space trails");
                    var points = new Vector3[trails.leftTrail.positionCount];
                    trails.leftTrail.GetPositions(points);
                    var bounds = new Bounds(points[0], Vector3.zero);
                    foreach (var p in points) bounds.Encapsulate(p);
                    Check(bounds.size.x > .2f && bounds.size.y > .2f, "Drawing a circle retains a visible circular path rather than a fixed line");
                    Check(trails.leftTrail.sharedMaterial && trails.leftTrail.sharedMaterial.shader.isSupported, "Trail shader is supported by the active renderer");
                    motion.drawing = false; Next(); break;
                case 1:
                    if (elapsed < trails.lifetime + .4f) return;
                    Check(trails.leftTrail.positionCount <= 1 && trails.rightTrail.positionCount <= 1, "Old strokes expire when hands stop moving");
                    trails.EndSession();
                    Check(!trails.IsActive && trails.leftTrail.positionCount == 0 && trails.rightTrail.positionCount == 0, "Ending a training session clears both trails");
                    trails.SetActive(true); motion.drawing = true; Next(); break;
                case 2:
                    if (elapsed < .4) return;
                    Check(trails.leftTrail.positionCount > 2, "Trails can resume for another exercise");
                    station.ResetSession();
                    Check(trails.leftTrail.positionCount == 0 && !trails.IsActive, "Session reset leaves no stale strokes");
                    Finish("PASS"); break;
            }
        }
        catch (Exception e) { Finish("FAIL: " + e.Message); }
    }
    static void Finish(string result)
    {
        EditorApplication.update -= Tick;
        if (motion) UnityEngine.Object.DestroyImmediate(motion);
        if (trails) trails.EndSession();
        if (station)
        {
            station.leftController.transform.position = savedLeft;
            station.rightController.transform.position = savedRight;
            station.leftController.enableInputTracking = savedLeftTracking;
            station.rightController.enableInputTracking = savedRightTracking;
            station.DesktopPreview = savedDesktop;
        }
        if (preview) preview.enabled = savedPreview;
        if (modality) modality.enabled = savedModality;
        report = result + "\n" + report;
        File.WriteAllText("Library/SilatHandTrailVerification.txt", report);
        if (result == "PASS") Debug.Log(report); else Debug.LogError(report);
    }
}
[DefaultExecutionOrder(-10000)]
public sealed class SilatTrailVerificationMotion : MonoBehaviour
{
    public SilatActivation station;
    public SilatHandTrails trails;
    public Vector3 center;
    public bool drawing = true;
    float angle;
    void Update()
    {
        if (!station) return;
        trails.SendMessage("OnApplicationFocus", true);
        if (drawing) angle += Time.deltaTime * Mathf.PI * 2;
        Vector3 circle = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * .15f;
        station.leftController.transform.position = center + Vector3.left * .25f + circle;
        station.rightController.transform.position = center + Vector3.right * .25f - circle;
    }
}
