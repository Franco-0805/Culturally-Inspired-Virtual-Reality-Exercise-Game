#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace FYP2.Editor {public static class ForestDownloadedArt {
public static string[] Ferns={"Assets/FYP2/Hub/Art/PolyHaven/fern_02/fern_02_b.fbx","Assets/FYP2/Hub/Art/PolyHaven/fern_02/fern_02_c.fbx","Assets/FYP2/Hub/Art/PolyHaven/fern_02/fern_02_a.fbx","Assets/FYP2/Hub/Art/PolyHaven/fern_02/fern_02_d.fbx"};
public static string[] Sorrel={"Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_k.fbx","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_b.fbx","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_a.fbx","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_c.fbx","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_d.fbx","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_e.fbx","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_f.fbx","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_g.fbx","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_h.fbx","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_i.fbx","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_j.fbx"};
public static string[] Pines={"Assets/FYP2/Hub/Art/PolyHaven/pine_sapling_small/pine_sapling_small_b.fbx","Assets/FYP2/Hub/Art/PolyHaven/pine_sapling_small/pine_sapling_small_a.fbx","Assets/FYP2/Hub/Art/PolyHaven/pine_sapling_small/pine_sapling_small_c.fbx"};
public const string Lantern="Assets/FYP2/Hub/Art/PolyHaven/wooden_lantern_01/ForestLantern.fbx";
public const string Plank="Assets/FYP2/Hub/Art/PolyHaven/modular_wooden_pier/ScannedBoardwalkPlank.fbx";
public const string Post="Assets/FYP2/Hub/Art/PolyHaven/modular_wooden_pier/ScannedFencePost.fbx";
public static void Prepare(){
Make("Assets/FYP2/Hub/Materials/PH fern_02.mat","Assets/FYP2/Hub/Art/PolyHaven/fern_02/fern_02_diff_1k_rgba.png","Assets/FYP2/Hub/Art/PolyHaven/fern_02/fern_02_nor_gl_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/fern_02/fern_02_arm_1k_metal_smooth.png",true,false);
Make("Assets/FYP2/Hub/Materials/PH shrub_sorrel_01.mat","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_diff_1k_rgba.png","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_nor_gl_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/shrub_sorrel_01/shrub_sorrel_01_arm_1k_metal_smooth.png",true,false);
Make("Assets/FYP2/Hub/Materials/PH pine_sapling_small_bark.mat","Assets/FYP2/Hub/Art/PolyHaven/pine_sapling_small/pine_sapling_small_bark_diff_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/pine_sapling_small/pine_sapling_small_bark_nor_gl_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/pine_sapling_small/pine_sapling_small_bark_arm_1k_metal_smooth.png",false,false);
Make("Assets/FYP2/Hub/Materials/PH pine_sapling_small_twig.mat","Assets/FYP2/Hub/Art/PolyHaven/pine_sapling_small/pine_sapling_small_twig_diff_1k_rgba.png","Assets/FYP2/Hub/Art/PolyHaven/pine_sapling_small/pine_sapling_small_twig_nor_gl_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/pine_sapling_small/pine_sapling_small_twig_arm_1k_metal_smooth.png",true,false);
Make("Assets/FYP2/Hub/Materials/PH wooden_lantern_01.mat","Assets/FYP2/Hub/Art/PolyHaven/wooden_lantern_01/wooden_lantern_01_diff_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/wooden_lantern_01/wooden_lantern_01_nor_gl_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/wooden_lantern_01/wooden_lantern_01_arm_1k_metal_smooth.png",false,false);
Make("Assets/FYP2/Hub/Materials/PH wooden_lantern_01_glass.mat","Assets/FYP2/Hub/Art/PolyHaven/wooden_lantern_01/wooden_lantern_01_glass_diff_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/wooden_lantern_01/wooden_lantern_01_glass_nor_gl_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/wooden_lantern_01/wooden_lantern_01_glass_arm_1k_metal_smooth.png",false,true);
Make("Assets/FYP2/Hub/Materials/PH modular_wooden_pier_planks.mat","Assets/FYP2/Hub/Art/PolyHaven/modular_wooden_pier/modular_wooden_pier_planks_diff_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/modular_wooden_pier/modular_wooden_pier_planks_nor_gl_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/modular_wooden_pier/modular_wooden_pier_planks_arm_1k_metal_smooth.png",false,false);
Make("Assets/FYP2/Hub/Materials/PH modular_wooden_pier_poles.mat","Assets/FYP2/Hub/Art/PolyHaven/modular_wooden_pier/modular_wooden_pier_poles_diff_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/modular_wooden_pier/modular_wooden_pier_poles_nor_gl_1k.jpg","Assets/FYP2/Hub/Art/PolyHaven/modular_wooden_pier/modular_wooden_pier_poles_arm_1k_metal_smooth.png",false,false);
}
public static void Assign(GameObject go){foreach(var renderer in go.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>("Assets/FYP2/Hub/Materials/PH "+m.name+".mat")??m).ToArray();}
static void Make(string path,string color,string normal,string metallic,bool cutout,bool glass){
var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find(cutout?"FYP2/Forest Foliage":"Standard"));AssetDatabase.CreateAsset(m,path);}
m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(color);m.color=Color.white;m.enableInstancing=true;
if(normal!=""){var importer=AssetImporter.GetAtPath(normal) as TextureImporter;if(importer&&importer.textureType!=TextureImporterType.NormalMap){importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();}m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));m.EnableKeyword("_NORMALMAP");}
if(metallic!=""&&!cutout){m.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(metallic));m.EnableKeyword("_METALLICGLOSSMAP");m.SetFloat("_GlossMapScale",.45f);}
if(cutout)m.SetFloat("_Cutoff",.38f);
if(glass){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(1,.55f,.16f)*1.8f);m.color=new Color(1,.8f,.47f);}
EditorUtility.SetDirty(m);
}
}}
#endif