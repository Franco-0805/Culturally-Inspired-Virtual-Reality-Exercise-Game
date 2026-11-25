using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
static class RefectoryInteriorRepair {
    static RefectoryInteriorRepair(){EditorApplication.update+=Repair;}
    static void Repair(){
        const string request="Library/CulturalRoaming/interior-repair";
        if(!File.Exists(request)||EditorApplication.isCompiling)return;
        const string folder="Assets/CulturalRoaming/Chinese/ImperialBuilding/Colors/";
        var shader=Shader.Find("Cultural Roaming/Refectory Two Sided");
        if(!shader)return;
        File.Delete(request);
        foreach(var name in new[]{"Roof","red plaster","stone brick","stone brick large (2)","colorful pattern"}){
            var material=AssetDatabase.LoadAssetAtPath<Material>(folder+name+".mat");
            material.shader=shader;
            EditorUtility.SetDirty(material);
        }
        var glass=new Material(Shader.Find("Standard"));
        glass.color=new Color(.72f,.78f,.77f,.13f);
        glass.SetFloat("_Mode",3);
        glass.SetInt("_SrcBlend",1);
        glass.SetInt("_DstBlend",10);
        glass.SetInt("_ZWrite",0);
        glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        glass.renderQueue=3000;
        AssetDatabase.CreateAsset(glass,folder+"Window glass.mat");
        var importer=(ModelImporter)AssetImporter.GetAtPath("Assets/CulturalRoaming/Chinese/Chinese_Building_Colored.fbx");
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"glass"),glass);
        AssetDatabase.SaveAssets();
        importer.SaveAndReimport();
        File.WriteAllText(request+".result","Saved; shader errors: "+ShaderUtil.ShaderHasError(shader));
    }
}
