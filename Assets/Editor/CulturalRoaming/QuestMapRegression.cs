using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using CulturalRoaming;
public static class QuestMapRegression
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use Unity batch mode for this regression.");
        QuestMapAudit.Run();
        var rows = System.IO.File.ReadAllLines("Artifacts/MapAudit/walks.tsv");
        if (rows.Length != 21 || rows.Skip(1).Any(r => !r.EndsWith("\tOK", StringComparison.Ordinal)))
            throw new Exception("Walking clearance regression. Check walks.tsv.");
        foreach(var s in new[]{"Main Menu Scence","Cultural Roaming","Main Menu Scence"}){
            EditorSceneManager.OpenScene("Assets/Scenes_dst/"+s+".unity");
            var managers=UnityEngine.Object.FindObjectsOfType<ActionBasedControllerManager>(true);
            foreach(var a in managers){
                a.transform.root.gameObject.SetActive(true);
                for(var t=a.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
                a.enabled=true;
            }
            var asset=Resources.Load<InputActionAsset>("XRI Default Input Actions");
            asset.Enable();
            typeof(FYP2.Hub.SceneTravel).GetMethod("RestoreRigInput", BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
            bool move=asset.FindAction("XRI LeftHand Locomotion/Move",true).enabled;
            bool teleport=asset.FindAction("XRI LeftHand Locomotion/Teleport Mode Activate",true).enabled;
            Debug.Log($"[MapAudit] {s} rig managers {managers.Length}, move {move}, teleport {teleport}");
            asset.Disable();
            if(!move||teleport) throw new Exception("Conflicting movement actions "+s);
            if(s!="Cultural Roaming")continue;
            var m=UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
            m.malayArea.SetActive(true);
            var recovery=m.gameObject.AddComponent<ChineseFallRecovery>();recovery.Initialize(m);
            var tform=m.origin.transform;
            foreach(bool chinese in new[]{true,false}){
                typeof(CulturalRoamingModule).GetProperty("InChinese").SetValue(m,chinese);
                typeof(CulturalRoamingModule).GetProperty("InMalay").SetValue(m,!chinese);
                var target=chinese?m.chineseSpawn.position:m.malaySpawn.position;
                tform.position=target-Vector3.up*18;
                Physics.SyncTransforms();
                typeof(ChineseFallRecovery).GetMethod("Update", BindingFlags.NonPublic|BindingFlags.Instance).Invoke(recovery,null);
                if(Mathf.Abs(tform.position.y-target.y)>.15f)throw new Exception("Recovery "+target+" "+tform.position);
                Debug.Log("[MapAudit] Recovery OK "+target);
            }
        }
        QuestViewAudit.Run();
    }
}
