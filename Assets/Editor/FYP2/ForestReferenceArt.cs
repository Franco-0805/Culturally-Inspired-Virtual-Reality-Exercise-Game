#if UNITY_EDITOR
using System.Linq;
using UnityEngine;
using UnityEditor;
namespace FYP2.Editor { public static class ForestReferenceArt {
public static readonly string[] Flowers={"Assets/FYP2/Hub/Art/ReferenceDetails/flower_empodium/flower_empodium_a_LOD0.fbx","Assets/FYP2/Hub/Art/ReferenceDetails/flower_empodium/flower_empodium_b_LOD0.fbx","Assets/FYP2/Hub/Art/ReferenceDetails/flower_empodium/flower_empodium_c_LOD0.fbx","Assets/FYP2/Hub/Art/ReferenceDetails/flower_empodium/flower_empodium_d_LOD0.fbx","Assets/FYP2/Hub/Art/ReferenceDetails/flower_empodium/flower_empodium_e_LOD0.fbx"};
public const string Planter="Assets/FYP2/Hub/Art/ReferenceDetails/planter_box_02/planter_box_02.fbx";
public const string Roof="Assets/FYP2/Hub/Art/ReferenceDetails/TimberGableRoof/DetailedTimberGableRoof.fbx";
public static void Prepare(){
Make("flower_empodium","Assets/FYP2/Hub/Art/ReferenceDetails/flower_empodium/flower_empodium_diff_1k_rgba.png","Assets/FYP2/Hub/Art/ReferenceDetails/flower_empodium/flower_empodium_nor_gl_1k.jpg","Assets/FYP2/Hub/Art/ReferenceDetails/flower_empodium/flower_empodium_arm_1k_metal_smooth.png",true);
Make("planter_box_02","Assets/FYP2/Hub/Art/ReferenceDetails/planter_box_02/planter_box_02_diff_1k.jpg","Assets/FYP2/Hub/Art/ReferenceDetails/planter_box_02/planter_box_02_nor_gl_1k.jpg","Assets/FYP2/Hub/Art/ReferenceDetails/planter_box_02/planter_box_02_arm_1k_metal_smooth.png",false);
}
public static void Assign(GameObject go){foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>m?(AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/Hub/Materials/REF "+m.name+".mat")??m):null).ToArray();}
static void Make(string name,string albedo,string normal,string metallic,bool cutout){
string path="Assets/FYP2/Hub/Materials/REF "+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find(cutout?"FYP2/Forest Foliage":"Standard"));AssetDatabase.CreateAsset(mat,path);}
mat.color=Color.white;mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(albedo);mat.enableInstancing=true;
if(cutout)mat.SetFloat("_Cutoff",.38f);
if(normal!=""){var importer=AssetImporter.GetAtPath(normal) as TextureImporter;if(importer&&importer.textureType!=TextureImporterType.NormalMap){importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();}mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));mat.EnableKeyword("_NORMALMAP");}
if(metallic!=""&&!cutout){mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(metallic));mat.EnableKeyword("_METALLICGLOSSMAP");mat.SetFloat("_GlossMapScale",.3f);}EditorUtility.SetDirty(mat);
} } }
#endif