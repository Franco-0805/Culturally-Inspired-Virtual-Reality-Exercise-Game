using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    /// <summary>One-minute sword duel. Its health values are separate from Chinese Qi.</summary>
    public sealed class ArenaDuel : MonoBehaviour
    {
        enum Phase { Waiting, Fighting, Knockdown, Standing, Finished }
        const float RoundLength=60f, MaxEnergy=100f, SwordDamage=12f, MonkDamage=10f;
        // Measured from the visible arena floor, excluding the tall banners and props.
        const float Left=539.50f, Right=555.22f, Back=-44.43f, Front=-28.71f, Floor=6.37f;
        const float ChaseSpeed=2.4f, AttackRange=2.25f, StrikeInterval=.65f;
        const float KnockbackDistance=.55f, KnockbackDuration=.42f;
        CulturalRoamingModule module; ArenaSwordInteraction sword; Animator animator; Transform monk;
        CapsuleCollider monkBody; Rigidbody monkRigidbody; Camera cameraView;
        Canvas panel; RectTransform playerFill, monkFill; TMP_Text title, details;
        Phase phase; float elapsed, playerEnergy, monkEnergy, phaseUntil, nextAttack, attackImpactAt, nextSwordHit;
        int strikesSinceFall; bool enteredArena, escaped, attackPending, wasBladeNear;
        Vector3 previousBladeCenter; bool bladeInitialized;
        float attackLength=3.53f, knockdownLength=2.4f, standLength=6.07f;
        float attackEndAt, knockbackRemaining, knockbackTime, knockbackProgress; Vector3 knockbackDirection; CharacterController playerController;
        Vector3 monkHome; Quaternion monkHomeRotation;
        public Vector3 MonkHome => monkHome;
        public bool Resetting {get;private set;}
        float finishedAt,retryUntil;
        public bool NearArena => cameraView && Vector3.ProjectOnPlane(cameraView.transform.position-new Vector3(547.36f,0,-36.57f),Vector3.up).magnitude<15f;
        public bool ShowRetryHint => phase==Phase.Finished&&!Resetting&&NearArena&&Time.time<retryUntil;
        bool monkReturning; Vector3 attackFacing;
        public bool ReadyForRound => phase==Phase.Waiting || (phase==Phase.Finished&&!Resetting);
        public bool AttackTelegraph => Active && attackPending;
        public Vector3 AttackDirection => attackFacing;
        public float AttackImpactRemaining => Mathf.Max(0,attackImpactAt-Time.time);
        public float OpponentAttackReach => AttackRange+.12f;
        ArenaPlayerDefeat defeat;
        public bool PlayerDowned => defeat && defeat.IsDowned;
        bool chaseRequested; MonkHitFlash hitFlash; float chaseSpeed;
        public bool Active => phase==Phase.Fighting||phase==Phase.Knockdown||phase==Phase.Standing;
        public float PlayerEnergy => playerEnergy; public float MonkEnergy => monkEnergy; public float Elapsed => elapsed;
        public string Outcome { get; private set; }
        public bool EnteredArena => enteredArena;
        public int StrikesSinceFall => strikesSinceFall;
        public Collider OpponentBody => monkBody;
        public bool CanPlayerAttack => Active && !escaped && !PlayerDowned && playerEnergy>0 && monkEnergy>0;
        public bool ReceiveSwordQiHit(){if(!CanPlayerAttack||phase!=Phase.Fighting)return false;DamageMonk(18f);RefreshPanel();return true;}
        public void Initialize(CulturalRoamingModule owner,ArenaSwordInteraction weapon)
        {
            module=owner;sword=weapon;cameraView=owner.origin.Camera;playerController=owner.origin.GetComponent<CharacterController>();
            var go=GameObject.Find("1 (2)");var controller=Resources.Load<RuntimeAnimatorController>("ArenaCombat/MonkCombat");
            var arena=GameObject.Find("Ancient Chinese Arena");
            if(!go||!controller||!sword||!sword.Grab||!sword.Blade||!arena) { Debug.LogWarning("Arena duel is missing its monk, animations, arena or sword."); enabled=false;return; }
            monk=go.transform;monkHome=monk.position;monkHomeRotation=monk.rotation;hitFlash=go.GetComponent<MonkHitFlash>();if(!hitFlash)hitFlash=go.AddComponent<MonkHitFlash>();animator=go.GetComponent<Animator>();if(!animator)animator=go.AddComponent<Animator>();
            animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            foreach(var c in controller.animationClips){if(c.name=="Attack")attackLength=c.length;else if(c.name=="Knockdown")knockdownLength=c.length;else if(c.name=="Stand")standLength=c.length;}
            // The stage is an imported visual mesh without physical surfaces.
            if(!arena.GetComponentInChildren<Collider>())foreach(var f in arena.GetComponentsInChildren<MeshFilter>())if(f.sharedMesh){var c=f.gameObject.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;}
            // Solid top beneath the decorative stage mesh prevents the XR controller falling through gaps.
            var floorSupport=new GameObject("Arena solid floor");floorSupport.transform.position=new Vector3((Left+Right)*.5f,Floor-.12f,(Back+Front)*.5f);var floorBox=floorSupport.AddComponent<BoxCollider>();floorBox.size=new Vector3(Right-Left,.24f,Front-Back);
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
            playerEnergy=monkEnergy=MaxEnergy;phase=Phase.Waiting;animator.Play("Idle",0,0);BuildPanel();gameObject.AddComponent<SwordQiCombat>().Initialize(owner,this,sword);gameObject.AddComponent<ArenaCombatFeedback>().Initialize(owner,this);sword.Grab.selectEntered.AddListener(SwordPickedUp);
        }
        void SwordPickedUp(SelectEnterEventArgs args)
        {
            if(!module||!module.ChineseTasksActive||module.IsTravelling||!ReadyForRound)return;
            phase=Phase.Fighting;elapsed=0;playerEnergy=monkEnergy=MaxEnergy;strikesSinceFall=0;enteredArena=IsOnStage();
            Resetting=false;chaseSpeed=0;nextSwordHit=0;wasBladeNear=false;escaped=false;bladeInitialized=false;attackPending=false;attackEndAt=0;knockbackRemaining=0;nextAttack=Time.time+.3f;Outcome=null;panel.gameObject.SetActive(true);RefreshPanel();
        }
        bool IsOnStage()
        {
            if(!cameraView)return false;var p=cameraView.transform.position;
            return p.x>=Left&&p.x<=Right&&p.z>=Back&&p.z<=Front&&p.y>=Floor+.45f&&p.y<=Floor+3.2f;
        }
        void Update()
        {
            chaseRequested=false;
            if(!module||!module.ChineseTasksActive||module.IsTravelling){if(Active)Finish("CHALLENGE ENDED");if(panel)panel.gameObject.SetActive(false);return;}
            if(knockbackRemaining>0)ApplyKnockback();
            if(!Active){if(panel)panel.gameObject.SetActive(phase==Phase.Finished&&NearArena&&Time.time<finishedAt+4f);return;}
            elapsed+=Time.deltaTime;
            if(!PlayerDowned){if(IsOnStage())enteredArena=true;else if(enteredArena)escaped=true;}
            if(escaped){Finish("ESCAPED — YOU LOSE");return;}
            if(elapsed>=RoundLength){Finish(!escaped && playerEnergy>monkEnergy && playerEnergy>0?"TIME UP — YOU WIN":"TIME UP — YOU LOSE");return;}
            if(escaped || playerEnergy<=0 || monkEnergy<=0){attackPending=false;RefreshPanel();return;}
            DetectSwordStrike();if(!Active)return;
            if(phase==Phase.Knockdown){if(Time.time>=phaseUntil){phase=Phase.Standing;phaseUntil=Time.time+standLength;animator.CrossFadeInFixedTime("Stand",.1f);}RefreshPanel();return;}
            if(phase==Phase.Standing){if(Time.time>=phaseUntil){phase=Phase.Fighting;nextAttack=Time.time+1f;animator.CrossFadeInFixedTime("Run",.12f);}RefreshPanel();return;}
            var player=cameraView.transform.position;var delta=Vector3.ProjectOnPlane(player-monk.position,Vector3.up);float distance=delta.magnitude;
            bool sameLevel=Mathf.Abs(player.y-(Floor+1.6f))<2f;
            if(attackPending && Time.time>=attackImpactAt){attackPending=false;var strikeDelta=Vector3.ProjectOnPlane(player-monkBody.bounds.center,Vector3.up);if(strikeDelta.magnitude<=OpponentAttackReach&&sameLevel&&(strikeDelta.sqrMagnitude<.001f||Vector3.Dot(attackFacing,strikeDelta.normalized)>.34f))DamagePlayer(MonkDamage);}
            if(!Active){RefreshPanel();return;}
            if(Time.time>=attackEndAt && Time.time>=nextAttack && distance<=AttackRange+.08f && sameLevel && (delta.sqrMagnitude<.001f||Vector3.Dot(monk.forward,delta.normalized)>.8f)){
                attackFacing=Vector3.ProjectOnPlane(monk.forward,Vector3.up).normalized;animator.speed=1f;animator.CrossFadeInFixedTime("Attack",.08f);attackPending=true;attackImpactAt=Time.time+attackLength*.45f;attackEndAt=Time.time+attackLength;nextAttack=attackEndAt+.35f;
            }
            if(Time.time>=attackEndAt && distance>AttackRange+.08f && delta.sqrMagnitude>.001f){
                chaseRequested=true;
                animator.speed=1f;if(!animator.GetCurrentAnimatorStateInfo(0).IsName("Run")&&!animator.IsInTransition(0))animator.CrossFadeInFixedTime("Run",.16f);
            } else if(Time.time>=attackEndAt && !attackPending && distance<=AttackRange+.08f && Time.time<nextAttack){
                animator.speed=1f;if(!animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")&&!animator.IsInTransition(0))animator.CrossFadeInFixedTime("Idle",.1f);
            }
            RefreshPanel();
        }
        void FixedUpdate()
        {
            if(!Active || playerEnergy<=0 || monkEnergy<=0 || !module || !module.ChineseTasksActive || module.IsTravelling || !monkRigidbody || !cameraView || escaped)return;
            var delta=Vector3.ProjectOnPlane(cameraView.transform.position-monkRigidbody.position,Vector3.up);
            if(phase==Phase.Fighting&&Time.time>=attackEndAt&&delta.sqrMagnitude>.001f)monkRigidbody.MoveRotation(Quaternion.RotateTowards(monkRigidbody.rotation,Quaternion.LookRotation(delta.normalized,Vector3.up),240f*Time.fixedDeltaTime));
            if(!chaseRequested || delta.magnitude<=AttackRange || phase!=Phase.Fighting){chaseSpeed=0;return;}
            chaseSpeed=Mathf.MoveTowards(chaseSpeed,ChaseSpeed,12f*Time.fixedDeltaTime);
            var distance=Mathf.Min(chaseSpeed*Time.fixedDeltaTime,Mathf.Max(0,delta.magnitude-AttackRange));
            var move=delta.normalized*distance;
            var target=monkRigidbody.position+move;
            target.x=Mathf.Clamp(target.x,Left+.4f,Right-.4f);target.z=Mathf.Clamp(target.z,Back+.4f,Front-.4f);target.y=Floor;
            move=target-monkRigidbody.position;distance=move.magnitude;
            if(distance<.0001f)return;
            var bottom=monkRigidbody.position+Vector3.up*.38f;var top=monkRigidbody.position+Vector3.up*1.42f;
            var hits=Physics.CapsuleCastAll(bottom,top,.32f,move/distance,distance+.02f,~0,QueryTriggerInteraction.Ignore);
            float allowed=distance;
            foreach(var hit in hits){
                if(!hit.collider || hit.collider.transform.IsChildOf(monk) || hit.collider.transform.IsChildOf(sword.Grab.transform))continue;
                // Ignore the walkable arena surface; still stop at real obstacles.
                if(Vector3.Dot(hit.normal,Vector3.up)>.6f)continue;
                allowed=Mathf.Min(allowed,Mathf.Max(0,hit.distance-.02f));
            }
            monkRigidbody.MovePosition(monkRigidbody.position+move.normalized*allowed);
        }
        void DetectSwordStrike()
        {
            if(!sword.Grab.isSelected||!sword.Blade){bladeInitialized=false;wasBladeNear=false;return;}
            var b=sword.Blade.bounds;var center=b.center;float speed=bladeInitialized?Vector3.Distance(center,previousBladeCenter)/Mathf.Max(Time.deltaTime,.0001f):0;
            var closest=monkBody.ClosestPoint(center);float radius=Mathf.Min(.65f,Mathf.Max(b.extents.x,b.extents.z));bool near=Vector3.Distance(center,closest)<=radius+.08f;
            if(bladeInitialized&&!near){var displacement=center-previousBladeCenter;float length=displacement.magnitude;if(length>.001f && monkBody.Raycast(new Ray(previousBladeCenter,displacement/length),out var hit,length))near=true;}
            if(phase==Phase.Fighting&&near&&!wasBladeNear&&speed>.35f&&Time.time>=nextSwordHit){nextSwordHit=Time.time+StrikeInterval;DamageMonk(SwordDamage);}
            previousBladeCenter=center;bladeInitialized=true;wasBladeNear=near;
        }
        void DamageMonk(float amount)
        {
            if(phase!=Phase.Fighting)return;if(hitFlash)hitFlash.Play();monkEnergy=Mathf.Max(0,monkEnergy-amount);strikesSinceFall++;
            if(monkEnergy<=0){attackPending=false;animator.speed=1f;animator.CrossFadeInFixedTime("Knockdown",.08f);return;}
            if(strikesSinceFall>=3){strikesSinceFall=0;phase=Phase.Knockdown;phaseUntil=Time.time+knockdownLength;attackPending=false;attackEndAt=0;animator.speed=1f;animator.CrossFadeInFixedTime("Knockdown",.08f);}
        }
        void DamagePlayer(float amount)
        {
            if(!Active||playerEnergy<=0)return;playerEnergy=Mathf.Max(0,playerEnergy-amount);
            var away=Vector3.ProjectOnPlane(cameraView.transform.position-monk.position,Vector3.up);
            if(away.sqrMagnitude<.001f)away=-monk.forward;knockbackDirection=away.normalized;knockbackRemaining=KnockbackDuration;knockbackTime=0;knockbackProgress=0;
            if(playerEnergy<=0){attackPending=false;chaseRequested=false;knockbackRemaining=0;animator.speed=1;animator.CrossFadeInFixedTime("Idle",.1f);sword.DropForDefeat();defeat.Begin(Floor);}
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
        void Finish(string message){if(phase==Phase.Finished)return;module.ChineseScore.DuelFinished(message.StartsWith("TIME UP"),message.Contains("YOU WIN"));phase=Phase.Finished;finishedAt=Time.time;retryUntil=0;Resetting=true;monkReturning=true;attackPending=false;chaseRequested=false;knockbackRemaining=0;Outcome=message;if(defeat)defeat.Recover();sword.SetAvailable(false);sword.ReturnHome();StartCoroutine(ReturnMonkHome());StartCoroutine(UnlockAfterReset());RefreshPanel();}
        IEnumerator ReturnMonkHome()
        {
            animator.speed=1;animator.CrossFadeInFixedTime("Run",.16f);
            var wait=new WaitForFixedUpdate();
            while(Vector3.Distance(monkRigidbody.position,monkHome)>.025f){
                var delta=monkHome-monkRigidbody.position;
                if(delta.sqrMagnitude>.001f)monkRigidbody.MoveRotation(Quaternion.RotateTowards(monkRigidbody.rotation,Quaternion.LookRotation(delta.normalized,Vector3.up),240f*Time.fixedDeltaTime));
                monkRigidbody.MovePosition(Vector3.MoveTowards(monkRigidbody.position,monkHome,ChaseSpeed*Time.fixedDeltaTime));yield return wait;
            }
            monkRigidbody.position=monkHome;monkRigidbody.rotation=monkHomeRotation;animator.CrossFadeInFixedTime("Idle",.16f);monkReturning=false;
        }
        IEnumerator UnlockAfterReset(){while(monkReturning||sword.IsReturning||PlayerDowned)yield return null;Resetting=false;retryUntil=Time.time+3f;sword.SetAvailable(true);}
        void BuildPanel()
        {
            var root=new GameObject("Arena Duel HUD",typeof(RectTransform),typeof(Canvas),typeof(Image));panel=root.GetComponent<Canvas>();panel.renderMode=RenderMode.WorldSpace;panel.worldCamera=cameraView;panel.sortingOrder=210;
            var rect=(RectTransform)root.transform;rect.SetParent(cameraView.transform,false);rect.sizeDelta=new Vector2(280,126);rect.localScale=Vector3.one*.00115f;rect.localPosition=new Vector3(-.45f,-.17f,.72f);rect.localRotation=Quaternion.identity;
            var bg=root.GetComponent<Image>();bg.color=new Color(.025f,.065f,.06f,.90f);bg.raycastTarget=false;
            title=Text(rect,"Arena title",new Vector2(12,-8),new Vector2(256,24),17);details=Text(rect,"Arena details",new Vector2(12,-35),new Vector2(256,78),15);
            playerFill=Bar(rect,"Player energy",new Vector2(95,-53),new Color(.32f,.8f,.55f));monkFill=Bar(rect,"Monk energy",new Vector2(95,-78),new Color(.93f,.56f,.25f));root.SetActive(false);
        }
        static TMP_Text Text(RectTransform parent,string name,Vector2 pos,Vector2 size,int fontSize){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;var t=go.GetComponent<TextMeshProUGUI>();t.fontSize=fontSize;t.color=new Color(.96f,.95f,.88f);t.raycastTarget=false;t.enableWordWrapping=false;return t;}
        static RectTransform Bar(RectTransform parent,string name,Vector2 pos,Color color){var back=new GameObject(name+" background",typeof(RectTransform),typeof(Image));var r=(RectTransform)back.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,.5f);r.anchoredPosition=pos;r.sizeDelta=new Vector2(170,9);var bg=back.GetComponent<Image>();bg.color=new Color(.3f,.3f,.3f,.8f);bg.raycastTarget=false;var child=new GameObject(name,typeof(RectTransform),typeof(Image));var f=(RectTransform)child.transform;f.SetParent(r,false);f.anchorMin=f.anchorMax=new Vector2(0,.5f);f.pivot=new Vector2(0,.5f);f.anchoredPosition=Vector2.zero;f.sizeDelta=new Vector2(170,9);var image=child.GetComponent<Image>();image.color=color;image.raycastTarget=false;return f;}
        void RefreshPanel(){if(!panel)return;title.text=Outcome??$"{(PlayerDowned ? "DEFEATED" : escaped ? "ESCAPED" : "ARENA DUEL")}   {Mathf.CeilToInt(Mathf.Max(0,RoundLength-elapsed)):00}s";details.text=$"YOU     {playerEnergy:0}\n\nMONK   {monkEnergy:0}";playerFill.sizeDelta=new Vector2(170*playerEnergy/MaxEnergy,9);monkFill.sizeDelta=new Vector2(170*monkEnergy/MaxEnergy,9);}
        void LateUpdate()
        {
            if(!panel||!cameraView)return;
            float depth=Mathf.Max(.6f,cameraView.nearClipPlane+.1f);float height=2f*depth*Mathf.Tan(cameraView.fieldOfView*Mathf.Deg2Rad*.5f);float width=height*cameraView.aspect;
            float scale=Mathf.Min(height*.21f/180f,width*.28f/270f);var r=(RectTransform)panel.transform;r.localScale=Vector3.one*scale;
            r.localPosition=new Vector3(-width*.5f+width*.025f+140*scale,-height*.5f+height*.065f+203*scale,depth);r.localRotation=Quaternion.identity;
        }
        void OnDestroy(){if(defeat)defeat.Cancel();if(sword&&sword.Grab)sword.Grab.selectEntered.RemoveListener(SwordPickedUp);if(panel)Destroy(panel.gameObject);}
    }
}
