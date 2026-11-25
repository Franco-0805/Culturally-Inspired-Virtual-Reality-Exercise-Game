using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FYP2.Hub;
using FYP2.LocalData;
using FYP2.Shared;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
namespace FYP2.Dragon
{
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
        public float Distance=>Mathf.Max(0,Vector3.Dot(boat.position-startPosition,Vector3.right));
        public int Position=>DragonRaceRules.Rank(Distance,rivalDistances);
        public DragonStage Stage=>DragonRaceRules.Stages[StageIndex];
        public float CrewBeatPhase=>(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice)?CurrentClock/BeatDuration:0;
        public bool AllowsPaddle=>Mode==DragonRaceMode.Rowing&&(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice);
        Canvas panel,hud;
        Transform page;
        TMP_Text hudStats,hudBeat,hudFeedback;
        AudioSource audioSource;AudioClip beatClip,hitClip;
        Vector3 startPosition,pausedVelocity;
        Quaternion startRotation;
        Vector3[] rivalStarts;
        readonly float[] rivalDistances=new float[5],rivalFinishTimes=new float[5];
        readonly HashSet<int> receivedBeats=new HashSet<int>();
        float pausedPracticeClock,nextHudStatsAt;
        float startedAt,practiceStartedAt,countdownStarted,lastFeedbackUntil,lastStrokeAt=-10;
        float[] previousTipHeights=new float[2],lastDrumHits={-10,-10};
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
            if(playerPaddle)playerPaddle.gameObject.SetActive(false);
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.spatialBlend=0;audioSource.volume=.33f;
            beatClip=DrumSound(110,.11f);hitClip=DrumSound(72,.27f);
            foreach(var paddle in paddles)paddle.StrokeStarted+=OnStroke;
            SessionLanguage.Changed+=RefreshLanguage;
            BuildHud();SelectStage(0);ShowSelection();
        }
        void OnDestroy(){foreach(var paddle in paddles)if(paddle)paddle.StrokeStarted-=OnStroke;SessionLanguage.Changed-=RefreshLanguage;if(beatClip)Destroy(beatClip);if(hitClip)Destroy(hitClip);}
        void Update()
        {
            if(!hud)return;
            foreach(var paddle in paddles)if(paddle){paddle.inputEnabled=AllowsPaddle;paddle.forceMultiplier=Phase==DragonRacePhase.Practice?0:1+(Combo>0?Mathf.Min(.7f,Combo*.035f):0);}
            bool menu=(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame);bool pressed;
            var input=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);if(input.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton,out pressed))menu|=pressed;
            if(menu&&!menuHeld){if(Phase==DragonRacePhase.Paused)Resume();else if(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice)Pause();}menuHeld=menu;
            if(Phase==DragonRacePhase.Countdown)
            {
                float remaining=3-(Time.unscaledTime-countdownStarted);hudBeat.text=remaining>0?Mathf.CeilToInt(remaining).ToString():"GO!";
                if(remaining<=0){Phase=DragonRacePhase.Racing;startedAt=Time.unscaledTime;boat.isKinematic=false;boat.constraints=RigidbodyConstraints.FreezeRotation|RigidbodyConstraints.FreezePositionZ;}
            }
            if(Phase==DragonRacePhase.Practice||Phase==DragonRacePhase.Racing)
            {
                float clock=Phase==DragonRacePhase.Racing?Time.unscaledTime-startedAt:Time.unscaledTime-practiceStartedAt;
                if(Phase==DragonRacePhase.Racing)Elapsed=clock;
                int beat=Mathf.FloorToInt(clock/BeatDuration);
                if(beat!=lastSoundBeat){lastSoundBeat=beat;audioSource.PlayOneShot(beatClip,.55f);}
                if(Mode==DragonRaceMode.Drumming)DetectDrumHits();
                if(Phase==DragonRacePhase.Racing)
                {
                    for(int missed=lastMissCheck+1;missed<(clock/BeatDuration-.30f);missed++)
                    {if(!receivedBeats.Contains(missed)){Misses++;Combo=0;if(Mode==DragonRaceMode.Drumming)Stamina=Mathf.Max(0,Stamina-5);}lastMissCheck=missed;}
                    if(Mode==DragonRaceMode.Drumming)Stamina=Mathf.Max(0,Stamina-Time.unscaledDeltaTime*1.5f);
                    for(int i=0;i<rivals.Length;i++)
                    {
                        float speed=Stage.opponentSpeed*(.80f+i*.085f)*(1+.055f*Mathf.Sin(clock*.48f+i*1.8f));
                        rivalDistances[i]=Mathf.Min(Stage.length,rivalDistances[i]+speed*Time.unscaledDeltaTime);
                        if(rivalDistances[i]>=Stage.length&&rivalFinishTimes[i]<=0)rivalFinishTimes[i]=clock;
                        rivals[i].position=rivalStarts[i]+Vector3.right*rivalDistances[i]+Vector3.up*(Mathf.Sin(clock*1.6f+i)*.025f);
                    }
                    if(Distance>=Stage.length)Finish(false);else if(clock>=240)Finish(true);
                }
                float progress=Mathf.Repeat(clock/BeatDuration,1);int expected=Mathf.RoundToInt(clock/BeatDuration);
                string hand=SessionLanguage.Text(expected%2==0?"LEFT":"RIGHT",expected%2==0?"左":"右");
                int cursor=Mathf.Clamp(Mathf.RoundToInt(progress*12),0,12);hudBeat.text="<mspace=0.6em>"+(Mode==DragonRaceMode.Drumming?hand.PadRight(5):SessionLanguage.Text("ROW  ","划桨  "))+" "+new string('─',cursor)+"●"+new string('─',12-cursor)+" │ "+Mathf.RoundToInt(Stage.bpm)+" BPM</mspace>";
                hudFeedback.text=Time.unscaledTime<lastFeedbackUntil?feedback:Phase==DragonRacePhase.Practice?SessionLanguage.Text("Practice freely, then START RACE.","先练习动作，再点击开始比赛。"):SessionLanguage.Text("Follow the drum. Smooth, steady movements.","跟随鼓点，动作平稳而有节奏。");
            }
            if(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice||Phase==DragonRacePhase.Countdown)
            {
                if(Time.unscaledTime>=nextHudStatsAt){nextHudStatsAt=Time.unscaledTime+.1f;
                hudStats.text=StageName()+"   "+SessionLanguage.Text("POSITION ","名次 ")+Position+" / 6\n"+Mathf.Min(Stage.length,Distance).ToString("0")+" / "+Stage.length+" m    "+boat.velocity.x.ToString("0.0")+" m/s    "+RaceResultUtility.FormatTime(Elapsed)+"    "+SessionLanguage.Text("COMBO ","连击 ")+Combo+(Mode==DragonRaceMode.Drumming?"    "+SessionLanguage.Text("CREW ","士气 ")+Mathf.RoundToInt(Stamina)+"%":"");}
            }
            if(Mode==DragonRaceMode.Drumming&&drum&&(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice))
            {FollowStick(leftStick,leftHand);FollowStick(rightStick,rightHand);}
        }
        void FixedUpdate()
        {
            if(Phase!=DragonRacePhase.Racing||!boat||boat.isKinematic)return;
            if(Mode==DragonRaceMode.Drumming){float target=.45f+Mathf.Clamp01(Stamina/100)*2.55f;var velocity=boat.velocity;velocity.x=Mathf.MoveTowards(velocity.x,target,Time.fixedDeltaTime*.6f);boat.velocity=velocity;}
            else if(boat.velocity.x>3.5f)boat.velocity=new Vector3(3.5f,boat.velocity.y,0);
        }
        float BeatDuration=>60/Stage.bpm;
        float CurrentClock=>Phase==DragonRacePhase.Racing?Time.unscaledTime-startedAt:Time.unscaledTime-practiceStartedAt;
        void OnStroke(float speed){if(AllowsPaddle&&Time.unscaledTime-lastStrokeAt>.32f){lastStrokeAt=Time.unscaledTime;RegisterAction(-1);}}
        void DetectDrumHits()
        {
            for(int i=0;i<2;i++)
            {
                var hand=i==0?leftHand:rightHand;if(!hand)continue;
                Vector3 tip=hand.position+hand.forward*.30f;float height=tip.y-drumTop.position.y;
                float radius=Vector3.ProjectOnPlane(tip-drumTop.position,Vector3.up).magnitude;
                if(height>.07f)tipReady[i]=true;
                if(tipReady[i]&&height<=.035f&&previousTipHeights[i]-height>Time.unscaledDeltaTime*.12f&&radius<.36f&&Time.unscaledTime-lastDrumHits[i]>.18f)
                {lastDrumHits[i]=Time.unscaledTime;tipReady[i]=false;RegisterAction(i);}
                previousTipHeights[i]=height;
            }
        }
        public RhythmGrade RegisterAction(int hand)
        {
            if(Phase!=DragonRacePhase.Racing&&Phase!=DragonRacePhase.Practice)return RhythmGrade.Miss;
            float clock=CurrentClock;int beat=Mathf.RoundToInt(clock/BeatDuration);
            var grade=DragonRaceRules.Grade(clock-beat*BeatDuration,BeatDuration);
            if(Mode==DragonRaceMode.Drumming&&hand!=beat%2)grade=RhythmGrade.Miss;
            if(receivedBeats.Contains(beat))return RhythmGrade.Miss;
            audioSource.PlayOneShot(hitClip,.8f);
            if(grade==RhythmGrade.Miss){Combo=0;feedback=SessionLanguage.Text(Mode==DragonRaceMode.Drumming?"Follow LEFT / RIGHT on the beat":"Pull the blade on the drum beat",Mode==DragonRaceMode.Drumming?"按鼓点左右交替敲击":"听到鼓点时向后划桨");}
            else
            {
                receivedBeats.Add(beat);Combo++;MaxCombo=Mathf.Max(MaxCombo,Combo);if(grade==RhythmGrade.Perfect)Perfects++;else Goods++;
                Stamina=Mathf.Min(100,Stamina+(grade==RhythmGrade.Perfect?13:9));
                feedback=SessionLanguage.Text(grade==RhythmGrade.Perfect?"PERFECT!":"GOOD!",grade==RhythmGrade.Perfect?"节奏完美！":"跟上节奏了！");
                InputDevices.GetDeviceAtXRNode(hand==0?XRNode.LeftHand:XRNode.RightHand).SendHapticImpulse(0,.24f,.055f);
            }
            lastFeedbackUntil=Time.unscaledTime+.7f;return grade;
        }
        void LateUpdate()
        {
            if(playerPaddle&&rightHand&&Mode==DragonRaceMode.Rowing&&(Phase==DragonRacePhase.Racing||Phase==DragonRacePhase.Practice||Phase==DragonRacePhase.Countdown))
                playerPaddle.SetPositionAndRotation(rightHand.TransformPoint(new Vector3(.06f,-.04f,.12f)),rightHand.rotation*Quaternion.Euler(0,0,-12));
        }
        static void FollowStick(Transform stick,Transform hand){if(stick&&hand)stick.SetPositionAndRotation(hand.position+hand.forward*.15f,hand.rotation*Quaternion.Euler(90,0,0));}
        public void SelectStage(int index)
        {
            StageIndex=Mathf.Clamp(index,0,DragonRaceRules.UnlockedStage());
            for(int i=0;i<stageLandmarks.Length;i++)if(stageLandmarks[i])stageLandmarks[i].SetActive(i==StageIndex);
            if(finishGate)finishGate.position=new Vector3(startPosition.x+Stage.length,finishGate.position.y,startPosition.z);
        }
        public void SelectMode(DragonRaceMode mode){Mode=mode;ShowSelection();}
        public void OnBoarded(){if(Phase==DragonRacePhase.Selection)ShowTutorial();}
        public void ShowTutorial()
        {
            Page(SessionLanguage.Text("YOUR ROLE IN THE CREW","你的龙舟任务"));
            Text("Instructions",Mode==DragonRaceMode.Rowing?
                SessionLanguage.Text("The paddle is equipped to your right hand. Dip its blade into the water, then pull backward on each drum beat.\\nSmooth strokes and good timing build a combo and increase speed.","船桨会装备到右手。将桨叶放入水中，跟随鼓点向后划。\\n平稳划桨与准确节奏可增加连击和船速。"):
                SessionLanguage.Text("Use both controllers as drumsticks.\\nRaise a stick and strike DOWN onto the drum. Follow LEFT / RIGHT on each beat to maintain crew stamina and speed.","双手柄化作鼓槌。\\n抬起鼓槌并向下击中鼓面，跟随鼓点左右交替，维持队员士气和船速。"),new Vector2(0,90),new Vector2(900,260),34);
            Text("Goal",SessionLanguage.Text("Six boats · top three unlock the next river.\\nComfortable seated play. Keep your movements within reach.","六艘船同场竞渡，前三名解锁下一站。\\n建议坐姿体验，动作保持在舒适可及范围。"),new Vector2(0,-100),new Vector2(900,110),28);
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
            bool drumming=Mode==DragonRaceMode.Drumming;boat.drag=drumming?.08f:.55f;drum.gameObject.SetActive(drumming);leftStick.gameObject.SetActive(drumming);rightStick.gameObject.SetActive(drumming);
            if(playerPaddle)playerPaddle.gameObject.SetActive(!drumming);
            prize.SetActive(false);Array.Clear(tipReady,0,tipReady.Length);
        }
        public void BeginPractice()
        {
            SeatAndPrepare();ResetCounters();practiceStartedAt=Time.unscaledTime;Phase=DragonRacePhase.Practice;ClosePanel();hud.gameObject.SetActive(true);
            var practice=Button("Begin race from practice",SessionLanguage.Text("START RACE","开始比赛"),new Vector2(0,-140),new Vector2(350,56),StartRace,true,hud.transform);
            practice.name="Practice start";
        }
        void ResetCounters()
        {
            Combo=MaxCombo=Perfects=Goods=Misses=0;Elapsed=0;Stamina=80;receivedBeats.Clear();lastSoundBeat=lastMissCheck=-1;lastStrokeAt=-10;saveDelivered=false;
            for(int i=0;i<5;i++){rivalDistances[i]=rivalFinishTimes[i]=0;rivals[i].position=rivalStarts[i];}raceId=Guid.NewGuid().ToString("N");try{ownerId=LocalGameDatabase.ActiveProfile.id;}catch(Exception){ownerId=null;}
        }
        public void StartRace()
        {
            if(Phase==DragonRacePhase.Countdown||Phase==DragonRacePhase.Racing)return;
            SeatAndPrepare();ResetCounters();ClosePanel();
            foreach(Transform t in hud.transform)if(t.name=="Practice start")Destroy(t.gameObject);
            Phase=DragonRacePhase.Countdown;countdownStarted=Time.unscaledTime;hud.gameObject.SetActive(true);
        }
        public void Pause()
        {
            if(Phase!=DragonRacePhase.Racing&&Phase!=DragonRacePhase.Practice)return;
            beforePause=Phase;if(Phase==DragonRacePhase.Practice)pausedPracticeClock=CurrentClock;Phase=DragonRacePhase.Paused;pausedVelocity=boat.velocity;boat.isKinematic=true;hud.gameObject.SetActive(false);
            Page(SessionLanguage.Text("REST A MOMENT","休息一下"));Text("Pause message",SessionLanguage.Text("The boat, rivals and race clock are paused.","船只、对手和计时都已暂停。"),new Vector2(0,80),new Vector2(900,180),36);
            Button("Resume",SessionLanguage.Text("RESUME","继续"),new Vector2(0,-100),new Vector2(900,65),Resume,true);
            Button("Retry",SessionLanguage.Text("RESTART THIS RACE","重新开始本场"),new Vector2(0,-195),new Vector2(900,65),()=>{Phase=DragonRacePhase.Results;StartRace();});
            Button("Park",SessionLanguage.Text("RETURN TO CULTURAL PARK","返回文化游园"),new Vector2(0,-290),new Vector2(900,65),SceneTravel.ReturnToHub);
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
            Phase=DragonRacePhase.Results;boat.isKinematic=true;hud.gameObject.SetActive(false);
            int rank=timedOut?6:1+rivalFinishTimes.Count(t=>t>0&&t<Elapsed);
            float accuracy=(Perfects+Goods)/(float)Mathf.Max(1,Perfects+Goods+Misses);
            int score=timedOut?Mathf.RoundToInt(accuracy*3000):Mathf.RoundToInt(accuracy*6000+(7-rank)*500+Mathf.Min(1000,MaxCombo*15));
            bool qualified=!timedOut&&rank<=3;string saveMessage=SessionLanguage.Text("Result saved locally.","成绩已保存到本地。");
            if(!saveDelivered)try
            {
                LocalGameDatabase.Save(new GameRecord{sessionId=raceId,profileId=ownerId,gameId="dragonboat",culture="Chinese",score=score,durationSeconds=Elapsed,completionRate=timedOut?Mathf.Clamp01(Distance/Stage.length):1,completedStages=timedOut?0:1,totalStages=1,
                    details=new JObject{{"stageIndex",StageIndex},{"river",Stage.english},{"mode",Mode.ToString()},{"rank",rank},{"trophy",timedOut?"PRACTICE COMPLETE":DragonRaceRules.Trophy(rank)},{"qualified",qualified},{"rhythmAccuracy",accuracy},{"perfects",Perfects},{"goods",Goods},{"misses",Misses},{"maxCombo",MaxCombo},{"championshipStages",5},{"timedOut",timedOut}}});saveDelivered=true;
            }
            catch(Exception){saveMessage=SessionLanguage.Text("Local saving failed. Your result is still shown.","本地保存失败，成绩仍然显示。");}
            Page(SessionLanguage.Text(timedOut?"TIME TO TRY AGAIN":"RACE COMPLETE",timedOut?"再试一次":"竞渡完成"));
            Text("Race result",StageName()+"\\n"+SessionLanguage.Text("POSITION ","名次 ")+rank+" / 6     "+RaceResultUtility.FormatTime(Elapsed)+"\\n"+SessionLanguage.Text("SCORE ","得分 ")+score+"    "+SessionLanguage.Text("RHYTHM ","节奏命中 ")+Mathf.RoundToInt(accuracy*100)+"%\\n"+DragonRaceRules.Trophy(rank)+"    "+SessionLanguage.Text("BEST COMBO ","最高连击 ")+MaxCombo,new Vector2(0,90),new Vector2(900,265),34);
            Text("Saved",saveMessage+"\\n"+(qualified?(saveDelivered?SessionLanguage.Text(StageIndex<4?"Next river unlocked!":"Championship complete! Try the other role.",StageIndex<4?"下一站已解锁！":"五站赛事已完成，也可挑战另一种角色。"):SessionLanguage.Text("Qualification earned; progress was not saved.","已获得晋级资格，但进度未保存。")):SessionLanguage.Text("Finish in the top three to unlock the next river.","获得前三名即可解锁下一站。")),new Vector2(0,-95),new Vector2(900,110),28);
            Button("Replay",SessionLanguage.Text("RETRY","重玩"),new Vector2(-300,-210),new Vector2(280,65),StartRace,true);
            var next=Button("Next stage",SessionLanguage.Text("NEXT RIVER","下一站"),new Vector2(0,-210),new Vector2(280,65),()=>{SelectStage(StageIndex+1);ShowTutorial();},true);next.interactable=qualified&&saveDelivered&&StageIndex<4;
            Button("Modes",SessionLanguage.Text("MODES & RIVERS","模式与赛站"),new Vector2(300,-210),new Vector2(280,65),ShowSelection);
            Button("Return",SessionLanguage.Text("RETURN TO CULTURAL PARK","返回文化游园"),new Vector2(0,-300),new Vector2(900,58),SceneTravel.ReturnToHub);
            if(rank<=3&&!timedOut){foreach(var r in prize.GetComponentsInChildren<Renderer>())if(trophyMaterials.Length>=rank)r.sharedMaterial=trophyMaterials[rank-1];prize.SetActive(true);prize.transform.SetPositionAndRotation(head.position+Vector3.right*2.1f+new Vector3(0,-.2f,1.1f),Quaternion.identity);}
        }
        public void ShowSelection()
        {
            Phase=DragonRacePhase.Selection;boat.isKinematic=true;if(hud)hud.gameObject.SetActive(false);if(prize)prize.SetActive(false);
            Page(SessionLanguage.Text("DRAGON BOAT CHAMPIONSHIP","龙舟巡回赛"));
            Button("Rowing mode",SessionLanguage.Text("ROWING · ","划桨 · ")+(Mode==DragonRaceMode.Rowing?"✓":"○"),new Vector2(-225,220),new Vector2(430,65),()=>SelectMode(DragonRaceMode.Rowing),Mode==DragonRaceMode.Rowing);
            Button("Drumming mode",SessionLanguage.Text("DRUMMING · ","击鼓 · ")+(Mode==DragonRaceMode.Drumming?"✓":"○"),new Vector2(225,220),new Vector2(430,65),()=>SelectMode(DragonRaceMode.Drumming),Mode==DragonRaceMode.Drumming);
            int unlocked=DragonRaceRules.UnlockedStage();
            for(int i=0;i<5;i++)
            {
                int index=i;var stage=DragonRaceRules.Stages[i];string name=(i+1)+"  "+SessionLanguage.Text(stage.english+" · "+stage.countryEn,stage.chinese+" · "+stage.countryZh);
                var button=Button("River "+i,name+(i>unlocked?SessionLanguage.Text("  LOCKED","  未解锁"):i==StageIndex?"  ✓":""),new Vector2(0,120-i*55),new Vector2(900,47),()=>{SelectStage(index);ShowSelection();},i==StageIndex);button.interactable=i<=unlocked;
            }
            Text("Race description",SessionLanguage.Text("Choose a role and river. Top three advance.\\nBest results are saved separately for each role.","选择角色与赛站，前三名晋级。\\n两种角色分别保留成绩，共享赛站解锁。"),new Vector2(0,-155),new Vector2(900,90),27);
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
            Text("Title",title,new Vector2(-60,340),new Vector2(800,100),44);
            var language=Button("Language",SessionLanguage.IsChinese?"EN":"中文",new Vector2(410,360),new Vector2(130,55),SessionLanguage.Toggle);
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
            GardenUI.Box("Background",hud.transform,Vector2.zero,new Vector2(1120,260),new Color(.02f,.06f,.07f,.63f));
            hudStats=Text("Live race stats","",new Vector2(0,65),new Vector2(1090,105),26,hud.transform);hudStats.enableWordWrapping=false;
            hudBeat=Text("Beat and expected hand","",new Vector2(0,-23),new Vector2(1000,65),40,hud.transform);hudBeat.color=GardenUI.Gold;hudBeat.enableWordWrapping=false;
            hudFeedback=Text("Rhythm feedback","",new Vector2(0,-86),new Vector2(1000,55),28,hud.transform);hudFeedback.enableWordWrapping=false;
            Button("Race pause","Ⅱ",new Vector2(510,-85),new Vector2(70,50),Pause,false,hud.transform);hud.gameObject.SetActive(false);
        }
        static AudioClip DrumSound(float frequency,float duration)
        {
            const int rate=22050;int samples=Mathf.RoundToInt(rate*duration);var data=new float[samples];var random=new System.Random(68);
            for(int i=0;i<samples;i++){float t=i/(float)rate;float envelope=Mathf.Exp(-t/duration*8);data[i]=(Mathf.Sin(2*Mathf.PI*frequency*t*(1-t*.9f))*.75f+((float)random.NextDouble()*2-1)*.12f)*envelope;}
            var clip=AudioClip.Create("Festival drum",samples,1,rate,false);clip.SetData(data,0);return clip;
        }
    }
}
