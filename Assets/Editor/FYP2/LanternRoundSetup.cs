#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.Lantern;
using FYP2.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FYP2.Editor
{
    public static class LanternRoundSetup
    {
        const string Root = "Assets/FYP2/LanternGarden";
        const string Malaysia = "https://www.tourism.gov.my/media/view/tanglung-tourism-fest";
        const string Moon = "https://science.nasa.gov/moon/moonlight/";
        [MenuItem("Tools/FYP2/Upgrade Lantern to Three Rounds")]
        public static void Upgrade()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before upgrading.");
            var game = Object.FindObjectOfType<LanternGardenGame>();
            if (!game || game.gameObject.scene.path != LanternSceneBuilder.ScenePath) throw new InvalidOperationException("Keep LanternRiddles open; no menu scene is loaded.");
            // Preserve current in-editor layout changes before touching only data/flow.
            EditorSceneManager.SaveScene(game.gameObject.scene);
            string backup = "Documentation/FYP2/BeforeStageTwo-20261018/LanternRiddles-preserved.unity";
            Directory.CreateDirectory(Path.GetDirectoryName(backup));
            if (!File.Exists(backup)) File.Copy(LanternSceneBuilder.ScenePath, backup);
            Directory.CreateDirectory(Root + "/Rounds"); AssetDatabase.Refresh();
            var extra = new[] {
                Riddle(4, "I am a round pastry with a filling, shared at Mid-Autumn. What am I?", "圆圆的糕点，里面有馅，中秋时与人分享。我是什么？", new[] { "A mooncake", "A rice dumpling", "A noodle bowl" }, new[] { "月饼", "粽子", "面条" }, 0, "Mooncakes are a signature food of Mid-Autumn. Their fillings come in many varieties.", "月饼是中秋的代表食物，馅料有许多种。", Malaysia),
                Riddle(5, "I have a light inside and can be carried on a festival walk. What am I?", "里面有光，节日夜游时可以提着走。我是什么？", new[] { "A fan", "A lantern", "A drum" }, new[] { "扇子", "灯笼", "鼓" }, 1, "Lantern activities are part of Mid-Autumn celebrations in Malaysia.", "在马来西亚，灯笼活动是中秋庆祝的一部分。", Malaysia),
                Riddle(6, "Families share mooncakes on lunar month eight, day fifteen. Which festival is this?", "家人在农历八月十五分享月饼。这是什么节日？", new[] { "Chinese New Year", "Dragon Boat Festival", "Mid-Autumn Festival" }, new[] { "春节", "端午节", "中秋节" }, 2, "Mid-Autumn is observed on the fifteenth day of the eighth lunar month.", "中秋节的日期是农历八月十五。", Malaysia),
                Riddle(7, "A visitor wants a Mid-Autumn evening. Which pair of activities best fits?", "游客想体验中秋之夜，哪一组活动最合适？", new[] { "Row a boat and fly a kite", "Share mooncakes and carry lanterns", "Beat a drum and build a snowman" }, new[] { "划船与放风筝", "分享月饼与提灯夜游", "击鼓与堆雪人" }, 1, "Mid-Autumn combines festival food and lantern activities, creating opportunities to gather together.", "中秋把节日食物与灯笼活动结合起来，让大家有机会相聚。", Malaysia),
                Riddle(8, "One shines in the sky; one is shared on a plate. Both fit Mid-Autumn. Which pair is it?", "一个在天上发光，一个在盘中分享；都与中秋有关。是哪一组？", new[] { "The Sun and a rice dumpling", "A cloud and a drum", "The Moon and a mooncake" }, new[] { "太阳与粽子", "云朵与鼓", "月亮与月饼" }, 2, "Festival riddles can connect the sights and foods of a celebration through several clues.", "节日谜题可以用多条线索，把庆祝时见到的景物与食物联系起来。", Malaysia),
                Riddle(9, "A guide says the Moon makes its own light. Use an earlier clue: what is the correction?", "导游说月亮会自己发光。用前面学过的线索，应该怎样纠正？", new[] { "It reflects sunlight", "It is a giant candle", "Lanterns light up the Moon" }, new[] { "它反射太阳光", "它是一根大蜡烛", "灯笼照亮了月亮" }, 0, "Moonlight is sunlight reflected by the Moon. A festival story and a scientific explanation can be enjoyed together.", "月光是月球反射的太阳光。欣赏节日故事，也可以认识背后的科学。", Moon)
            };
            var titles = new[] { new LocalizedText("Warm-up", "入门"), new LocalizedText("Festival Explorer", "文化探索"), new LocalizedText("Festival Detective", "综合挑战") };
            var rounds = new LanternRound[3];
            for (int i = 0; i < 3; i++)
            {
                string path = Root + "/Rounds/Round " + (i + 1) + ".asset";
                var round = AssetDatabase.LoadAssetAtPath<LanternRound>(path);
                if (!round) { round = ScriptableObject.CreateInstance<LanternRound>(); AssetDatabase.CreateAsset(round, path); }
                round.title = titles[i];
                round.riddles = i == 0 ? Enumerable.Range(1, 3).Select(n => AssetDatabase.LoadAssetAtPath<LanternRiddle>(Root + "/Riddles/Lantern " + n + ".asset")).ToArray() : extra.Skip((i - 1) * 3).Take(3).ToArray();
                EditorUtility.SetDirty(round); rounds[i] = round;
            }
            Undo.RecordObject(game, "Add three lantern rounds"); game.rounds = rounds;
            game.sessionPanel.briefing = new LocalizedText("Three rounds. Nine riddles.\n\nStart with simple clues, discover festival traditions, then combine what you have learned.", "三轮挑战，九道谜题。\n\n先熟悉线索，再探索节日文化，最后运用学到的知识。");
            game.sessionPanel.tutorial = new LocalizedText("1. Walk to a lantern and choose an answer.\n2. Read its fact, then find the next lantern.\n3. After three answers, select NEXT ROUND.\n\nNo time limit. Wrong answers can be retried.", "1. 走近灯笼，选择答案。\n2. 阅读知识，再找下一盏灯。\n3. 完成三题后，进入下一轮。\n\n没有限时，答错可以重试。");
            EditorUtility.SetDirty(game); EditorUtility.SetDirty(game.sessionPanel);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene); EditorSceneManager.SaveScene(game.gameObject.scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Documentation/FYP2/LanternGarden/phase-two-setup.txt", "Three rounds and nine bilingual riddles assigned. Existing courtyard layout preserved.\nOnly the final result is saved; per-round breakdown is included.\n");
        }
        static LanternRiddle Riddle(int number, string questionEn, string questionZh, string[] answersEn, string[] answersZh, int correct, string factEn, string factZh, string source)
        {
            string path = Root + "/Riddles/Lantern " + number + ".asset";
            var riddle = AssetDatabase.LoadAssetAtPath<LanternRiddle>(path); if (riddle) return riddle;
            riddle = ScriptableObject.CreateInstance<LanternRiddle>(); riddle.riddleId = "lantern_" + number;
            riddle.question = new LocalizedText(questionEn, questionZh); riddle.answers = answersEn.Select((a, i) => new LocalizedText(a, answersZh[i])).ToArray();
            riddle.correctAnswer = correct; riddle.fact = new LocalizedText(factEn, factZh); riddle.sourceUrl = source;
            AssetDatabase.CreateAsset(riddle, path); return riddle;
        }
    }
}
#endif
