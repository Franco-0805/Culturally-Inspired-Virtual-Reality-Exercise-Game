using System.Collections.Generic;
using TMPro;
using UnityEngine;
namespace CulturalRoaming
{
    [DefaultExecutionOrder(11000)]
    public sealed class SwordQiCombat : MonoBehaviour
    {
        CulturalRoamingModule module;ArenaDuel duel;ArenaSwordInteraction sword;Material material;
        readonly CrossSlashGesture gesture=new CrossSlashGesture();readonly List<SwordQiProjectile> waves=new List<SwordQiProjectile>();
        Vector3 localTip,lastCameraPosition;Quaternion lastCameraRotation;bool sampled;float nextShot;
        Canvas canvas;TMP_Text label;
        public int ShotsFired {get;private set;}
        public float CooldownRemaining=>Mathf.Max(0,nextShot-Time.time);
        public void Initialize(CulturalRoamingModule owner,ArenaDuel combat,ArenaSwordInteraction weapon)
        {
            module=owner;duel=combat;sword=weapon;
            var mesh=sword.Blade.GetComponent<MeshFilter>();var grip=sword.Grab.attachTransform.position;
            if(mesh&&mesh.sharedMesh){
                // Imported meshes may be non-readable. Bounds remain available without a CPU vertex copy.
                var bounds=mesh.sharedMesh.bounds;float farthest=-1;
                for(int axis=0;axis<3;axis++)for(int sign=-1;sign<=1;sign+=2){var v=bounds.center;v[axis]+=bounds.extents[axis]*sign;float distance=(mesh.transform.TransformPoint(v)-grip).sqrMagnitude;if(distance>farthest){farthest=distance;localTip=v;}}
            }
            else localTip=sword.Blade.transform.InverseTransformPoint(sword.Blade.bounds.center);
            var template=Resources.Load<Material>("ArenaCombat/SwordQi");if(template)material=new Material(template);else{var shader=Shader.Find("CulturalRoaming/SwordQi");if(shader)material=new Material(shader);}
            var go=new GameObject("Sword grip and Qi status",typeof(RectTransform),typeof(Canvas));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=owner.origin.Camera;canvas.sortingOrder=220;
            var rect=(RectTransform)go.transform;rect.SetParent(owner.origin.Camera.transform,false);rect.localPosition=new Vector3(0,.23f,.85f);rect.localScale=Vector3.one*.0012f;rect.sizeDelta=new Vector2(420,65);
            var text=new GameObject("Grip and gesture",typeof(RectTransform),typeof(TextMeshProUGUI));text.transform.SetParent(rect,false);label=text.GetComponent<TextMeshProUGUI>();label.rectTransform.sizeDelta=rect.sizeDelta;label.fontSize=18;label.alignment=TextAlignmentOptions.Center;label.color=new Color(.7f,1f,.92f);label.raycastTarget=false;go.SetActive(false);
        }
        void LateUpdate()
        {
            waves.RemoveAll(w=>!w);
            bool running=module&&module.InChinese&&!module.IsTravelling&&duel&&duel.CanPlayerAttack;
            if(!running){ClearWaves();ResetGesture();if(canvas)canvas.gameObject.SetActive(false);return;}
            bool held=sword&&sword.Grab&&sword.Grab.isSelected&&!sword.IsReturning;
            canvas.gameObject.SetActive(held);
            if(!held){ResetGesture();return;}
            label.text=CooldownRemaining>0?$"QI RELEASED  |  {CooldownRemaining:F1}s\nGRIP LOCKED — G / GRIP TO RELEASE":"DRAW X TO RELEASE SWORD QI\nGRIP LOCKED — G / GRIP TO RELEASE";
            var view=module.origin.Camera.transform;
            if(sampled&&(Vector3.Distance(view.position,lastCameraPosition)>.5f||Quaternion.Angle(lastCameraRotation,view.rotation)>12f))gesture.Reset();
            lastCameraPosition=view.position;lastCameraRotation=view.rotation;sampled=true;
            var tip=sword.Blade.transform.TransformPoint(localTip);var sample=view.InverseTransformPoint(tip);
            if(CooldownRemaining>0){gesture.Reset();return;}
            if(gesture.Sample(new Vector2(sample.x,sample.y),Time.time))Fire(tip,view.forward,view.up);
        }
        void ResetGesture(){gesture.Reset();sampled=false;}
        void Fire(Vector3 start,Vector3 direction,Vector3 up)
        {
            if(!material||!duel.CanPlayerAttack||!sword.Grab.isSelected||CooldownRemaining>0)return;
            nextShot=Time.time+1.2f;ShotsFired++;
            var go=new GameObject("X Sword Qi");var wave=go.AddComponent<SwordQiProjectile>();wave.Initialize(module,duel,sword,start+direction*.1f,direction,up,material);waves.Add(wave);
        }
        void ClearWaves(){foreach(var wave in waves)if(wave)Destroy(wave.gameObject);waves.Clear();}
        void OnDisable(){ClearWaves();ResetGesture();if(canvas)canvas.gameObject.SetActive(false);}
        void OnDestroy(){ClearWaves();if(material)Destroy(material);if(canvas)Destroy(canvas.gameObject);}
    }
    public sealed class SwordQiProjectile : MonoBehaviour
    {
        CulturalRoamingModule module;ArenaDuel duel;ArenaSwordInteraction sword;Material material;Vector3 direction;float age;
        const float Speed=9f,Duration=2f;
        public void Initialize(CulturalRoamingModule owner,ArenaDuel combat,ArenaSwordInteraction weapon,Vector3 start,Vector3 forward,Vector3 up,Material effectMaterial)
        {
            module=owner;duel=combat;sword=weapon;direction=forward.normalized;material=effectMaterial;
            transform.position=start;transform.rotation=Quaternion.LookRotation(direction,up);
            for(int slash=0;slash<2;slash++)for(int layer=0;layer<2;layer++){
                var go=new GameObject(layer==0?"Qi halo":"Qi bright core");go.transform.SetParent(transform,false);var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.sharedMaterial=material;line.positionCount=17;line.numCapVertices=5;line.widthMultiplier=layer==0?.13f:.035f;
                var color=layer==0?new Color(.05f,.8f,.65f,.35f):new Color(.82f,1f,.9f,.95f);line.startColor=line.endColor=color;
                line.widthCurve=new AnimationCurve(new Keyframe(0,.05f),new Keyframe(.25f,.8f),new Keyframe(.5f,1),new Keyframe(.75f,.8f),new Keyframe(1,.05f));
                for(int i=0;i<17;i++){float t=i/16f,u=(t-.5f)*1.25f;line.SetPosition(i,new Vector3(u,(slash==0?u:-u),-.14f*Mathf.Sin(t*Mathf.PI)));}
            }
            var trails=new GameObject("Qi sparks");trails.transform.SetParent(transform,false);var ps=trails.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.startLifetime=.25f;main.startSpeed=.12f;main.startSize=.035f;main.startColor=new Color(.4f,1f,.8f,.65f);main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=40;var emission=ps.emission;emission.rateOverTime=35;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.35f;ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;ps.Play();
        }
        void Update()
        {
            if(!module||!module.InChinese||module.IsTravelling||!duel||!duel.CanPlayerAttack){Destroy(gameObject);return;}
            float step=Speed*Time.deltaTime;Physics.SyncTransforms();
            var hits=Physics.SphereCastAll(transform.position,.24f,direction,step,~0,QueryTriggerInteraction.Ignore);System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits){var c=hit.collider;if(!c||c.transform.IsChildOf(module.origin.transform)||c.transform.IsChildOf(sword.Grab.transform))continue;
                if(c==duel.OpponentBody)duel.ReceiveSwordQiHit();
                Impact(hit.point);Destroy(gameObject);return;
            }
            transform.position+=direction*step;age+=Time.deltaTime;if(age>=Duration)Destroy(gameObject);
        }
        void Impact(Vector3 point)
        {
            var go=new GameObject("Qi impact burst");go.transform.position=point;var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.loop=false;main.duration=.25f;main.startLifetime=.3f;main.startSpeed=1.5f;main.startSize=.05f;main.startColor=new Color(.55f,1f,.8f,.9f);main.maxParticles=24;var emission=ps.emission;emission.rateOverTime=0;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.08f;ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;ps.Play();ps.Emit(20);Destroy(go,.6f);
        }
    }
}
