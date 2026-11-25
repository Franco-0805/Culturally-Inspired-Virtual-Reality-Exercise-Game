using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Animations;
using UnityEngine.Playables;
namespace CulturalRoaming {
 public class RestaurantFoodGuide : MonoBehaviour {
  public static RestaurantFoodGuide Instance {get; private set;}
  public Animator characterAnimator;
  public AnimationClip standing, salute, talk, talk1;
  public float greetingDistance=3f, speechSeconds=10f;
  static readonly string[] names={"240317_Gado Gado","SM_NasiLemak","roti canai","250331_Sotong Kangkung"};
  static readonly string[] lessons={
   "GADO-GADO\nAn Indonesian vegetable salad, commonly served with peanut sauce. It often includes vegetables, tofu or tempeh, and boiled egg.",
   "NASI LEMAK\nFragrant rice cooked with coconut milk and pandan. It is commonly served with sambal, cucumber, peanuts, anchovies and egg.",
   "ROTI CANAI\nA flaky, layered flatbread made from wheat flour, water and fat, often served with dhal or curry. Recipes vary.",
   "SOTONG KANGKUNG\nA dish of cuttlefish and water spinach, often dressed in a sweet and spicy sauce with crushed peanuts. Recipes vary."
  };
  enum State {Standing,Salute,Talk,Talk1}
  State state; PlayableGraph graph; AnimationClipPlayable playable; AnimationClip current;
  Camera view; CulturalRoamingModule module; Canvas bubble; TextMeshProUGUI text;
  int active=-1;float hideAt,stateStarted;bool greeted; bool pendingSpeech;
  void Awake(){Instance=this;}
  void Start(){
   module=FindObjectOfType<CulturalRoamingModule>();view=module&&module.origin?module.origin.Camera:Camera.main;
   if(characterAnimator){characterAnimator.applyRootMotion=false;characterAnimator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
    graph=PlayableGraph.Create("Restaurant guide animations");graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
    var output=AnimationPlayableOutput.Create(graph,"character",characterAnimator);
    if(standing){playable=AnimationClipPlayable.Create(graph,standing);playable.SetApplyFootIK(false);output.SetSourcePlayable(playable);current=standing;}
    graph.Play();
   }
   var canvasObj=new GameObject("Food Guide Speech",typeof(RectTransform),typeof(Canvas));
   canvasObj.transform.SetParent(transform,false);canvasObj.transform.localPosition=new Vector3(0,2.05f,0);canvasObj.transform.localScale=Vector3.one*.0015f;
   bubble=canvasObj.GetComponent<Canvas>();bubble.renderMode=RenderMode.WorldSpace;bubble.worldCamera=view;
   var rect=canvasObj.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(780,260);
   var panel=new GameObject("Panel",typeof(RectTransform),typeof(Image));panel.transform.SetParent(canvasObj.transform,false);
   panel.GetComponent<RectTransform>().sizeDelta=rect.sizeDelta;var image=panel.GetComponent<Image>();image.color=new Color(.035f,.12f,.13f,.95f);image.raycastTarget=false;
   var label=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));label.transform.SetParent(panel.transform,false);
   text=label.GetComponent<TextMeshProUGUI>();text.rectTransform.sizeDelta=new Vector2(720,220);text.fontSize=29;text.color=new Color(1,.94f,.79f);text.alignment=TextAlignmentOptions.Center;text.enableWordWrapping=true;text.raycastTarget=false;bubble.gameObject.SetActive(false);
  }
  void SetState(State next){
   state=next;stateStarted=Time.time;
   var c=next==State.Standing?standing:next==State.Salute?salute:next==State.Talk?talk:talk1;
   if(!graph.IsValid()||!c)return;
   var output=(AnimationPlayableOutput)graph.GetOutput(0);
   var previous=playable;playable=AnimationClipPlayable.Create(graph,c);playable.SetApplyFootIK(false);
   output.SetSourcePlayable(playable);if(previous.IsValid())graph.DestroyPlayable(previous);current=c;
  }
  public void PointAt(Transform food){
   if(!module||!module.InMalay||!food)return;
   int i=System.Array.FindIndex(names,n=>food.name==n||food.name.StartsWith(n+" - serving "));if(i<0)return;
   active=i;hideAt=Time.time+speechSeconds;if(text)text.text=lessons[i];if(bubble)bubble.gameObject.SetActive(true);
   if(state==State.Salute){pendingSpeech=true;return;}
   if(state!=State.Talk&&state!=State.Talk1)SetState(State.Talk);
  }
  void Update(){
   if(!module||!module.InMalay){if(bubble)bubble.gameObject.SetActive(false);active=-1;greeted=false;pendingSpeech=false;if(state!=State.Standing)SetState(State.Standing);return;}
   if(view){
    Vector3 delta=view.transform.position-transform.position;delta.y=0;
    if(delta.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),160f*Time.deltaTime);
    if(!greeted&&delta.sqrMagnitude<greetingDistance*greetingDistance){greeted=true;SetState(State.Salute);}
   }
   if(state==State.Salute&&Time.time-stateStarted >= (salute?salute.length:0)){
    if(pendingSpeech&&active>=0&&Time.time<hideAt){pendingSpeech=false;SetState(State.Talk);}else {pendingSpeech=false;SetState(State.Standing);}
   }
   if(active>=0&&Time.time>=hideAt){active=-1;pendingSpeech=false;if(bubble)bubble.gameObject.SetActive(false);if(state!=State.Salute)SetState(State.Standing);}
   else if(active>=0&&(state==State.Talk||state==State.Talk1)&&Time.time-stateStarted>=Mathf.Min(current?current.length:3f,3.5f))SetState(state==State.Talk?State.Talk1:State.Talk);
   if(playable.IsValid()&&current&&state!=State.Salute&&current.length>0&&playable.GetTime()>=current.length)playable.SetTime(playable.GetTime()%current.length);
   if(bubble&&bubble.gameObject.activeSelf&&view)bubble.transform.rotation=Quaternion.LookRotation(bubble.transform.position-view.transform.position,Vector3.up);
  }
  void OnDestroy(){if(graph.IsValid())graph.Destroy();if(Instance==this)Instance=null;}
 }
}
