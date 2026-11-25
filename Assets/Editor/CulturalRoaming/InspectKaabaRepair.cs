using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
public static class InspectKaabaRepair {
[InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=()=>{var t=UnityEngine.Object.FindObjectsOfType<Transform>().FirstOrDefault(x=>x.name=="Kaaba AR new");if(!t)return; File.WriteAllLines("Library/CulturalRoaming/kaaba-inspect.txt",new[]{"root "+t.position+" scale "+t.localScale}.Concat(t.GetComponentsInChildren<Renderer>(true).Select(r=>r.name+" "+r.bounds+" | "+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"null")))));};}
}
