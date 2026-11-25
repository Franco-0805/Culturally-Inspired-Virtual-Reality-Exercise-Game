using System.Linq;
using UnityEngine;
namespace CulturalRoaming
{
    /// <summary>Restores the player to the last supported location if they fall below the mountain terrain.</summary>
    public sealed class ChineseFallRecovery : MonoBehaviour
    {
        CulturalRoamingModule module;Terrain terrain;Vector3 lastSafe;bool hasSafe;float nextSample;
        public void Initialize(CulturalRoamingModule owner){module=owner;var g=GameObject.Find("Editable Mountain Terrain");terrain=g?g.GetComponent<Terrain>():null;}
        void Update()
        {
            if(!module||!module.InChinese||module.IsTravelling||!terrain||!module.origin||!module.origin.Camera){hasSafe=false;return;}
            var cam=module.origin.Camera.transform;var p=cam.position;var origin=terrain.transform.position;var size=terrain.terrainData.size;
            bool within=p.x>=origin.x&&p.x<=origin.x+size.x&&p.z>=origin.z&&p.z<=origin.z+size.z;
            if(within){
                float ground=terrain.SampleHeight(p)+origin.y;
                if(p.y<ground-2f){Recover();return;}
                if(Time.time>=nextSample&&p.y>ground+.4f){nextSample=Time.time+.2f;
                    var hits=Physics.RaycastAll(p,Vector3.down,3f,~0,QueryTriggerInteraction.Ignore);
                    if(hits.Any(h=>h.collider&&!h.collider.transform.IsChildOf(module.origin.transform)&&h.distance>=.4f&&h.distance<2.5f&&!h.collider.GetComponentInParent<ArenaDuel>())){lastSafe=p;hasSafe=true;}
                }
            }else if(p.y<origin.y-5f)Recover();
        }
        void Recover(){var target=hasSafe?lastSafe:module.chineseSpawn.position+Vector3.up*module.origin.CameraInOriginSpaceHeight;var controllers=module.origin.GetComponentsInChildren<CharacterController>();foreach(var c in controllers)c.enabled=false;module.origin.MoveCameraToWorldLocation(target);Physics.SyncTransforms();foreach(var c in controllers)c.enabled=true;}
    }
}
