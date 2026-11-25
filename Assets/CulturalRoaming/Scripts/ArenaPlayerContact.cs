using UnityEngine;
namespace CulturalRoaming
{
    /// <summary>Keeps the tracked player's head/body outside the monk, including simulator and room-scale movement.</summary>
    [DefaultExecutionOrder(10500)]
    public sealed class ArenaPlayerContact : MonoBehaviour
    {
        CulturalRoamingModule module; Transform monk, pelvis; CapsuleCollider body; CharacterController controller;
        Vector3 previous; bool ready;
        const float Floor=6.37f;
        public void Initialize(CulturalRoamingModule owner,Transform opponent,CapsuleCollider capsule)
        {module=owner;monk=opponent;body=capsule;controller=owner.origin.GetComponent<CharacterController>();pelvis=monk.Find("Bip01/Bip01 Pelvis");}
        void LateUpdate()
        {
            if(!module||!monk||!body||!module.InChinese||module.IsTravelling){ready=false;return;}
            // Generic attack clips move the pelvis independently of the model origin. Keep the
            // physical torso under the visible torso rather than leaving it at the idle pivot.
            var torso=pelvis?pelvis.position:monk.position;
            body.transform.position=new Vector3(torso.x,Floor+1.0f,torso.z);
            Physics.SyncTransforms();
            var p=module.origin.Camera.transform.position;
            if(p.y<Floor+.15f||p.y>Floor+3.5f){previous=p;ready=true;return;}
            var center=body.bounds.center;center.y=p.y;
            float radius=body.radius+Mathf.Max(.15f,controller?controller.radius:0)+.06f;
            var corrected=p;var flat=p-center;flat.y=0;
            // Sweep the tracked head as well as resolving overlaps: a fast simulated hand/head
            // update must not teleport the player to the other side of the opponent.
            if(ready&&Vector3.Distance(previous,p)<3f){
                var startPoint=previous;var start=Vector3.ProjectOnPlane(startPoint-center,Vector3.up);
                if(start.magnitude<=radius){var outward=start.sqrMagnitude>.00001f?start.normalized:-monk.forward;startPoint=center+outward*(radius+.003f);startPoint.y=p.y;start=Vector3.ProjectOnPlane(startPoint-center,Vector3.up);}
                var movement=p-startPoint;movement.y=0;
                float a=movement.sqrMagnitude,b=2*Vector3.Dot(start,movement),c=start.sqrMagnitude-radius*radius;
                float discriminant=b*b-4*a*c;
                if(a>.000001f&&c>0&&discriminant>=0){float t=(-b-Mathf.Sqrt(discriminant))/(2*a);if(t>=0&&t<=1){
                    var contact=startPoint+movement*Mathf.Max(0,t-.002f);var normal=Vector3.ProjectOnPlane(contact-center,Vector3.up).normalized;
                    corrected=contact+Vector3.ProjectOnPlane(movement*(1-t),normal);corrected.y=p.y;
                    if(Vector3.Dot(Vector3.ProjectOnPlane(corrected-center,Vector3.up),normal)<radius)corrected=contact;
                }}
            }
            flat=Vector3.ProjectOnPlane(corrected-center,Vector3.up);
            if(flat.magnitude<radius){var direction=flat.sqrMagnitude>.00001f?flat.normalized:-monk.forward;corrected=center+direction*radius;corrected.y=p.y;}
            var correction=corrected-p;
            if(correction.sqrMagnitude>.0000001f){
                if(controller&&controller.enabled){controller.detectCollisions=true;Physics.SyncTransforms();controller.Move(correction);}
                else module.origin.transform.position+=correction;
                // CharacterController depenetration cannot always resolve a headset that was
                // moved straight into a collider by tracked input. Correct only that residual.
                var residual=corrected-module.origin.Camera.transform.position;residual.y=0;
                if(residual.sqrMagnitude>.000001f)module.origin.transform.position+=residual;
                Physics.SyncTransforms();
            }
            previous=module.origin.Camera.transform.position;ready=true;
        }
    }
}
