using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
namespace CulturalRoaming
{
    /// <summary>World-anchored, prayer-gated fortune-stick activity. Verses are original reflective exhibit text.</summary>
    [DefaultExecutionOrder(500)]
    public sealed class PagodaFortuneInteraction : MonoBehaviour
    {
        public Transform cylinder,prayerAnchor,altarTarget;
        public TMP_FontAsset font;
        public enum Phase { AwaitPrayer, Praying, Ready, Shaking, Drawing, Reading, Returning }
        public Phase CurrentPhase {get;private set;}
        public int ShakeCount {get;private set;}
        public int CompletedDraws {get;private set;}
        public string CurrentReading=>readingBody?readingBody.text:"";
        public bool PrayerActive=>presentation&&presentation.IsActive;
        CulturalRoamingModule module;BuddhistDevotionPresentation presentation;
        readonly PrayerPracticeInput prayerInput = new PrayerPracticeInput();
        XRBaseInteractor[] interactors;
        XRGrabInteractable grab;Rigidbody cylinderBody;ControllerHandVisuals handVisuals;
        TMP_Text prompt,readingBody,readingTitle;GameObject instructionPanel,readingPanel;
        XRBaseControllerInteractor holding;XRBaseControllerInteractor.InputTriggerType previousTrigger;
        XRRayInteractor hoverRay;bool previousForceGrab;
        Vector3 homePosition,lastSample,shakeDirection,returnStart;Quaternion homeRotation,returnRotation;
        Vector3[] rayPositions;float travel,lastShake,drawAt,returnAt,droppedAt;int completedBefore,readingIndex=-1;
        bool requireExit,wasChinese,returnToReading;GameObject fallingStick;Rigidbody stickBody;Transform[] visibleSticks;int hiddenStick=-1;
        const float ExtractionSeconds = .23f;
        const float LandingClearance = .065f;
        BoxCollider landingSurface;
        Vector3 extractedFrom, launchPosition, landingPosition, stickSize;
        Quaternion extractedRotation, launchRotation, landingRotation;
        float flightSeconds, settlingSince, lastSettlingSample;
        bool launched, dropped;
        readonly string[] verses={"心存善念，福自相隨。","行穩致遠，靜待花開。","海納百川，有容乃大。","山重水複，柳暗花明。","與人為善，春滿心田。","知足常樂，心安是福。","勤修己德，莫問前程。","風雨過後，自見晴光。"};
        readonly string[] themes={"KINDNESS","PATIENCE","TOLERANCE","A NEW PERSPECTIVE","GENEROSITY","GRATITUDE","INTEGRITY","PERSEVERANCE"};
        readonly string[] meanings={
            "Keep kindness in your heart, and let it guide your actions. A thoughtful word or a small act of help can strengthen the relationships around you.\n\nReflection: What is one kind action you can take today?",
            "Move steadily and allow good things time to grow. Progress often comes from small, consistent efforts rather than haste.\n\nReflection: Which goal deserves your patience and attention?",
            "The sea receives many rivers. In the same spirit, make room for different viewpoints and respond to others' imperfections with understanding.\n\nReflection: Where could a little more tolerance bring peace?",
            "A difficult path may open into a new possibility. Pause, reconsider your approach, and remain willing to learn or ask for help.\n\nReflection: Is there another way to understand your present challenge?",
            "Treat others with goodwill. Generosity can mean sharing time, knowledge, encouragement, or care, as well as material things.\n\nReflection: What can you offer without expecting a reward?",
            "Notice the things that already sustain you. Contentment does not mean abandoning ambition; it means pursuing growth without forgetting gratitude.\n\nReflection: What are you thankful for today?",
            "Strengthen your character through the choices you make. Let honesty and responsibility guide your actions, even when recognition is uncertain.\n\nReflection: Which choice would leave your conscience clear?",
            "Hardship need not erase hope. Rest when you need to, seek support, and take the next manageable step with courage.\n\nReflection: What would help you keep moving forward?"};
        void Start()
        {
            module=FindObjectOfType<CulturalRoamingModule>();if(!module||!cylinder||!prayerAnchor){enabled=false;return;}
            handVisuals=module.origin.GetComponent<ControllerHandVisuals>();
            interactors=module.origin.GetComponentsInChildren<XRBaseInteractor>(true);
            presentation=prayerAnchor.gameObject.AddComponent<BuddhistDevotionPresentation>();presentation.Initialize(module,prayerAnchor,font,false,"Take the cylinder from the table and gently shake it.");
            cylinderBody=cylinder.GetComponent<Rigidbody>();homePosition=cylinder.position;homeRotation=cylinder.rotation;
            visibleSticks=cylinder.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Bamboo slip ")).ToArray();
            grab=cylinder.gameObject.AddComponent<XRGrabInteractable>();grab.colliders.Clear();grab.colliders.Add(cylinder.GetComponent<Collider>());
            grab.movementType=XRBaseInteractable.MovementType.VelocityTracking;grab.throwOnDetach=false;grab.trackRotation=true;grab.retainTransformParent=true;
            var grip=new GameObject("Cylinder palm grip").transform;grip.SetParent(cylinder,false);grip.localPosition=new Vector3(0,-.03f,0);grab.attachTransform=grip;
            grab.hoverEntered.AddListener(Hovered);grab.hoverExited.AddListener(Unhovered);grab.selectEntered.AddListener(Taken);grab.selectExited.AddListener(Released);grab.enabled=false;
            var runner = transform.Find("Pagoda offering table/Green altar runner");
            if (runner)
            {
                landingSurface = runner.GetComponent<BoxCollider>();
                if (!landingSurface) landingSurface = runner.gameObject.AddComponent<BoxCollider>();
            }
            else
            {
                var tabletop = transform.Find("Pagoda offering table/Solid tabletop");
                if (tabletop) landingSurface = tabletop.GetComponent<BoxCollider>();
            }
            BuildPanels();CurrentPhase=Phase.AwaitPrayer;
        }
        void Update()
        {
            if(!module||!instructionPanel)return;
            bool confirm = prayerInput.ReadDevotionStart(out bool cancel);
            bool active=module.ChineseTasksActive;
            var camera=module.origin.Camera.transform;var delta=camera.position-prayerAnchor.position;float horizontal=new Vector2(delta.x,delta.z).magnitude;
            if(!active){if(wasChinese)ResetActivity();instructionPanel.SetActive(false);readingPanel.SetActive(false);wasChinese=false;return;}wasChinese=true;
            bool nearby=horizontal<5.5f&&Mathf.Abs(delta.y)<3.4f;
            instructionPanel.SetActive(nearby&&CurrentPhase!=Phase.Reading&&CurrentPhase!=Phase.Praying);
            if(!nearby){if(CurrentPhase!=Phase.AwaitPrayer)ResetActivity();requireExit=false;return;}
            var feet=module.origin.Camera.transform.position;bool inside=Mathf.Abs(feet.x-prayerAnchor.position.x)<.67f&&Mathf.Abs(feet.z-prayerAnchor.position.z)<.5f;
            if(!inside&&CurrentPhase==Phase.AwaitPrayer){requireExit=false;}
            switch(CurrentPhase)
            {
                case Phase.AwaitPrayer:
                    bool empty = !interactors.Any(i => i && i.hasSelection);
                    bool canBegin = inside && !requireExit && empty && !(module.ChineseGuide && module.ChineseGuide.IsOpen);
                    if (canBegin) presentation.PrepareGuide();
                    if (canBegin && confirm) BeginPrayer();
                    SetPrompt(requireExit ? "Step out of the golden area before trying again." :
                        canBegin ? "Squeeze both triggers for guided bows, or press A / P." :
                        "Enter the golden rectangle with empty hands to begin.");
                    break;
                case Phase.Praying:
                    SetPrompt("Follow the steps on the practice card.");
                    if (Mathf.Abs(delta.x) > 1f || Mathf.Abs(delta.z) > 1f) presentation.Cancel();
                    if (!presentation.IsActive)
                    {
                        if (presentation.CompletedRituals > completedBefore)
                        {
                            CurrentPhase = Phase.Ready;
                            grab.enabled = true;
                        }
                        else { CurrentPhase = Phase.AwaitPrayer; requireExit = false; }
                    }
                    break;
                case Phase.Ready:SetPrompt("Take the fortune-stick cylinder from the table.\nGrip / G: take or release. Keep the cylinder upright.");RecoverDropped();break;
                case Phase.Shaking:
                    SetPrompt($"Gently shake the cylinder back and forth.\nShake progress: {Mathf.Min(ShakeCount,3)} / 3   •   Grip / G: release");
                    if(grab.isSelected){SampleShake(cylinder.position,Time.deltaTime);if(ShakeCount>=3)ReleaseOneStick();}break;
                case Phase.Drawing:
                    SetPrompt("One stick is falling. Let it land to reveal your reading.");
                    UpdateDraw();break;
                case Phase.Reading:
                    if(cancel)CloseReading();break;
                case Phase.Returning:
                    float t=Mathf.Clamp01((Time.time-returnAt)/(returnToReading?.7f:1.1f));float ease=t*t*(3-2*t);
                    cylinderBody.position=Vector3.Lerp(returnStart,homePosition,ease)+Vector3.up*Mathf.Sin(Mathf.PI*t)*.15f;
                    cylinderBody.rotation=Quaternion.Slerp(returnRotation,homeRotation,ease);SetPrompt("Returning the cylinder to the table...");
                    if(t>=1){cylinderBody.isKinematic=false;cylinderBody.useGravity=true;cylinderBody.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;if(returnToReading){returnToReading=false;CurrentPhase=Phase.Reading;readingPanel.SetActive(true);instructionPanel.SetActive(false);}else{CurrentPhase=Phase.AwaitPrayer;requireExit=true;}}break;
            }
            if(!grab.isSelected&&CurrentPhase!=Phase.Returning&&CurrentPhase!=Phase.Drawing&&(cylinder.position-homePosition).sqrMagnitude>16)ResetCylinder();
        }
        void BeginPrayer(){if(CurrentPhase!=Phase.AwaitPrayer)return;completedBefore=presentation.CompletedRituals;if(presentation.Begin()){CurrentPhase=Phase.Praying;}}
        void SampleShake(Vector3 position,float dt)
        {
            Vector3 motion=position-lastSample;lastSample=position;if(dt<=0||motion.magnitude>.45f){travel=0;shakeDirection=Vector3.zero;return;}
            if(motion.magnitude<.0015f||motion.magnitude/dt<.12f)return;
            if(shakeDirection.sqrMagnitude<.1f){shakeDirection=motion.normalized;travel=motion.magnitude;return;}
            if(Vector3.Dot(motion.normalized,shakeDirection)<-.45f){if(travel>=.055f&&Time.time-lastShake>.12f){ShakeCount++;lastShake=Time.time;}shakeDirection=motion.normalized;travel=motion.magnitude;}else travel+=motion.magnitude;
        }
        void Hovered(HoverEnterEventArgs e){if(e.interactorObject is XRRayInteractor r){hoverRay=r;previousForceGrab=r.useForceGrab;r.useForceGrab=true;}}
        void Unhovered(HoverExitEventArgs e){if(!grab.isSelected)RestoreRay();}
        void Taken(SelectEnterEventArgs e)
        {
            holding=e.interactorObject as XRBaseControllerInteractor;if(holding){previousTrigger=holding.selectActionTrigger;holding.selectActionTrigger=XRBaseControllerInteractor.InputTriggerType.Toggle;}
            if(handVisuals)handVisuals.SetHoldingObject(e.interactorObject.transform,true);
            if(CurrentPhase==Phase.Ready){CurrentPhase=Phase.Shaking;ShakeCount=0;travel=0;shakeDirection=Vector3.zero;lastSample=cylinder.position;lastShake=Time.time;}
        }
        void Released(SelectExitEventArgs e)
        {
            if(handVisuals)handVisuals.SetHoldingObject(e.interactorObject.transform,false);RestoreGrip();RestoreRay();droppedAt=Time.time;
            if(CurrentPhase==Phase.Shaking){CurrentPhase=Phase.Ready;ShakeCount=0;}
        }
        void RestoreGrip(){if(holding)holding.selectActionTrigger=previousTrigger;holding=null;}
        void RestoreRay(){if(hoverRay)hoverRay.useForceGrab=previousForceGrab;hoverRay=null;}
        void RecoverDropped(){if(!grab.isSelected&&Time.time-droppedAt>3&&(cylinder.position-homePosition).sqrMagnitude>.12f)ResetCylinder();}
        void ReleaseOneStick()
        {
            if (CurrentPhase != Phase.Shaking || !grab.isSelected || !landingSurface || visibleSticks.Length == 0)
                return;

            CurrentPhase = Phase.Drawing;
            drawAt = Time.time;
            launched = dropped = false;
            readingIndex = UnityEngine.Random.Range(0, verses.Length);

            // Pull one of the actual visible sticks through the rim along the cylinder's axis.
            hiddenStick = UnityEngine.Random.Range(0, visibleSticks.Length);
            Transform slip = visibleSticks[hiddenStick];
            extractedFrom = cylinder.InverseTransformPoint(slip.position);
            extractedRotation = Quaternion.Inverse(cylinder.rotation) * slip.rotation;
            stickSize = slip.lossyScale;
            slip.gameObject.SetActive(false);

            fallingStick = new GameObject($"Drawn fortune stick {readingIndex + 1:00}");
            fallingStick.transform.SetPositionAndRotation(slip.position, slip.rotation);
            fallingStick.transform.SetParent(transform, true);
            var visual = Instantiate(slip.gameObject, fallingStick.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = stickSize;
            visual.SetActive(true);
            var stickCollider = fallingStick.AddComponent<BoxCollider>();
            stickCollider.size = stickSize;
            stickCollider.enabled = false;
            stickBody = fallingStick.AddComponent<Rigidbody>();
            stickBody.mass = .02f;
            stickBody.isKinematic = true;
            stickBody.useGravity = false;
            stickBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            stickBody.interpolation = RigidbodyInterpolation.Interpolate;
            stickBody.drag = 1.5f;
            stickBody.angularDrag = 3f;

            var number = new GameObject("Fortune number", typeof(TextMeshPro));
            number.transform.SetParent(fallingStick.transform, false);
            number.transform.localPosition = new Vector3(0, stickSize.y * .27f, -stickSize.z * .5f - .0005f);
            number.transform.localScale = Vector3.one * .001f;
            var text = number.GetComponent<TextMeshPro>();
            if (font) text.font = font;
            text.text = (readingIndex + 1).ToString("00");
            text.fontSize = 24;
            text.rectTransform.sizeDelta = new Vector2(30, 45);
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.42f, .075f, .025f);

            Bounds surface = landingSurface.bounds;
            landingPosition = new Vector3(surface.center.x + surface.extents.x * .4f,
                surface.max.y + stickSize.z * .5f + .001f, surface.center.z);
            landingRotation = Quaternion.Euler(90f, UnityEngine.Random.Range(-16f, -8f), 0f);
        }

        void UpdateDraw()
        {
            if (!stickBody) return;
            float now = Time.time;
            if (!launched)
            {
                float t = Mathf.Clamp01((now - drawAt) / ExtractionSeconds);
                Vector3 position = extractedFrom + Vector3.up * (.31f * t);
                stickBody.position = cylinder.TransformPoint(position);
                stickBody.rotation = cylinder.rotation * extractedRotation;
                if (t < 1f) return;

                launchPosition = stickBody.position;
                launchRotation = stickBody.rotation;
                float height = Mathf.Max(0f, launchPosition.y - landingPosition.y);
                flightSeconds = Mathf.Clamp(Mathf.Sqrt(2f * (height + .18f) / 9.81f), .42f, .85f);
                launched = true;
                drawAt = now;
                ReleaseHeldCylinder();
                grab.enabled = false;
                ParkCylinderForReturn();
                return;
            }
            if (!dropped)
            {
                float t = Mathf.Clamp01((now - drawAt) / flightSeconds);
                // Guide the airborne stick over the clear part of the runner, then let physics handle contact.
                Vector3 dropPoint = landingPosition + Vector3.up * LandingClearance;
                float arc = .5f * 9.81f * flightSeconds * flightSeconds * t * (1f - t);
                stickBody.position = Vector3.Lerp(launchPosition, dropPoint, t) + Vector3.up * arc;
                stickBody.rotation = Quaternion.Slerp(launchRotation,
                    Quaternion.AngleAxis(9f, Vector3.right) * landingRotation, Mathf.SmoothStep(0f, 1f, t));
                if (t < 1f) return;

                stickBody.isKinematic = false;
                stickBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                stickBody.useGravity = true;
                fallingStick.GetComponent<BoxCollider>().enabled = true;
                stickBody.velocity = Vector3.down * .28f;
                stickBody.angularVelocity = Vector3.left * .45f;
                dropped = true;
                drawAt = now;
                settlingSince = -1f;
                lastSettlingSample = now;
                return;
            }

            Bounds area = landingSurface.bounds;
            Vector3 center = stickBody.position;
            bool supported = center.x > area.min.x && center.x < area.max.x
                && center.z > area.min.z && center.z < area.max.z
                && Mathf.Abs(center.y - landingPosition.y) < .02f
                && Vector3.Dot(stickBody.rotation * Vector3.back, Vector3.up) > .94f;
            bool steady = stickBody.velocity.sqrMagnitude < .0025f && stickBody.angularVelocity.sqrMagnitude < .09f;
            if (supported && steady)
            {
                if (settlingSince < 0f) settlingSince = now;
                if (now - settlingSince >= .12f)
                {
                    stickBody.isKinematic = true;
                    ShowReading();
                }
                return;
            }

            settlingSince = -1f;
            if (now - drawAt < .8f)
            {
                lastSettlingSample = now;
                return;
            }
            // A physics interruption must not leave the draw stuck or reveal a reading with the stick off the table.
            stickBody.isKinematic = true;
            float recover = Mathf.Clamp01((now - lastSettlingSample) / .18f);
            stickBody.position = Vector3.Lerp(stickBody.position, landingPosition, recover);
            stickBody.rotation = Quaternion.Slerp(stickBody.rotation, landingRotation, recover);
            if (recover >= 1f) ShowReading();
        }

        void ParkCylinderForReturn()
        {
            if (!cylinderBody.isKinematic)
            {
                cylinderBody.velocity = Vector3.zero;
                cylinderBody.angularVelocity = Vector3.zero;
            }
            cylinderBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            cylinderBody.isKinematic = true;
            cylinderBody.useGravity = false;
        }

        void ShowReading()
        {
            if(CurrentPhase!=Phase.Drawing||!module.ChineseTasksActive)return;CompletedDraws++;module.ChineseScore.Fortune();
            readingTitle.text=$"FORTUNE STICK {readingIndex+1:00} — {themes[readingIndex]}";
            readingBody.text=$"<size=31><b>{verses[readingIndex]}</b></size>\n\n{meanings[readingIndex]}\n\n<size=17>Cultural reflection · Exhibit interpretation</size>";
            StartCylinderReturn(true);
        }
        public void CloseReading()
        {
            if(CurrentPhase!=Phase.Reading)return;readingPanel.SetActive(false);ClearStick();
            CurrentPhase=Phase.AwaitPrayer;requireExit=true;ShakeCount=0;grab.enabled=false;
        }
        void StartCylinderReturn(bool revealReading)
        {
            returnToReading=revealReading;CurrentPhase=Phase.Returning;ReleaseHeldCylinder();grab.enabled=false;
            ParkCylinderForReturn();
            returnStart=cylinder.position;returnRotation=cylinder.rotation;returnAt=Time.time;
        }
        void ClearStick(){if(fallingStick)Destroy(fallingStick);fallingStick=null;stickBody=null;if(hiddenStick>=0&&hiddenStick<visibleSticks.Length)visibleSticks[hiddenStick].gameObject.SetActive(true);hiddenStick=-1;}
        void ReleaseHeldCylinder(){if(grab&&grab.interactionManager)while(grab.isSelected)grab.interactionManager.SelectExit(grab.interactorsSelecting[0],grab);RestoreGrip();RestoreRay();}
        void ResetCylinder(){ReleaseHeldCylinder();cylinderBody.isKinematic=false;cylinderBody.useGravity=true;cylinderBody.velocity=Vector3.zero;cylinderBody.angularVelocity=Vector3.zero;cylinderBody.position=homePosition;cylinderBody.rotation=homeRotation;Physics.SyncTransforms();}
        void ResetActivity(){if(presentation)presentation.Cancel();ClearStick();if(grab){ResetCylinder();grab.enabled=false;}CurrentPhase=Phase.AwaitPrayer;ShakeCount=0;requireExit=false;returnToReading=false;if(readingPanel)readingPanel.SetActive(false);}
        void SetPrompt(string text){prompt.text="<b>PAGODA · BOW & DRAW A STICK</b>\n"+text;}
        void BuildPanels()
        {
            instructionPanel=Panel("Pagoda step guidance",altarTarget.position+new Vector3(0,1.1f,-1.1f),new Vector2(820,165));prompt=Label(instructionPanel.transform,"Current step",Vector2.zero,new Vector2(780,145),25);instructionPanel.SetActive(false);
            readingPanel=Panel("Pagoda fortune interpretation",prayerAnchor.position+new Vector3(0,1.49f,.78f),new Vector2(820,590));readingTitle=Label(readingPanel.transform,"Reading title",new Vector2(0,244),new Vector2(770,65),25);readingTitle.color=new Color(.95f,.8f,.45f);readingBody=Label(readingPanel.transform,"Reading meaning",new Vector2(0,0),new Vector2(755,410),23);readingBody.alignment=TextAlignmentOptions.TopLeft;readingBody.enableAutoSizing=true;readingBody.fontSizeMin=19;readingBody.fontSizeMax=23;
            var button=new GameObject("CLOSE / FINISH READING",typeof(RectTransform),typeof(Image),typeof(Button));button.transform.SetParent(readingPanel.transform,false);var r=(RectTransform)button.transform;r.anchoredPosition=new Vector2(0,-247);r.sizeDelta=new Vector2(600,55);button.GetComponent<Image>().color=new Color(.14f,.32f,.23f);button.GetComponent<Button>().onClick.AddListener(CloseReading);Label(button.transform,"CLOSE / FINISH READING",Vector2.zero,new Vector2(590,50),21);var c=button.AddComponent<BoxCollider>();c.size=new Vector3(600,55,12);var xr=button.AddComponent<XRSimpleInteractable>();xr.selectEntered.AddListener(_=>CloseReading());readingPanel.SetActive(false);
        }
        GameObject Panel(string name,Vector3 position,Vector2 size){var g=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(TrackedDeviceGraphicRaycaster));g.transform.SetParent(transform,true);g.transform.position=position;g.transform.rotation=Quaternion.identity;g.transform.localScale=Vector3.one*.0013f;((RectTransform)g.transform).sizeDelta=size;var canvas=g.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=module.origin.Camera;var image=g.AddComponent<Image>();image.color=new Color(.025f,.06f,.045f,.96f);image.raycastTarget=false;return g;}
        TMP_Text Label(Transform parent,string text,Vector2 p,Vector2 size,float fontSize){var g=new GameObject(text,typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(parent,false);var t=g.GetComponent<TextMeshProUGUI>();if(font)t.font=font;t.rectTransform.anchoredPosition=p;t.rectTransform.sizeDelta=size;t.fontSize=fontSize;t.color=new Color(.95f,.92f,.8f);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.text=text;return t;}
        void OnDisable(){if(module)ResetActivity();if(instructionPanel)instructionPanel.SetActive(false);if(readingPanel)readingPanel.SetActive(false);}
    }
}
