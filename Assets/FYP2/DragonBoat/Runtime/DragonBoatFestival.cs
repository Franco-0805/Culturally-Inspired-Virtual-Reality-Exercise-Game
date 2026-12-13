using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FYP2.AI;
using FYP2.Hub;
using FYP2.LocalData;
using FYP2.Shared;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using InputSystemController = UnityEngine.InputSystem.XR.XRController;
namespace FYP2.Dragon
{
    [DefaultExecutionOrder(30)]
    public sealed class DragonBoatFestival:MonoBehaviour
    {
        public BoatDriving driver;
        public Rigidbody boat;
        public PaddlePropulsion[] paddles;
        public TMP_FontAsset font;
        public Transform head,leftHand,rightHand,drum,drumTop,leftStick,rightStick,finishGate;
        public Transform[] rivals;
        public GameObject[] stageLandmarks;
        public GameObject prize;
        public Transform playerPaddle;
        public Material[] trophyMaterials;
        public GameObject quayGuideModel;
        public GameObject quayGuideHat;
        public Vector3 quayGuideAnchor;
        public Material skyDay, skyMorning, skyDusk;
        public Texture2D vfxRingTex, vfxStarTex, vfxMistTex, vfxHitTex, vfxTrailTex;
        public Material quayGuideLinen, quayGuideSkin, quayGuideScalp;
        public DragonRaceMode Mode{get;private set;}
        public DragonRacePhase Phase{get;private set;}
        public int StageIndex{get;private set;}
        public int Combo{get;private set;}
        public int MaxCombo{get;private set;}
        public int Perfects{get;private set;}
        public int Goods{get;private set;}
        public int Misses{get;private set;}
        public float Stamina{get;private set;}=80;
        public float Elapsed{get;private set;}
        public bool ComfortWaveMode{get;private set;}=true;
        public bool DragonSurgeActive=>Combo>=6;
        public int SurgeCount{get;private set;}
        public DragonRiverProfile ActiveRiver=>DragonRiverProfile.ForStage(StageIndex);
        public float EstimatedKcal=>fitnessTracker!=null?fitnessTracker.TotalKcal:0f;
        public float Distance=>Mathf.Max(0,Vector3.Dot(boat.position-startPosition,Vector3.right));
        public int Position=>DragonRaceRules.Rank(Distance,rivalDistances);
        public DragonStage Stage=>DragonRaceRules.Stages[StageIndex];
        public float CrewBeatPhase=>(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice)?CurrentClock/BeatDuration:0;
        public bool AllowsPaddle=>Mode==DragonRaceMode.Rowing&&(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice);
        Canvas panel,hud;
        Button startFromPractice, reviewPractice;
        readonly DragonPracticeTiming practiceTiming = new DragonPracticeTiming();
        readonly DragonRivalAI[] rivalControllers = new DragonRivalAI[5];
        BoatBuoyancy boatBuoyancy;
        DragonWaterSplashVfx splashVfx;
        DragonAtmosphereDirector atmosphereDirector;
        DragonJuiceDirector juiceDirector;
        KinematicFitnessTracker fitnessTracker;
        GameObject currentZonesGroup;
        bool wasSurgeActive;
        float speedAccum, bladeEffAccum;
        int speedSamples, bladeEffSamples;
        Transform visualShaft, visualHandle;
        Transform page;
        TMP_Text hudStats,hudBeat,hudFeedback;
        Image beatFill;
        AudioSource audioSource, drumAudio;
        AudioClip beatClip,hitClip;
        readonly DragonPaddleGrip paddleGrip = new DragonPaddleGrip();
        Material cueMaterial;
        Transform paddleShaft, paddleHandle;
        float shaftBladeEnd;
        LineRenderer drumRing, drumLeftCue, drumRightCue, leftGripRing, rightGripRing, entryRing, exitRing;
        Vector3 entryBoatLocal, exitBoatLocal;
        float drumImpactAt = -10;
        Color drumImpactColor;
        static readonly Color ReadyColor = new Color(.39f, .86f, 1f, .96f);
        static readonly Color HitColor = new Color(.53f, 1f, .64f, 1f);
        static readonly Color WarningColor = new Color(1f, .64f, .3f, 1f);
        Vector3 startPosition,pausedVelocity;
        Quaternion startRotation;
        Vector3[] rivalStarts;
        readonly float[] rivalDistances=new float[5],rivalFinishTimes=new float[5];
        readonly HashSet<int> receivedBeats=new HashSet<int>();
        float pausedPracticeClock,nextHudStatsAt;
        float startedAt,practiceStartedAt,countdownStarted,lastFeedbackUntil,lastStrokeAt=-10;
        readonly Vector3[] previousTips = new Vector3[2];
        readonly float[] lastDrumHits={-10,-10};
        bool[] tipReady=new bool[2];
        int lastSoundBeat=-1,lastMissCheck=-1;
        string feedback="",ownerId,raceId;
        bool saveDelivered,menuHeld;
        DragonRacePhase beforePause;
        IEnumerator Start()
        {
            yield return null;
            startPosition=boat.position;startRotation=boat.rotation;rivalStarts=rivals.Select(t=>t.position).ToArray();
            boat.isKinematic=true;
            if (playerPaddle)
            {
                playerPaddle.gameObject.SetActive(false);
                paddleShaft = playerPaddle.Find("Cedar shaft");
                paddleHandle = playerPaddle.Find("Grip");
                if (paddleShaft) shaftBladeEnd = paddleShaft.localPosition.y - paddleShaft.localScale.y;
                var refined = playerPaddle.Find("Refined cedar paddle visual");
                if (refined)
                {
                    visualShaft = refined.Find("PaddleShaft");
                    visualHandle = refined.Find("PaddleTGrip");
                }
            }
            boatBuoyancy = boat ? boat.GetComponent<BoatBuoyancy>() : null;
            if (boat) splashVfx = DragonWaterSplashVfx.Create(boat.transform);
            atmosphereDirector = DragonAtmosphereDirector.Install(transform, skyDay, skyMorning, skyDusk);
            juiceDirector = DragonJuiceDirector.Install(transform, boat ? boat.transform : null, head, drum, drumTop, playerPaddle, font,
                vfxRingTex, vfxStarTex, vfxMistTex, vfxHitTex, vfxTrailTex);
            for (int i = 0; i < rivalControllers.Length; i++) rivalControllers[i] = new DragonRivalAI(i);
            try { ComfortWaveMode = (bool?)LocalGameDatabase.Config("global_settings")["dragon_comfort_waves"] ?? true; }
            catch { ComfortWaveMode = true; }
            if (boatBuoyancy) { boatBuoyancy.comfortMode = ComfortWaveMode; boatBuoyancy.ActiveRiverProfile = ActiveRiver; }
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.spatialBlend=0;audioSource.volume=.33f;
            drumAudio=drum.gameObject.AddComponent<AudioSource>();drumAudio.spatialBlend=1;drumAudio.minDistance=.5f;drumAudio.maxDistance=5f;
            drumAudio.dopplerLevel=0;drumAudio.volume=.85f;
            beatClip=DrumSound(150,.09f);hitClip=DrumSound(72,.27f);
            foreach(var paddle in paddles){paddle.StrokeStarted+=OnStroke;paddle.StrokeSplash+=OnPaddleSplash;}
            SessionLanguage.Changed+=RefreshLanguage;
            DragonBoatQuayGuide.Install(transform, head, quayGuideModel, quayGuideLinen, quayGuideSkin, quayGuideScalp, quayGuideHat, quayGuideAnchor);
            BuildHud();BuildEquipmentCues();SelectStage(0);ShowSelection();
        }
        void OnDestroy(){foreach(var paddle in paddles)if(paddle){paddle.StrokeStarted-=OnStroke;paddle.StrokeSplash-=OnPaddleSplash;}SessionLanguage.Changed-=RefreshLanguage;if(beatClip)Destroy(beatClip);if(hitClip)Destroy(hitClip);if(cueMaterial)Destroy(cueMaterial);}
        void Update()
        {
            if(!hud)return;
            bool menu=(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame);bool pressed;
            var input=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);if(input.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton,out pressed))menu|=pressed;
            if(menu&&!menuHeld){if(Phase==DragonRacePhase.Paused)Resume();else if(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice)Pause();}menuHeld=menu;
            if(Phase==DragonRacePhase.Countdown)
            {
                float remaining=3-(Time.unscaledTime-countdownStarted);hudBeat.text=remaining>0?Mathf.CeilToInt(remaining).ToString():"GO!";
                hudBeat.color=GardenUI.Gold;
                beatFill.enabled=false;
                if(remaining<=0){Phase=DragonRacePhase.Racing;startedAt=Time.unscaledTime;boat.isKinematic=false;boat.constraints=RigidbodyConstraints.FreezeRotation|RigidbodyConstraints.FreezePositionZ;}
            }
            if(Phase==DragonRacePhase.Practice||Phase==DragonRacePhase.Racing)
            {
                float clock=Phase==DragonRacePhase.Racing?Time.unscaledTime-startedAt:Time.unscaledTime-practiceStartedAt;
                if(Phase==DragonRacePhase.Racing)Elapsed=clock;
                int beat=Mathf.FloorToInt(clock/BeatDuration);
                if(beat!=lastSoundBeat){lastSoundBeat=beat;audioSource.PlayOneShot(beatClip,.55f);}
                if(Mode==DragonRaceMode.Drumming)
                {
                    FollowStick(leftStick,leftHand,true);
                    FollowStick(rightStick,rightHand,false);
                    DetectDrumHits();
                }
                if(Phase==DragonRacePhase.Racing)
                {
                    var river = ActiveRiver;
                    if (boatBuoyancy) { boatBuoyancy.ActiveRiverProfile = river; boatBuoyancy.comfortMode = ComfortWaveMode; boatBuoyancy.WaveClock = clock; }
                    if (DragonSurgeActive && !wasSurgeActive) SurgeCount++;
                    wasSurgeActive = DragonSurgeActive;
                    if (fitnessTracker != null && head && leftHand && rightHand)
                        fitnessTracker.Sample(Time.unscaledDeltaTime, head.position, leftHand.position, rightHand.position, Stage.bpm / 60f, true);
                    if (splashVfx) splashVfx.UpdateWake(boat.velocity.x, true, DragonSurgeActive);
                    speedAccum += Mathf.Max(0f, boat.velocity.x); speedSamples++;

                    for(int missed=lastMissCheck+1;missed<(clock/BeatDuration-.30f);missed++)
                    {if(!receivedBeats.Contains(missed)){Misses++;Combo=0;if(Mode==DragonRaceMode.Drumming)Stamina=Mathf.Max(0,Stamina-5);}lastMissCheck=missed;}
                    if(Mode==DragonRaceMode.Drumming)Stamina=Mathf.Max(0,Stamina-Time.unscaledDeltaTime*1.5f);
                    for(int i=0;i<rivals.Length;i++)
                    {
                        var ai = rivalControllers[i];
                        float d = ai != null
                            ? ai.Step(Time.unscaledDeltaTime, clock, Stage.length, Stage.opponentSpeed, Distance, river)
                            : Mathf.Min(Stage.length, rivalDistances[i] + Stage.opponentSpeed * (.80f + i * .085f) * Time.unscaledDeltaTime);
                        rivalDistances[i] = d;
                        if (ai != null && ai.FinishTime > 0f && rivalFinishTimes[i] <= 0f) rivalFinishTimes[i] = ai.FinishTime;
                        else if (rivalDistances[i] >= Stage.length && rivalFinishTimes[i] <= 0f) rivalFinishTimes[i] = clock;
                        Vector3 rp = rivalStarts[i] + Vector3.right * rivalDistances[i];
                        float wh = DragonHydrodynamics.SampleWaveHeight(rp.x, rp.z, clock, river);
                        rivals[i].position = rp + Vector3.up * wh;
                        float bowH = DragonHydrodynamics.SampleWaveHeight(rp.x + 4.2f, rp.z, clock, river);
                        float sternH = DragonHydrodynamics.SampleWaveHeight(rp.x - 4.2f, rp.z, clock, river);
                        float pitch = Mathf.Clamp(Mathf.Atan2(bowH - sternH, 8.4f) * Mathf.Rad2Deg * 1.8f, -4f, 4f);
                        rivals[i].rotation = Quaternion.Euler(0f, 0f, pitch);
                    }
                    if(Distance>=Stage.length)Finish(false);else if(clock>=240)Finish(true);
                }
                else if (splashVfx) splashVfx.UpdateWake(0f, false, false);
                if(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice)
                {
                    UpdateCues(clock);
                    if (juiceDirector)
                    {
                        float surfaceY = boatBuoyancy && boatBuoyancy.waterTransform ? boatBuoyancy.waterTransform.position.y : 10f;
                        Vector3 entryW = boat.transform.TransformPoint(entryBoatLocal); entryW.y = surfaceY + 0.04f;
                        Vector3 exitW = boat.transform.TransformPoint(exitBoatLocal); exitW.y = surfaceY + 0.04f;
                        bool bladeArmed = paddles != null && paddles.Length > 0 && paddles[0] && paddles[0].inputEnabled;
                        juiceDirector.Tick(Phase, Mode, clock, BeatDuration, Combo, DragonSurgeActive, entryW, exitW, bladeArmed);
                    }
                }
            }
            if(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice||Phase==DragonRacePhase.Countdown)
            {
                if(Time.unscaledTime>=nextHudStatsAt){nextHudStatsAt=Time.unscaledTime+.1f;
                string speed = boat.velocity.x.ToString("0.0") + " m/s";
                if (Mode == DragonRaceMode.Drumming && Phase == DragonRacePhase.Racing)
                {
                    float change = DrumTargetSpeed - boat.velocity.x;
                    if (Mathf.Abs(change) > .10f) speed += change > 0 ? " ↑" : " ↓";
                }
                DragonHydrodynamics.SampleCurrentVelocity(Distance, ActiveRiver, out var activeZone);
                string zoneTag = activeZone.HasValue ? "   [" + SessionLanguage.Text(activeZone.Value.labelEn, activeZone.Value.labelZh) + "]" : "";
                string surgeTag = DragonSurgeActive ? SessionLanguage.Text("   SURGE!", "   龙魂冲刺!") : "";
                string kcalTag = EstimatedKcal >= 0.05f ? "   " + EstimatedKcal.ToString("0.0") + " kcal" : "";
                hudStats.text=StageName()+"   "+Mathf.RoundToInt(Stage.bpm)+" BPM   "+SessionLanguage.Text("POSITION ","名次 ")+Position+" / 6"+zoneTag+"\n"+Mathf.Min(Stage.length,Distance).ToString("0")+" / "+Stage.length+" m    "+speed+"    "+RaceResultUtility.FormatTime(Elapsed)+"    "+SessionLanguage.Text("COMBO ","连击 ")+Combo+surgeTag+kcalTag+(Mode==DragonRaceMode.Drumming?"    "+SessionLanguage.Text("CREW ","士气 ")+Mathf.RoundToInt(Stamina)+"%":"");}
            }
        }
        void FixedUpdate()
        {
            if(Phase!=DragonRacePhase.Racing||!boat||boat.isKinematic)return;
            var river = ActiveRiver;
            float currentFlow = DragonHydrodynamics.SampleCurrentVelocity(Distance, river, out _);
            if(Mode==DragonRaceMode.Drumming)
            {
                float target = Mathf.Clamp(DrumTargetSpeed + currentFlow * 0.65f + (DragonSurgeActive ? 0.30f : 0f), 0.45f, 3.85f);
                var velocity=boat.velocity;velocity.x=Mathf.MoveTowards(velocity.x,target,Time.fixedDeltaTime*.72f);boat.velocity=velocity;
            }
            else
            {
                float dragForce = DragonHydrodynamics.ComputeDragForce(boat.velocity.x, currentFlow, river);
                boat.AddForce(Vector3.right * dragForce, ForceMode.Force);
                float maxCap = DragonSurgeActive ? 4.15f : 3.65f;
                if(boat.velocity.x>maxCap)boat.velocity=new Vector3(maxCap,boat.velocity.y,0);
            }
        }
        void OnPaddleSplash(Vector3 worldPos, float intensity01)
        {
            if (splashVfx) splashVfx.EmitPaddleSplash(worldPos, intensity01, DragonSurgeActive);
            if (paddles != null && paddles.Length > 0 && paddles[0]) { bladeEffAccum += paddles[0].LastBladeEfficiency; bladeEffSamples++; }
        }
        float BeatDuration=>60/Stage.bpm;
        float DrumTargetSpeed => .45f + Mathf.Clamp01(Stamina / 100) * 2.55f;
        float CurrentClock=>Phase==DragonRacePhase.Racing?Time.unscaledTime-startedAt:Time.unscaledTime-practiceStartedAt;
        void OnStroke(float speed){if(AllowsPaddle&&Time.unscaledTime-lastStrokeAt>.32f){lastStrokeAt=Time.unscaledTime;RegisterAction(-1);}}
        void DetectDrumHits()
        {
            const float contactHeight = .035f;
            for(int i=0;i<2;i++)
            {
                var stick=i==0?leftStick:rightStick;
                var hand=i==0?leftHand:rightHand;
                if (!stick || !hand || !ControllerTracked(i == 0 ? XRNode.LeftHand : XRNode.RightHand))
                {
                    tipReady[i] = false;
                    continue;
                }
                Vector3 tip = Quaternion.Inverse(drumTop.rotation) * (stick.TransformPoint(Vector3.up * .20f) - drumTop.position);
                Vector3 previous = previousTips[i];
                previousTips[i] = tip;
                if(tip.y>.075f)tipReady[i]=true;
                if (!tipReady[i] || previous.y <= contactHeight || tip.y > contactHeight ||
                    previous.y - tip.y <= Time.unscaledDeltaTime * .12f || Time.unscaledTime - lastDrumHits[i] <= .18f)
                    continue;
                tipReady[i] = false;
                float crossing = (previous.y - contactHeight) / (previous.y - tip.y);
                Vector3 contact = Vector3.Lerp(previous, tip, crossing);
                if (contact.x * contact.x + contact.z * contact.z >= .36f * .36f) continue;
                lastDrumHits[i] = Time.unscaledTime;
                PlayDrumImpact(i, RegisterAction(i));
            }
        }
        public RhythmGrade RegisterAction(int hand)
        {
            if(Phase!=DragonRacePhase.Racing&&Phase!=DragonRacePhase.Practice)return RhythmGrade.Miss;
            float clock=CurrentClock;int beat=Mathf.RoundToInt(clock/BeatDuration);
            float offset = clock - beat * BeatDuration;
            bool expectedHand = Mode != DragonRaceMode.Drumming || hand == beat % 2;
            if (Phase == DragonRacePhase.Practice && expectedHand)
                practiceTiming.Record(beat, offset);
            var grade = expectedHand ? DragonRaceRules.Grade(offset, BeatDuration) : RhythmGrade.Miss;
            if(receivedBeats.Contains(beat))return RhythmGrade.Miss;
            bool prevSurge = DragonSurgeActive;
            if(grade==RhythmGrade.Miss)
            {
                Combo=0;
                feedback=!expectedHand ? SessionLanguage.Text("Use the highlighted hand.","用高亮提示的手敲击。") :
                    offset < 0 ? SessionLanguage.Text("Too early. Wait for the pulse.","偏早。等亮起再动。") :
                    SessionLanguage.Text("Too late. Get ready sooner.","偏晚。提早准备。");
            }
            else
            {
                receivedBeats.Add(beat);Combo++;MaxCombo=Mathf.Max(MaxCombo,Combo);if(grade==RhythmGrade.Perfect)Perfects++;else Goods++;
                Stamina=Mathf.Min(100,Stamina+(grade==RhythmGrade.Perfect?13:9));
                feedback=SessionLanguage.Text(grade==RhythmGrade.Perfect?"PERFECT!":"GOOD!",grade==RhythmGrade.Perfect?"节奏完美！":"跟上节奏了！");
                if (Mode == DragonRaceMode.Rowing)
                {
                    SendPulse(XRNode.LeftHand, .24f, .055f);
                    SendPulse(XRNode.RightHand, .24f, .055f);
                }
            }
            if (juiceDirector)
            {
                Vector3 impactPos = hand >= 0 && drumTop
                    ? drumTop.position + Vector3.Cross(Vector3.up, Vector3.right) * (hand == 0 ? -0.145f : 0.145f)
                    : (paddles != null && paddles.Length > 0 && paddles[0] ? paddles[0].transform.position : (boat ? boat.position + Vector3.right : Vector3.zero));
                juiceDirector.OnRhythmAction(hand, beat, grade, Combo, DragonSurgeActive, !prevSurge && DragonSurgeActive, impactPos);
            }
            lastFeedbackUntil=Time.unscaledTime+.7f;return grade;
        }
        void LateUpdate()
        {
            if (Mode == DragonRaceMode.Drumming && (Phase == DragonRacePhase.Practice || Phase == DragonRacePhase.Racing || Phase == DragonRacePhase.Countdown))
            {
                // Keep drumsticks locked inside the clenched VR palm cavity AFTER BoatDriving moves XR Origin in LateUpdate (zero boat-speed lag!)
                FollowStick(leftStick, leftHand, true);
                FollowStick(rightStick, rightHand, false);
            }
            if (!playerPaddle || !leftHand || !rightHand || Mode != DragonRaceMode.Rowing ||
                (!AllowsPaddle && Phase != DragonRacePhase.Countdown)) return;

            var left = ReadPaddleHand(XRNode.LeftHand);
            var right = ReadPaddleHand(XRNode.RightHand);
            bool leftWasHeld = paddleGrip.UpperHeld, rightWasHeld = paddleGrip.LowerHeld;
            var bladeReference = Quaternion.LookRotation(Vector3.ProjectOnPlane(boat.transform.right, Vector3.up));
            bool posed = paddleGrip.TryUpdate(leftHand.position, left.tracked, left.grip,
                rightHand.position, right.tracked, right.grip, bladeReference,
                Time.unscaledTime, out Pose pose, out float handSpan);
            if (posed)
            {
                playerPaddle.SetPositionAndRotation(pose.position, pose.rotation);
                ShapePaddle(handSpan);
            }

            bool canStroke = AllowsPaddle && paddleGrip.CanStroke(Time.unscaledTime);
            foreach (var paddle in paddles)
                if (paddle)
                {
                    if (paddle.inputEnabled != canStroke) paddle.ResetStrokeSample();
                    paddle.inputEnabled = canStroke;
                    paddle.dragonSurgeActive = DragonSurgeActive;
                    paddle.forceMultiplier = Phase == DragonRacePhase.Practice ? 0 : 1 + Mathf.Min(.7f, Combo * .035f);
                }
            if (paddleGrip.UpperHeld && !leftWasHeld) SendPulse(XRNode.LeftHand, .28f, .05f);
            if (paddleGrip.LowerHeld && !rightWasHeld) SendPulse(XRNode.RightHand, .28f, .05f);
            if (leftGripRing && rightGripRing)
            {
                if (left.tracked) TintRing(leftGripRing, paddleGrip.UpperHeld ? HitColor : ReadyColor, .010f);
                else leftGripRing.enabled = false;
                if (right.tracked) TintRing(rightGripRing, paddleGrip.LowerHeld ? HitColor : GardenUI.Gold, .010f);
                else rightGripRing.enabled = false;
            }
        }

        void ShapePaddle(float handSpan)
        {
            Vector3 upperGrip = Vector3.up * handSpan;
            if (paddleHandle) paddleHandle.localPosition = upperGrip;
            if (leftGripRing) leftGripRing.transform.localPosition = upperGrip;
            if (paddleShaft)
            {
                // The cylinder meets the left grip and overlaps the original blade neck.
                var scale = paddleShaft.localScale;
                scale.y = (handSpan - shaftBladeEnd) * .5f;
                paddleShaft.localScale = scale;
                paddleShaft.localPosition = Vector3.up * ((handSpan + shaftBladeEnd) * .5f);
            }
            if (visualHandle) visualHandle.localPosition = Vector3.up * (handSpan - 0.28f);
            if (visualShaft)
            {
                // PaddleShaft mesh spans y in [-0.62, +0.265] (length 0.885m). Keep base locked at -0.62 and top at handSpan.
                float s = Mathf.Clamp((handSpan + 0.62f) / 0.885f, 0.65f, 2.2f);
                visualShaft.localScale = new Vector3(1f, s, 1f);
                visualShaft.localPosition = new Vector3(0f, 0.62f * (s - 1f), 0f);
            }
        }

        static (bool tracked, float grip) ReadPaddleHand(XRNode node)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            var inputSystem = node == XRNode.LeftHand ? InputSystemController.leftHand : InputSystemController.rightHand;
            bool tracked;
            if (device.isValid)
            {
                tracked = !device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool active) || active;
                if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trackingState, out InputTrackingState state))
                    tracked &= (state & InputTrackingState.Position) != 0;
                if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float grip)) return (tracked, grip);
                if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out bool gripButton)) return (tracked, gripButton ? 1 : 0);
            }
            else tracked = inputSystem != null && inputSystem.isTracked.isPressed &&
                (inputSystem.trackingState.ReadValue() & (int)InputTrackingState.Position) != 0;

            // Read Grip itself. The XRI Select action can also be bound to the index trigger.
            return (tracked, inputSystem?.TryGetChildControl<AxisControl>("grip")?.ReadValue()
                ?? inputSystem?.TryGetChildControl<ButtonControl>("gripButton")?.ReadValue() ?? 0);
        }

        static bool ControllerTracked(XRNode node)
        {
            var controller = InputDevices.GetDeviceAtXRNode(node);
            if (controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked)) return tracked;
            return controller.isValid || Application.isEditor;
        }

        static void SendPulse(XRNode node, float amplitude, float duration)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (device.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse && capabilities.numChannels > 0)
                device.SendHapticImpulse(0, amplitude, duration);
        }

        void PlayDrumImpact(int hand, RhythmGrade grade)
        {
            drumAudio.PlayOneShot(hitClip, grade == RhythmGrade.Perfect ? 1f : .72f);
            drumImpactAt = Time.unscaledTime;
            drumImpactColor = grade == RhythmGrade.Miss ? WarningColor : HitColor;
            SendPulse(hand == 0 ? XRNode.LeftHand : XRNode.RightHand,
                grade == RhythmGrade.Perfect ? .75f : grade == RhythmGrade.Good ? .58f : .40f,
                grade == RhythmGrade.Miss ? .055f : .09f);
        }

        void UpdateCues(float clock)
        {
            float elapsedBeats = clock / BeatDuration;
            float phase = Mathf.Repeat(elapsedBeats, 1);
            int nearest = Mathf.RoundToInt(elapsedBeats);
            float offset = elapsedBeats - nearest;
            bool inWindow = Mathf.Abs(offset) <= .27f;
            string instruction;
            string idleFeedback;
            Color accent;

            if (Mode == DragonRaceMode.Drumming)
            {
                int cueBeat = offset > .27f ? nearest + 1 : nearest;
                instruction = cueBeat % 2 == 0
                    ? SessionLanguage.Text(inWindow ? "LEFT · STRIKE" : "LEFT · GET READY", inWindow ? "左手 · 敲击" : "左手 · 准备")
                    : SessionLanguage.Text(inWindow ? "RIGHT · STRIKE" : "RIGHT · GET READY", inWindow ? "右手 · 敲击" : "右手 · 准备");
                idleFeedback = SessionLanguage.Text("Steady hits keep crew speed up.", "合拍敲击可维持船速。");
                accent = inWindow ? HitColor : ReadyColor;
                if (drumRing)
                {
                    float impactRemaining = Mathf.Clamp01(1 - (Time.unscaledTime - drumImpactAt) / .18f);
                    float beatPulse = offset >= 0 ? Mathf.Clamp01(1 - offset / .12f) : 0;
                    TintRing(drumRing, Color.Lerp(accent, drumImpactColor, impactRemaining),
                        .006f + .012f * Mathf.Max(impactRemaining, beatPulse));
                    bool leftCue = cueBeat % 2 == 0;
                    drumLeftCue.enabled = leftCue;
                    drumRightCue.enabled = !leftCue;
                    TintRing(leftCue ? drumLeftCue : drumRightCue, accent, inWindow ? .020f : .011f);
                }
            }
            else
            {
                bool prepare = phase >= .68f;
                bool pull = phase <= .27f;
                bool bothHeld = paddleGrip.UpperHeld && paddleGrip.LowerHeld && paddleGrip.HasStrokeSpacing;
                instruction = bothHeld
                    ? prepare ? SessionLanguage.Text("LOWER BLADE", "桨叶入水") :
                        pull ? SessionLanguage.Text("PULL BACK", "向后拉桨") : SessionLanguage.Text("LIFT & REACH", "抬桨向前")
                    : SessionLanguage.Text("HOLD BOTH GRIPS", "按住双手握键");
                if (!paddleGrip.HandsTracked)
                    idleFeedback = SessionLanguage.Text("Bring both controllers into view.", "请让头显看到两个手柄。");
                else if (!paddleGrip.HasStrokeSpacing)
                    idleFeedback = SessionLanguage.Text("Move your hands farther apart.", "请把双手稍微分开。");
                else if (!paddleGrip.UpperHeld)
                    idleFeedback = SessionLanguage.Text(paddleGrip.LowerHeld ? "Squeeze the LEFT Grip." : "Left at the tail · Right by the blade.",
                        paddleGrip.LowerHeld ? "按住左手侧握键。" : "左手握杆尾 · 右手靠桨叶");
                else if (!paddleGrip.LowerHeld)
                    idleFeedback = SessionLanguage.Text("Squeeze the RIGHT Grip.", "按住右手侧握键。");
                else idleFeedback = SessionLanguage.Text("Keep both Grip buttons held.", "持续按住两个侧握键。");

                accent = bothHeld && pull ? HitColor : ReadyColor;
                if (entryRing && exitRing)
                {
                    UpdateWaterRing(entryRing, entryBoatLocal, bothHeld && (prepare || pull), prepare ? ReadyColor : GardenUI.Gold);
                    UpdateWaterRing(exitRing, exitBoatLocal, bothHeld && pull, HitColor);
                }
            }

            if (hudBeat.text != instruction) hudBeat.text = instruction;
            hudBeat.color = accent;
            bool canShowRhythmFeedback = Mode == DragonRaceMode.Drumming || paddleGrip.CanStroke(Time.unscaledTime);
            string detail = canShowRhythmFeedback && Time.unscaledTime < lastFeedbackUntil ? feedback : idleFeedback;
            if (hudFeedback.text != detail) hudFeedback.text = detail;
            beatFill.enabled = true;
            beatFill.color = accent;
            float width = Mathf.Max(1, 520 * phase);
            beatFill.rectTransform.sizeDelta = new Vector2(width, 8);
            beatFill.rectTransform.anchoredPosition = new Vector2(-260 + width * .5f, -55);
        }

        void BuildEquipmentCues()
        {
            var shader = Shader.Find("Sprites/Default");
            if (!shader) return;
            cueMaterial = new Material(shader) { name = "Dragon boat cue lines" };
            drumRing = CreateCueRing("Drum contact light", drum, new Vector3(0, .035f, 0), .31f);
            drumLeftCue = CreateCueRing("Suggested left strike", drum, new Vector3(-.13f, .035f, 0), .095f);
            drumRightCue = CreateCueRing("Suggested right strike", drum, new Vector3(.13f, .035f, 0), .095f);
            entryRing = CreateCueRing("Suggested blade entry", transform, Vector3.zero, .15f);
            exitRing = CreateCueRing("Suggested end of pull", transform, Vector3.zero, .13f);
            if (playerPaddle)
            {
                leftGripRing = CreateCueRing("Left paddle grip band", playerPaddle, Vector3.up * DragonPaddleGrip.RestHandSpan, .044f);
                rightGripRing = CreateCueRing("Right paddle grip band", playerPaddle, Vector3.zero, .044f);
            }
        }

        LineRenderer CreateCueRing(string name, Transform parent, Vector3 localPosition, float radius)
        {
            var marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.localPosition = localPosition;
            var line = marker.AddComponent<LineRenderer>();
            line.sharedMaterial = cueMaterial;
            line.useWorldSpace = false;
            line.loop = true;
            var points = new Vector3[32];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / points.Length;
                points[i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            }
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.enabled = false;
            return line;
        }

        static void TintRing(LineRenderer ring, Color color, float width)
        {
            ring.startColor = ring.endColor = color;
            ring.startWidth = ring.endWidth = width;
            ring.enabled = true;
        }

        void UpdateWaterRing(LineRenderer ring, Vector3 boatPoint, bool show, Color color)
        {
            ring.enabled = show;
            if (!show) return;
            Vector3 world = boat.transform.TransformPoint(boatPoint);
            var blade = paddles.Length > 0 ? paddles[0] : null;
            if (blade) world.y = (blade.waterTransform ? blade.waterTransform.position.y : blade.waterSurfaceY) + .032f;
            ring.transform.SetPositionAndRotation(world, Quaternion.identity);
            TintRing(ring, color, .014f);
        }

        void ResetEquipmentInput()
        {
            paddleGrip.Reset();
            foreach (var paddle in paddles)
                if (paddle)
                {
                    paddle.inputEnabled = false;
                    paddle.ResetStrokeSample();
                }
            Array.Clear(tipReady, 0, tipReady.Length);
            if (drumRing) drumRing.enabled = false;
            if (drumLeftCue) drumLeftCue.enabled = false;
            if (drumRightCue) drumRightCue.enabled = false;
            if (leftGripRing) leftGripRing.enabled = false;
            if (rightGripRing) rightGripRing.enabled = false;
            if (entryRing) entryRing.enabled = false;
            if (exitRing) exitRing.enabled = false;
        }
        static void FollowStick(Transform stick, Transform hand, bool isLeft)
        {
            if (!stick || !hand) return;
            // Seat drumstick shaft inside the clenched VR hand palm cavity (eliminates knuckle/back-of-hand clipping)
            Vector3 gripOffset = new Vector3(isLeft ? 0.011f : -0.011f, -0.024f, 0.142f);
            stick.SetPositionAndRotation(hand.TransformPoint(gripOffset), hand.rotation * Quaternion.Euler(90f, 0f, 0f));
        }
        public void SelectStage(int index)
        {
            StageIndex=Mathf.Clamp(index,0,DragonRaceRules.UnlockedStage());
            for(int i=0;i<stageLandmarks.Length;i++)if(stageLandmarks[i])stageLandmarks[i].SetActive(i==StageIndex);
            if(finishGate)finishGate.position=new Vector3(startPosition.x+Stage.length,finishGate.position.y,startPosition.z);
            if(boatBuoyancy)boatBuoyancy.ActiveRiverProfile=ActiveRiver;
            if(atmosphereDirector)atmosphereDirector.ApplyRiverMood(StageIndex);
            RebuildCurrentZoneVisuals();
        }
        public void ToggleComfortWaves()
        {
            ComfortWaveMode = !ComfortWaveMode;
            if (boatBuoyancy) boatBuoyancy.comfortMode = ComfortWaveMode;
            try { LocalGameDatabase.SetConfig("global_settings", new JObject { ["dragon_comfort_waves"] = ComfortWaveMode }); } catch { }
            if (Phase == DragonRacePhase.Selection) ShowSelection();
        }
        void RebuildCurrentZoneVisuals()
        {
            if (currentZonesGroup) Destroy(currentZonesGroup);
            var river = ActiveRiver;
            if (river == null || river.zones == null || river.zones.Length == 0) return;
            currentZonesGroup = new GameObject("River current zone visuals");
            currentZonesGroup.transform.SetParent(transform, false);
            float waterY = boatBuoyancy && boatBuoyancy.waterTransform ? boatBuoyancy.waterTransform.position.y : 10f;
            var shader = Shader.Find("Sprites/Default");
            if (!shader) return;
            for (int i = 0; i < river.zones.Length; i++)
            {
                var z = river.zones[i];
                bool boost = z.speedDeltaMs >= 0f;
                Color col = boost ? new Color(.25f, .92f, .78f, .52f) : new Color(1f, .52f, .24f, .50f);
                for (int r = 0; r < 2; r++)
                {
                    float x = startPosition.x + Mathf.Lerp(z.startMetres, z.endMetres, r == 0 ? 0.15f : 0.85f);
                    var go = new GameObject($"CurrentStrip_{i}_{r}");
                    go.transform.SetParent(currentZonesGroup.transform, false);
                    var lr = go.AddComponent<LineRenderer>();
                    lr.sharedMaterial = cueMaterial ? cueMaterial : new Material(shader);
                    lr.useWorldSpace = true;
                    lr.startColor = lr.endColor = col;
                    lr.startWidth = lr.endWidth = 0.22f;
                    lr.positionCount = 3;
                    float chevron = boost ? 2.2f : -2.2f;
                    lr.SetPositions(new[]
                    {
                        new Vector3(x - chevron, waterY + 0.06f, startPosition.z - 15f),
                        new Vector3(x + chevron, waterY + 0.06f, startPosition.z),
                        new Vector3(x - chevron, waterY + 0.06f, startPosition.z + 15f)
                    });
                }
            }
        }
        public void SelectMode(DragonRaceMode mode){Mode=mode;ShowSelection();}
        public void OnBoarded(){if(Phase==DragonRacePhase.Selection)ShowTutorial();}
        public void ShowTutorial()
        {
            Page(SessionLanguage.Text("YOUR ROLE IN THE CREW","你的龙舟任务"));
            Text("Instructions",Mode==DragonRaceMode.Rowing?
                SessionLanguage.Text("Left hand at the shaft end. Right hand near the blade.\\nHold both side Grip buttons to row.\\nDip at the front ring, pull back on the beat, then lift.","左手握桨杆尾端，右手握靠近桨叶的位置。\\n同时按住两个手柄侧面的握键。\\n在前方圆环处入水，跟着节拍后拉，再抬桨。"):
                SessionLanguage.Text("Raise a stick, then hit the drum when the matching hand lights up.\\nSteady hits keep the crew rowing faster.","抬起鼓槌，按高亮提示用对应的手敲击鼓面。\\n连续合拍可以维持船速。"),new Vector2(0,90),new Vector2(900,260),34);
            Text("Goal",SessionLanguage.Text("Six boats · top three unlock the next river.\\nComfortable seated play. Keep your movements within reach.","六艘船同场竞渡，前三名解锁下一站。\\n建议坐姿体验，动作保持在舒适可及范围。"),new Vector2(0,-78),new Vector2(900,84),28);
            Button("Practice",SessionLanguage.Text("PRACTICE FIRST","先练习"),new Vector2(-225,-215),new Vector2(430,65),BeginPractice,true);
            Button("Start",SessionLanguage.Text("START RACE","开始比赛"),new Vector2(225,-215),new Vector2(430,65),StartRace,true);
            Button("Back",SessionLanguage.Text("BACK TO MODES","返回选择"),new Vector2(0,-300),new Vector2(900,58),ShowSelection);
        }
        void SeatAndPrepare()
        {
            Phase=DragonRacePhase.Practice;
            if(!boat.isKinematic){boat.velocity=Vector3.zero;boat.angularVelocity=Vector3.zero;}boat.isKinematic=true;boat.position=startPosition;boat.rotation=startRotation;
            if(!driver.IsBoarded)driver.Board();else driver.RecenterSeat();
            AnchorHudToSeat();
            Vector3 forward=Vector3.right;
            drum.position=head.position+forward*.65f+Vector3.down*.53f;drum.rotation=Quaternion.LookRotation(forward);drum.SetParent(boat.transform,true);
            bool drumming=Mode==DragonRaceMode.Drumming;boat.drag=drumming?.08f:.26f;drum.gameObject.SetActive(drumming);leftStick.gameObject.SetActive(drumming);rightStick.gameObject.SetActive(drumming);
            if(boatBuoyancy){boatBuoyancy.ActiveRiverProfile=ActiveRiver;boatBuoyancy.comfortMode=ComfortWaveMode;boatBuoyancy.ResetWaveAttitude();}
            Vector3 rightSide = Vector3.Cross(Vector3.up, forward);
            if (playerPaddle)
            {
                if (!drumming)
                {
                    playerPaddle.SetPositionAndRotation(head.position + forward * .40f + rightSide * .45f + Vector3.down * .36f,
                        Quaternion.LookRotation(forward));
                    ShapePaddle(DragonPaddleGrip.RestHandSpan);
                }
                playerPaddle.gameObject.SetActive(!drumming);
            }
            Vector3 entry = head.position + forward * .45f + rightSide * .74f;
            entryBoatLocal = boat.transform.InverseTransformPoint(entry);
            exitBoatLocal = boat.transform.InverseTransformPoint(entry - forward * .68f);
            prize.SetActive(false);ResetEquipmentInput();
        }
        public void BeginPractice()
        {
            SeatAndPrepare();ResetCounters();practiceStartedAt=Time.unscaledTime;Phase=DragonRacePhase.Practice;ClosePanel();hud.gameObject.SetActive(true);
            startFromPractice.gameObject.SetActive(true);
            reviewPractice.gameObject.SetActive(true);
            GardenUI.Label(startFromPractice, SessionLanguage.Text("START RACE", "开始比赛"));
            GardenUI.Label(reviewPractice, SessionLanguage.Text("CHECK TIMING", "查看节奏"));
        }

        void ShowPracticeTiming()
        {
            if (Phase != DragonRacePhase.Practice) return;
            var summary = practiceTiming.Summarize(BeatDuration);
            PauseSession();
            Page(SessionLanguage.Text("PRACTICE TIMING", "练习节奏"));
            string message;
            if (summary.advice == PracticeTimingAdvice.NeedMore)
                message = SessionLanguage.Text(
                    $"Play at least {DragonPracticeTiming.MinimumSamples} different beats. Recorded: {summary.count}.",
                    $"请至少跟随 {DragonPracticeTiming.MinimumSamples} 个不同节拍。已记录 {summary.count} 个。");
            else
            {
                int biasMs = Mathf.RoundToInt((float)(summary.centre * 1000));
                int spreadMs = Mathf.RoundToInt((float)(summary.spread * 1000));
                string advice;
                switch (summary.advice)
                {
                    case PracticeTimingAdvice.Early:
                        advice = SessionLanguage.Text("You tend to move early. Wait for the cue.", "动作通常偏早。等到节拍提示再动。");
                        break;
                    case PracticeTimingAdvice.Late:
                        advice = SessionLanguage.Text("You tend to move late. Make a shorter movement.", "动作通常偏晚。试着缩短动作。");
                        break;
                    case PracticeTimingAdvice.Variable:
                        advice = SessionLanguage.Text("Timing varies. Aim for even intervals.", "节奏起伏较大。试着保持动作间隔一致。");
                        break;
                    default:
                        advice = SessionLanguage.Text("Your timing is steady and close to the cue.", "节奏稳定，动作接近提示时刻。");
                        break;
                }
                message = SessionLanguage.Text(
                    $"{summary.count} beats  |  Median offset {biasMs:+0;-0;0} ms  |  Variation {spreadMs} ms",
                    $"{summary.count} 个节拍  |  偏差中位数 {biasMs:+0;-0;0} 毫秒  |  波动 {spreadMs} 毫秒") + "\n\n" + advice;
            }
            Text("Practice timing summary", message, new Vector2(0, 65), new Vector2(875, 250), 31);
            Button("Resume practice", SessionLanguage.Text("KEEP PRACTISING", "继续练习"), new Vector2(0, -100), new Vector2(900, 65), Resume, true);
            Button("Reset practice", SessionLanguage.Text("RESET PRACTICE", "重新练习"), new Vector2(0, -195), new Vector2(900, 65), BeginPractice);
            Button("Start after timing review", SessionLanguage.Text("START RACE", "开始比赛"), new Vector2(0, -290), new Vector2(900, 65), StartRace);
        }
        void ResetCounters()
        {
            practiceTiming.Reset();
            drumImpactAt = lastFeedbackUntil = -10;
            lastDrumHits[0] = lastDrumHits[1] = -10;
            Combo=MaxCombo=Perfects=Goods=Misses=0;Elapsed=0;Stamina=80;SurgeCount=0;wasSurgeActive=false;speedAccum=0;speedSamples=0;bladeEffAccum=0;bladeEffSamples=0;
            float massKg = KinematicFitnessTracker.DefaultBodyMassKg;
            try { massKg = (float?)LocalGameDatabase.Config("global_settings")["body_mass_kg"] ?? massKg; } catch { }
            fitnessTracker = new KinematicFitnessTracker(Mode == DragonRaceMode.Rowing ? FitnessActivity.DragonBoatRowing : FitnessActivity.DragonBoatDrumming, massKg);
            receivedBeats.Clear();lastSoundBeat=lastMissCheck=-1;lastStrokeAt=-10;saveDelivered=false;
            for(int i=0;i<5;i++){rivalDistances[i]=rivalFinishTimes[i]=0;if(rivalControllers[i]!=null)rivalControllers[i].Reset();rivals[i].SetPositionAndRotation(rivalStarts[i],Quaternion.identity);}
            if(splashVfx)splashVfx.UpdateWake(0f,false,false);
            if(juiceDirector)juiceDirector.ResetAll();
            raceId=Guid.NewGuid().ToString("N");try{ownerId=LocalGameDatabase.ActiveProfile.id;}catch(Exception){ownerId=null;}
        }
        public void StartRace()
        {
            if(Phase==DragonRacePhase.Countdown||Phase==DragonRacePhase.Racing)return;
            SeatAndPrepare();ResetCounters();ClosePanel();
            startFromPractice.gameObject.SetActive(false);
            reviewPractice.gameObject.SetActive(false);
            Phase=DragonRacePhase.Countdown;countdownStarted=Time.unscaledTime;hud.gameObject.SetActive(true);
        }
        public void Pause()
        {
            if(Phase!=DragonRacePhase.Racing&&Phase!=DragonRacePhase.Practice)return;
            PauseSession();
            Page(SessionLanguage.Text("REST A MOMENT","休息一下"));Text("Pause message",SessionLanguage.Text("The boat, rivals and race clock are paused.","船只、对手和计时都已暂停。"),new Vector2(0,80),new Vector2(900,180),36);
            Button("Resume",SessionLanguage.Text("RESUME","继续"),new Vector2(0,-100),new Vector2(900,65),Resume,true);
            Button("Retry",SessionLanguage.Text("RESTART THIS RACE","重新开始本场"),new Vector2(0,-195),new Vector2(900,65),()=>{Phase=DragonRacePhase.Results;StartRace();});
            Button("Park",SessionLanguage.Text("RETURN TO CULTURAL PARK","返回文化游园"),new Vector2(0,-290),new Vector2(900,65),SceneTravel.ReturnToHub);
        }
        void PauseSession()
        {
            beforePause = Phase;
            if (Phase == DragonRacePhase.Practice) pausedPracticeClock = CurrentClock;
            Phase = DragonRacePhase.Paused;
            ResetEquipmentInput();
            pausedVelocity = boat.velocity;
            boat.isKinematic = true;
            hud.gameObject.SetActive(false);
        }

        public void Resume()
        {
            if(Phase!=DragonRacePhase.Paused)return;
            Phase=beforePause;if(Phase==DragonRacePhase.Racing){startedAt=Time.unscaledTime-Elapsed;boat.isKinematic=false;boat.velocity=pausedVelocity;}else practiceStartedAt=Time.unscaledTime-pausedPracticeClock;
            ClosePanel();hud.gameObject.SetActive(true);
        }
        void OnApplicationFocus(bool focus){if(!focus&&!Application.isEditor)Pause();}
        public void Finish(bool timedOut)
        {
            if(Phase!=DragonRacePhase.Racing)return;
            Phase=DragonRacePhase.Results;boat.isKinematic=true;hud.gameObject.SetActive(false);ResetEquipmentInput();
            int rank=timedOut?6:1+rivalFinishTimes.Count(t=>t>0&&t<Elapsed);
            float accuracy=(Perfects+Goods)/(float)Mathf.Max(1,Perfects+Goods+Misses);
            int score=timedOut?Mathf.RoundToInt(accuracy*3000):Mathf.RoundToInt(accuracy*6000+(7-rank)*500+Mathf.Min(1000,MaxCombo*15));
            bool qualified=!timedOut&&rank<=3;string saveMessage=SessionLanguage.Text("Result saved locally.","成绩已保存到本地。");
            float avgSpeed = speedSamples > 0 ? speedAccum / speedSamples : (Elapsed > 0.1f ? Distance / Elapsed : 0f);
            float meanEff = bladeEffSamples > 0 ? bladeEffAccum / bladeEffSamples : 0.82f;
            var fitJson = fitnessTracker != null ? fitnessTracker.ToJson() : new JObject { ["kcal"] = 0 };
            if (splashVfx) splashVfx.UpdateWake(0f, false, false);
            if (boatBuoyancy) boatBuoyancy.ResetWaveAttitude();
            if(!saveDelivered)try
            {
                if (string.IsNullOrEmpty(ownerId)) throw new InvalidOperationException("No player profile was available when this race started.");
                LocalGameDatabase.Save(new GameRecord{sessionId=raceId,profileId=ownerId,gameId="dragonboat",culture="Chinese",score=score,durationSeconds=Elapsed,completionRate=timedOut?Mathf.Clamp01(Distance/Stage.length):1,completedStages=timedOut?0:1,totalStages=1,
                    details=new JObject{{"metricVersion",1},{"metric","rhythm_accuracy"},{"beatSeconds",BeatDuration},
                        {"stageIndex",StageIndex},{"river",Stage.english},{"mode",Mode.ToString()},{"rank",rank},
                        {"trophy",timedOut?"PRACTICE COMPLETE":DragonRaceRules.Trophy(rank)},{"qualified",qualified},
                        {"rhythmAccuracy",accuracy},{"perfects",Perfects},{"goods",Goods},{"misses",Misses},
                        {"maxCombo",MaxCombo},{"championshipStages",5},{"timedOut",timedOut},
                        {"hydrodynamics",new JObject{{"avgSpeedMs",Math.Round(avgSpeed,2)},{"bladeEfficiency",Math.Round(meanEff,2)},{"surgeCount",SurgeCount},{"comfortWaves",ComfortWaveMode},{"riverProfile",ActiveRiver.hydroTagEn}}},
                        {"fitness",fitJson}}});
                string grade = rank == 1 && accuracy >= 0.80f ? "S" : rank <= 2 ? "A" : rank <= 3 ? "B" : "C";
                LocalGameDatabase.UpsertMastery("dragonboat", score / 1000f, 1, grade, ownerId);
                if (qualified) LocalGameDatabase.UnlockCodex("dragon_river_" + StageIndex, "DragonBoat", Stage.english + " Regatta", Stage.chinese + "龙舟赛", ownerId);
                saveDelivered=true;
            }
            catch(Exception){saveMessage=SessionLanguage.Text("Local saving failed. Your result is still shown.","本地保存失败，成绩仍然显示。");}
            var coachCtx = new JObject
            {
                ["rank"] = rank, ["avgSpeedMs"] = avgSpeed, ["bladeEfficiency"] = meanEff,
                ["maxCombo"] = MaxCombo, ["surgeCount"] = SurgeCount, ["kcal"] = EstimatedKcal,
                ["stageEn"] = Stage.english, ["stageZh"] = Stage.chinese
            };
            var coachResp = CulturalCoachAgent.Shared.AskSync(AgentIntent.PostRaceDragonBoat, ownerId, coachCtx, persistMemory: saveDelivered, scene: "dragonboat");
            Page(SessionLanguage.Text(timedOut?"TIME TO TRY AGAIN":"RACE COMPLETE",timedOut?"再试一次":"竞渡完成"));
            Text("Race result",StageName()+"\\n"+SessionLanguage.Text("POSITION ","名次 ")+rank+" / 6     "+RaceResultUtility.FormatTime(Elapsed)+"     ~"+EstimatedKcal.ToString("0.0")+" kcal\\n"+SessionLanguage.Text("SCORE ","得分 ")+score+"    "+SessionLanguage.Text("RHYTHM ","节奏命中 ")+Mathf.RoundToInt(accuracy*100)+"%    "+SessionLanguage.Text("SURGE ","冲刺 ")+SurgeCount+"\\n"+DragonRaceRules.Trophy(rank)+"    "+SessionLanguage.Text("BEST COMBO ","最高连击 ")+MaxCombo,new Vector2(0,118),new Vector2(900,220),30);
            Text("Coach advice",coachResp.Localized(SessionLanguage.IsChinese),new Vector2(0,-22),new Vector2(900,82),23);
            Text("Saved",saveMessage+"  "+(qualified?(saveDelivered?SessionLanguage.Text(StageIndex<4?"Next river unlocked!":"Championship complete!",StageIndex<4?"下一站已解锁！":"五站赛事已完成！"):SessionLanguage.Text("Qualification not saved.","进度未保存。")):SessionLanguage.Text("Top three unlock next river.","前三名解锁下一站。")),new Vector2(0,-108),new Vector2(900,72),24);
            Button("Replay",SessionLanguage.Text("RETRY","重玩"),new Vector2(-300,-210),new Vector2(280,65),StartRace,true);
            var next=Button("Next stage",SessionLanguage.Text("NEXT RIVER","下一站"),new Vector2(0,-210),new Vector2(280,65),()=>{SelectStage(StageIndex+1);ShowTutorial();},true);next.interactable=qualified&&saveDelivered&&StageIndex<4;
            Button("Modes",SessionLanguage.Text("MODES & RIVERS","模式与赛站"),new Vector2(300,-210),new Vector2(280,65),ShowSelection);
            Button("Return",SessionLanguage.Text("RETURN TO CULTURAL PARK","返回文化游园"),new Vector2(0,-300),new Vector2(900,58),SceneTravel.ReturnToHub);
            if(rank<=3&&!timedOut){foreach(var r in prize.GetComponentsInChildren<Renderer>())if(trophyMaterials.Length>=rank)r.sharedMaterial=trophyMaterials[rank-1];prize.SetActive(true);prize.transform.SetPositionAndRotation(head.position+Vector3.right*2.1f+new Vector3(0,-.2f,1.1f),Quaternion.identity);if(juiceDirector&&finishGate)juiceDirector.TriggerFinishCelebration(finishGate.position,rank);}
        }
        public void ShowSelection()
        {
            Phase=DragonRacePhase.Selection;boat.isKinematic=true;if(hud)hud.gameObject.SetActive(false);if(prize)prize.SetActive(false);if(juiceDirector)juiceDirector.ResetAll();ResetEquipmentInput();
            if (playerPaddle) playerPaddle.gameObject.SetActive(false);
            Page(SessionLanguage.Text("DRAGON BOAT CHAMPIONSHIP","龙舟巡回赛"));
            Button("Rowing mode",SessionLanguage.Text("ROWING · ","划桨 · ")+(Mode==DragonRaceMode.Rowing?"✓":"○"),new Vector2(-225,220),new Vector2(430,65),()=>SelectMode(DragonRaceMode.Rowing),Mode==DragonRaceMode.Rowing);
            Button("Drumming mode",SessionLanguage.Text("DRUMMING · ","击鼓 · ")+(Mode==DragonRaceMode.Drumming?"✓":"○"),new Vector2(225,220),new Vector2(430,65),()=>SelectMode(DragonRaceMode.Drumming),Mode==DragonRaceMode.Drumming);
            int unlocked=DragonRaceRules.UnlockedStage();
            for(int i=0;i<5;i++)
            {
                int index=i;var stage=DragonRaceRules.Stages[i];string name=(i+1)+"  "+SessionLanguage.Text(stage.english+" · "+stage.countryEn,stage.chinese+" · "+stage.countryZh);
                var button=Button("River "+i,name+(i>unlocked?SessionLanguage.Text("  LOCKED","  未解锁"):i==StageIndex?"  ✓":""),new Vector2(0,132-i*51),new Vector2(900,44),()=>{SelectStage(index);ShowSelection();},i==StageIndex);button.interactable=i<=unlocked;
            }
            string hydroDesc = SessionLanguage.Text(ActiveRiver.hydroTagEn, ActiveRiver.hydroTagZh);
            Text("Race description",SessionLanguage.Text("River Hydro: ","河道水文：")+hydroDesc+"\\n"+SessionLanguage.Text("Top three advance · Gerstner 4-point wave buoyancy & tactical rival AI.","前三名晋级 · 四点波浪浮力 + 战术型 AI 对手"),new Vector2(0,-152),new Vector2(900,72),22);
            string waveLabel = ComfortWaveMode ? SessionLanguage.Text("WAVES: COMFORT", "浪涌：防晕") : SessionLanguage.Text("WAVES: REALISTIC", "浪涌：拟真");
            var waveBtn = Button("Wave comfort",waveLabel,new Vector2(215,360),new Vector2(252,50),ToggleComfortWaves);
            var waveText = waveBtn.GetComponentInChildren<TMP_Text>();
            if (waveText) { waveText.fontSize = 20; waveText.enableWordWrapping = false; }
            Button("Continue",SessionLanguage.Text("HOW TO PLAY / BOARD","玩法说明 / 登船"),new Vector2(0,-235),new Vector2(900,65),ShowTutorial,true);
            Button("Park",SessionLanguage.Text("RETURN TO CULTURAL PARK","返回文化游园"),new Vector2(0,-315),new Vector2(900,55),SceneTravel.ReturnToHub);
        }
        string StageName()=>SessionLanguage.Text(Stage.english,Stage.chinese)+" · "+SessionLanguage.Text(Mode==DragonRaceMode.Rowing?"ROWING":"DRUMMING",Mode==DragonRaceMode.Rowing?"划桨":"击鼓");
        void RefreshLanguage(){if(Phase==DragonRacePhase.Selection)ShowSelection();}
        void Page(string title)
        {
            if(!panel){panel=GardenUI.Canvas("Dragon championship panel",transform,new Vector2(1000,850),.00145f,head.GetComponent<Camera>(),font);GardenUI.Box("Background",panel.transform,Vector2.zero,new Vector2(1000,850),new Color(.025f,.065f,.075f,.9f),true);GardenUI.Box("Brass edge",panel.transform,new Vector2(0,421),new Vector2(1000,6),GardenUI.Gold);}
            panel.gameObject.SetActive(true);if(page){page.gameObject.SetActive(false);Destroy(page.gameObject);}page=new GameObject("Championship page",typeof(RectTransform)).transform;page.SetParent(panel.transform,false);
            var direction=Vector3.ProjectOnPlane(head.forward,Vector3.up).normalized;if(direction.sqrMagnitude<.1f)direction=Vector3.right;
            float distance=driver.IsBoarded?.85f:1.65f;panel.transform.localScale=Vector3.one*(.00145f*distance/1.65f);
            panel.transform.SetPositionAndRotation(head.position+direction*distance,Quaternion.LookRotation(direction));
            Text("Title",title,new Vector2(-210,355),new Vector2(540,86),36);
            var language=Button("Language",SessionLanguage.IsChinese?"EN":"中文",new Vector2(418,360),new Vector2(120,52),SessionLanguage.Toggle);
            language.gameObject.SetActive(Phase==DragonRacePhase.Selection);
        }
        TMP_Text Text(string name,string value,Vector2 at,Vector2 size,float fontSize,Transform parent=null)=>GardenUI.Text(name,parent?parent:page,value.Replace("\\n","\n"),at,size,fontSize,font,GardenUI.Paper);
        Button Button(string name,string label,Vector2 at,Vector2 size,Action action,bool primary=false,Transform parent=null)
        {var button=GardenUI.Button(name,parent?parent:page,label,at,size,font,primary);button.onClick.AddListener(()=>action());return button;}
        void ClosePanel(){if(panel)panel.gameObject.SetActive(false);}
        void AnchorHudToSeat()
        {
            if(!hud||!driver||!driver.xrOrigin||!head)return;
            // Share the rig hierarchy with the camera. BoatDriving moves that hierarchy in LateUpdate,
            // so the HUD no longer lags a frame behind it or chases every tracked head movement.
            hud.transform.SetParent(driver.xrOrigin.transform,true);
            hud.transform.SetPositionAndRotation(head.position+Vector3.right*.85f+Vector3.up*.3f,Quaternion.LookRotation(Vector3.right));nextHudStatsAt=0;
        }
        void BuildHud()
        {
            hud=GardenUI.Canvas("Dragon race HUD",transform,new Vector2(1120,260),.0007f,head.GetComponent<Camera>(),font);
            GardenUI.Box("Background",hud.transform,Vector2.zero,new Vector2(1120,260),new Color(.02f,.06f,.08f,.84f));
            hudStats=Text("Live race stats","",new Vector2(0,65),new Vector2(1090,105),26,hud.transform);hudStats.enableWordWrapping=false;
            hudBeat=Text("Beat and expected hand","",new Vector2(0,-23),new Vector2(1000,65),40,hud.transform);hudBeat.color=GardenUI.Gold;hudBeat.enableWordWrapping=false;
            GardenUI.Box("Beat track", hud.transform, new Vector2(0,-55), new Vector2(520,8), new Color(.18f,.29f,.32f,.9f));
            beatFill = GardenUI.Box("Beat progress", hud.transform, new Vector2(-259,-55), new Vector2(1,8), ReadyColor);
            hudFeedback=Text("Rhythm feedback","",new Vector2(0,-86),new Vector2(1000,55),28,hud.transform);hudFeedback.enableWordWrapping=false;
            Button("Race pause","Ⅱ",new Vector2(510,-85),new Vector2(70,50),Pause,false,hud.transform);
            startFromPractice = Button("Practice start", "", new Vector2(-200, -140), new Vector2(370, 56), StartRace, true, hud.transform);
            reviewPractice = Button("Check practice timing", "", new Vector2(200, -140), new Vector2(370, 56), ShowPracticeTiming, false, hud.transform);
            startFromPractice.gameObject.SetActive(false);
            reviewPractice.gameObject.SetActive(false);
            hud.gameObject.SetActive(false);
        }
        static AudioClip DrumSound(float frequency,float duration)
        {
            const int rate=22050;int samples=Mathf.RoundToInt(rate*duration);var data=new float[samples];var random=new System.Random(68);
            for(int i=0;i<samples;i++){float t=i/(float)rate;float envelope=Mathf.Exp(-t/duration*8);data[i]=(Mathf.Sin(2*Mathf.PI*frequency*t*(1-t*.9f))*.75f+((float)random.NextDouble()*2-1)*.12f)*envelope;}
            var clip=AudioClip.Create("Festival drum",samples,1,rate,false);clip.SetData(data,0);return clip;
        }
    }
}
