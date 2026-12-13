using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace CulturalRoaming
{
    /// <summary>Readable arena limits, a directional attack wind-up, and reset/retry feedback.</summary>
    public sealed class ArenaCombatFeedback : MonoBehaviour
    {
        CulturalRoamingModule module;ArenaDuel duel;GameObject ground;LineRenderer border,arc;Material material;Canvas canvas;TMP_Text label;
        AudioSource bladeAudio;
        AudioClip bladeTap;
        ParticleSystem sparks;
        public void Initialize(CulturalRoamingModule owner,ArenaDuel combat)
        {
            module=owner;duel=combat;var template=Resources.Load<Material>("ArenaCombat/BoundaryCue");material=template?new Material(template):new Material(Shader.Find("Sprites/Default"));
            ground=new GameObject("Arena combat boundaries and attack cue");border=Line("Arena boundary",.035f);border.positionCount=5;
            border.SetPositions(new[]{new Vector3(539.5f,6.45f,-44.43f),new Vector3(555.22f,6.45f,-44.43f),new Vector3(555.22f,6.45f,-28.71f),new Vector3(539.5f,6.45f,-28.71f),new Vector3(539.5f,6.45f,-44.43f)});
            arc=Line("Monk attack wind-up arc",.045f);arc.positionCount=21;arc.gameObject.SetActive(false);
            CreateBladeFeedback();
            var go=new GameObject("Arena status",typeof(RectTransform),typeof(Canvas));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=owner.origin.Camera;canvas.sortingOrder=225;
            var r=(RectTransform)go.transform;r.SetParent(owner.origin.Camera.transform,false);r.localPosition=new Vector3(0,.11f,.85f);r.localScale=Vector3.one*.0012f;r.sizeDelta=new Vector2(480,45);
            var text=new GameObject("Arena edge and reset status",typeof(RectTransform),typeof(TextMeshProUGUI));text.transform.SetParent(r,false);label=text.GetComponent<TextMeshProUGUI>();label.rectTransform.sizeDelta=r.sizeDelta;label.fontSize=18;label.alignment=TextAlignmentOptions.Center;label.color=new Color(1,.8f,.4f);label.raycastTarget=false;go.SetActive(false);
        }
        void CreateBladeFeedback()
        {
            var contact = new GameObject("Blade impact");
            contact.transform.SetParent(transform, false);
            bladeAudio = contact.AddComponent<AudioSource>();
            bladeAudio.playOnAwake = false;
            bladeAudio.spatialBlend = 1f;
            bladeAudio.minDistance = .65f;
            bladeAudio.maxDistance = 12f;
            const int sampleRate = 24000;
            var samples = new float[2880];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                samples[i] = (Mathf.Sin(2f * Mathf.PI * 940f * t) * .28f +
                    Mathf.Sin(2f * Mathf.PI * 1730f * t) * .14f) * Mathf.Exp(-t * 43f);
            }
            bladeTap = AudioClip.Create("Blade contact", samples.Length, 1, sampleRate, false);
            bladeTap.SetData(samples, 0);

            sparks = contact.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.11f, .24f);
            main.startSize = new ParticleSystem.MinMaxCurve(.018f, .034f);
            main.startColor = new Color(1f, .71f, .27f);
            main.maxParticles = 24;
            var shape = sparks.shape;
            shape.enabled = false;
            var emission = sparks.emission;
            emission.enabled = false;
            var render = sparks.GetComponent<ParticleSystemRenderer>();
            render.sharedMaterial = material;
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        internal void PlayBladeContact(Vector3 point, bool damaging)
        {
            if (!sparks) return;
            bladeAudio.transform.position = point;
            bladeAudio.PlayOneShot(bladeTap, damaging ? .75f : .3f);
            if (!sparks.isPlaying) sparks.Play();
            int count = damaging ? 10 : 4;
            for (int i = 0; i < count; i++)
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = point,
                    velocity = (Random.onUnitSphere + Vector3.up * .4f) * 1.4f
                }, 1);
        }

        LineRenderer Line(string name,float width){var go=new GameObject(name);go.transform.SetParent(ground.transform,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=material;l.useWorldSpace=true;l.widthMultiplier=width;l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;return l;}
        void LateUpdate()
        {
            bool visible=module&&module.InChinese&&!module.IsTravelling&&duel;
            ground.SetActive(visible&&duel.Active);if(!visible){canvas.gameObject.SetActive(false);return;}
            var p=module.origin.Camera.transform.position;
            bool onStage=p.x>=539.5f&&p.x<=555.22f&&p.z>=-44.43f&&p.z<=-28.71f;
            float edge=Mathf.Min(p.x-539.5f,555.22f-p.x,p.z+44.43f,-28.71f-p.z);
            bool warning=duel.Active&&!duel.PlayerDowned&&onStage&&edge<.85f;
            var color=warning?new Color(1,.3f,.08f,.9f):new Color(.85f,.64f,.27f,.45f);border.startColor=border.endColor=color;
            arc.gameObject.SetActive(duel.AttackTelegraph);
            if(duel.AttackTelegraph&&duel.OpponentBody){var center=duel.OpponentBody.bounds.center;center.y=6.47f;var forward=duel.AttackDirection;
                arc.SetPosition(0,center);
                for(int i=1;i<20;i++){float angle=Mathf.Lerp(-70,70,(i-1)/18f);arc.SetPosition(i,center+Quaternion.AngleAxis(angle,Vector3.up)*forward*duel.OpponentAttackReach);}
                arc.SetPosition(20,center);var c=duel.AttackImpactRemaining<.3f?new Color(1,.25f,.08f,.95f):new Color(1,.65f,.2f,.6f);arc.startColor=arc.endColor=c;
            }
            string status=warning?"ARENA EDGE — STEP BACK INSIDE":"";
            label.text=status;canvas.gameObject.SetActive(status.Length>0);
        }
        void OnDestroy(){if(ground)Destroy(ground);if(canvas)Destroy(canvas.gameObject);if(material)Destroy(material);if(bladeTap)Destroy(bladeTap);if(sparks)Destroy(sparks.gameObject);}
    }
}
