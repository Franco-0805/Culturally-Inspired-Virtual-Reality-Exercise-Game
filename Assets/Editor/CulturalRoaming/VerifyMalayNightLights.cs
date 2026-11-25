using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class VerifyMalayNightLights
{
    const string Report = "Library/CulturalRoaming/verify-night-lights.txt";
    const string Request = "Library/CulturalRoaming/verify-night-lights.request";

    static VerifyMalayNightLights()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlaying && File.Exists(Request)) Check();
        };
    }

    [MenuItem("Cultural Roaming/Verify Night Lights")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory("Library/CulturalRoaming");
        File.WriteAllText(Request, "verify");
        EditorApplication.isPlaying = true;
    }

    static void Check()
    {
        try
        {
            var cycle = UnityEngine.Object.FindObjectOfType<IslandDayNightCycle>();
            var module = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
            if (!cycle || !module || !module.malayArea) throw new Exception("Day/night cycle or Malay Area missing.");
            var lights = module.malayArea.GetComponentsInChildren<Light>(true);
            var streets = lights.Where(l => l.name == "Night Street Light").ToArray();
            var interiors = lights.Where(l => l.name.StartsWith("Mosque Chandelier Light") ||
                l.name.StartsWith("Restaurant Night Light") ||
                l.name.StartsWith("Beach House Night Light")).ToArray();
            if (streets.Length != 6 || interiors.Length != 4)
                throw new Exception("Expected 6 street and 4 interior lights, got " +
                    streets.Length + " street and " + interiors.Length + " interior.");
            var hourField = typeof(IslandDayNightCycle).GetField("currentHour",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var apply = typeof(IslandDayNightCycle).GetMethod("Apply",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (hourField == null || apply == null) throw new Exception("Day/night test hooks missing.");
            CheckHour(17.99f, false);
            CheckHour(18f, true);
            CheckHour(5.99f, true);
            CheckHour(6f, false);
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(Report, "PASS: 6 street lights and 4 interior lights switch at 18:00 and 06:00.\n");
            Debug.Log("Night lighting verification passed.");

            void CheckHour(float hour, bool expected)
            {
                hourField.SetValue(cycle, hour);
                apply.Invoke(cycle, null);
                if (streets.Any(l => (l.intensity > 0f) != expected) ||
                    interiors.Any(l => l.enabled != expected))
                    throw new Exception("Lights incorrect at " + hour.ToString("0.00"));
            }
        }
        catch (Exception error)
        {
            File.WriteAllText(Report, "FAIL: " + error);
            Debug.LogException(error);
        }
        finally
        {
            if (File.Exists(Request)) File.Delete(Request);
            EditorApplication.isPlaying = false;
        }
    }
}
