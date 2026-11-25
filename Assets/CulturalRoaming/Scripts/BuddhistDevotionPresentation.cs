using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
namespace CulturalRoaming
{
    /// <summary>A simplified three-prostration devotional presentation, then returns tracked hands for the wooden fish.</summary>
    [DefaultExecutionOrder(12500)]
    public sealed class BuddhistDevotionPresentation : MonoBehaviour
    {
        // Ritual reference: chiefsun.org.tw/zh-tw/7_summon/3_detail.php?ID=15&sID=153&tag=1&type=1
        // Public-domain Heart Sutra excerpts (Xuanzang): ctworld.org.tw/turn/sutra/025.htm
        CulturalRoamingModule module;BuddhistPrayerZone zone;Transform offset;
        Transform altarOverride;bool awardScheduledPrayer=true;string completionHint="拿起木鱼棒，继续诵念与敲击。";
        Vector3 savedOffset,standingEye,feet;Quaternion savedOffsetRotation,initialView,yaw;
        Transform[] hands;Vector3[] handPositions,startHandPositions;Quaternion[] handRotations,startHandRotations;
        PrayerHand[] rigs;Behaviour[] controls;bool[] controlStates;LineRenderer[] rays;bool[] rayStates;
        GameObject panel;TMP_Text thought,englishNote,caption;Material textMaterial,backMaterial;float began,duration,thoughtUntil,ritualMinute;bool lastCancel;
        public bool IsActive {get;private set;}
        public int CompletedBows {get;private set;}
        public int CompletedRituals {get;private set;}
        public float Elapsed=>IsActive?Time.time-began:0;
        public int CurrentBow {get;private set;}
        public string CurrentStage {get;private set;}="";
        public string CurrentThought=>thought?thought.text:"";
        public float PalmGap=>rigs!=null&&rigs.Length==2?Vector3.Distance(rigs[0].Surface,rigs[1].Surface):float.PositiveInfinity;
        public float PalmFacingDot=>rigs!=null&&rigs.Length==2?Vector3.Dot(rigs[0].Normal,-rigs[1].Normal):-1;
        public float PalmUpDot=>rigs!=null&&rigs.Length==2?Mathf.Min(rigs[0].Normal.y,rigs[1].Normal.y):-1;
        static readonly (string Chinese, string English)[] Chants =
        {
            ("南无阿弥陀佛。", "Silently reciting Amitabha Buddha's name as a sign of reverence."),
            ("南无观世音菩萨。", "Calling to Guanyin, the Bodhisattva of Compassion."),
            ("观自在菩萨，行深般若波罗蜜多时。", "Reciting the Heart Sutra as Guanyin contemplates the nature of experience."),
            ("照见五蕴皆空，度一切苦厄。", "Reflecting on how insight into emptiness can ease suffering."),
            ("色不异空，空不异色。", "Reflecting on the Heart Sutra's teaching on form and emptiness."),
            ("色即是空，空即是色。", "Continuing the reflection on how form and emptiness relate."),
            ("心无罣碍，无罣碍故，无有恐怖。", "Reflecting on letting go of mental obstacles and fear."),
            ("揭谛揭谛，波罗揭谛，波罗僧揭谛，菩提萨婆诃。", "Reciting the Heart Sutra's closing mantra.")
        };
        const string Invocation = "心中默念 · 佛号";
        const string HeartSutra = "心中默念 · 《般若波罗蜜多心经》节选";
        static readonly float[] Keys={0,.16f,.38f,.48f,.62f,.80f,1};
        static readonly float[] Heights={1,.62f,.20f,.17f,.17f,.62f,1};
        static readonly float[] Pitches={0,22,58,62,60,20,0};
        static readonly float[] Lean={0,.1f,.29f,.35f,.35f,.08f,0};
        public void Initialize(CulturalRoamingModule owner,BuddhistPrayerZone area,Transform target=null,bool awardScore=true,string readyHint=null)
        {
            module=owner;zone=area;altarOverride=target;awardScheduledPrayer=awardScore;if(readyHint!=null)completionHint=readyHint;offset=owner.origin.CameraFloorOffsetObject.transform;BuildThoughtPanel();
        }
        public bool Begin(float seconds)
        {
            if(IsActive||!module||!module.ChineseTasksActive||module.IsTravelling)return false;
            hands=module.origin.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Left Virtual Hand"||t.name=="Right Virtual Hand").OrderBy(t=>t.name).ToArray();if(hands.Length!=2)return false;
            handPositions=hands.Select(t=>t.localPosition).ToArray();handRotations=hands.Select(t=>t.localRotation).ToArray();startHandPositions=hands.Select(t=>t.position).ToArray();startHandRotations=hands.Select(t=>t.rotation).ToArray();
            rigs=hands.Select(t=>new PrayerHand(t)).ToArray();if(rigs.Any(r=>!r.Valid))return false;
            savedOffset=offset.localPosition;savedOffsetRotation=offset.localRotation;standingEye=module.origin.Camera.transform.position;initialView=module.origin.Camera.transform.rotation;
            feet=new Vector3(standingEye.x,zone.transform.position.y-.02f,standingEye.z);
            var altar=altarOverride?altarOverride:GameObject.Find("chinese_commode (1)")?.transform;var forward=Vector3.ProjectOnPlane((altar?altar.position:zone.transform.position+Vector3.forward*2)-feet,Vector3.up);
            yaw=Quaternion.LookRotation(forward.sqrMagnitude>.01f?forward.normalized:Vector3.forward,Vector3.up);
            controls=module.origin.GetComponentsInChildren<Behaviour>(true).Where(c=>c is LocomotionProvider||c is XRBaseInteractor||c is XRInteractorLineVisual||c.GetType().Name=="CharacterControllerDriver").ToArray();controlStates=controls.Select(c=>c.enabled).ToArray();foreach(var c in controls)c.enabled=false;
            rays=module.origin.GetComponentsInChildren<LineRenderer>(true);rayStates=rays.Select(r=>r.enabled).ToArray();foreach(var r in rays)r.enabled=false;
            ritualMinute=module.GetComponent<CulturalRoamingHud>().ChineseMinutes;began=Time.time;duration=Mathf.Max(20,seconds);IsActive=true;CompletedBows=0;CurrentBow=0;CurrentStage="合十";panel.SetActive(true);Show(Chants[0],Invocation);return true;
        }
        void Update()
        {
            bool cancel=false;var device=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton,out cancel);bool pressed=cancel&&!lastCancel;lastCancel=cancel;
            if(!module||!module.ChineseTasksActive||module.IsTravelling){if(IsActive)End(false,false);if(panel)panel.SetActive(false);return;}
            if(IsActive){if(pressed||(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)){End(false,true);return;}if(Elapsed>=duration){End(true,true);return;}UpdateThought(Elapsed/duration*26f);}
            else if(panel&&panel.activeSelf&&Time.time>=thoughtUntil)panel.SetActive(false);
        }
        void UpdateThought(float t)
        {
            if(t<2){CurrentBow=0;CurrentStage="合十";Show(Chants[0],Invocation);return;}
            if(t>=23.6f){CompletedBows=3;CurrentBow=3;CurrentStage="起身合十";Show(Chants[6],HeartSutra);return;}
            int bow=Mathf.Clamp(Mathf.FloorToInt((t-2)/7.2f),0,2);float phase=(t-2-bow*7.2f)/7.2f;CurrentBow=bow+1;CompletedBows=bow;
            CurrentStage=phase<.16f?"合十":phase<.38f?"跪拜":phase<.70f?"伏地翻掌":"起身合十";
            if(bow==0)
            {
                if(phase<.48f) Show(Chants[1],Invocation);
                else Show(("愿以清净心，礼敬诸佛菩萨。", "Offering respect to the Buddhas and Bodhisattvas with a calm mind."), "心中默念 · 礼敬");
            }
            else Show(Chants[(bow==1?2:4)+(phase<.48f?0:1)],HeartSutra);
        }
        void LateUpdate()
        {
            if(!IsActive||!offset){PlaceThought();return;}
            float t=Mathf.Clamp01(Elapsed/duration)*26f;float phase=0;
            if(t>=2&&t<23.6f){int bow=Mathf.Clamp(Mathf.FloorToInt((t-2)/7.2f),0,2);phase=(t-2-bow*7.2f)/7.2f;}
            float height=Sample(phase,Heights),pitch=Sample(phase,Pitches),lean=Sample(phase,Lean);
            if(t<2||t>=23.6f){height=1;pitch=0;lean=0;}
            float opening=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/1.5f));float closing=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-23.6f)/2.4f));
            var desiredView=Quaternion.Slerp(initialView,yaw*Quaternion.Euler(pitch,0,0),opening);desiredView=Quaternion.Slerp(desiredView,initialView,closing);
            float eyeHeight=Mathf.Clamp(standingEye.y-feet.y,1f,2.2f);
            var desiredEye=feet+Vector3.up*(eyeHeight*height)+yaw*Vector3.forward*lean;
            desiredEye=Vector3.Lerp(standingEye,desiredEye,opening);desiredEye=Vector3.Lerp(desiredEye,standingEye,closing);
            // Rotate around the eye and translate the floor-offset object, never the tracked camera itself.
            offset.localPosition=savedOffset;offset.localRotation=savedOffsetRotation;var view=module.origin.Camera.transform;
            offset.rotation=desiredView*Quaternion.Inverse(view.rotation)*offset.rotation;offset.position+=desiredEye-view.position;
            for(int i=0;i<rigs.Length;i++){
                bool left=hands[i].name.StartsWith("Left");float side=left?-1:1;var right=yaw*Vector3.right;var forward=yaw*Vector3.forward;
                float handPhase=Mathf.Clamp01(phase-(left?.025f:0));float ground=GroundBlend(handPhase);if(t<2||t>=23.6f)ground=0;
                float flip=phase<.44f?0:phase<.52f?Mathf.SmoothStep(0,1,(phase-.44f)/.08f):phase<.62f?1:phase<.72f?1-Mathf.SmoothStep(0,1,(phase-.62f)/.1f):0;
                var joined=desiredEye+forward*.50f+Vector3.down*.18f+right*(side*.0025f);
                var grounded=feet+forward*.62f+right*(side*.18f)+Vector3.up*(.028f+flip*.025f);
                var joinedNormal=Quaternion.AngleAxis(left?-4:4,forward)*(left?right:-right);
                var palm=Vector3.Slerp(joinedNormal,Quaternion.AngleAxis(flip*180*(left?1:-1),forward)*Vector3.down,ground).normalized;
                var fingers=Vector3.Slerp((Vector3.up+forward*.12f).normalized,forward,ground).normalized;
                fingers=Vector3.ProjectOnPlane(fingers,palm).normalized;
                if(fingers.sqrMagnitude<.01f)fingers=forward;
                rigs[i].Pose(Vector3.Lerp(joined,grounded,ground),palm,fingers,opening,startHandPositions[i],startHandRotations[i],1-closing);
                if(closing>0){hands[i].position=Vector3.Lerp(hands[i].position,hands[i].parent.TransformPoint(handPositions[i]),closing);hands[i].rotation=Quaternion.Slerp(hands[i].rotation,hands[i].parent.rotation*handRotations[i],closing);}
            }
            PlaceThought();
            string action = CurrentStage switch
            {
                "跪拜" => "Kneeling and bowing",
                "伏地翻掌" => "Prostrating with palms turned up",
                "起身合十" => "Rising and joining palms",
                _ => "Joining palms"
            };
            caption.text=$"{CurrentStage} · {action}   {Mathf.Clamp(CurrentBow,1,3)} / 3\nEsc / B to stop";
        }
        static float Sample(float t,float[] values){for(int i=1;i<Keys.Length;i++)if(t<=Keys[i])return Mathf.Lerp(values[i-1],values[i],Mathf.SmoothStep(0,1,Mathf.InverseLerp(Keys[i-1],Keys[i],t)));return values[values.Length-1];}
        static float GroundBlend(float t){if(t<.1f)return 0;if(t<.38f)return Mathf.SmoothStep(0,1,(t-.1f)/.28f);if(t<.68f)return 1;if(t<.86f)return 1-Mathf.SmoothStep(0,1,(t-.68f)/.18f);return 0;}
        public void Cancel(){if(IsActive)End(false,false);}
        void End(bool completed,bool showReady)
        {
            if(!IsActive)return;IsActive=false;offset.localPosition=savedOffset;offset.localRotation=savedOffsetRotation;
            foreach(var rig in rigs)rig.RestoreFingers();
            for(int i=0;i<hands.Length;i++)if(hands[i]){hands[i].localPosition=handPositions[i];hands[i].localRotation=handRotations[i];}
            if(completed){if(awardScheduledPrayer)module.ChineseScore.Prayer(ritualMinute);CompletedBows=3;CompletedRituals++;var c=module.origin.GetComponent<CharacterController>();bool enabled=c&&c.enabled;if(enabled)c.enabled=false;module.origin.MoveCameraToWorldLocation(standingEye);if(enabled)c.enabled=true;}
            for(int i=0;i<controls.Length;i++)if(controls[i])controls[i].enabled=controlStates[i];for(int i=0;i<rays.Length;i++)if(rays[i])rays[i].enabled=rayStates[i];
            CurrentStage=completed?"礼拜完成":"礼拜停止";
            if(showReady)
            {
                if(completed) Show(Chants[0],"心中默念");
                else Show(("静心片刻，再继续修习。", "Taking a quiet moment before resuming the practice."), "心中默念");
                caption.text=completionHint;
                thoughtUntil=Time.time+4;
                panel.SetActive(true);
            }
            else panel.SetActive(false);
        }
        public void ShowStrikeThought(int strike)
        {
            if(IsActive||!module||!module.ChineseTasksActive)return;int index=((strike-1)/3)%Chants.Length;
            Show(Chants[index],index<2?Invocation:HeartSutra);caption.text="诵念 · 木鱼   |   Chanting with the wooden fish";thoughtUntil=Time.time+2.5f;panel.SetActive(true);
        }
        void Show((string Chinese, string English) chant, string source)
        {
            thought.text=$"<size=14>{source}</size>\n{chant.Chinese}";
            englishNote.text=chant.English;
        }
        void PlaceThought()
        {
            if(!panel||!module||!module.origin.Camera)return;
            float height=module.origin.Camera.transform.position.y-(zone.transform.position.y-.02f);
            float depth=Mathf.Clamp(height*.55f,.18f,.85f);float scale=depth/.85f;
            panel.transform.localPosition=new Vector3(0,.17f*scale,depth);panel.transform.localScale=Vector3.one*(.00105f*scale);
        }
        void BuildThoughtPanel()
        {
            panel=new GameObject("Buddhist inner voice",typeof(RectTransform),typeof(Canvas));var r=(RectTransform)panel.transform;r.SetParent(module.origin.Camera.transform,false);r.localPosition=new Vector3(0,.17f,.85f);r.localScale=Vector3.one*.00105f;r.sizeDelta=new Vector2(600,206);
            var canvas=panel.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=module.origin.Camera;canvas.sortingOrder=450;
            var background=new GameObject("Inner voice background",typeof(RectTransform),typeof(Image));background.transform.SetParent(r,false);var br=(RectTransform)background.transform;br.sizeDelta=r.sizeDelta;var image=background.GetComponent<Image>();image.color=new Color(.02f,.035f,.025f,.65f);image.raycastTarget=false;
            backMaterial=new Material(Shader.Find("UI/Default"));backMaterial.SetInt("unity_GUIZTestMode",(int)UnityEngine.Rendering.CompareFunction.Always);image.material=backMaterial;
            if(zone.scriptureFont){textMaterial=new Material(zone.scriptureFont.material);textMaterial.SetFloat("_ZTestMode",(float)UnityEngine.Rendering.CompareFunction.Always);}
            thought=Text(r,"Inner Buddhist thought",new Vector2(0,54),new Vector2(570,78),25);
            englishNote=Text(r,"English chant explanation",new Vector2(0,-16),new Vector2(550,56),18);
            englishNote.color=new Color(.96f,.94f,.85f);
            caption=Text(r,"Ritual stage",new Vector2(0,-73),new Vector2(570,48),14);caption.color=new Color(.78f,.78f,.67f);panel.SetActive(false);
        }
        TMP_Text Text(Transform parent,string name,Vector2 pos,Vector2 size,float font){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchoredPosition=pos;r.sizeDelta=size;var t=go.GetComponent<TextMeshProUGUI>();if(zone.scriptureFont)t.font=zone.scriptureFont;if(textMaterial)t.fontSharedMaterial=textMaterial;t.text="";t.fontSize=font;t.color=new Color(1,.86f,.55f);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
        void OnDisable(){Cancel();if(panel)panel.SetActive(false);}
        void OnDestroy(){Cancel();if(panel)Destroy(panel);if(textMaterial)Destroy(textMaterial);if(backMaterial)Destroy(backMaterial);}

        sealed class PrayerHand
        {
            readonly Transform root,wrist,middle,index,little;readonly Vector3 palmLocal,normalLocal,fingerLocal;readonly Quaternion basis;readonly float depth;
            readonly Transform[] joints;readonly Quaternion[] rest;readonly Transform[] tips;
            public bool Valid=>wrist&&middle&&index&&little;
            public Vector3 Normal=>root.TransformDirection(normalLocal).normalized;
            public Vector3 Surface=>root.TransformPoint(palmLocal)+Normal*depth;
            public PrayerHand(Transform hand)
            {
                root=hand;var bones=hand.GetComponentsInChildren<Transform>(true);Transform Find(string name)=>bones.FirstOrDefault(t=>t.name.EndsWith(name));
                wrist=Find("Wrist");middle=Find("MiddleProximal");index=Find("IndexProximal");little=Find("LittleProximal");if(!Valid)return;
                var center=Vector3.Lerp(wrist.position,middle.position,.65f);var normal=Vector3.Cross(index.position-wrist.position,little.position-wrist.position).normalized;var thumb=Find("ThumbProximal");if(thumb&&Vector3.Dot(normal,thumb.position-wrist.position)<0)normal=-normal;
                var finger=(middle.position-wrist.position).normalized;normalLocal=hand.InverseTransformDirection(normal);fingerLocal=hand.InverseTransformDirection(finger);palmLocal=hand.InverseTransformPoint(center);basis=Quaternion.LookRotation(normalLocal,fingerLocal);depth=MeasurePalmDepth(hand,center,normal,finger);
                joints=new[]{Find("IndexProximal"),Find("MiddleProximal"),Find("RingProximal"),Find("LittleProximal"),Find("ThumbMetacarpal"),Find("ThumbProximal"),Find("ThumbDistal")};tips=new[]{Find("IndexTip"),Find("MiddleTip"),Find("RingTip"),Find("LittleTip"),Find("ThumbTip"),Find("ThumbTip"),Find("ThumbTip")};rest=joints.Select(t=>t?t.localRotation:Quaternion.identity).ToArray();
            }
            static float MeasurePalmDepth(Transform hand,Vector3 center,Vector3 normal,Vector3 finger)
            {
                var depths=new System.Collections.Generic.List<float>();var across=Vector3.Cross(normal,finger).normalized;
                foreach(var renderer in hand.GetComponentsInChildren<SkinnedMeshRenderer>()){
                    var mesh=new Mesh();renderer.BakeMesh(mesh);
                    foreach(var v in mesh.vertices){var delta=renderer.transform.TransformPoint(v)-center;if(Mathf.Abs(Vector3.Dot(delta,finger))<.025f&&Mathf.Abs(Vector3.Dot(delta,across))<.018f){float d=Vector3.Dot(delta,normal);if(d>0)depths.Add(d);}}
                    UnityEngine.Object.Destroy(mesh);
                }
                depths.Sort();return depths.Count>0?Mathf.Clamp(depths[depths.Count/2]+.001f,.008f,.020f):.012f;
            }
            public void Pose(Vector3 contact,Vector3 normal,Vector3 finger,float blend,Vector3 from,Quaternion fromRotation,float fingerWeight)
            {
                root.rotation=Quaternion.LookRotation(normal,finger)*Quaternion.Inverse(basis);var rotation=root.rotation;var position=contact-normal*depth-root.TransformVector(palmLocal);
                root.rotation=Quaternion.Slerp(fromRotation,rotation,blend);root.position=Vector3.Lerp(from,position,blend);
                for(int i=0;i<joints.Length;i++)if(joints[i]&&tips[i]){
                    joints[i].localRotation=rest[i];var direction=tips[i].position-joints[i].position;var desired=root.TransformDirection(fingerLocal);
                    joints[i].rotation=Quaternion.Slerp(joints[i].rotation,Quaternion.FromToRotation(direction,desired)*joints[i].rotation,fingerWeight);
                }
            }
            public void RestoreFingers(){if(joints==null)return;for(int i=0;i<joints.Length;i++)if(joints[i])joints[i].localRotation=rest[i];}
        }
    }
}
