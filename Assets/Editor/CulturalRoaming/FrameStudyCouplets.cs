using System.Linq;
using UnityEditor;
using UnityEngine;
public static class FrameStudyCouplets
{
    [MenuItem("Cultural Roaming/Environment/Frame Traditional Brush Couplets")]
    public static void Build()
    {
        var group=GameObject.Find("Map couplets");var art=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CulturalRoaming/Chinese/StudyBookshelf/Traditional_Brush_Couplets.png");
        var old=group.transform.Find("Wood Frames and Silk Mounting");if(old)Undo.DestroyObjectImmediate(old.gameObject);var frames=new GameObject("Wood Frames and Silk Mounting");frames.transform.SetParent(group.transform,false);
        var wood=Make("Study Couplet Dark Wood",new Color(.15f,.075f,.035f));var silk=Make("Study Couplet Silk Mount",new Color(.68f,.61f,.44f));
        var paintings=group.GetComponentsInChildren<MeshRenderer>().Where(r=>r.sharedMaterial.name=="Couplet 1"||r.sharedMaterial.name=="Couplet 2").ToArray();
        foreach(var r in paintings){bool first=r.sharedMaterial.name=="Couplet 1";r.gameObject.name=first?"垂淚望北海，是我舊時疆":"凝眸念南垂，何時復我邦";float x=first?480.37f:476.63f;r.transform.position=new Vector3(x,3.15f,11.855f);r.transform.localScale=new Vector3(.45f,2.7f,1);var mat=r.sharedMaterial;mat.mainTexture=art;mat.mainTextureScale=new Vector2(.49f,1);mat.mainTextureOffset=new Vector2(first?.51f:0,0);EditorUtility.SetDirty(mat);
            Box(frames.transform,"Silk mounting",new Vector3(x,3.15f,11.90f),new Vector3(.65f,2.96f,.055f),silk);
            foreach(float side in new[]{-1f,1f})Box(frames.transform,"Dark wood vertical frame",new Vector3(x+side*.35f,3.15f,11.855f),new Vector3(.055f,3.06f,.085f),wood);
            foreach(float side in new[]{-1f,1f})Box(frames.transform,"Dark wood horizontal frame",new Vector3(x,3.15f+side*1.5f,11.855f),new Vector3(.75f,.06f,.085f),wood);
        }
        AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(group.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();Selection.activeGameObject=group;
    }
    static Material Make(string name,Color color){string path="Assets/CulturalRoaming/Chinese/StudyBookshelf/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}mat.color=color;mat.SetFloat("_Glossiness",.2f);EditorUtility.SetDirty(mat);return mat;}
    static void Box(Transform parent,string name,Vector3 position,Vector3 size,Material mat){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,true);g.transform.position=position;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(g.GetComponent<Collider>());}
}
