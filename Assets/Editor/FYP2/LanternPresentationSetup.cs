#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using FYP2.Lantern;
using FYP2.Shared;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    public static class LanternPresentationSetup
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        [MenuItem("Tools/FYP2/Disable Lantern Movement Vignette")]
        public static void DisableMovementVignette()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play to save the vignette setting.");
            var game = Object.FindObjectOfType<LanternGardenGame>();
            if (!game || game.gameObject.scene.path != LanternSceneBuilder.ScenePath)
                throw new InvalidOperationException("Keep LanternRiddles open. No other scene will be loaded.");
            foreach (var vignette in game.playerRig.GetComponentsInChildren<TunnelingVignetteController>(true))
            {
                Undo.RecordObject(vignette, "Disable lantern movement vignette");
                Undo.RecordObject(vignette.gameObject, "Hide lantern vignette renderer");
                vignette.enabled = false; vignette.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(vignette);
                PrefabUtility.RecordPrefabInstancePropertyModifications(vignette.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            EditorSceneManager.SaveScene(game.gameObject.scene);
            Report();
        }
        [MenuItem("Tools/FYP2/Apply XR Controls and Readable UI")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before applying scene settings.");
            var game = Object.FindObjectOfType<LanternGardenGame>();
            if (!game || game.gameObject.scene.path != LanternSceneBuilder.ScenePath)
                throw new InvalidOperationException("Keep LanternRiddles open. This utility never opens other scenes.");
            Undo.RecordObject(game.GetComponent<LanternDesktopPreview>(), "Restore lantern XR controls");
            game.GetComponent<LanternDesktopPreview>().enableKeyboardFallback = false;
            var panel = game.sessionPanel;
            Undo.RecordObject(panel, "Make lantern instructions readable");
            panel.briefing = new LocalizedText("Explore this courtyard and light three lanterns.\n\nSolve each riddle to discover a cultural fact.", "探索这座小院，点亮三盏灯笼。\n\n解开谜题，认识一条文化小知识。");
            panel.tutorial = new LocalizedText("1. Move toward a numbered lantern.\n2. Point at an answer and press the trigger.\n3. Read the fact, then find the next lantern.\n\nWrong answers can be retried. MENU pauses.", "1. 走近带编号的灯笼。\n2. 用手柄指向答案，按扳机选择。\n3. 阅读知识，再寻找下一盏灯。\n\n答错可重试，点击菜单可暂停。");
            foreach (var controller in game.playerRig.GetComponentsInChildren<ActionBasedController>(true))
            {
                string hand = controller.name == "Left Controller" ? "Left" : controller.name == "Right Controller" ? "Right" : null;
                if (hand == null) continue;
                Undo.RecordObject(controller, "Keep existing XR controller models");
                var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/2.6.5/Starter Assets/Prefabs/Controllers/XR Controller " + hand + ".prefab");
                controller.modelPrefab = model.transform;
                controller.enableInputTracking = true;
                controller.enabled = true; controller.gameObject.SetActive(true);
                EditorUtility.SetDirty(controller);
            }
            if (game.font)
            {
                foreach (var atlas in game.font.atlasTextures) if (atlas) { atlas.filterMode = FilterMode.Bilinear; EditorUtility.SetDirty(atlas); }
                var material = game.font.material;
                if (material.HasProperty("_Sharpness")) material.SetFloat("_Sharpness", .1f);
                if (material.HasProperty("_FaceDilate")) material.SetFloat("_FaceDilate", .025f);
                EditorUtility.SetDirty(material);
            }
            ImproveGameViews();
            EditorUtility.SetDirty(panel); EditorUtility.SetDirty(game.GetComponent<LanternDesktopPreview>());
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            EditorSceneManager.SaveScene(game.gameObject.scene); AssetDatabase.SaveAssets();
            Report();
        }

        static void ImproveGameViews()
        {
            var type = typeof(EditorApplication).Assembly.GetType("UnityEditor.GameView");
            foreach (EditorWindow window in Resources.FindObjectsOfTypeAll(type))
            {
                var lowResolution = type.GetProperty("lowResolutionForAspectRatios", Flags);
                if (lowResolution != null && lowResolution.CanWrite) lowResolution.SetValue(window, false);
                var serialized = new SerializedObject(window);
                var filter = serialized.FindProperty("m_TextureFilterMode");
                if (filter != null) filter.intValue = (int)FilterMode.Bilinear;
                var playBehavior = serialized.FindProperty("m_EnterPlayModeBehavior");
                if (playBehavior != null) playBehavior.intValue = 1; // Maximize Game view during Play.
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var fit = type.GetMethods(Flags).FirstOrDefault(m => m.Name == "SnapZoomToFit" && m.GetParameters().Length == 0);
                fit?.Invoke(window, null); window.Repaint();
            }
        }

        [MenuItem("Tools/FYP2/Read Lantern XR State")]
        public static void Report()
        {
            var game = Object.FindObjectOfType<LanternGardenGame>();
            var views = typeof(EditorApplication).Assembly.GetType("UnityEditor.GameView");
            string viewInfo = string.Join("\n", Resources.FindObjectsOfTypeAll(views).Cast<EditorWindow>().Select(w => {
                var serialized = new SerializedObject(w);
                var low = views.GetProperty("lowResolutionForAspectRatios", Flags);
                return "Game view: low resolution=" + low?.GetValue(w) + "; texture filter=" + serialized.FindProperty("m_TextureFilterMode")?.intValue + "; size=" + w.position.size;
            }));
            string controls = game ? string.Join("\n", game.playerRig.GetComponentsInChildren<ActionBasedController>(true).Select(c =>
                c.name + ": active=" + c.gameObject.activeInHierarchy + "; tracking=" + c.enableInputTracking + "; model=" + (c.modelPrefab ? c.modelPrefab.name : "none") + "; child renderers=" + c.GetComponentsInChildren<Renderer>().Length)) : "No lantern scene";
            Directory.CreateDirectory("Library/FYP2");
            File.WriteAllText("Library/FYP2/xr-presentation.txt", "Scene=" + EditorSceneManager.GetActiveScene().path + "; playing=" + EditorApplication.isPlaying + "\n" + viewInfo + "\n" + controls +
                "\nSimulators=" + Object.FindObjectsOfType<XRDeviceSimulator>().Length + "\nDevices=" + string.Join(", ", InputSystem.devices.Select(d => d.displayName)) +
                (game ? "\nCamera=" + game.head.position + "; pixel size=" + game.head.GetComponent<Camera>().pixelWidth + "x" + game.head.GetComponent<Camera>().pixelHeight + "; keyboard fallback=" + game.GetComponent<LanternDesktopPreview>().enableKeyboardFallback + "; XR device active=" + UnityEngine.XR.XRSettings.isDeviceActive +
                "\nMovement vignettes: " + string.Join(", ", game.playerRig.GetComponentsInChildren<TunnelingVignetteController>(true).Select(v => v.name + " active=" + v.gameObject.activeSelf + " enabled=" + v.enabled)) : ""));
        }
    }
}
#endif
