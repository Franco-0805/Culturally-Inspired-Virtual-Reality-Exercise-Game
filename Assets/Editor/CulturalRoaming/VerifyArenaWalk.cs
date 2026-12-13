using System;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class VerifyArenaWalk
{
    const string Key = "VerifyArenaWalk.Active";
    static VerifyArenaWalk() => EditorApplication.update += Tick;

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes_dst/Cultural Roaming.unity");
        SessionState.SetBool(Key, true);
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || Time.frameCount < 5) return;
        SessionState.SetBool(Key, false);
        try
        {
            var module = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
            module.GetComponent<ChineseSimulatorGrounding>().enabled = false;
            var cc = module.origin.GetComponent<CharacterController>();
            var ground = GameObject.Find("Editable Mountain Terrain").GetComponent<Terrain>();
            var guide = UnityEngine.Object.FindObjectOfType<ArenaGuideNpc>().GetComponent<Collider>();
            var stair = GameObject.Find("Arena stair support").GetComponent<BoxCollider>();
            Physics.SyncTransforms();
            Debug.Log($"STAIRS step={cc.stepOffset} slope={cc.slopeLimit} radius={cc.radius} guide={guide.bounds} layer={cc.gameObject.layer}");
            foreach (var surface in new Collider[] { guide, stair, ground.GetComponent<TerrainCollider>(), stair.transform.parent.GetComponent<BoxCollider>() })
                if (!surface.enabled || surface.isTrigger || Physics.GetIgnoreLayerCollision(cc.gameObject.layer, surface.gameObject.layer))
                    throw new Exception("Inactive collision with " + surface.name);
            int failures = 0;
            foreach (float step in new[] { cc.stepOffset, .18f, .35f })
            foreach (float z in new[] { -36.57f, -35.8f, -37.34f })
            foreach (int hz in new[] { 72, 90 })
            {
                cc.enabled = false;
                cc.stepOffset = step;
                var start = new Vector3(532.5f, 0, z);
                start.y = ground.SampleHeight(start) + ground.transform.position.y + .1f;
                cc.transform.position = start;
                cc.enabled = true;
                Physics.SyncTransforms();
                for (int i = 0; i < 20; i++) cc.Move(Vector3.down * .02f);
                Walk(cc, hz, 1);
                var top = cc.transform.position;
                bool up = top.x >= 542 && Mathf.Abs(top.y - 6.37f) < .06f;
                Walk(cc, hz, -1);
                var end = cc.transform.position;
                bool ok = up && end.x <= 532.5f && Mathf.Abs(end.y - start.y) < .25f;
                if (!ok) failures++;
                Debug.Log($"STAIRS {ok} step={step} hz={hz} start={start:F3} top={top:F3} end={end:F3}");
            }
            if (failures != 0) throw new Exception($"Failed {failures} stair traversals");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogError("STAIRS " + e); EditorApplication.Exit(1); }
    }

    static void Walk(CharacterController cc, int hz, int direction)
    {
        float speedY = 0;
        for (int i = 0; i < 12 * hz; i++)
        {
            speedY = cc.isGrounded ? 0 : speedY + Physics.gravity.y / hz;
            cc.Move(new Vector3(direction * 1.6f, speedY, 0) / hz);
            if (direction > 0 ? cc.transform.position.x >= 542 : cc.transform.position.x <= 532.5f) break;
        }
        for (int i = 0; i < 25; i++) cc.Move(Vector3.down * .02f);
    }
}
