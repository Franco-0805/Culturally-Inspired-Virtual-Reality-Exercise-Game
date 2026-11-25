using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] static class AuditChineseAssets {
 const string Req="Library/CulturalRoaming/audit-chinese-assets.request";
 static AuditChineseAssets(){EditorApplication.update+=Run;}
 static void Run(){if(!File.Exists(Req)||EditorApplication.isCompiling)return;File.Delete(Req);var root=GameObject.Find("Chinese Mountain - Layout Prototype");if(!root){File.WriteAllText(Req+".result","root missing");return;}int missingMesh=0,missingMat=0, renderers=0;foreach(var r in root.GetComponentsInChildren<Renderer>(true)){renderers++;foreach(var m in r.sharedMaterials)if(!m)missingMat++;}foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))if(!f.sharedMesh)missingMesh++;File.WriteAllText(Req+".result","renderers="+renderers+" missingMaterials="+missingMat+" missingMeshes="+missingMesh);}
}
