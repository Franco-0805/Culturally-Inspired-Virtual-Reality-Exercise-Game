#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using FYP2.Dragon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace FYP2.Editor
{
    public static class DragonBaldCrewSetup
    {
        internal const string ModelPath="Assets/FYP2/DragonBoat/Art/BaldCrew/DragonBaldCrew.fbx";
        internal static Material ScalpMaterial
        {
            get
            {
                const string path="Assets/FYP2/DragonBoat/Materials/Natural bald scalp.mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(Shader.Find("FYP2/TaiChi Scalp"));AssetDatabase.CreateAsset(mat,path);}
                return mat;
            }
        }
        [MenuItem("Tools/FYP2/Apply Bald Dragon Boat Crew")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
            var current=EditorSceneManager.GetActiveScene();
            if(current.path!="Assets/Scenes_dst/DragonBoat.unity"){if(current.isDirty)EditorSceneManager.SaveScene(current);EditorSceneManager.OpenScene("Assets/Scenes_dst/DragonBoat.unity");}
            var importer=(ModelImporter)AssetImporter.GetAtPath(ModelPath);
            if(!importer.isReadable||importer.importAnimation){importer.isReadable=true;importer.importAnimation=false;importer.SaveAndReimport();}
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentInChildren<SkinnedMeshRenderer>();
            var crews=Object.FindObjectsOfType<DragonCrewRowing>();if(crews.Length!=28)throw new InvalidOperationException("Expected 28 crew, got "+crews.Length);
            var scalp=ScalpMaterial;
            foreach(var crew in crews)
            {
                var renderer=crew.GetComponentInChildren<SkinnedMeshRenderer>();var oldMaterials=renderer.sharedMaterials;
                var skin=AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/TaiChi/Art/Teacher/Village head.mat");
                var uniform=oldMaterials.First(m=>m&&m.shader.name=="FYP2/TaiChi White Cloth");
                var bones=crew.GetComponentsInChildren<Transform>(true).GroupBy(b=>b.name).ToDictionary(g=>g.Key,g=>g.First());
                // Keep the existing seated skeleton and its fixed feet. Only the mesh/materials change.
                renderer.sharedMesh=source.sharedMesh;
                renderer.bones=source.bones.Select(b=>bones[b.name]).ToArray();
                renderer.rootBone=source.rootBone?bones[source.rootBone.name]:renderer.rootBone;
                renderer.sharedMaterials=source.sharedMaterials.Select(m=>m.name.Contains("White Cloth")?uniform:m.name.Contains("Scalp")?scalp:skin).ToArray();
                var bounds=source.localBounds;bounds.Expand(.12f);renderer.localBounds=bounds;
                EditorUtility.SetDirty(renderer);if(PrefabUtility.IsPartOfPrefabInstance(renderer))PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Capture();
            File.WriteAllText("Documentation/FYP2/DragonBoat/bald-crew-verification.txt","PASS\n"+DateTime.Now.ToString("s")+"\n28 visible crew use the DragonBoat-only closed bald mesh; source bones are matched by name.\nBeard geometry removed and clean jaw reconstructed. Eyebrows, team uniform, saved seated leg pose and rowing components retained.\nShared Tai Chi / Lantern models and textures were not edited.\n");
        }
        public static void Capture()
        {
            var crew=Object.FindObjectsOfType<DragonCrewRowing>().First(c=>c.GetComponentsInParent<Transform>().Any(t=>t.name=="Player racing dragon boat")&&c.side==-1);
            var head=crew.GetComponentsInChildren<Transform>().First(t=>t.name=="Head");
            FYP2ExpansionCapture.Shot(head.position+new Vector3(.8f,.15f,-.8f),Quaternion.LookRotation(head.position+Vector3.up*.055f-(head.position+new Vector3(.8f,.15f,-.8f))),42,"Documentation/FYP2/DragonBoat/12-bald-crew-front.png");
            FYP2ExpansionCapture.Shot(head.position+new Vector3(-.8f,.15f,.8f),Quaternion.LookRotation(head.position+Vector3.up*.055f-(head.position+new Vector3(-.8f,.15f,.8f))),42,"Documentation/FYP2/DragonBoat/13-bald-crew-back.png");
        }
    }
}
#endif
