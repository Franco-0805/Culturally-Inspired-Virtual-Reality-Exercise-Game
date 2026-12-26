using System.Collections;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace CulturalRoaming
{
    public class CulturalRoamingModule : MonoBehaviour
    {
        public XROrigin origin;
        [SerializeField, Min(125f)] float questViewDistance = 135f;
        [SerializeField] AudioClip[] footstepSounds;
        public GameObject hubArea, malayArea, malayGate;
        public Transform hubSpawn, malaySpawn, gateThreshold;
        public Transform chineseSpawn;
        public GameObject chineseArea;
        public CanvasGroup fade;
        public TMP_Text status;
        public bool InMalay { get; private set; }
        public bool InChinese { get; private set; }
        bool chineseSelected;
        readonly System.Collections.Generic.List<CharacterController> travelControllers =
            new System.Collections.Generic.List<CharacterController>();
        public ChineseScoreManager ChineseScore {get;private set;}
        ChineseResultsPanel chineseResults;
        public bool IsTravelling => busy;
        internal BeachHouseRest Rest { get; private set; }
        public bool IsResting => Rest && Rest.IsActive;
        public bool ChineseTasksActive=>InChinese&&!busy&&ChineseScore&&ChineseScore.Running;
        ChineseSessionEndNotice chineseEndNotice;
        public const float MalayRoundSeconds = 480f;
        public float RoundElapsedSeconds { get; private set; }
        CulturalRoamingHud hud;
        MalayWelcomePanel welcome;
        public ChineseTrackGuidance ChineseGuide { get; private set; }
        MalayResultsPanel results;
        IslandDayNightCycle dayNight;
        MalayPrayerProgress prayerProgress;
        QuranReadingProgress quranProgress;
        MalayScoreManager scoring;
        BeachCleanupInteraction cleanup;
        KapakChallenge kapak;
        ChineseFoodInteraction chineseFood;
        ChineseDevotionInteraction chineseDevotion;
        public MalayPrayerProgress PrayerProgress => prayerProgress;
        GuidedPrayerPresentation guidedPrayer;
        BuddhistPrayerZone buddhistPrayer;
        PagodaFortuneInteraction pagodaFortune;
        ArenaPlayerDefeat arenaDefeat;
        bool busy;
        float yaw, pitch;
#if UNITY_EDITOR
        bool simulatorInstalled;

#endif
        void Awake()
        {
            if (!origin) return;
            DisableImportedCameras();
#if UNITY_ANDROID && !UNITY_EDITOR
            // Floor tracking supplies physical eye height for the camera and both hands.
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            if (origin.Camera)
            {
                var view = origin.Camera.transform;
                // Both tracks share a scene. The moon is 120 m from the camera.
                origin.Camera.farClipPlane = Mathf.Min(origin.Camera.farClipPlane, questViewDistance);
                if (malayArea)
                {
                    malayArea.AddComponent<MalayMosqueDetails>().Initialize(view);
                    malayArea.AddComponent<QuestTrackVisibility>().Initialize(view);
                    var wildlife = malayArea.transform.Find("Coastal Wildlife");
                    if (wildlife)
                        foreach (var light in wildlife.GetComponentsInChildren<Light>(true))
                            light.enabled = false;
                }
                if (chineseArea)
                {
                    var root = chineseArea.transform.root.gameObject;
                    if (!root.TryGetComponent<QuestTrackVisibility>(out var visibility))
                        visibility = root.AddComponent<QuestTrackVisibility>();
                    visibility.Initialize(view, this);
                }
            }
            foreach (var vignette in origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.TunnelingVignetteController>(true))
                vignette.gameObject.SetActive(false);
#endif
        }

        void Start()
        {
            hud = gameObject.AddComponent<CulturalRoamingHud>();
            hud.Initialize(this);
            foreach (var mover in origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets.DynamicMoveProvider>(true))
                mover.UseWalkingResponse = true;
            if (footstepSounds != null && footstepSounds.Length != 0)
                origin.Camera.gameObject.AddComponent<RoamingFootsteps>().Initialize(this, footstepSounds);
            ChineseScore=gameObject.AddComponent<ChineseScoreManager>();
            chineseResults=gameObject.AddComponent<ChineseResultsPanel>();chineseResults.Initialize(this);
            welcome = gameObject.AddComponent<MalayWelcomePanel>();
            welcome.Initialize(origin.Camera);
            results = gameObject.AddComponent<MalayResultsPanel>();
            results.Initialize(origin.Camera);
            dayNight = FindObjectOfType<IslandDayNightCycle>();
            prayerProgress = gameObject.AddComponent<MalayPrayerProgress>();
            prayerProgress.Initialize(this, dayNight);
            quranProgress = gameObject.AddComponent<QuranReadingProgress>();
            quranProgress.Initialize(this, hud, malayArea.GetComponentInChildren<QuranPageTurner>(true));
            cleanup = gameObject.AddComponent<BeachCleanupInteraction>();
            cleanup.Initialize(this, hud);
            kapak = malayArea.GetComponentInChildren<KapakChallenge>(true);
            if (kapak) kapak.gameObject.AddComponent<KapakLaneSetup>().Initialize(this, kapak);
            scoring = gameObject.AddComponent<MalayScoreManager>();
            scoring.Initialize(this, hud, prayerProgress, quranProgress, kapak);
            Rest = gameObject.AddComponent<BeachHouseRest>();
            Rest.Initialize(this);
            gameObject.AddComponent<RestaurantFoodInteraction>().Initialize(this, hud);
            chineseFood = gameObject.AddComponent<ChineseFoodInteraction>();
            chineseFood.Initialize(this, hud);
            chineseDevotion = gameObject.AddComponent<ChineseDevotionInteraction>();
            chineseDevotion.Initialize(this, hud);
            gameObject.AddComponent<ChinesePortraitExhibit>().Initialize(this);
            var arenaSword = gameObject.AddComponent<ArenaSwordInteraction>();
            arenaSword.Initialize(this);
            gameObject.AddComponent<ArenaDuel>().Initialize(this, arenaSword);
            gameObject.AddComponent<ChineseGardenExhibit>().Initialize(this);
            gameObject.AddComponent<ChineseFallRecovery>().Initialize(this);
            gameObject.AddComponent<ChineseSimulatorGrounding>().Initialize(this);
            gameObject.AddComponent<MalayPlayerGravity>().Initialize(this);
            guidedPrayer = gameObject.AddComponent<GuidedPrayerPresentation>();
            guidedPrayer.Initialize(this);
            buddhistPrayer = FindObjectOfType<BuddhistPrayerZone>(true);
            pagodaFortune = FindObjectOfType<PagodaFortuneInteraction>(true);
            var salah = malayArea.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.name == "Salah Demonstrator");
            if (salah && !salah.GetComponent<SalahDemonstrationCaption>())
                salah.gameObject.AddComponent<SalahDemonstrationCaption>().Initialize(this);
            gameObject.AddComponent<ChickenCultureInteraction>().Initialize(this);
            gameObject.AddComponent<KapakCultureInfo>().Initialize(this);
            ChineseGuide=gameObject.AddComponent<ChineseTrackGuidance>();ChineseGuide.Initialize(this);
            chineseEndNotice=gameObject.AddComponent<ChineseSessionEndNotice>();chineseEndNotice.Initialize(this);
            InMalay = malayArea.activeSelf && !hubArea.activeSelf;
            if (InMalay) welcome.Show();
            DisableImportedCameras();
#if UNITY_EDITOR
            simulatorInstalled = GameObject.Find("XR Device Simulator (Editor Only)") != null;
            if (!simulatorInstalled) return;

            // Keep the simulator view unobstructed too.
            foreach (var child in origin.GetComponentsInChildren<Transform>(true))
                if (child.name == "TunnelingVignette") child.gameObject.SetActive(false);
#endif
        }
        void DisableImportedCameras()
        {
            // Imported architecture can contain an authoring camera with a higher depth
            // than the XR camera. It otherwise takes over the Game view on arrival.
            foreach (var camera in FindObjectsOfType<Camera>(true))
            {
                if (camera == origin.Camera || camera.transform.IsChildOf(origin.transform)) continue;
                camera.enabled = false;
                var listener = camera.GetComponent<AudioListener>();
                if (listener) listener.enabled = false;
            }
        }
        public void SelectMalay() { if (!busy && !InMalay && !InChinese) { chineseSelected = false; SetGateLabel("MALAY TRACK"); malayGate.SetActive(true); } }
        public void SelectChinese() { if (!busy && !InMalay && !InChinese && chineseSpawn) { chineseSelected = true; SetGateLabel("CHINESE TRACK"); malayGate.SetActive(true); } }
        void SetGateLabel(string label)
        {
            foreach (var text in malayGate.GetComponentsInChildren<TMP_Text>(true))
                if (text.name == "Gate Sign") text.text = label;
        }
        public void ReturnToHub() { if (!busy && (InMalay || InChinese)) {if(InChinese)ChineseScore.End(false); if(InMalay)StartCoroutine(FinishMalayRound(true));else StartCoroutine(Travel(false));} }
        public void ExpireChineseRound(){if(!ChineseTasksActive)return;ChineseScore.End(true);if(chineseFood&&chineseFood.Presentation)chineseFood.Presentation.Cancel();}
        internal bool PrayerInProgress =>
            (guidedPrayer && guidedPrayer.IsActive) ||
            (buddhistPrayer && buddhistPrayer.Presentation && buddhistPrayer.Presentation.IsActive) ||
            (pagodaFortune && pagodaFortune.PrayerActive);

        internal bool CountsInactivity
        {
            get
            {
                if (busy || IsResting || PrayerInProgress) return false;
                if (InMalay) return RoundElapsedSeconds < MalayRoundSeconds && (!welcome || !welcome.IsOpen);
                if (!ChineseTasksActive || (ChineseGuide && ChineseGuide.IsOpen)) return false;
                if (!arenaDefeat) arenaDefeat = GetComponent<ArenaPlayerDefeat>();
                return !arenaDefeat || !arenaDefeat.IsDowned;
            }
        }

        internal float ApplyInactivityPenalty()
        {
            if (InMalay && scoring) return scoring.DeductInactivity(RoamingInactivity.Points);
            if (!ChineseTasksActive) return 0;
            float before = ChineseScore.Karma;
            ChineseScore.AdjustKarma(-RoamingInactivity.Points, RoamingInactivity.Reason);
            return before - ChineseScore.Karma;
        }

        void Update()
        {
            if (!origin || busy || IsResting) return;
            if(InChinese&&!busy){if(!(ChineseGuide&&ChineseGuide.IntroOpen))ChineseScore.Advance(Time.deltaTime);if(ChineseScore.Elapsed>=ChineseTrackSchedule.RoundSeconds&&ChineseScore.Running){ExpireChineseRound();}}
            if (InMalay && (!welcome || !welcome.IsOpen))
            {
                RoundElapsedSeconds += Time.deltaTime;
                if (RoundElapsedSeconds >= MalayRoundSeconds)
                {
                    RoundElapsedSeconds = MalayRoundSeconds;
                    StartCoroutine(FinishMalayRound());
                    return;
                }
            }
            if (!InMalay && !InChinese && malayGate.activeSelf)
            {
                var p = gateThreshold.InverseTransformPoint(origin.Camera.transform.position);
                if (Mathf.Abs(p.x) < 1.65f && Mathf.Abs(p.z) < .6f && p.y > 0 && p.y < 3.5f)
                    StartCoroutine(Travel(true, chineseSelected));
            }
#if UNITY_EDITOR
            // The XR Device Simulator already owns WASD, mouse look, and hand keys.
            // Running the old desktop controls too moves the rig twice and can push it into geometry.
            if (!simulatorInstalled && !XRSettings.isDeviceActive && Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectMalay();
                if (Keyboard.current.hKey.wasPressedThisFrame) ReturnToHub();
                var key = Keyboard.current;
                Vector3 input = new Vector3((key.dKey.isPressed?1:0)-(key.aKey.isPressed?1:0),0,(key.wKey.isPressed?1:0)-(key.sKey.isPressed?1:0));
                Vector3 forward=Vector3.ProjectOnPlane(origin.Camera.transform.forward,Vector3.up).normalized;
                Vector3 move=(forward*input.z+Vector3.Cross(Vector3.up,forward)*input.x).normalized*hud.CurrentMoveSpeed*Time.deltaTime;
                var cc=origin.GetComponent<CharacterController>();
                if(cc && cc.enabled) cc.Move(move); else origin.transform.position+=move;
                if(Mouse.current != null && Mouse.current.rightButton.isPressed)
                {
                    var delta=Mouse.current.delta.ReadValue();yaw+=delta.x*.12f;pitch=Mathf.Clamp(pitch-delta.y*.12f,-65,65);
                    origin.Camera.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
                }
            }
#endif
        }
        IEnumerator FinishMalayRound(bool exitedEarly = false)
        {
            var finalScore = scoring ? scoring.Calculate() : default;
            float elapsed = RoundElapsedSeconds;
            yield return Travel(false);
            if (results) results.Show(finalScore, prayerProgress, exitedEarly, elapsed);
        }
        IEnumerator Travel(bool entering, bool toChinese = false)
        {
            bool finishingChinese=!entering&&InChinese;
            if(finishingChinese)ChineseScore.Stop();
            if(entering&&chineseResults)chineseResults.Hide();
            bool toMalay = entering && !toChinese;
            busy=true;
            yield return FadeTo(1);
            hubArea.SetActive(!entering); malayArea.SetActive(toMalay);
            if (toMalay)
            {
                DisableImportedCameras();
                RoundElapsedSeconds = 0f;
                if (Rest) Rest.ResetSession();
                if (prayerProgress) prayerProgress.ResetSession();
                if (quranProgress) quranProgress.ResetSession();
                if (cleanup) cleanup.ResetSession();
                var restaurantFood = GetComponents<RestaurantFoodInteraction>().FirstOrDefault(f => f.ServingCount > 0);
                if (restaurantFood) restaurantFood.ResetSession();
                if (kapak) kapak.ResetSession();
                if (scoring) scoring.ResetSession();
                if (hud) hud.ResetSession();
                if (dayNight) dayNight.RestartDay();
                if (results) results.Hide();
            }
            if (toChinese && hud) { ChineseScore.Begin();hud.ResetChineseClock(); if (chineseFood) chineseFood.ResetSession(); if (chineseDevotion) chineseDevotion.ResetSession(); }
            var spawn=toChinese ? chineseSpawn : toMalay ? malaySpawn : hubSpawn;
            // Only restore collision components which were enabled before this move.
            origin.GetComponentsInChildren(false, travelControllers);
            for (int i = travelControllers.Count - 1; i >= 0; i--)
            {
                if (travelControllers[i].enabled) travelControllers[i].enabled = false;
                else travelControllers.RemoveAt(i);
            }
            origin.MatchOriginUpCameraForward(Vector3.up,spawn.forward);
            origin.MoveCameraToWorldLocation(spawn.position+Vector3.up*origin.CameraInOriginSpaceHeight);
            Physics.SyncTransforms();
            foreach (var controller in travelControllers) if (controller) controller.enabled = true;
            travelControllers.Clear();
            InMalay=toMalay;
            InChinese=entering && toChinese;
            if (!toMalay && dayNight) dayNight.RestartDay();
            if (toMalay) welcome.Show(); else welcome.Hide();
            if(!toMalay)malayGate.SetActive(false);
            if(status)status.text=InChinese ? "CHINESE TRACK" : toMalay?"MALAY TRACK   |   08:00   |   SCORE 10   |   STAMINA 100%":"CULTURAL ROAMING   |   Choose your track";
            yield return FadeTo(0);busy=false;
            if(finishingChinese&&chineseResults)chineseResults.Show();
        }
        IEnumerator FadeTo(float target)
        {
            while(!Mathf.Approximately(fade.alpha,target)){fade.alpha=Mathf.MoveTowards(fade.alpha,target,Time.unscaledDeltaTime*2.5f);yield return null;}
        }
    }
}
