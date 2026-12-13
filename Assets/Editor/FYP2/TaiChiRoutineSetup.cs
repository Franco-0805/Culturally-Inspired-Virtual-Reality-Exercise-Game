#if UNITY_EDITOR
using System;
using System.IO;
using FYP2.TaiChi;
using FYP2.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace FYP2.Editor
{
    public static class TaiChiRoutineSetup
    {
        [MenuItem("Tools/FYP2/Apply Tai Chi Stepping Lesson")]
        public static void Apply()
        {
            var game=UnityEngine.Object.FindObjectOfType<TaiChiPracticeGame>();
            if(EditorApplication.isPlaying||!game||game.gameObject.scene.path!=TaiChiSceneBuilder.ScenePath)throw new InvalidOperationException("Keep TaiChiPractice open outside Play.");
            Undo.RecordObject(game,"Configure flowing practice");
            game.requiredHoldSeconds=TaiChiRoutine.MovementSeconds;game.successDisplaySeconds=TaiChiRoutine.FeedbackSeconds;game.positionTolerance=.16f;
            var panel=game.sessionPanel;Undo.RecordObject(panel,"Explain flowing hand practice");
            panel.briefing=new LocalizedText("About three minutes: opening, left/right brush knee, cloud-hands stepping and closing.\nSelected basic drills from 24-form teaching; this is not the complete form.\n\nWatch the mirrored guide's hands AND feet, then follow the blue LEFT and gold RIGHT circles.\nEnable the PC webcam to measure your steps.","约三分钟：起势、左右搂膝拗步、云手步法与收势。\n节选二十四式教学的基础动作分段练习，并非完整套路。\n\n先看镜像人物的手和脚，再跟随蓝色左手、金色右手圆圈。\n开启电脑摄像头即可测量步法。");
            panel.tutorial=new LocalizedText("1. The guide steps into the starting stance.\n2. Watch the complete seven-second demonstration. Hand circles stay hidden so you can see the feet.\n3. The guide steps back to the start; then follow for 17 seconds.\n4. Gold foot rings show a lifting foot; green rings show support. Read the footwork cue.\n\nMake comfortable small steps, or observe from a steady stance. RECENTER and +/- adapt the hand targets. Optional camera feedback tracks your steps.","1. 人物先迈步调整到本段站位。\n2. 观看七秒完整示范；此时手部圆圈隐藏，方便看清脚步。\n3. 人物迈步回到起点，再跟随练习十七秒。\n4. 金色脚环提示提脚，绿色脚环提示支撑，配合脚步口令模仿。\n\n可舒适小步模仿，也可稳站观察。重新定位与 +/- 调整手位；摄像头可单独评估步法。");
            EditorUtility.SetDirty(game);EditorUtility.SetDirty(panel);EditorSceneManager.MarkSceneDirty(game.gameObject.scene);EditorSceneManager.SaveScene(game.gameObject.scene);
            File.WriteAllText("Documentation/FYP2/TaiChi/stepping-lesson.md","# Sourced stepping lesson\n\n6 segments x (2s stance preparation + 7s complete preview + 2s stepping back to the start + 17s controller following + 2s feedback) = nominal 180s. Missed hand targets add time.\n\nOpening/step-out; left brush knee; right brush knee; cloud-hands side step; cloud-hands following step; closing/gathering. These are abridged learning drills from 24-form references, not a full routine.\n\nHand tracking drives the lesson. Optional PC webcam tracking compares the player's steps with each drill and records footwork separately. Feet use explicit lifting, moving, heel/forefoot landing and full-foot settling phases. Supporting feet retain their ground placement. Preview hides the hand circles to reveal lower-body motion; gold/green foot rings and bilingual phase cues direct attention.\n\nThe original video footage and CMU data are not shipped in the game. Animation is manually reconstructed from the listed teaching principles and selected video observations; it is not certified motion capture. See teaching-sources.md for the exact references, observed footage and limitations.\n");
        }
    }
}
#endif
