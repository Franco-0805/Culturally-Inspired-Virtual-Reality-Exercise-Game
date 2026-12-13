using System.Collections;
using UnityEngine;
namespace CulturalRoaming
{
    public sealed class MonkHitFlash : MonoBehaviour
    {
        Renderer[] renderers; MaterialPropertyBlock[][] original; Coroutine flash;
        void Awake()=>RefreshRenderers();
        public void RefreshRenderers()
        {
            renderers=GetComponentsInChildren<SkinnedMeshRenderer>(true);
            original=new MaterialPropertyBlock[renderers.Length][];
            for(int i=0;i<renderers.Length;i++){
                original[i]=new MaterialPropertyBlock[renderers[i].sharedMaterials.Length];
                for(int j=0;j<original[i].Length;j++){original[i][j]=new MaterialPropertyBlock();renderers[i].GetPropertyBlock(original[i][j],j);}
            }
        }
        public void Play()
        {
            if(flash!=null)StopCoroutine(flash);
            flash=StartCoroutine(Flash());
        }
        IEnumerator Flash()
        {
            for(int i=0;i<renderers.Length;i++)for(int j=0;j<original[i].Length;j++){
                var block=new MaterialPropertyBlock();renderers[i].GetPropertyBlock(block,j);
                block.SetColor("_Color",new Color(1f,.08f,.06f,1));
                block.SetColor("_BaseColor",new Color(1f,.08f,.06f,1));
                renderers[i].SetPropertyBlock(block,j);
            }
            yield return new WaitForSeconds(.16f);
            Restore();flash=null;
        }
        void Restore(){if(renderers==null)return;for(int i=0;i<renderers.Length;i++)if(renderers[i])for(int j=0;j<original[i].Length;j++)renderers[i].SetPropertyBlock(original[i][j],j);}
        void OnDisable(){if(flash!=null)StopCoroutine(flash);Restore();flash=null;}
    }
}
