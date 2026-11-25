using System;
using System.IO;
using System.Linq;
using CulturalRoaming;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupTunkuWalking
{
    const string ModelPath = "Assets/tunku-abdul-rahman-baju-muskat-berjalan/source/Tunku Abdul Rahman Baju Muskat Berjalan.fbx";
    const string ControllerPath = "Assets/tunku-abdul-rahman-baju-muskat-berjalan/Tunku Walk.controller";
    const string GreetingPath = "Assets/tunku-abdul-rahman-baju-muskat-berjalan/animation/Standing Greeting.fbx";
    const string TalkingPath = "Assets/tunku-abdul-rahman-baju-muskat-berjalan/animation/Talking.fbx";
    const string ReportPath = "Library/CulturalRoaming/tunku-walking.txt";

    [MenuItem("Cultural Roaming/Setup Tunku Walking")]
    public static void Run()
    {
        try
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Cultural Roaming.unity")) throw new Exception("Open the Cultural Roaming scene.");
            var module = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>(true);
            var guide = module && module.malayArea ? module.malayArea.GetComponentInChildren<PrayerGuideNpc>(true) : null;
            var model = guide ? guide.transform.Find("Tunku Model") : null;
            if (!model) throw new Exception("Tunku scene model not found.");
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer && importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
            var importedClips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            foreach (var importedClip in importedClips)
            {
                importedClip.loopTime = true;
                importedClip.loopPose = true;
                importedClip.lockRootPositionXZ = true;
                importedClip.lockRootHeightY = true;
            }
            importer.clipAnimations = importedClips;
            importer.SaveAndReimport();
            var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__")).ToArray();
            if (clips.Length == 0) throw new Exception("No imported walking animation found.");
            var clip = clips.FirstOrDefault(c => c.name.IndexOf("walk", StringComparison.OrdinalIgnoreCase) >= 0) ?? clips[0];
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                controller.AddParameter("Walking", AnimatorControllerParameterType.Bool);
                var machine = controller.layers[0].stateMachine;
                var idle = machine.AddState("Idle");
                var walk = machine.AddState("Walk");
                walk.motion = clip;
                machine.defaultState = idle;
                var begin = idle.AddTransition(walk);
                begin.hasExitTime = false;
                begin.duration = .15f;
                begin.AddCondition(AnimatorConditionMode.If, 0, "Walking");
                var end = walk.AddTransition(idle);
                end.hasExitTime = false;
                end.duration = .15f;
                end.AddCondition(AnimatorConditionMode.IfNot, 0, "Walking");
            }
            var greeting = AssetDatabase.LoadAllAssetsAtPath(GreetingPath).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (!greeting) throw new Exception("Standing Greeting animation is not imported.");
            var stateMachine = controller.layers[0].stateMachine;
            var walkState = stateMachine.states.Select(s => s.state).First(s => s.name == "Walk");
            walkState.motion = clip;
            walkState.speed = 1f;
            var idleState = stateMachine.states.Select(s => s.state).First(s => s.name == "Idle");
            idleState.motion = greeting;
            idleState.speed = 0f;
            var greetState = stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Greeting")
                ?? stateMachine.AddState("Greeting");
            greetState.motion = greeting;
            var talkingImporter = AssetImporter.GetAtPath(TalkingPath) as ModelImporter;
            if (!talkingImporter) throw new Exception("Talking animation is not imported.");
            var talkingClips = talkingImporter.clipAnimations.Length > 0
                ? talkingImporter.clipAnimations : talkingImporter.defaultClipAnimations;
            foreach (var talkingClip in talkingClips)
            {
                talkingClip.loopTime = true;
                talkingClip.loopPose = true;
                talkingClip.lockRootPositionXZ = true;
                talkingClip.lockRootHeightY = true;
            }
            talkingImporter.clipAnimations = talkingClips;
            talkingImporter.SaveAndReimport();
            var talking = AssetDatabase.LoadAllAssetsAtPath(TalkingPath).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (!talking) throw new Exception("No Talking animation clip found.");
            var talkingState = stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Talking")
                ?? stateMachine.AddState("Talking");
            talkingState.motion = talking;
            EditorUtility.SetDirty(controller);
            var animator = model.GetComponent<Animator>();
            if (!animator) animator = model.gameObject.AddComponent<Animator>();
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            EditorUtility.SetDirty(animator);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(ReportPath, "Controller: " + ControllerPath + "\nWalk clip: " + clip.name + "\nGreeting: " + greeting.name + "\nAnimator avatar: " + (animator.avatar ? animator.avatar.name : "none") + "\n");
            Debug.Log("Tunku walking animator configured.");
        }
        catch (Exception e)
        {
            Directory.CreateDirectory("Library/CulturalRoaming");
            File.WriteAllText(ReportPath, e.ToString());
            Debug.LogException(e);
        }
    }
}
