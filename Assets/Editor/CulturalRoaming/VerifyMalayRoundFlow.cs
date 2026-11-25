using System;
using System.IO;
using System.Reflection;
using CulturalRoaming;
using TMPro;
using UnityEditor;
using UnityEngine;

public static class VerifyMalayRoundFlow
{
    [MenuItem("Cultural Roaming/Verify Malay Round Flow")]
    public static void Run()
    {
        var report = new System.Text.StringBuilder();
        int checks = 0;
        var root = new GameObject("Temporary Malay flow verification");
        try
        {
            var module = root.AddComponent<CulturalRoamingModule>();
            var clock = root.AddComponent<IslandDayNightCycle>();
            var prayers = root.AddComponent<MalayPrayerProgress>();
            var score = root.AddComponent<MalayScoreManager>();
            clock.startHour = 8f;
            Set(module, "<InMalay>k__BackingField", true);
            Set(prayers, "module", module);
            Set(prayers, "clock", clock);
            prayers.ResetSession();
            score.Initialize(module, null, prayers, null, null);

            float[] starts = { 5f + 50f / 60f, 13f + 10f / 60f, 16f + 15f / 60f,
                19f + 10f / 60f, 20f + 20f / 60f };
            float[] ends = { 7f, 16f + 15f / 60f, 19f + 10f / 60f,
                20f + 20f / 60f, 5f + 50f / 60f };
            for (int i = 0; i < 5; i++)
            {
                var prayer = (MalayPrayerProgress.Prayer)i;
                float start = starts[i] < 8f ? starts[i] + 24f : starts[i];
                float end = ends[i] <= start ? ends[i] + 24f : ends[i];
                CheckAt(start - .01f, prayer, MalayPrayerProgress.Result.Upcoming);
                CheckAt(start + .01f, prayer, MalayPrayerProgress.Result.Available);
                CheckAt(end - .01f, prayer, MalayPrayerProgress.Result.Available);
                CheckAt(end + .01f, prayer, MalayPrayerProgress.Result.Missed);
                SetTime((start + end) * .5f);
                if (!prayers.TryCompleteCurrentPrayer(out var selected) || selected != prayer)
                    throw new Exception(prayer + " did not complete in its window");
                checks++;
            }
            var all = score.Calculate();
            if (all.prayers != 5 || all.prayer != 26f || all.Total != 36f)
                throw new Exception("Full prayer score incorrect: " + all.prayer + ", total " + all.Total);
            checks++;

            prayers.ResetSession();
            SetTime(19f + 20f / 60f);
            if (!prayers.TryCompleteCurrentPrayer(out var only) || only != MalayPrayerProgress.Prayer.Maghrib)
                throw new Exception("Single Maghrib completion failed");
            var partial = score.Calculate();
            if (partial.prayers != 1 || partial.prayer != 5f || partial.Total != 15f)
                throw new Exception("Partial prayer score incorrect: " + partial.prayer + ", total " + partial.Total);
            checks++;

            var camera = new GameObject("Verification Camera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform);
            var results = root.AddComponent<MalayResultsPanel>();
            results.Initialize(camera);
            results.Show(partial, prayers);
            var labels = camera.GetComponentsInChildren<TMP_Text>(true);
            string displayed = string.Join("\n", Array.ConvertAll(labels, label => label.text));
            if (!displayed.Contains("SCORE  15/100") ||
                !displayed.Contains("SUBUH  05:50-07:00 (next day)  |  Missed: -5") ||
                !displayed.Contains("MAGHRIB  19:10-20:20  |  On time: +5") ||
                !displayed.Contains("ISYAK  20:20-05:50 (+1 day)  |  Missed: -5"))
                throw new Exception("Results panel is missing a score, time window, or penalty: " + displayed);
            checks++;

            SetTime(32f);
            if (prayers.TryCompleteCurrentPrayer(out _))
                throw new Exception("Prayer accepted at the 8-minute round limit");
            checks++;
            report.AppendLine("PASS: " + checks + " prayer window and scoring checks.");

            void SetTime(float absoluteHour)
            {
                Set(module, "<RoundElapsedSeconds>k__BackingField", (absoluteHour - 8f) / 24f * 480f);
            }
            void CheckAt(float absoluteHour, MalayPrayerProgress.Prayer prayer, MalayPrayerProgress.Result expected)
            {
                SetTime(absoluteHour);
                var actual = prayers.GetResult(prayer);
                if (actual != expected)
                    throw new Exception(prayer + " at " + absoluteHour.ToString("0.00") +
                        ": expected " + expected + ", got " + actual);
                checks++;
            }
        }
        catch (Exception error)
        {
            report.AppendLine("FAIL: " + error);
            Debug.LogError(report.ToString());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText("Library/CulturalRoaming/verify-malay-round-flow.txt", report.ToString());
        }
        if (report.ToString().StartsWith("PASS")) Debug.Log(report.ToString());
    }

    static void Set(object target, string name, object value)
    {
        var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null) throw new Exception("Missing field: " + name);
        field.SetValue(target, value);
    }
}
