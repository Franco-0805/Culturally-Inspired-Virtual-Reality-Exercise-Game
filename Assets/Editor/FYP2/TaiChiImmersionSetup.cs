#if UNITY_EDITOR
using System;
using FYP2.Shared;
using FYP2.TaiChi;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FYP2.Editor
{
    public static class TaiChiImmersionSetup
    {
        [MenuItem("Tools/FYP2/Apply Tai Chi Automatic Practice")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before updating the scene.");
            var game = UnityEngine.Object.FindObjectOfType<TaiChiPracticeGame>();
            if (!game || game.gameObject.scene.path != TaiChiSceneBuilder.ScenePath) throw new InvalidOperationException("Keep TaiChiPractice open.");
            EditorSceneManager.SaveScene(game.gameObject.scene);
            game.sessionPanel.briefing = new LocalizedText("Three gentle hand-position exercises.\n\nWatch the guide. Move the controllers themselves into the blue and gold targets. Hold for two seconds; the practice advances automatically.", "三个轻缓的双手位置练习。\n\n观察示范，将手柄本体放进蓝色与金色目标。稳定保持两秒，练习将自动进入下一式。");
            game.sessionPanel.tutorial = new LocalizedText("1. Blue is left; gold is right. Look down to find both targets.\n2. Place both controllers inside; counting starts automatically.\n3. Hold for two seconds. The next position follows automatically.\n\nRECENTER and +/- adjust the targets to your comfortable reach.", "1. 蓝色是左手，金色是右手；可以低头查看目标。\n2. 将左右手柄放进目标，自动开始计时。\n3. 保持两秒，随后自动进入下一式。\n\n可用重新定位和 +/- 调整舒适范围。");
            var help = game.GetComponent<TaiChiSimulatorHelp>();
            if (!help) help = game.gameObject.AddComponent<TaiChiSimulatorHelp>();
            help.font = game.font;
            EditorUtility.SetDirty(game); EditorUtility.SetDirty(help); EditorUtility.SetDirty(game.sessionPanel);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene); EditorSceneManager.SaveScene(game.gameObject.scene);
        }
    }
}
#endif
