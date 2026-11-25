using TMPro;
using UnityEngine;
namespace FYP2.TaiChi
{
    public sealed class TaiChiHandTargetVisual:MonoBehaviour
    {
        Transform head,ring;
        LineRenderer line;
        Material material;
        public void Initialize(Transform viewer,float radius)
        {
            head=viewer;
            var go=new GameObject("Clear hand target ring");ring=go.transform;ring.SetParent(transform,false);
            line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.loop=true;line.positionCount=64;
            // LineRenderer width is in world units, even with local-space positions.
            float scale=transform.lossyScale.x;line.widthMultiplier=.0035f;line.numCornerVertices=2;
            material=new Material(Shader.Find("Sprites/Default"));line.sharedMaterial=material;
            for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;line.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius/scale);}
            var label=GetComponentInChildren<TMP_Text>();if(label)label.fontSize=.48f;
        }
        public void SetColor(Color color){if(line)line.startColor=line.endColor=new Color(color.r,color.g,color.b,.9f);}
        void LateUpdate(){if(ring&&head)ring.rotation=Quaternion.LookRotation(transform.position-head.position,Vector3.up);}
        void OnDestroy(){if(material)Destroy(material);}
    }
}
