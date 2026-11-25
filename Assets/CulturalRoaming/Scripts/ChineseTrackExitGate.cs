using UnityEngine;
namespace CulturalRoaming
{
    /// <summary>Only an outward crossing through the opening ends the visit; approaching or entering does not.</summary>
    public sealed class ChineseTrackExitGate : MonoBehaviour
    {
        public float openingWidth=3.2f,openingHeight=4f;
        CulturalRoamingModule module;
        Vector3 previous;bool sampled;
        void Start(){module=FindObjectOfType<CulturalRoamingModule>();}
        public bool CrossesOutward(Vector3 from,Vector3 to)
        {
            if(from.z<=0||to.z>0||Vector3.Distance(from,to)>5f)return false;
            var crossing=Vector3.Lerp(from,to,from.z/(from.z-to.z));
            return Mathf.Abs(crossing.x)<openingWidth*.5f&&crossing.y>=-.5f&&crossing.y<=openingHeight;
        }
        void Update()
        {
            if(!module||!module.InChinese||module.IsTravelling||(module.ChineseGuide&&module.ChineseGuide.IntroOpen)){sampled=false;return;}
            var feet=module.origin.Camera.transform.position-Vector3.up*module.origin.CameraInOriginSpaceHeight;
            var current=transform.InverseTransformPoint(feet);
            bool leave=sampled&&CrossesOutward(previous,current);previous=current;sampled=true;
            if(leave){sampled=false;module.ReturnToHub();}
        }
        void OnDisable(){sampled=false;}
        void OnDrawGizmosSelected(){Gizmos.color=Color.cyan;Gizmos.matrix=transform.localToWorldMatrix;Gizmos.DrawWireCube(new Vector3(0,openingHeight*.5f,0),new Vector3(openingWidth,openingHeight,.1f));}
    }
}
