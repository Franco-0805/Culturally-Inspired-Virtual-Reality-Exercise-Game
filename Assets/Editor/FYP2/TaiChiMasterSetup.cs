#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.TaiChi;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace FYP2.Editor
{
    public static class TaiChiMasterSetup
    {
        const string Root="Assets/FYP2/TaiChi/Art/Teacher";
        [MenuItem("Tools/FYP2/Apply White Robe Tai Chi Master")]
        public static void Apply()
        {
            var g=UnityEngine.Object.FindObjectOfType<TaiChiPracticeGame>();
            if(EditorApplication.isPlaying||!g||g.gameObject.scene.path!=TaiChiSceneBuilder.ScenePath)throw new InvalidOperationException("Keep TaiChiPractice open outside Play.");
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/WhiteMaster/TaiChiMasterWhite.fbx");
            if(!asset)throw new InvalidOperationException("Import the white master FBX first.");
            var rig=g.guideRoot.GetComponent<TaiChiGuideRig>();if(!rig||!rig.IsConfigured)throw new InvalidOperationException("Preserve the existing teacher rig.");
            Transform old=rig.viewLeftUpperArm;while(old.parent!=g.guideRoot)old=old.parent;
            var model=(GameObject)PrefabUtility.InstantiatePrefab(asset);model.transform.SetParent(g.guideRoot,false);
            model.transform.localPosition=old.localPosition;model.transform.localRotation=old.localRotation;model.transform.localScale=old.localScale;
            model.name="White robes, no hat - Hipuff Village head adapted";
            var skin=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Village head.mat");
            if(!skin)throw new InvalidOperationException("Keep the approved original skin material.");
            var cloth=Material("White practice linen","FYP2/TaiChi White Cloth");
            cloth.SetTexture("_MainTex",skin.mainTexture);cloth.SetTexture("_BumpMap",skin.GetTexture("_BumpMap"));cloth.SetFloat("_BumpScale",.5f);cloth.SetColor("_Color",new Color(.96f,.965f,.94f));EditorUtility.SetDirty(cloth);
            var scalp=Material("Blended uncovered scalp","FYP2/TaiChi Scalp");EditorUtility.SetDirty(scalp);
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterials=r.sharedMaterials.Select(m=>m.name.Contains("White Cloth")?cloth:m.name.Contains("Scalp")?scalp:skin).ToArray();
                r.updateWhenOffscreen=true;var bounds=r.localBounds;bounds.Expand(1.8f);r.localBounds=bounds;
            }
            Transform Bone(string name)=>model.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
            bool l=Bone("UpperArm_L").position.x<Bone("UpperArm_R").position.x;string left=l?"L":"R",right=l?"R":"L";
            Undo.RecordObject(rig,"Connect white-robed master");
            rig.viewLeftUpperArm=Bone("UpperArm_"+left);rig.viewLeftForearm=Bone("Forearm_"+left);rig.viewLeftHand=Bone("Hand_"+left);
            rig.viewRightUpperArm=Bone("UpperArm_"+right);rig.viewRightForearm=Bone("Forearm_"+right);rig.viewRightHand=Bone("Hand_"+right);
            old.gameObject.SetActive(false);old.name="Previous teacher appearance - preserved inactive";
            foreach(var t in model.GetComponentsInChildren<Transform>(true)){PrefabUtility.RecordPrefabInstancePropertyModifications(t);PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);}
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            PrefabUtility.RecordPrefabInstancePropertyModifications(old.gameObject);EditorUtility.SetDirty(rig);AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(g.gameObject.scene);EditorSceneManager.SaveScene(g.gameObject.scene);
            File.WriteAllText("Documentation/FYP2/TaiChi/white-master-setup.txt","White practice linen replaces cloth only; original skin, face, beard and body scale preserved.\nCap mesh removed; closed scalp reconstructed with blended boundary vertex colors.\nOriginal 19-bone hierarchy retained. White teacher uses three material regions (original skin, white linen, scalp).\nOld appearance preserved inactive. Gentle knee bend, wider planted stance, pelvis shift, spinal rotation, shoulder support and wrist articulation demonstrate the unchanged hand-following route.\n");
        }
        static Material Material(string name,string shaderName)
        {
            var shader=Shader.Find(shaderName);if(!shader||!shader.isSupported)throw new InvalidOperationException("Compile shader: "+shaderName);
            string path=Root+"/WhiteMaster/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}m.shader=shader;m.enableInstancing=true;return m;
        }
    }
}
#endif
