using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
namespace CulturalRoaming
{
    /// <summary>Greets the player, leads along the stairs and explains the rules at centre stage.</summary>
    public sealed class ArenaGuideNpc : MonoBehaviour
    {
        public Animator animator;
        public float greetingDistance=3.8f;
        public float greetingSeconds=2f;
        enum Phase { Waiting, Greeting, Leading, AwaitingPlayer, Explaining, Returning, Done }
        Phase phase;CulturalRoamingModule module;ArenaDuel duel;
        Vector3 home;Quaternion homeRotation;Vector3[] route;int waypoint;float greetingUntil;bool moving;
        Transform arena;Terrain ground;Material panelMaterial,textMaterial;GameObject panel,hint;TMP_Text hintText;
        static readonly Vector3 Centre=new Vector3(547.3f,6.37f,-36.5f);
        public bool IsOpen=>panel&&panel.activeSelf;
        public bool IsWalking=>moving;
        public string Stage=>phase.ToString();
        void Start()
        {
            home=transform.position;homeRotation=transform.rotation;module=FindObjectOfType<CulturalRoamingModule>();duel=FindObjectOfType<ArenaDuel>();ground=Terrain.activeTerrains.FirstOrDefault(t=>t.name=="Editable Mountain Terrain");
            var stage=GameObject.Find("Ancient Chinese Arena");arena=stage?stage.transform:null;
            // Keep the guide on the front stairs, leaving the middle clear even during the greeting.
            const float guideLane = -35.18f;
            if (arena && ground)
            {
                home.z = guideLane;
                home.y = ground.SampleHeight(home) + ground.transform.position.y + .015f;
                transform.position = home;
            }
            route=new[]{new Vector3(535.6f,0,home.z),new Vector3(540f,0,home.z),new Vector3(543.5f,0,home.z),new Vector3(545.3f,0,-37.2f)};
            if(!module){enabled=false;return;}BuildPanel();
            hint=new GameObject("Arena guide follow prompt",typeof(RectTransform),typeof(Canvas));var r=(RectTransform)hint.transform;r.SetParent(module.origin.Camera.transform,false);r.localPosition=new Vector3(0,.32f,1.3f);r.localScale=Vector3.one*.001f;r.sizeDelta=new Vector2(760,85);var canvas=hint.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=module.origin.Camera;
            hintText=Label(r,"Follow me up the stairs to the centre of the arena.",Vector2.zero,r.sizeDelta,24,new Color(1,.85f,.48f));hint.SetActive(false);
        }
        void Update()
        {
            if(!module||!module.InChinese||module.IsTravelling){Close();if(hint)hint.SetActive(false);ResetHome();return;}
            var player=module.origin.Camera.transform.position;
            bool fighting=duel&&(duel.Active||duel.Resetting);
            if(fighting&&phase!=Phase.Returning&&phase!=Phase.Done&&phase!=Phase.Waiting)BeginReturn();
            var body=GetComponent<Collider>();if(body)body.enabled=!fighting;
            if(phase==Phase.Waiting&&!fighting&&FlatDistance(player,home)<=greetingDistance&&!(module.ChineseGuide&&module.ChineseGuide.IsOpen)){
                phase=Phase.Greeting;greetingUntil=Time.time+greetingSeconds;Face(player);animator.CrossFadeInFixedTime("Greet",.15f);hint.SetActive(true);hintText.text="Welcome, traveller. Follow me to the arena.";
            }
            else if(phase==Phase.Greeting){Face(player);if(Time.time>=greetingUntil){phase=Phase.Leading;waypoint=0;hintText.text="Follow me up the stairs to the centre of the arena.";}}
            else if(phase==Phase.Leading){
                if(FlatDistance(player,transform.position)>12f){BeginReturn();return;}
                if(FlatDistance(player,transform.position)>4f){SetMoving(false);Face(player);hintText.text="I'll wait here. Come closer to follow me.";}
                else{hintText.text="Follow me up the stairs to the centre of the arena.";if(WalkTo(route[waypoint])){waypoint++;if(waypoint==route.Length){phase=Phase.AwaitingPlayer;SetMoving(false);}}}
            }
            else if(phase==Phase.AwaitingPlayer){Face(player);hintText.text="Come to the centre of the arena to hear the rules.";if(FlatDistance(player,Centre)<=2.4f&&player.y>=7f){phase=Phase.Explaining;hint.SetActive(false);Open();}else if(FlatDistance(player,transform.position)>12f)BeginReturn();}
            else if(phase==Phase.Explaining){Face(player);if(FlatDistance(player,Centre)>5f)Close();}
            else if(phase==Phase.Returning){if(waypoint>=0){if(WalkTo(route[waypoint]))waypoint--;}else if(WalkTo(home)){SetMoving(false);transform.rotation=homeRotation;phase=Phase.Done;}}
            else if(phase==Phase.Done&&FlatDistance(player,home)>16f&&!fighting)phase=Phase.Waiting;
            if(IsOpen&&Keyboard.current!=null&&(Keyboard.current.enterKey.wasPressedThisFrame||Keyboard.current.escapeKey.wasPressedThisFrame))Close();
        }
        static float FlatDistance(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
        void Face(Vector3 target){var d=Vector3.ProjectOnPlane(target-transform.position,Vector3.up);if(d.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(d),150*Time.deltaTime);}
        void SetMoving(bool value){if(value==moving)return;moving=value;if(animator)animator.CrossFadeInFixedTime(value?"Walk":"Idle",.18f);}
        bool WalkTo(Vector3 target)
        {
            SetMoving(true);Face(target);var next=Vector3.MoveTowards(transform.position,new Vector3(target.x,transform.position.y,target.z),1.05f*Time.deltaTime);
            float height=ground?ground.SampleHeight(next)+ground.transform.position.y:home.y;
            foreach(var hit in Physics.RaycastAll(next+Vector3.up*15f,Vector3.down,30f,~0,QueryTriggerInteraction.Ignore))if((arena&&hit.transform.IsChildOf(arena))||hit.collider.name=="Arena solid floor"||hit.collider.name=="Arena stair support")height=Mathf.Max(height,hit.point.y);
            next.y=height+.015f;transform.position=next;return FlatDistance(next,target)<.045f;
        }
        void BeginReturn(){if(panel)panel.SetActive(false);if(hint)hint.SetActive(false);phase=Phase.Returning;waypoint=Mathf.Clamp(waypoint-1,0,route.Length-1);SetMoving(false);}
        void ResetHome(){if(panel)panel.SetActive(false);phase=Phase.Waiting;moving=false;transform.SetPositionAndRotation(home,homeRotation);if(animator)animator.Play("Idle");}
        void Open(){if(panel)panel.SetActive(true);}
        public void Close(){if(!IsOpen)return;BeginReturn();}
        void BuildPanel()
        {
            panel=new GameObject("Fisherman - Arena Instructions",typeof(RectTransform),typeof(Canvas),typeof(TrackedDeviceGraphicRaycaster));var r=(RectTransform)panel.transform;r.SetParent(module.origin.Camera.transform,false);r.localPosition=new Vector3(0,.22f,1.3f);r.localScale=Vector3.one*.00115f;r.sizeDelta=new Vector2(760,620);var c=panel.GetComponent<Canvas>();c.renderMode=RenderMode.WorldSpace;c.worldCamera=module.origin.Camera;c.sortingOrder=350;
            var bg=panel.AddComponent<Image>();bg.color=new Color(.025f,.06f,.055f,.98f);bg.raycastTarget=false;
            Label(r,"ARENA KEEPER",new Vector2(0,265),new Vector2(700,48),30,new Color(.95f,.81f,.48f));
            var body=Label(r,"Welcome, traveller. Ready to challenge the Bronze Guardian?\n\n<b>1. ENTER & ARM YOURSELF</b>\nYou are now in the arena. Take the sword beside it when you are ready. Picking it up starts the duel immediately.\n\n<b>2. FIGHT FOR UP TO 60 SECONDS</b>\nSwing the sword through the guardian. Two brisk crossing diagonal slashes (an X) release sword Qi. Empty the guardian's energy or lead when time runs out.\n\n<b>3. STAY ALERT</b>\nDodge its punches and palm strikes. Three hits knock it down. Its moves change at 70% and 35% energy.\n\n<b>STAY INSIDE THE ARENA.</b> Leaving is a loss. Dropping the sword does not stop the duel. The sword returns to its rack automatically when the duel ends.\n\n<b>SIMULATOR:</b> Tap G to take/release the sword. Select a hand, move the mouse to swing; Ctrl + mouse rotates it.",new Vector2(0,0),new Vector2(690,455),21,new Color(.95f,.94f,.88f));body.alignment=TextAlignmentOptions.TopLeft;body.enableAutoSizing=true;body.fontSizeMin=18;
            var button=new GameObject("UNDERSTOOD",typeof(RectTransform),typeof(Image),typeof(Button),typeof(BoxCollider),typeof(XRSimpleInteractable));var br=(RectTransform)button.transform;br.SetParent(r,false);br.anchoredPosition=new Vector2(0,-263);br.sizeDelta=new Vector2(280,52);button.GetComponent<Image>().color=new Color(.14f,.33f,.25f);button.GetComponent<Button>().onClick.AddListener(Close);button.GetComponent<BoxCollider>().size=new Vector3(280,52,12);button.GetComponent<XRSimpleInteractable>().selectEntered.AddListener(_=>Close());Label(br,"UNDERSTOOD / BEGIN",Vector2.zero,new Vector2(280,52),20,Color.white);
            panelMaterial=new Material(Shader.Find("UI/Default"));panelMaterial.SetInt("unity_GUIZTestMode",(int)UnityEngine.Rendering.CompareFunction.Always);
            foreach(var image in panel.GetComponentsInChildren<Image>())image.material=panelMaterial;
            var labels=panel.GetComponentsInChildren<TMP_Text>();textMaterial=new Material(labels[0].fontSharedMaterial);textMaterial.SetFloat("_ZTestMode",(float)UnityEngine.Rendering.CompareFunction.Always);foreach(var label in labels)label.fontSharedMaterial=textMaterial;
            panel.SetActive(false);
        }
        static TMP_Text Label(Transform parent,string text,Vector2 position,Vector2 size,float font,Color color){var go=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchoredPosition=position;r.sizeDelta=size;var t=go.GetComponent<TextMeshProUGUI>();t.text=text;t.fontSize=font;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
        void OnDisable(){Close();}
        void OnDestroy(){Close();if(panel)Destroy(panel);if(hint)Destroy(hint);if(panelMaterial)Destroy(panelMaterial);if(textMaterial)Destroy(textMaterial);}
    }
}
