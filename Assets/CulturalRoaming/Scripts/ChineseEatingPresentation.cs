using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
namespace CulturalRoaming
{
    /// <summary>Brief food-specific hand presentation; headset tracking is never replaced on a device.</summary>
    [DefaultExecutionOrder(13500)]
    public sealed class ChineseEatingPresentation : MonoBehaviour
    {
        public bool IsActive=>serving;
        public int CompletedMeals{get;private set;}
        public string LastFeedback{get;private set;}="";
        ChineseFoodInteraction owner;CulturalRoamingModule module;ChineseEdibleServing serving;
        ControllerHandVisuals handVisuals;Transform hand,offset;Behaviour interactor;bool interactorEnabled;
        Vector3 handLocalPosition,handStart,palmLocal,offsetPosition,foodStart,foodScale;Quaternion handLocalRotation,handStartRotation,offsetRotation,foodStartRotation;
        Quaternion palmBasis;float began;bool simulated,noodles;GameObject emptyBowl;
        AudioSource audioSource;AudioClip bite,sip;GameObject popup;TMP_Text feedback;Vector3 popupStart;float feedbackAt;
        Mesh bowlMesh;Material porcelain,blueRim;readonly List<GameObject> bowls=new List<GameObject>();
        const float Duration=1.25f;
        public void Initialize(ChineseFoodInteraction food,CulturalRoamingModule context)
        {
            owner=food;module=context;handVisuals=context.origin.GetComponent<ControllerHandVisuals>();offset=context.origin.CameraFloorOffsetObject.transform;
#if UNITY_EDITOR
            simulated=GameObject.Find("XR Device Simulator (Editor Only)")&&!XRSettings.isDeviceActive;
#endif
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.spatialBlend=0;audioSource.volume=.15f;audioSource.playOnAwake=false;bite=Sound(false);sip=Sound(true);BuildPopup();BuildBowl();
        }
        public bool Begin(ChineseEdibleServing food,IXRSelectInteractor holder)
        {
            if(serving||!owner.CanEat||holder==null)return false;
            bool left=holder.transform.GetComponentsInParent<Transform>().Any(t=>t.name.Contains("Left"));
            hand=module.origin.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==(left?"Left Virtual Hand":"Right Virtual Hand"));if(!hand)return false;
            serving=food;noodles=food.IsNoodles;began=Time.time;handLocalPosition=hand.localPosition;handLocalRotation=hand.localRotation;handStart=hand.position;handStartRotation=hand.rotation;
            foodStart=food.VisualCenter;foodScale=food.transform.localScale;foodStartRotation=food.transform.rotation;offsetPosition=offset.localPosition;offsetRotation=offset.localRotation;
            interactor=holder as Behaviour;interactorEnabled=interactor&&interactor.enabled;
            food.DetachForEating();if(interactor)interactor.enabled=false;if(handVisuals)handVisuals.SetHoldingObject(holder.transform,!noodles);
            string prefix=left?"L_":"R_";var bones=hand.GetComponentsInChildren<Transform>();var wrist=bones.FirstOrDefault(t=>t.name==prefix+"Wrist");var middle=bones.FirstOrDefault(t=>t.name==prefix+"MiddleProximal");var index=bones.FirstOrDefault(t=>t.name==prefix+"IndexProximal");var little=bones.FirstOrDefault(t=>t.name==prefix+"LittleProximal");var thumb=bones.FirstOrDefault(t=>t.name==prefix+"ThumbProximal");
            palmLocal=Vector3.zero;palmBasis=Quaternion.identity;
            if(wrist&&middle&&index&&little){var normal=Vector3.Cross(index.position-wrist.position,little.position-wrist.position).normalized;if(thumb&&Vector3.Dot(normal,thumb.position-wrist.position)<0)normal=-normal;var fingers=(middle.position-wrist.position).normalized;palmLocal=hand.InverseTransformPoint(Vector3.Lerp(wrist.position,middle.position,.6f));palmBasis=Quaternion.LookRotation(hand.InverseTransformDirection(fingers),hand.InverseTransformDirection(normal));}
            audioSource.clip=noodles?sip:bite;return true;
        }
        void LateUpdate()
        {
            if(serving){
                if(!owner.CanEat||!serving.gameObject.activeInHierarchy){Cancel();return;}
                float time=Time.time-began;float t=Mathf.Clamp01(time/Duration);var camera=module.origin.Camera.transform;
                if(simulated){offset.localPosition=offsetPosition;offset.localRotation=offsetRotation;var eye=camera.position;float wave=t>.26f&&t<.80f?Mathf.Sin((t-.26f)/.54f*Mathf.PI*2)*1.25f:0;offset.localRotation=offsetRotation*Quaternion.Euler(wave,0,0);offset.position+=eye-camera.position;}
                var forward=Vector3.ProjectOnPlane(camera.forward,Vector3.up).normalized;if(forward.sqrMagnitude<.1f)forward=Vector3.forward;
                var mouth=owner.Mouth;var target=mouth+camera.forward*(noodles?.16f:.10f)+Vector3.up*(noodles?.025f:.035f);
                float lift=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.34f));float returning=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,1,t));
                var center=Vector3.Lerp(foodStart,target,lift);var tilt=noodles?Quaternion.AngleAxis(-28*Mathf.Sin(Mathf.Clamp01((t-.25f)/.53f)*Mathf.PI),camera.right):Quaternion.AngleAxis(8*Mathf.Sin(t*Mathf.PI),camera.forward);
                serving.transform.rotation=tilt*foodStartRotation;
                if(!noodles)serving.transform.localScale=foodScale*Mathf.Lerp(1,.015f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.79f,t)));
                serving.PlaceCenter(center);
                var desiredRotation=(noodles?Quaternion.LookRotation(forward,Vector3.up):Quaternion.LookRotation(Vector3.up,forward))*Quaternion.Inverse(palmBasis);
                var palm=center+(noodles?Vector3.down*.095f:-camera.forward*.055f);
                var desiredHand=palm-desiredRotation*palmLocal;
                hand.rotation=Quaternion.Slerp(Quaternion.Slerp(handStartRotation,desiredRotation,lift),hand.parent.rotation*handLocalRotation,returning);
                hand.position=Vector3.Lerp(Vector3.Lerp(handStart,desiredHand,lift),hand.parent.TransformPoint(handLocalPosition),returning);
                if(time>=.4f&&!audioSource.isPlaying&&audioSource.clip){audioSource.PlayOneShot(audioSource.clip);audioSource.clip=null;}
                if(noodles&&t>=.67f){if(!emptyBowl){emptyBowl=CreateBowl();serving.SetVisuals(false);}emptyBowl.transform.SetPositionAndRotation(center-Vector3.up*.035f,tilt);}
                if(t>=1)Complete();
            }
            if(popup&&popup.activeSelf){float t=Mathf.Clamp01((Time.time-feedbackAt)/1.4f);popup.transform.position=popupStart+Vector3.up*t*.16f;popup.transform.rotation=module.origin.Camera.transform.rotation;feedback.color=new Color(1,.91f,.65f,1-t);if(t>=1||!owner.CanEat)popup.SetActive(false);}
        }
        void Complete()
        {
            var eaten=serving;
            var hud=module.GetComponent<CulturalRoamingHud>();
            float beforeQi=hud.ChineseQi;
            float beforeKarma=hud.ChineseKarma;
            owner.Consume(eaten.Kind);
            if(emptyBowl){var bowl=emptyBowl;emptyBowl=null;StartCoroutine(ReturnBowl(bowl,eaten.HomeCenter));}
            RestorePose();serving=null;eaten.CompleteEating();CompletedMeals++;
            if(eaten.Kind is ChineseFoodKind.Onion or ChineseFoodKind.Garlic)
            {
                LastFeedback="";
                popup.SetActive(false);
                return;
            }

            float qi=hud.ChineseQi-beforeQi;
            float karma=hud.ChineseKarma-beforeKarma;
            LastFeedback=qi>.01f?$"QI +{qi:0.#}":"QI FULL";if(Mathf.Abs(karma)>.01f)LastFeedback+=$"\nKARMA {(karma>0?"+":"")}{karma:0.#}";
            feedback.text=LastFeedback;popupStart=module.origin.Camera.transform.TransformPoint(new Vector3(0,.04f,.75f));feedbackAt=Time.time;popup.SetActive(true);
        }
        public void Cancel(ChineseEdibleServing expected=null)
        {
            if(!serving||(expected&&serving!=expected))return;var current=serving;RestorePose();serving=null;current.AbortEating();if(emptyBowl){bowls.Remove(emptyBowl);Destroy(emptyBowl);emptyBowl=null;}audioSource.Stop();
        }
        void RestorePose(){if(simulated&&offset){offset.localPosition=offsetPosition;offset.localRotation=offsetRotation;}if(hand){hand.localPosition=handLocalPosition;hand.localRotation=handLocalRotation;}if(handVisuals&&interactor)handVisuals.SetHoldingObject(interactor.transform,false);if(interactor)interactor.enabled=interactorEnabled;interactor=null;}
        public void ResetMeals(){Cancel();StopAllCoroutines();foreach(var bowl in bowls)if(bowl)Destroy(bowl);bowls.Clear();if(popup)popup.SetActive(false);}
        IEnumerator ReturnBowl(GameObject bowl,Vector3 home)
        {
            var start=bowl.transform.position;var rotation=bowl.transform.rotation;var target=new Vector3(home.x,home.y-.035f,home.z);
            for(float t=0;t<1;t+=Time.deltaTime/.65f){if(!bowl)yield break;float ease=t*t*(3-2*t);bowl.transform.position=Vector3.Lerp(start,target,ease)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.12f;bowl.transform.rotation=Quaternion.Slerp(rotation,Quaternion.identity,ease);yield return null;}
            if(bowl){bowl.transform.SetPositionAndRotation(target,Quaternion.identity);var box=bowl.AddComponent<BoxCollider>();box.center=new Vector3(0,.025f,0);box.size=new Vector3(.26f,.05f,.26f);var body=bowl.AddComponent<Rigidbody>();body.mass=.2f;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;}
        }
        GameObject CreateBowl(){var g=new GameObject("Empty noodle bowl",typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(module.chineseArea?module.chineseArea.transform:module.transform,true);g.GetComponent<MeshFilter>().sharedMesh=bowlMesh;g.GetComponent<MeshRenderer>().sharedMaterials=new[]{porcelain,blueRim};bowls.Add(g);return g;}
        void BuildBowl()
        {
            porcelain=new Material(Shader.Find("Standard"));porcelain.color=new Color(.84f,.88f,.85f);porcelain.SetFloat("_Glossiness",.35f);blueRim=new Material(porcelain);blueRim.color=new Color(.08f,.18f,.3f);
            var profile=new[]{new Vector2(0,0),new Vector2(.105f,0),new Vector2(.129f,.018f),new Vector2(.133f,.048f),new Vector2(.123f,.048f),new Vector2(.099f,.012f),new Vector2(0,.012f)};var vertices=new List<Vector3>();var body=new List<int>();var rim=new List<int>();int count=profile.Length;
            for(int i=0;i<=36;i++){float a=i*Mathf.PI*2/36;foreach(var p in profile)vertices.Add(new Vector3(Mathf.Cos(a)*p.x,p.y,Mathf.Sin(a)*p.x));}
            for(int i=0;i<36;i++)for(int j=0;j<count-1;j++){int k=i*count+j;var triangles=j==2||j==3?rim:body;triangles.AddRange(new[]{k,k+count+1,k+count,k,k+1,k+count+1});}
            bowlMesh=new Mesh{name="Empty ceramic bowl"};bowlMesh.SetVertices(vertices);bowlMesh.subMeshCount=2;bowlMesh.SetTriangles(body,0);bowlMesh.SetTriangles(rim,1);bowlMesh.RecalculateNormals();bowlMesh.RecalculateBounds();
        }
        void BuildPopup(){popup=new GameObject("Chinese food Qi and Karma feedback",typeof(RectTransform),typeof(Canvas));popup.transform.SetParent(module.transform,true);popup.transform.localScale=Vector3.one*.0011f;var canvas=popup.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=module.origin.Camera;var g=new GameObject("Food feedback",typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(popup.transform,false);feedback=g.GetComponent<TextMeshProUGUI>();feedback.rectTransform.sizeDelta=new Vector2(450,110);feedback.fontSize=29;feedback.alignment=TextAlignmentOptions.Center;feedback.raycastTarget=false;popup.SetActive(false);}
        static AudioClip Sound(bool soup){const int rate=22050;var samples=new float[11025];var random=new System.Random(soup?17:31);float filtered=0;for(int i=0;i<samples.Length;i++){float t=i/(float)rate;float noise=(float)(random.NextDouble()*2-1);filtered=Mathf.Lerp(filtered,noise,soup?.13f:.4f);float pulse=soup?Mathf.Sin(t*Mathf.PI/.5f):Mathf.Exp(-Mathf.Pow((t-.08f)/.045f,2))+Mathf.Exp(-Mathf.Pow((t-.27f)/.055f,2));samples[i]=filtered*pulse*(soup?.38f:.55f);}var clip=AudioClip.Create(soup?"Gentle noodle sip":"Soft eating sound",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;}
        void OnDisable(){Cancel();if(popup)popup.SetActive(false);}
        void OnDestroy(){ResetMeals();if(popup)Destroy(popup);if(bite)Destroy(bite);if(sip)Destroy(sip);if(bowlMesh)Destroy(bowlMesh);if(porcelain)Destroy(porcelain);if(blueRim)Destroy(blueRim);}
    }
}
