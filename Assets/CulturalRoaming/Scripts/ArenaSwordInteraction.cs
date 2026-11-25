using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    /// <summary>Lets the player pick up the sword resting beside the arena.</summary>
    public sealed class ArenaSwordInteraction : MonoBehaviour
    {
        XRGrabInteractable grab;
        public XRGrabInteractable Grab => grab;
        public Renderer Blade { get; private set; }
        Rigidbody body;
        ControllerHandVisuals hands;
        XRRayInteractor hoverRay;
        XRBaseControllerInteractor holdingInteractor; XRBaseControllerInteractor.InputTriggerType previousTrigger;
        bool originalForceGrab, returning, available=true; Vector3 homePosition; Quaternion homeRotation;
        public Vector3 HomePosition => homePosition;
        public bool IsReturning => returning;
        public void Initialize(CulturalRoamingModule owner)
        {
            var sword=GameObject.Find("Banquet Sword");
            if(!sword) { Debug.LogWarning("Arena sword not found."); return; }
            var parts=sword.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
            var handle=sword.GetComponent<Renderer>();
            var blade=parts.FirstOrDefault(r=>r.name.ToLowerInvariant().Contains("hoja"));
            if(parts.Length==0 || !handle || !blade) { Debug.LogWarning("Arena sword geometry missing."); return; }
            Blade=blade;homePosition=sword.transform.position;homeRotation=sword.transform.rotation;
            var bounds=parts[0].bounds; foreach(var r in parts.Skip(1))bounds.Encapsulate(r.bounds);
            var box=sword.AddComponent<BoxCollider>();
            var min=Vector3.one*float.PositiveInfinity;var max=Vector3.one*float.NegativeInfinity;
            for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++) {
                var p=sword.transform.InverseTransformPoint(new Vector3(x==0?bounds.min.x:bounds.max.x,y==0?bounds.min.y:bounds.max.y,z==0?bounds.min.z:bounds.max.z));min=Vector3.Min(min,p);max=Vector3.Max(max,p);
            }
            box.center=(min+max)*.5f;box.size=max-min;
            body=sword.AddComponent<Rigidbody>();body.mass=.8f;body.isKinematic=true;body.useGravity=false;
            grab=sword.AddComponent<ArenaSwordGrabInteractable>();grab.colliders.Clear();grab.colliders.Add(box);
            grab.movementType=XRBaseInteractable.MovementType.Instantaneous;grab.throwOnDetach=false;
            var grip=new GameObject("Arena sword grip").transform;grip.SetParent(sword.transform,false);grip.position=handle.bounds.center;
            var direction=blade.bounds.center-handle.bounds.center;if(direction.sqrMagnitude>.0001f)grip.rotation=Quaternion.LookRotation(direction.normalized,Vector3.up);
            grab.attachTransform=grip;hands=owner.origin.GetComponent<ControllerHandVisuals>();
            grab.hoverEntered.AddListener(Hovered);grab.hoverExited.AddListener(Unhovered);grab.selectEntered.AddListener(Grabbed);grab.selectExited.AddListener(Released);
            // Imported banquet has no collider; its mesh provides a surface for a dropped sword.
            var table=GameObject.Find("Chinese Ancient Banquet");
            if(table && !table.GetComponentInChildren<Collider>()) foreach(var mesh in table.GetComponentsInChildren<MeshFilter>()) if(mesh.sharedMesh) { var c=mesh.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mesh.sharedMesh; }
        }
        void Hovered(HoverEnterEventArgs e){if(e.interactorObject is XRRayInteractor ray){hoverRay=ray;originalForceGrab=ray.useForceGrab;ray.useForceGrab=true;}}
        void Unhovered(HoverExitEventArgs e){if(grab && !grab.isSelected && hoverRay==e.interactorObject as XRRayInteractor)RestoreRay();}
        void Grabbed(SelectEnterEventArgs e){RestoreGripMode();holdingInteractor=e.interactorObject as XRBaseControllerInteractor;if(holdingInteractor){previousTrigger=holdingInteractor.selectActionTrigger;holdingInteractor.selectActionTrigger=XRBaseControllerInteractor.InputTriggerType.Toggle;}if(hands)hands.SetHoldingObject(e.interactorObject.transform,true);}
        void Released(SelectExitEventArgs e){RestoreGripMode();if(hands)hands.SetHoldingObject(e.interactorObject.transform,false);RestoreRay();StartCoroutine(EnableGravityAfterRelease());}
        IEnumerator EnableGravityAfterRelease(){yield return null;if(body && grab && !grab.isSelected && !returning){body.isKinematic=false;body.useGravity=true;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;}}
        public void SetAvailable(bool value){available=value;if(grab&&!returning)grab.enabled=value;}
        public void DropForDefeat()
        {
            if(!grab)return;
            var manager=grab.interactionManager;
            while(grab.isSelected && manager)manager.SelectExit(grab.interactorsSelecting[0],grab);
            grab.enabled=false;
        }
        public void ReturnHome(){if(!returning&&grab)StartCoroutine(FlyHome());}
        IEnumerator FlyHome()
        {
            returning=true;
            var manager=grab.interactionManager;
            while(grab.isSelected && manager)manager.SelectExit(grab.interactorsSelecting[0],grab);
            grab.enabled=false;RestoreRay();body.isKinematic=true;body.useGravity=false;
            var start=body.position;var rotation=body.rotation;float elapsed=0;const float duration=1.2f;
            while(elapsed<duration){elapsed+=Time.deltaTime;float t=Mathf.Clamp01(elapsed/duration);float ease=t*t*(3-2*t);
                body.position=Vector3.Lerp(start,homePosition,ease)+Vector3.up*(Mathf.Sin(Mathf.PI*t)*.65f);
                body.rotation=Quaternion.Slerp(rotation,homeRotation,ease);yield return null;
            }
            body.position=homePosition;body.rotation=homeRotation;Physics.SyncTransforms();returning=false;grab.enabled=available;
        }
        void RestoreGripMode(){if(holdingInteractor)holdingInteractor.selectActionTrigger=previousTrigger;holdingInteractor=null;}
        void RestoreRay(){if(hoverRay)hoverRay.useForceGrab=originalForceGrab;hoverRay=null;}
        void OnDestroy(){RestoreGripMode();RestoreRay();if(grab){grab.hoverEntered.RemoveListener(Hovered);grab.hoverExited.RemoveListener(Unhovered);grab.selectEntered.RemoveListener(Grabbed);grab.selectExited.RemoveListener(Released);}}
    }
}
