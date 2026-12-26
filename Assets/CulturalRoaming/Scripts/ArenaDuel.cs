using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Transformers;
using Move = CulturalRoaming.GuardianMotion.Action;

namespace CulturalRoaming
{
    /// <summary>One-minute sword duel. Its health values are separate from Chinese Qi.</summary>
    public sealed class ArenaDuel : MonoBehaviour
    {
        enum Phase { Waiting, Fighting, Knockdown, Standing, Finished }
        enum RoundEnd { TimeUp, Escape, Knockout, TrackClosed }
        const float RoundLength=60f, MaxEnergy=100f, SwordDamage=12f, MonkDamage=10f;
        // Measured from the visible arena floor, excluding the tall banners and props.
        const float Left=539.50f, Right=555.22f, Back=-44.43f, Front=-28.71f, Floor=6.37f;
        const float ChaseSpeed=2.65f, AttackRange=1.02f, AttackStartRange=1.08f, ChaseResumeRange=1.17f, StrikeInterval=.65f;
        const float StrikeRadius=.085f, ContactTolerance=.025f;
        const float KnockbackDistance=.55f, KnockbackDuration=.42f;
        CulturalRoamingModule module; ArenaSwordInteraction sword; Transform monk;
        CapsuleCollider monkBody; Rigidbody monkRigidbody; Camera cameraView;
        Canvas panel, opponentPanel; RectTransform monkFill; TMP_Text title, details, opponentLabel;
        Phase phase; float elapsed, playerEnergy, monkEnergy, phaseUntil, nextAttack, attackImpactAt, nextSwordHit;
        int strikesSinceFall; bool enteredArena, escaped, attackPending;
        float staggerUntil, bladeCueAt;
        ArenaCombatFeedback feedback;
        BronzeGuardian guardian;
        float attackEndAt, knockbackRemaining, knockbackTime, knockbackProgress; Vector3 knockbackDirection; CharacterController playerController;
        Vector3 monkHome; Quaternion monkHomeRotation;
        public Vector3 MonkHome => monkHome;
        public bool Resetting {get;private set;}
        float finishedAt;
        public bool NearArena => cameraView && Vector3.ProjectOnPlane(cameraView.transform.position-new Vector3(547.36f,0,-36.57f),Vector3.up).magnitude<15f;
        bool monkReturning; Vector3 attackFacing;
        bool approaching; float attackStartedAt,attackDuration,previousStrikePhase;
        Vector3 previousLeftStrike,previousRightStrike;
        GuardianMotion.Action attackMove;
        static readonly Move[][] FormMoves={
            new[]{ Move.Mountain,Move.Palm,Move.Sweep,Move.Shift },
            new[]{ Move.Wind,Move.Cross,Move.Kick,Move.Palm,Move.Mountain,Move.Shift },
            new[]{ Move.Awakened,Move.Sweep,Move.Cross,Move.Wind,Move.Palm,Move.Mountain,Move.Kick,Move.Shift }
        };
        readonly Move[] sequence=new Move[8];
        const float StepDistance=.68f;
        float stepStarted, stepSeconds, nextEvade, cueReach;
        Vector3 stepOrigin,stepTravel,previousCue,previousHeading;
        bool cueSampled;
        readonly RaycastHit[] clearanceHits=new RaycastHit[24];
        public bool IsEvading {get;private set;}
        public int Evasions {get;private set;}
        int sequenceForm=-1,sequenceIndex;
        public bool ReadyForRound => (phase==Phase.Waiting || phase==Phase.Finished) && !Resetting && (!sword||!sword.IsReturning);
        public bool AttackTelegraph => Active && attackPending;
        public Vector3 AttackDirection => attackFacing;
        public float AttackImpactRemaining => Mathf.Max(0,attackImpactAt-Time.time);
        public float OpponentAttackReach => AttackStartRange;
        ArenaPlayerDefeat defeat;
        public bool PlayerDowned => defeat && defeat.IsDowned;
        bool chaseRequested; MonkHitFlash hitFlash; float chaseSpeed;
        public bool Active => phase==Phase.Fighting||phase==Phase.Knockdown||phase==Phase.Standing;
        public float PlayerEnergy => playerEnergy; public float MonkEnergy => monkEnergy; public float Elapsed => elapsed;
        public string Outcome { get; private set; }
        public bool EnteredArena => enteredArena;
        public int StrikesSinceFall => strikesSinceFall;
        public CapsuleCollider OpponentBody => monkBody;
        public bool BlocksHeldSword => Active && monkBody && monkBody.enabled;
        public bool CanPlayerAttack => Active && !escaped && !PlayerDowned && playerEnergy>0 && monkEnergy>0;
        public bool ReceiveSwordQiHit(){if(!CanPlayerAttack||phase!=Phase.Fighting)return false;DamageMonk(18f);RefreshPanel();return true;}
        public static void InstallArenaFloor(GameObject arena)
        {
            // The stage is an imported visual mesh without physical surfaces.
            if(!arena.GetComponentInChildren<Collider>())foreach(var f in arena.GetComponentsInChildren<MeshFilter>())if(f.sharedMesh){var c=f.gameObject.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;}
            // Solid top beneath the decorative stage mesh prevents the XR controller falling through gaps.
            var floorSupport=new GameObject("Arena solid floor");floorSupport.transform.position=new Vector3((Left+Right)*.5f,Floor-.12f,(Back+Front)*.5f);var floorBox=floorSupport.AddComponent<BoxCollider>();floorBox.size=new Vector3(Right-Left,.24f,Front-Back);
            // Bridge the 34.5 cm risers without raising the XR rig's step limit elsewhere.
            // The upper face starts inside the terrain and meets the solid deck at its lip.
            var foot = new Vector3(535.85f, 4.78f, (Back + Front) * .5f);
            var lip = new Vector3(Left, Floor + .025f, foot.z);
            var ramp = new GameObject("Arena stair support").AddComponent<BoxCollider>();
            ramp.transform.SetParent(floorSupport.transform, false);
            ramp.transform.rotation = Quaternion.FromToRotation(Vector3.right, lip - foot);
            ramp.size = new Vector3(Vector3.Distance(foot, lip), .16f, 3.62f);
            ramp.transform.position = (foot + lip) * .5f - ramp.transform.up * (ramp.size.y * .5f);
        }

        public void Initialize(CulturalRoamingModule owner,ArenaSwordInteraction weapon)
        {
            module=owner;sword=weapon;cameraView=owner.origin.Camera;playerController=owner.origin.GetComponent<CharacterController>();
            var go=GameObject.Find("1 (2)");
            var arena=GameObject.Find("Ancient Chinese Arena");
            if(!go||!sword||!sword.Grab||!sword.Blade||!arena) { Debug.LogWarning("Arena duel is missing its opponent, arena or sword."); enabled=false;return; }
            monk=go.transform;monkHome=monk.position;monkHomeRotation=monk.rotation;hitFlash=go.GetComponent<MonkHitFlash>();if(!hitFlash)hitFlash=go.AddComponent<MonkHitFlash>();
            foreach (var importedAnimator in go.GetComponentsInChildren<Animator>(true))
            {
                importedAnimator.applyRootMotion = false;
                importedAnimator.enabled = false;
            }
            guardian = go.AddComponent<BronzeGuardian>();
            guardian.Initialize(this,arena.transform);
            guardian.Motion.PoseSampled+=ProcessOpponentStrike;
            InstallArenaFloor(arena);
            monkRigidbody=go.GetComponent<Rigidbody>();if(!monkRigidbody)monkRigidbody=go.AddComponent<Rigidbody>();monkRigidbody.isKinematic=true;monkRigidbody.useGravity=false;monkRigidbody.interpolation=RigidbodyInterpolation.Interpolate;
            var collision=new GameObject("Monk collision body");collision.transform.SetParent(monk,false);var scale=monk.lossyScale;
            collision.transform.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(scale.x)),1/Mathf.Max(.001f,Mathf.Abs(scale.y)),1/Mathf.Max(.001f,Mathf.Abs(scale.z)));
            collision.transform.localPosition=new Vector3(0,.9f/Mathf.Max(.001f,Mathf.Abs(scale.y)),0);
            monkBody=collision.AddComponent<CapsuleCollider>();monkBody.radius=.50f;monkBody.height=2f;monkBody.isTrigger=false;
            monkRigidbody.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            if(playerController){playerController.detectCollisions=true;Physics.IgnoreCollision(playerController,monkBody,false);}
            gameObject.AddComponent<ArenaPlayerContact>().Initialize(owner,monk,monkBody);
            defeat=gameObject.AddComponent<ArenaPlayerDefeat>();defeat.Initialize(owner);
            // Prevent the held sword's broad pickup collider physically pushing the opponent; hits use its blade below.
            foreach(var c in sword.Grab.colliders)if(c)Physics.IgnoreCollision(c,monkBody,true);
            playerEnergy=monkEnergy=MaxEnergy;phase=Phase.Waiting;BuildPanel();gameObject.AddComponent<SwordQiCombat>().Initialize(owner,this,sword);feedback=gameObject.AddComponent<ArenaCombatFeedback>();
            feedback.Initialize(owner,this);
            sword.Grab.addDefaultGrabTransformers=false;
            var grabPose=sword.Grab.gameObject.AddComponent<XRGeneralGrabTransformer>();
            sword.Grab.AddSingleGrabTransformer(grabPose);
            var bladeContact=sword.Grab.gameObject.AddComponent<ArenaBladeContact>();
            bladeContact.Initialize(this,sword.Grab,sword.Blade);
            cueReach=Vector3.Distance(sword.Grab.attachTransform.position,sword.Blade.bounds.center);
            sword.Grab.AddSingleGrabTransformer(bladeContact);
            sword.Grab.selectEntered.AddListener(SwordPickedUp);
        }
        void SwordPickedUp(SelectEnterEventArgs args)
        {
            cueSampled=false;
            if(!module||!module.ChineseTasksActive||module.IsTravelling||!ReadyForRound)return;
            guardian.Awaken();
            sequenceForm=-1;sequenceIndex=0;
            Evasions=0;IsEvading=false;cueSampled=false;nextEvade=Time.time+.35f;
            phase=Phase.Fighting;elapsed=0;playerEnergy=monkEnergy=MaxEnergy;strikesSinceFall=0;enteredArena=IsOnStage();
            Resetting=false;approaching=true;chaseSpeed=0;nextSwordHit=0;bladeCueAt=0;staggerUntil=0;escaped=false;attackPending=false;attackEndAt=0;knockbackRemaining=0;nextAttack=Time.time+.16f;Outcome=null;panel.gameObject.SetActive(true);RefreshPanel();
        }
        bool IsOnStage()
        {
            if(!cameraView)return false;var p=cameraView.transform.position;
            return p.x>=Left&&p.x<=Right&&p.z>=Back&&p.z<=Front&&p.y>=Floor+.45f&&p.y<=Floor+3.2f;
        }
        void Update()
        {
            chaseRequested=false;
            if(!module||!module.ChineseTasksActive||module.IsTravelling)
            {
                if(Active)Finish(RoundEnd.TrackClosed);
                else if(PlayerDowned)defeat.Cancel();
                if(panel)panel.gameObject.SetActive(false);if(opponentPanel)opponentPanel.gameObject.SetActive(false);return;
            }
            if(knockbackRemaining>0)ApplyKnockback();
            if(!Active)
            {
                bool show=phase==Phase.Finished&&NearArena&&Time.time<finishedAt+4f;
                if(panel)panel.gameObject.SetActive(show);
                if(show)RefreshPanel();
                return;
            }
            elapsed+=Time.deltaTime;
            if(!PlayerDowned){if(IsOnStage())enteredArena=true;else if(enteredArena)escaped=true;}
            if(escaped){Finish(RoundEnd.Escape);return;}
            if(elapsed>=RoundLength){Finish(RoundEnd.TimeUp);return;}
            if (phase == Phase.Knockdown)
            {
                if (Time.time >= phaseUntil)
                {
                    phase = Phase.Standing;
                    float recovery = GuardianMotion.RiseSeconds / guardian.Tempo;
                    phaseUntil = Time.time + recovery;
                    guardian.Motion.Play(GuardianMotion.Action.Rise,.10f,recovery);
                }
                RefreshPanel();
                return;
            }
            if (phase == Phase.Standing)
            {
                if (Time.time >= phaseUntil)
                {
                    phase = Phase.Fighting;
                    nextAttack = Time.time + .18f / guardian.Tempo;
                    guardian.Motion.Play(GuardianMotion.Action.Guard);
                }
                RefreshPanel();
                return;
            }
            if(Time.time<staggerUntil) { RefreshPanel(); return; }
            var player=cameraView.transform.position;var delta=Vector3.ProjectOnPlane(player-monk.position,Vector3.up);float distance=delta.magnitude;
            bool sameLevel=Mathf.Abs(player.y-(Floor+1.6f))<2f;
            if(IsEvading||TryEvade(player,delta,distance,sameLevel)){RefreshPanel();return;}
            if(Time.time>=attackEndAt && Time.time>=nextAttack && distance<=AttackStartRange && sameLevel && (delta.sqrMagnitude<.001f||Vector3.Dot(monk.forward,delta.normalized)>.95f)){
                attackFacing = Vector3.ProjectOnPlane(monk.forward, Vector3.up).normalized;
                var move=NextAttack(guardian.CurrentForm);
                var timing=GuardianMotion.Timing(move);
                float duration=timing.seconds/guardian.Tempo;
                guardian.Motion.Play(move,.12f,duration,true);
                attackMove=move;attackStartedAt=Time.time;attackDuration=duration;previousStrikePhase=0;
                previousLeftStrike=guardian.Motion.StrikeCenter(true);previousRightStrike=guardian.Motion.StrikeCenter(false);
                approaching=false;chaseSpeed=0;attackPending = true;
                attackImpactAt = Time.time + duration * timing.first.peak;
                attackEndAt = Time.time + duration;
                nextAttack = attackEndAt + .085f / guardian.Tempo;
            }
            if (Time.time >= attackEndAt)
            {
                approaching=WantsToApproach(distance,approaching);
                // Re-engage after a short guard beat if the opponent stopped just outside reach.
                if(!approaching && distance>AttackStartRange && Time.time>nextAttack+.06f)approaching=true;
                chaseRequested = approaching;
                guardian.Motion.Play(chaseRequested ? GuardianMotion.Action.Run : GuardianMotion.Action.Guard,
                    chaseRequested ? .24f : .20f);
            }
            RefreshPanel();
        }
        internal Move NextAttack(BronzeGuardian.Form form)
        {
            int index=(int)form;
            var choices=FormMoves[index];
            bool entering=sequenceForm!=index;
            if(entering||sequenceIndex==choices.Length)
            {
                // Shuffle the opening set too. Avoid a duplicate across phase changes.
                var last=sequenceIndex>0?sequence[sequenceIndex-1]:Move.Guard;
                Array.Copy(choices,sequence,choices.Length);
                for(int i=choices.Length-1;i>0;--i)
                {
                    int j=UnityEngine.Random.Range(0,i+1);
                    (sequence[i],sequence[j])=(sequence[j],sequence[i]);
                }
                if(sequence[0]==last)(sequence[0],sequence[1])=(sequence[1],sequence[0]);
                sequenceForm=index;sequenceIndex=0;
            }
            return sequence[sequenceIndex++];
        }
        bool TryEvade(Vector3 player, Vector3 towardPlayer, float distance, bool sameLevel)
        {
            // Read the controller and head in the same update. The constrained
            // prop may still be on its previous pose when locomotion runs.
            var heading=Vector3.ProjectOnPlane(cameraView.transform.forward,Vector3.up);
            if(!sword.Grab.isSelected||heading.sqrMagnitude<.04f||!sameLevel||distance>1.85f||knockbackRemaining>0||
                Vector3.Dot(monk.forward,towardPlayer)<distance*.38f)
            {
                cueSampled=false;
                return false;
            }
            var grip=sword.Grab.interactorsSelecting[0].GetAttachTransform(sword.Grab);
            if(!grip){cueSampled=false;return false;}
            Vector3 cue=grip.position+grip.forward*cueReach;
            Vector3 sample=cue-player;
            Vector3 change=sample-previousCue;
            bool independent=cueSampled && IndependentMotion(previousCue,sample,previousHeading,heading,Time.deltaTime);
            previousCue=sample;previousHeading=heading;cueSampled=true;
            if(!independent)return false;
            if(Time.time<nextEvade||(Time.time<attackEndAt&&!CanTrackAttack(Time.time)))return false;
            var offset=cue-monkBody.bounds.center;
            if(!IncomingGesture(offset,change,Time.deltaTime))return false;
            float side=Vector3.Dot(offset+change*(.1f/Time.deltaTime),monk.right);
            return BeginStep(side>0?-1:1);
        }

        internal static bool IndependentMotion(Vector3 before,Vector3 current,Vector3 oldHeading,Vector3 heading,float dt)
        {
            // Ignore rigid turns (including snap turn), and looking around
            // without moving the controller. The approach test still uses
            // actual world direction, independent of where the user looks.
            if(Vector3.Dot(oldHeading.normalized,heading.normalized)<.94f)return false;
            var relative=current-Quaternion.FromToRotation(oldHeading,heading)*before;
            return relative.sqrMagnitude>.5f*.5f*dt*dt;
        }

        internal static bool IncomingGesture(Vector3 offset,Vector3 change,float dt)
        {
            if(dt<.001f||dt>.1f||change.sqrMagnitude>.45f*.45f||Mathf.Abs(offset.y)>1.02f)return false;
            var velocity=change/dt;
            float speed=velocity.magnitude;
            if(speed<.85f||speed>13f)return false;
            float eta=-Vector3.Dot(offset,velocity)/(speed*speed);
            if(eta<=0||Vector3.Dot(offset,velocity)>-.5f)return false;
            return (offset+velocity*Mathf.Min(eta,.26f)).sqrMagnitude<.83f*.83f;
        }

        bool BeginStep(int side)
        {
            if(IsEvading||phase!=Phase.Fighting||Time.time<nextEvade||Time.time<staggerUntil||
                (Time.time<attackEndAt&&!CanTrackAttack(Time.time)))return false;
            stepOrigin=monkRigidbody.position;
            var travel=monk.right*(side*StepDistance);
            if(!StepClear(stepOrigin,travel))
            {
                side=-side;travel=-travel;
                if(!StepClear(stepOrigin,travel))return false;
            }
            stepTravel=travel;
            stepStarted=Time.time;
            stepSeconds=Mathf.Clamp(.48f/guardian.Tempo,.38f,.50f);
            nextEvade=stepStarted+3.6f/guardian.Tempo;
            attackPending=false;attackEndAt=0;chaseRequested=false;chaseSpeed=0;
            cueSampled=false;IsEvading=true;Evasions++;
            guardian.Motion.Play(side<0?Move.StepLeft:Move.StepRight,.065f,stepSeconds,true);
            return true;
        }

        bool StepClear(Vector3 from,Vector3 move)
        {
            var end=from+move;
            const float edge=.74f;
            if(end.x<Left+edge||end.x>Right-edge||end.z<Back+edge||end.z>Front-edge)return false;
            if(move.sqrMagnitude<.000001f)return true;
            int count=Physics.CapsuleCastNonAlloc(from+Vector3.up*.56f,from+Vector3.up*1.44f,.48f,
                move.normalized,clearanceHits,move.magnitude+.015f,~0,QueryTriggerInteraction.Ignore);
            if(count==clearanceHits.Length)return false;
            for(int i=0;i<count;i++)
            {
                var hit=clearanceHits[i];var c=hit.collider;
                if(!c||c.transform.IsChildOf(monk)||c.transform.IsChildOf(sword.Grab.transform)||c.GetComponentInParent<Canvas>())continue;
                if(hit.normal.y<.60f)return false;
            }
            return true;
        }

        void AdvanceStep()
        {
            // Same travel curve as guardian_evade.py. The actual collision
            // capsule moves throughout, with no invulnerable frames.
            float t=Mathf.Clamp01((Time.time-stepStarted)/stepSeconds);
            float fraction=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.035f,.825f,t));
            Vector3 target=stepOrigin+stepTravel*fraction;
            bool clear=StepClear(monkRigidbody.position,target-monkRigidbody.position);
            if(clear)monkRigidbody.MovePosition(target);
            if(clear&&t<1)return;
            IsEvading=false;approaching=true;
            nextAttack=Time.time+.045f;
            guardian.Motion.Play(Move.Guard,.09f);
        }

        internal static bool WantsToApproach(float distance,bool wasApproaching)
            =>distance>(wasApproaching?AttackRange:ChaseResumeRange);
        bool CanTrackAttack(float now)=>attackPending&&now<attackEndAt&&now-attackStartedAt<attackDuration*GuardianMotion.Timing(attackMove).commit;

        Quaternion AttackHeading(Quaternion current,Vector3 direction,float now,float deltaTime)
        {
            if(direction.sqrMagnitude<.001f)return current;
            bool preparing=CanTrackAttack(now);
            if(now<attackEndAt&&!preparing)return current;
            return Quaternion.RotateTowards(current,Quaternion.LookRotation(direction.normalized,Vector3.up),
                (preparing?145f:380f)*deltaTime);
        }

        // Called after GuardianMotion has sampled and blended the visible bones.
        // A timer/cone can telegraph a punch, but only a sampled limb can deal damage.
        void ProcessOpponentStrike()
        {
            if(!attackPending||phase!=Phase.Fighting||playerEnergy<=0||monkEnergy<=0||!guardian||!playerController)return;
            if(module&&(!module.ChineseTasksActive||module.IsTravelling)){attackPending=false;return;}
            var motion=guardian.Motion;
            if(motion.CurrentAction!=attackMove){attackPending=false;return;}
            float now=motion.NormalizedTime;
            var left=motion.StrikeCenter(true);var right=motion.StrikeCenter(false);
            var timing=GuardianMotion.Timing(attackMove);
            bool combo=timing.second.end>0;
            // The two parts of Cross have independent contact windows but a
            // single damage budget. A missed opener can still be followed up.
            if(StrikeConnects(timing.first,now,left,right)||(combo&&StrikeConnects(timing.second,now,left,right)))
            {
                attackPending=false;DamagePlayer(MonkDamage);RefreshPanel();
            }
            else if(combo&&now>=timing.first.end)attackImpactAt=attackStartedAt+attackDuration*timing.second.peak;
            previousStrikePhase=now;previousLeftStrike=left;previousRightStrike=right;
            if(now>=(combo?timing.second.end:timing.first.end))attackPending=false;
        }
        bool StrikeConnects(GuardianMotion.Strike strike,float now,Vector3 left,Vector3 right)
        {
            float from=Mathf.Max(previousStrikePhase,strike.start);
            float to=Mathf.Min(now,strike.end);
            if(to<from||now<=previousStrikePhase)return false;
            float a=Mathf.InverseLerp(previousStrikePhase,now,from),b=Mathf.InverseLerp(previousStrikePhase,now,to);
            if(strike.hand!=GuardianMotion.Hand.Right&&SweptHandTouchesPlayer(
                Vector3.Lerp(previousLeftStrike,left,a),Vector3.Lerp(previousLeftStrike,left,b),playerController))return true;
            return strike.hand!=GuardianMotion.Hand.Left&&SweptHandTouchesPlayer(
                Vector3.Lerp(previousRightStrike,right,a),Vector3.Lerp(previousRightStrike,right,b),playerController);
        }
        internal static bool SweptHandTouchesPlayer(Vector3 from,Vector3 to,CharacterController controller)
        {
            if(!controller||!controller.enabled)return false;
            var scale=controller.transform.lossyScale;
            float radius=controller.radius*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z));
            float half=Mathf.Max(0,controller.height*Mathf.Abs(scale.y)*.5f-radius);
            var center=controller.transform.TransformPoint(controller.center);
            var axis=controller.transform.up*half;
            float reach=radius+StrikeRadius+ContactTolerance;
            return SegmentDistanceSquared(from,to,center-axis,center+axis)<=reach*reach;
        }
        static float SegmentDistanceSquared(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            var u=b-a;var v=d-c;var w=a-c;
            float aa=Vector3.Dot(u,u),bb=Vector3.Dot(u,v),cc=Vector3.Dot(v,v),dd=Vector3.Dot(u,w),ee=Vector3.Dot(v,w);
            float s=0,t=0;
            if(aa<.0000001f)t=cc>0?Mathf.Clamp01(ee/cc):0;
            else if(cc<.0000001f)s=Mathf.Clamp01(-dd/aa);
            else
            {
                float denominator=aa*cc-bb*bb;
                s=denominator>.0000001f?Mathf.Clamp01((bb*ee-cc*dd)/denominator):0;
                t=(bb*s+ee)/cc;
                if(t<0){t=0;s=Mathf.Clamp01(-dd/aa);}
                else if(t>1){t=1;s=Mathf.Clamp01((bb-dd)/aa);}
            }
            return (w+s*u-t*v).sqrMagnitude;
        }
        void FixedUpdate()
        {
            if(!Active || playerEnergy<=0 || monkEnergy<=0 || !module || !module.ChineseTasksActive || module.IsTravelling || !monkRigidbody || !cameraView || escaped)return;
            if(IsEvading){AdvanceStep();return;}
            var delta=Vector3.ProjectOnPlane(cameraView.transform.position-monkRigidbody.position,Vector3.up);
            if(phase==Phase.Fighting&&delta.sqrMagnitude>.001f)
            {
                var turn=AttackHeading(monkRigidbody.rotation,delta,Time.time,Time.fixedDeltaTime);
                monkRigidbody.MoveRotation(turn);
                if(CanTrackAttack(Time.time))attackFacing=turn*Vector3.forward;
            }
            if(!chaseRequested || delta.magnitude<=AttackRange || phase!=Phase.Fighting){chaseSpeed=Mathf.MoveTowards(chaseSpeed,0,10f*Time.fixedDeltaTime);return;}
            const float acceleration = 13f;
            float remaining = Mathf.Max(0,delta.magnitude-AttackRange);
            float approachSpeed = Mathf.Min(ChaseSpeed*guardian.Tempo,Mathf.Sqrt(2*acceleration*remaining));
            approachSpeed *= Mathf.InverseLerp(.1f,.85f,Vector3.Dot(monk.forward,delta.normalized));
            chaseSpeed = Mathf.MoveTowards(chaseSpeed,approachSpeed,acceleration*Time.fixedDeltaTime);
            var distance = Mathf.Min(chaseSpeed*Time.fixedDeltaTime,remaining);
            var move=delta.normalized*distance;
            var target=monkRigidbody.position+move;
            target.x=Mathf.Clamp(target.x,Left+.4f,Right-.4f);target.z=Mathf.Clamp(target.z,Back+.4f,Front-.4f);target.y=Floor;
            move=target-monkRigidbody.position;distance=move.magnitude;
            if(distance<.0001f)return;
            var bottom=monkRigidbody.position+Vector3.up*.38f;var top=monkRigidbody.position+Vector3.up*1.42f;
            var hits=Physics.CapsuleCastAll(bottom,top,.32f,move/distance,distance+.02f,~0,QueryTriggerInteraction.Ignore);
            float allowed=distance;
            foreach(var hit in hits){
                if(!hit.collider || hit.collider.transform.IsChildOf(monk) || hit.collider.transform.IsChildOf(sword.Grab.transform) || hit.collider.GetComponentInParent<Canvas>())continue;
                // Ignore the walkable arena surface; still stop at real obstacles.
                if(Vector3.Dot(hit.normal,Vector3.up)>.6f)continue;
                allowed=Mathf.Min(allowed,Mathf.Max(0,hit.distance-.02f));
            }
            monkRigidbody.MovePosition(monkRigidbody.position+move.normalized*allowed);
        }
        internal void HeldBladeContact(Vector3 point, float speed, IXRSelectInteractor holder)
        {
            if (!CanPlayerAttack || speed < .16f) return;
            bool damaging = phase == Phase.Fighting && speed >= .35f && Time.time >= nextSwordHit;
            // A light tap may suppress another tap, but never a fresh legal strike.
            if (!damaging && Time.time < bladeCueAt) return;
            bladeCueAt = Time.time + .16f;
            feedback.PlayBladeContact(point, damaging);
            if (holder is XRBaseControllerInteractor controller && controller.xrController)
                controller.xrController.SendHapticImpulse(damaging ? .62f : .22f, damaging ? .085f : .040f);
            if (!damaging) return;
            nextSwordHit = Time.time + StrikeInterval;
            guardian.Motion.SetImpactDirection(monkBody.bounds.center-point);
            DamageMonk(SwordDamage);
            RefreshPanel();
        }

        void DamageMonk(float amount)
        {
            if(phase!=Phase.Fighting)return;
            IsEvading=false;cueSampled=false;
            if(hitFlash)hitFlash.Play();monkEnergy=Mathf.Max(0,monkEnergy-amount);strikesSinceFall++;
            guardian.Impact(monkEnergy);
            if (monkEnergy <= 0 || strikesSinceFall >= 3)
            {
                attackPending = false;
                attackEndAt = 0;
                float fall = GuardianMotion.FallSeconds / guardian.Tempo;
                guardian.Motion.Play(GuardianMotion.Action.Fall,.13f,fall,true);
                if (monkEnergy > 0)
                {
                    strikesSinceFall = 0;
                    phase = Phase.Knockdown;
                    phaseUntil = Time.time + fall;
                }
                else Finish(RoundEnd.Knockout);
            }
            else
            {
                attackPending=false;
                staggerUntil=Time.time+GuardianMotion.RecoilSeconds;
                attackEndAt=staggerUntil;
                nextAttack=staggerUntil+.065f/guardian.Tempo;
                chaseRequested=false;
                guardian.Motion.Play(GuardianMotion.Action.Recoil,.08f,GuardianMotion.RecoilSeconds,true);
            }
        }
        void DamagePlayer(float amount)
        {
            if(!Active||playerEnergy<=0)return;playerEnergy=Mathf.Max(0,playerEnergy-amount);
            var away=Vector3.ProjectOnPlane(cameraView.transform.position-monk.position,Vector3.up);
            if(away.sqrMagnitude<.001f)away=-monk.forward;knockbackDirection=away.normalized;knockbackRemaining=KnockbackDuration;knockbackTime=0;knockbackProgress=0;
            if(playerEnergy<=0)
            {
                guardian.Motion.Play(GuardianMotion.Action.Guard);
                Finish(RoundEnd.Knockout);
            }
        }
        void ApplyKnockback()
        {
            knockbackTime=Mathf.Min(KnockbackDuration,knockbackTime+Time.deltaTime);
            float t=knockbackTime/KnockbackDuration;
            // Fast initial impact, then a small damped return as the player regains balance.
            float progress=1f-Mathf.Exp(-5f*t)*Mathf.Cos(8f*t);
            if(t>=1f)progress=1f;
            var displacement=knockbackDirection*((progress-knockbackProgress)*KnockbackDistance);
            knockbackProgress=progress;
            if(enteredArena){var p=cameraView.transform.position;displacement.x=Mathf.Clamp(p.x+displacement.x,Left+.12f,Right-.12f)-p.x;displacement.z=Mathf.Clamp(p.z+displacement.z,Back+.12f,Front-.12f)-p.z;}
            if(playerController&&playerController.enabled)playerController.Move(displacement);else module.origin.transform.position+=displacement;
            knockbackRemaining=KnockbackDuration-knockbackTime;
        }
        void Finish(RoundEnd reason)
        {
            if(!Active)return;
            bool completed=reason==RoundEnd.TimeUp||reason==RoundEnd.Knockout;
            bool won=completed&&playerEnergy>monkEnergy;
            if(module&&module.ChineseScore)module.ChineseScore.DuelFinished(completed,won);
            IsEvading=false;cueSampled=false;
            phase=Phase.Finished;finishedAt=Time.time;
            attackPending=false;chaseRequested=false;chaseSpeed=0;attackEndAt=0;knockbackRemaining=0;
            Outcome=reason==RoundEnd.Escape?"ESCAPED — YOU LOSE":reason==RoundEnd.TrackClosed?"CHALLENGE ENDED":
                (reason==RoundEnd.TimeUp?"TIME UP":"KNOCKOUT")+(won?" — YOU WIN":" — YOU LOSE");
            // Detach before the fall disables interactors and records the resting hand poses.
            Resetting=true;
            sword.ReturnHome();
            if(reason==RoundEnd.Knockout&&playerEnergy<=0)defeat.Begin(Floor);
            monkReturning=true;
            StartCoroutine(ReturnMonkHome());
            StartCoroutine(UnlockAfterReset());
            RefreshPanel();
            if(panel)panel.gameObject.SetActive(reason!=RoundEnd.TrackClosed);
        }
        IEnumerator ReturnMonkHome()
        {
            var wait = new WaitForFixedUpdate();
            if (guardian.Motion.CurrentAction == GuardianMotion.Action.Fall ||
                guardian.Motion.CurrentAction == GuardianMotion.Action.Rise)
            {
                // Finish the current physical sequence instead of restarting midway from the floor.
                if (guardian.Motion.CurrentAction == GuardianMotion.Action.Fall)
                {
                    yield return new WaitForSeconds(guardian.Motion.RemainingSeconds);
                    guardian.Motion.Play(GuardianMotion.Action.Rise,.12f,GuardianMotion.RiseSeconds);
                }
                yield return new WaitForSeconds(guardian.Motion.RemainingSeconds);
            }

            guardian.Motion.Play(GuardianMotion.Action.Run,.22f);
            float returningSpeed = 0;
            const float acceleration = 7f;
            while (Vector3.Distance(monkRigidbody.position,monkHome) > .018f)
            {
                var delta = monkHome-monkRigidbody.position;
                var heading = Quaternion.LookRotation(delta,Vector3.up);
                monkRigidbody.MoveRotation(Quaternion.RotateTowards(monkRigidbody.rotation,heading,380f*Time.fixedDeltaTime));
                float targetSpeed = Mathf.Min(ChaseSpeed,Mathf.Sqrt(2*acceleration*delta.magnitude));
                returningSpeed = Mathf.MoveTowards(returningSpeed,targetSpeed,acceleration*Time.fixedDeltaTime);
                monkRigidbody.MovePosition(Vector3.MoveTowards(monkRigidbody.position,monkHome,returningSpeed*Time.fixedDeltaTime));
                yield return wait;
            }
            monkRigidbody.MovePosition(monkHome);
            guardian.Motion.Play(GuardianMotion.Action.Guard,.24f);
            while (Quaternion.Angle(monkRigidbody.rotation,monkHomeRotation) > .5f)
            {
                monkRigidbody.MoveRotation(Quaternion.RotateTowards(monkRigidbody.rotation,monkHomeRotation,185f*Time.fixedDeltaTime));
                yield return wait;
            }
            guardian.ReturnSalute();
            monkReturning=false;
        }
        IEnumerator UnlockAfterReset()
        {
            if(PlayerDowned)
            {
                yield return new WaitForSecondsRealtime(1.65f);
                if(PlayerDowned)defeat.Recover();
            }
            while(monkReturning||PlayerDowned||!sword.IsDocked)yield return null;
            Resetting=false;
            sword.SetAvailable(true);
            RefreshPanel();
        }
        void BuildPanel()
        {
            var root=new GameObject("Arena Duel HUD",typeof(RectTransform),typeof(Canvas),typeof(Image));panel=root.GetComponent<Canvas>();panel.renderMode=RenderMode.WorldSpace;panel.worldCamera=cameraView;panel.sortingOrder=210;
            var rect=(RectTransform)root.transform;rect.SetParent(cameraView.transform,false);rect.sizeDelta=new Vector2(420,84);rect.localScale=Vector3.one*.00115f;rect.localPosition=new Vector3(0,.20f,.72f);rect.localRotation=Quaternion.identity;
            var bg=root.GetComponent<Image>();bg.color=new Color(.025f,.065f,.06f,.90f);bg.raycastTarget=false;
            title=Text(rect,"Arena title",new Vector2(12,-8),new Vector2(396,28),21);title.enableAutoSizing=true;title.fontSizeMin=16;title.fontSizeMax=21;
            details=Text(rect,"Arena details",new Vector2(12,-42),new Vector2(396,36),17);details.enableWordWrapping=true;details.enableAutoSizing=true;details.fontSizeMin=14;details.fontSizeMax=17;
            root.SetActive(false);
            var overhead=new GameObject("Bronze Guardian overhead health",typeof(RectTransform),typeof(Canvas),typeof(Image));
            opponentPanel=overhead.GetComponent<Canvas>();opponentPanel.renderMode=RenderMode.WorldSpace;
            opponentPanel.worldCamera=cameraView;
            var overheadRect=(RectTransform)overhead.transform;overheadRect.SetParent(transform,false);
            overheadRect.sizeDelta=new Vector2(250,57);overheadRect.localScale=Vector3.one*.0035f;
            var background=overhead.GetComponent<Image>();background.color=new Color(.025f,.04f,.035f,.82f);background.raycastTarget=false;
            opponentLabel=Text(overheadRect,"Guardian energy label",new Vector2(10,-6),new Vector2(230,23),17);
            opponentLabel.alignment=TextAlignmentOptions.Center;
            monkFill=Bar(overheadRect,"Guardian energy",new Vector2(40,-39),new Color(.93f,.67f,.27f));
            overhead.SetActive(false);
        }
        static TMP_Text Text(RectTransform parent,string name,Vector2 pos,Vector2 size,int fontSize){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;var t=go.GetComponent<TextMeshProUGUI>();t.fontSize=fontSize;t.color=new Color(.96f,.95f,.88f);t.raycastTarget=false;t.enableWordWrapping=false;return t;}
        static RectTransform Bar(RectTransform parent,string name,Vector2 pos,Color color){var back=new GameObject(name+" background",typeof(RectTransform),typeof(Image));var r=(RectTransform)back.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,.5f);r.anchoredPosition=pos;r.sizeDelta=new Vector2(170,9);var bg=back.GetComponent<Image>();bg.color=new Color(.3f,.3f,.3f,.8f);bg.raycastTarget=false;var child=new GameObject(name,typeof(RectTransform),typeof(Image));var f=(RectTransform)child.transform;f.SetParent(r,false);f.anchorMin=f.anchorMax=new Vector2(0,.5f);f.pivot=new Vector2(0,.5f);f.anchoredPosition=Vector2.zero;f.sizeDelta=new Vector2(170,9);var image=child.GetComponent<Image>();image.color=color;image.raycastTarget=false;return f;}
        void RefreshPanel()
        {
            if(!panel)return;
            bool finished=phase==Phase.Finished;
            title.text=Outcome??$"ARENA DUEL   {Mathf.CeilToInt(Mathf.Max(0,RoundLength-elapsed)):00}s";
            details.gameObject.SetActive(finished);
            details.text=!finished?"":sword.IsReturning?"The sword is returning to its rack.":
                Resetting?"Sword returned. The arena is resetting.":"Sword returned. Take it to start another duel.";
            ((RectTransform)panel.transform).sizeDelta=finished?new Vector2(420,84):new Vector2(200,42);
            title.rectTransform.sizeDelta=new Vector2(finished?396:176,28);
            monkFill.sizeDelta=new Vector2(170*monkEnergy/MaxEnergy,9);opponentLabel.text=$"BRONZE GUARDIAN   {monkEnergy:0}";
        }
        void LateUpdate()
        {
            if(!panel||!cameraView)return;
            float depth=Mathf.Max(.6f,cameraView.nearClipPlane+.1f);float height=2f*depth*Mathf.Tan(cameraView.fieldOfView*Mathf.Deg2Rad*.5f);float width=height*cameraView.aspect;
            bool finished=phase==Phase.Finished;
            float scale=finished?Mathf.Min(height*.143f/84f,width*.58f/420f):Mathf.Min(height*.055f/42f,width*.24f/200f);
            var r=(RectTransform)panel.transform;r.localScale=Vector3.one*scale;
            r.localPosition=new Vector3(0,finished?height*.20f:height*.33f,depth);r.localRotation=Quaternion.identity;
        }
        internal void UpdateOpponentPanel()
        {
            if(!opponentPanel||!guardian)return;
            bool visible=Active&&module&&module.ChineseTasksActive&&!module.IsTravelling;
            opponentPanel.gameObject.SetActive(visible);
            if(!visible)return;
            // Follow the animated head even while kneeling, without inheriting its tilt or scale.
            var target=guardian.Motion.HeadPosition+Vector3.up*.51f;
            opponentPanel.transform.position=target;
            var forward=target-cameraView.transform.position;
            if(forward.sqrMagnitude>.001f)opponentPanel.transform.rotation=Quaternion.LookRotation(forward,Vector3.up);
        }
        void OnDisable()
        {
            StopAllCoroutines();IsEvading=false;cueSampled=false;
            attackPending=false;chaseRequested=false;chaseSpeed=0;knockbackRemaining=0;monkReturning=false;Resetting=false;
            if(module){phase=Phase.Waiting;Outcome=null;}
            if(sword)sword.RestoreHomeImmediately();
            if(monkRigidbody){monkRigidbody.position=monkHome;monkRigidbody.rotation=monkHomeRotation;}
            if(guardian&&guardian.Motion!=null)guardian.Motion.Play(GuardianMotion.Action.Guard,0,0,true);
            if(defeat)defeat.Cancel();
            if(panel)panel.gameObject.SetActive(false);if(opponentPanel)opponentPanel.gameObject.SetActive(false);
        }
        void OnEnable(){if(sword&&ReadyForRound)sword.SetAvailable(true);}
        void OnDestroy(){if(guardian&&guardian.Motion!=null)guardian.Motion.PoseSampled-=ProcessOpponentStrike;if(defeat)defeat.Cancel();if(sword&&sword.Grab)sword.Grab.selectEntered.RemoveListener(SwordPickedUp);if(panel)Destroy(panel.gameObject);if(opponentPanel)Destroy(opponentPanel.gameObject);}
    }
}
