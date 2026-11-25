using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
namespace CulturalRoaming {
 public class CoastalAnimalMotion : MonoBehaviour {
  public Animator animator;
  public AnimationClip clip;
  public bool flying;
  public float radius=1f, speed=1f, phase;
  Vector3 center;
  PlayableGraph graph;
  Transform leftWing, rightWing;
  Quaternion leftRest, rightRest;
  Transform chickenHead, chickenSpine;
  Quaternion chickenHeadRest, chickenSpineRest;
  void Start() {
   center=transform.position;
   if(flying && animator) {
    foreach(var bone in animator.GetComponentsInChildren<Transform>(true)) { if(bone.name=="Bn-L-Wing-1") leftWing=bone; else if(bone.name=="Bn-R-Wing-1") rightWing=bone; }
    if(leftWing)leftRest=leftWing.localRotation; if(rightWing)rightRest=rightWing.localRotation;
   }
   if(!flying && animator) {
    foreach(var bone in animator.GetComponentsInChildren<Transform>(true)) { if(bone.name=="head")chickenHead=bone; else if(bone.name=="spine")chickenSpine=bone; }
    if(chickenHead)chickenHeadRest=chickenHead.localRotation; if(chickenSpine)chickenSpineRest=chickenSpine.localRotation;
   }
   if(animator && clip) {
    clip.wrapMode=WrapMode.Loop;
    graph=PlayableGraph.Create(name+" animation");
    var output=AnimationPlayableOutput.Create(graph,"animal",animator);
    var playable=AnimationClipPlayable.Create(graph,clip);
    playable.SetApplyFootIK(false); playable.SetDuration(double.PositiveInfinity);
    output.SetSourcePlayable(playable); graph.Play();
   }
  }
  void Update() {
   if(!flying)return;
   float a=Time.time*Mathf.Max(speed,5.5f)/Mathf.Max(radius,.1f)+phase;
   transform.position=center+new Vector3(Mathf.Cos(a)*radius, Mathf.Sin(a*1.7f)*.3f, Mathf.Sin(a)*radius);
   Vector3 direction=new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a));
   if(direction.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(direction);
  }
  void LateUpdate() {
   if(!flying) {
    float peck=(1f-Mathf.Cos(Time.time*5.5f+phase))*0.5f;
    if(chickenHead)chickenHead.localRotation=chickenHeadRest*Quaternion.Euler(24f*peck,0,0);
    if(chickenSpine)chickenSpine.localRotation=chickenSpineRest*Quaternion.Euler(8f*peck,0,0);
    return;
   }
   float flap=Mathf.Sin(Time.time*8.5f+phase)*32f;
   if(leftWing)leftWing.localRotation=leftRest*Quaternion.Euler(0,0,flap);
   if(rightWing)rightWing.localRotation=rightRest*Quaternion.Euler(0,0,-flap);
  }
  void OnDestroy(){if(graph.IsValid())graph.Destroy();}
 }
}
