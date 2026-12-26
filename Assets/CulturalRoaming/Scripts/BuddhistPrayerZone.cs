using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
namespace CulturalRoaming
{
    /// <summary>Explicitly starts three player-led bows inside the devotional area.</summary>
    [DefaultExecutionOrder(2000)]
    public sealed class BuddhistPrayerZone : MonoBehaviour
    {
        public TMP_FontAsset scriptureFont;
        public Texture2D scriptReference;
        public Shader scriptShader;
        public Vector2 size=new Vector2(2.2f,2.4f);
        public bool PlayerInside {get;private set;}
        public bool GestureActive {get;private set;}
        public int ActivationCount {get;private set;}
        public BuddhistDevotionPresentation Presentation {get;private set;}
        CulturalRoamingModule module;
        GameObject effect;Transform[] glyphs;Material[] glyphMaterials;Material lineMaterial;LineRenderer border;
        ParticleSystem borderParticles;
        float nextParticle;
        readonly PrayerPracticeInput input = new PrayerPracticeInput();
        XRBaseInteractor[] interactors;
        void Start()
        {
            module=FindObjectOfType<CulturalRoamingModule>();if(!module){enabled=false;return;}
            Presentation=GetComponent<BuddhistDevotionPresentation>();if(!Presentation)Presentation=gameObject.AddComponent<BuddhistDevotionPresentation>();Presentation.Initialize(module,transform,scriptureFont);
            interactors=module.origin.GetComponentsInChildren<XRBaseInteractor>(true);
            CreateBorder();CreateEffect();
        }
        void Update()
        {
            bool confirm = input.ReadDevotionStart(out _);
            if (!module || !module.ChineseTasksActive || !module.origin || !module.origin.Camera)
            {
                ResetVisit();
                return;
            }

            var view = module.origin.Camera.transform;
            var feet = view.position - Vector3.up * module.origin.CameraInOriginSpaceHeight;
            var p = transform.InverseTransformPoint(feet);
            PlayerInside = Mathf.Abs(p.x) <= size.x * .5f &&
                Mathf.Abs(p.z) <= size.y * .5f && Mathf.Abs(p.y) <= .8f;
            bool canPray = PlayerInside && !(module.ChineseGuide && module.ChineseGuide.IsOpen) &&
                !interactors.Any(i => i && i.hasSelection);
            if (!PlayerInside && Presentation.IsActive) Presentation.Cancel();

            GestureActive = Presentation.IsActive;
            Presentation.OfferStart(canPray);
            if (canPray && confirm && !GestureActive && Presentation.Begin())
            {
                GestureActive = true;
                ActivationCount++;
            }

            if (!PlayerInside) return;
            if(borderParticles&&Time.time>=nextParticle){
                if(!borderParticles.isPlaying)borderParticles.Play();nextParticle=Time.time+.12f;
                float x=Random.Range(-size.x*.5f,size.x*.5f),z=Random.Range(-size.y*.5f,size.y*.5f);
                if(Random.value<.5f)x=(Random.value<.5f?-1:1)*size.x*.5f;else z=(Random.value<.5f?-1:1)*size.y*.5f;
                borderParticles.Emit(new ParticleSystem.EmitParams {position=transform.TransformPoint(new Vector3(x,.05f,z)),velocity=new Vector3(Random.Range(-.018f,.018f),Random.Range(.12f,.23f),Random.Range(-.018f,.018f)),startColor=new Color(1,.79f,.38f,.7f),startSize=Random.Range(.015f,.03f),startLifetime=Random.Range(.7f,1.3f)},1);
            }
        }
        void LateUpdate()
        {
            if(!effect||!module||!module.origin.Camera)return;
            var view=module.origin.Camera.transform;bool show=GestureActive&&view.position.y-transform.position.y>.65f;effect.SetActive(show);if(!show||glyphs==null)return;
            var forward=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;if(forward.sqrMagnitude<.01f)forward=transform.forward;
            effect.transform.position=view.position+forward*.72f+Vector3.up*.10f;
            for(int i=0;i<glyphs.Length;i++){if(!glyphs[i])continue;float a=Time.time*.5f+i*Mathf.PI*2/glyphs.Length;glyphs[i].position=effect.transform.position+view.right*(Mathf.Cos(a)*.35f)+Vector3.up*(Mathf.Sin(a)*.16f);glyphs[i].rotation=Quaternion.LookRotation(glyphs[i].position-view.position,view.up);}
        }
        void ResetVisit()
        {
            if (Presentation) Presentation.Cancel();
            GestureActive = false;
            PlayerInside = false;
            if (effect) effect.SetActive(false);
        }
        void CreateBorder()
        {
            var go=new GameObject("Prayer zone outline");go.transform.SetParent(transform,false);border=go.AddComponent<LineRenderer>();border.useWorldSpace=false;border.loop=true;border.positionCount=4;border.widthMultiplier=.018f;lineMaterial=new Material(Shader.Find("Sprites/Default"));border.sharedMaterial=lineMaterial;border.startColor=border.endColor=new Color(.9f,.72f,.36f,.65f);
            float x=size.x*.5f,z=size.y*.5f;border.SetPositions(new[]{new Vector3(-x,.03f,-z),new Vector3(-x,.03f,z),new Vector3(x,.03f,z),new Vector3(x,.03f,-z)});border.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var particles=new GameObject("Prayer zone golden motes");particles.transform.SetParent(transform,false);borderParticles=particles.AddComponent<ParticleSystem>();
            borderParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=borderParticles.main;main.playOnAwake=false;main.loop=true;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=36;main.startSpeed=0;
            var emission=borderParticles.emission;emission.enabled=false;var shape=borderParticles.shape;shape.enabled=false;
            var pr=borderParticles.GetComponent<ParticleSystemRenderer>();pr.renderMode=ParticleSystemRenderMode.Billboard;pr.sharedMaterial=lineMaterial;pr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;borderParticles.Play();
        }
        void CreateEffect()
        {
            effect=new GameObject("Buddhist scripture effect");
            glyphs=new Transform[7]; glyphMaterials=new Material[glyphs.Length];
            var shader=scriptShader ? scriptShader : Shader.Find("Cultural Roaming/Golden Ink Glyphs");
            if (!scriptReference || !shader) { Debug.LogWarning("Prayer script texture or shader missing.");effect.SetActive(false); return; }
            for(int i=0;i<glyphs.Length;i++)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Quad);go.name="Scripture "+(i+1);go.transform.SetParent(effect.transform,false);
                Destroy(go.GetComponent<Collider>());go.transform.localScale=new Vector3(.36f,.045f,1f);
                var material=new Material(shader);material.mainTexture=scriptReference;material.SetTextureScale("_MainTex",new Vector2(1f,33f/718f));material.SetTextureOffset("_MainTex",new Vector2(0f,(718f-(16f+i*81f+33f))/718f));
                go.GetComponent<Renderer>().sharedMaterial=material;glyphMaterials[i]=material;glyphs[i]=go.transform;
            }
            effect.SetActive(false);
        }
        void OnDisable(){ResetVisit();if(borderParticles)borderParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
        void OnDestroy(){ResetVisit();if(effect)Destroy(effect);if(lineMaterial)Destroy(lineMaterial);if(glyphMaterials!=null)foreach(var m in glyphMaterials)if(m)Destroy(m);}
    }
}
