using System.Linq;
using UnityEditor;
using UnityEngine;

// Applies only to the authored guardian, never to other characters or imported animations.
public sealed class ImportShaolinGuardian : AssetPostprocessor
{
    const string Model = "Assets/Resources/ArenaCombat/ShaolinGuardian.fbx";
    void OnPreprocessModel()
    {
        if(assetPath!=Model)return;
        var importer=(ModelImporter)assetImporter;
        importer.animationType=ModelImporterAnimationType.Legacy;
        importer.importAnimation=true;
        // Preserve the contact-tested baked poses instead of reducing curves
        // enough to move fingers or planted feet through nearby surfaces.
        importer.animationCompression=ModelImporterAnimationCompression.Off;
        importer.materialImportMode=ModelImporterMaterialImportMode.None;
        importer.meshCompression=ModelImporterMeshCompression.Off;
        importer.isReadable=true;
    }
    void OnPreprocessAnimation()
    {
        if(assetPath!=Model)return;
        var importer=(ModelImporter)assetImporter;
        var clips=importer.defaultClipAnimations;
        foreach(var clip in clips)
        {
            int begin=clip.name.IndexOf("SG_");
            if(begin>=0)clip.name=clip.name.Substring(begin);
            clip.loopTime=clip.name=="SG_Guard"||clip.name=="SG_Run"||clip.name=="SG_Walk";
            clip.wrapMode=clip.loopTime?WrapMode.Loop:WrapMode.ClampForever;
        }
        importer.clipAnimations=clips;
    }
    void OnPostprocessModel(GameObject model)
    {
        if(assetPath!=Model)return;
        foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh=renderer.sharedMesh;
            mesh.SetUVs(0,mesh.vertices.ToList());
            mesh.name="Shaolin Guardian | authored bronze monk";
        }
    }
}
