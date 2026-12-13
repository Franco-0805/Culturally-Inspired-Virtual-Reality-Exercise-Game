using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
namespace CulturalRoaming
{
    /// <summary>One-time arrival instructions. Closing the introduction removes all guidance UI.</summary>
    public sealed class ChineseTrackGuidance : MonoBehaviour
    {
        CulturalRoamingModule module; GameObject root, panel; TMP_Text heading, body, pageLabel;
        int page; bool wasInside, intro;
        public bool IntroOpen => intro && panel && panel.activeSelf;
        public bool IsOpen => panel && panel.activeSelf;
        readonly string[] headings={"WELCOME TO THE MOUNTAIN TEMPLE","DAILY PRACTICE","THE ARENA & CONTROLS"};
        readonly string[] pages={
            "Begin with <b>10 Karma</b>. Karma is your score; Qi is your stamina. Your visit lasts <b>8 real minutes</b>, from 05:00 to 21:00. Staying idle for 20 seconds costs 2 Karma. Walk through the entrance archway to return to the lobby and see your results.\n\n<b>REFECTORY</b>\nAll food restores Qi. Grab a serving and hold it near your mouth briefly to eat.\n\nExplore the halls and point at the historical portraits to read their introductions.",
            "<b>MORNING DEVOTION   05:30–07:30</b>\n<b>EVENING DEVOTION     16:30–18:30</b>\n\nEach game-time window lasts <b>60 real seconds</b>. Visit the main devotional hall during these windows. Enter the glowing area behind the wooden-fish playing position with empty hands. Press A / P to begin. Squeeze both triggers for a demonstration. Face your palms together at chest height, bow, then straighten up. Repeat three times. B / Esc exits.\n\nAfter the bows, step forward to the altar, take the wooden mallet and strike the wooden fish. Each valid strike earns <b>Merit +1</b>. Each valid strike adds 1 Karma to your score.\n\n<b>Check the clock yourself.</b> No bells or pop-up reminders announce these sessions. Missing a session costs Karma.",
            "<b>ARENA CHALLENGE</b>\nTap grip (G) to take the sword and start a <b>60-second duel</b>. Tap again to release. Swing through the guardian for a melee hit, or draw X with two brisk crossing diagonal slashes to fire sword Qi. A red flash confirms a hit. Win by knockout or by leading at time-up.\n\nStay inside the arena. Leaving immediately ends the duel as a loss. Dropping the sword does not stop the timer. The sword returns to its rack automatically when the duel ends.\n\n<b>XR SIMULATOR</b>\nWASD: move  |  Space: right hand  |  Left Shift: left hand\nG: toggle sword grip  |  Left Ctrl + mouse: rotate hand\nMove the selected hand with the mouse to swing your sword."
        };
        public void Initialize(CulturalRoamingModule owner)
        {
            module=owner;root=new GameObject("Chinese Track Guidance",typeof(RectTransform),typeof(Canvas),typeof(TrackedDeviceGraphicRaycaster));
            var rect=(RectTransform)root.transform;rect.SetParent(owner.origin.Camera.transform,false);rect.localPosition=new Vector3(0,0,1.3f);rect.localScale=Vector3.one*.0015f;rect.sizeDelta=new Vector2(760,570);
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=owner.origin.Camera;canvas.sortingOrder=320;
            panel=Block(rect,"Guide panel",Vector2.zero,new Vector2(760,570),new Color(.025f,.065f,.055f,.98f)).gameObject;
            heading=Label(panel.transform,"Heading",new Vector2(0,235),new Vector2(690,50),29);heading.color=new Color(.94f,.81f,.48f);
            body=Label(panel.transform,"Instructions",new Vector2(0,10),new Vector2(680,370),22);body.alignment=TextAlignmentOptions.TopLeft;
            pageLabel=Label(panel.transform,"Page",new Vector2(0,-208),new Vector2(160,35),18);
            Button(panel.transform,"BACK",new Vector2(-245,-239),new Vector2(140,48),()=>{page=Mathf.Max(0,page-1);Refresh();});
            Button(panel.transform,"NEXT",new Vector2(245,-239),new Vector2(140,48),()=>{if(page<2){page++;Refresh();}else Close();});
            Button(panel.transform,"CLOSE / BEGIN",new Vector2(0,-239),new Vector2(210,48),Close);
            panel.SetActive(false);root.SetActive(false);
        }
        void Open(bool first){intro=first;page=0;panel.SetActive(true);Refresh();}
        void Refresh(){heading.text=headings[page];body.text=pages[page];pageLabel.text=$"{page+1} / 3";}
        public void Close(){intro=false;panel.SetActive(false);root.SetActive(false);}
        void Update()
        {
            bool inside=module&&module.InChinese&&!module.IsTravelling;
            if(!inside){if(root)root.SetActive(false);wasInside=false;intro=false;return;}
            if(!wasInside){wasInside=true;root.SetActive(true);Open(true);}
            if(Keyboard.current!=null){if(IsOpen&&(Keyboard.current.escapeKey.wasPressedThisFrame||Keyboard.current.enterKey.wasPressedThisFrame))Close();}

        }
        static RectTransform Block(Transform parent,string name,Vector2 pos,Vector2 size,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(Image));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchoredPosition=pos;r.sizeDelta=size;var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=false;return r;}
        static TMP_Text Label(Transform parent,string name,Vector2 pos,Vector2 size,float font){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchoredPosition=pos;r.sizeDelta=size;var t=go.GetComponent<TextMeshProUGUI>();t.text=name;t.fontSize=font;t.color=new Color(.94f,.94f,.88f);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
        static RectTransform Button(Transform parent,string label,Vector2 pos,Vector2 size,UnityEngine.Events.UnityAction action){var r=Block(parent,label,pos,size,new Color(.14f,.33f,.25f));var b=r.gameObject.AddComponent<Button>();r.GetComponent<Image>().raycastTarget=true;int lastFrame=-1;UnityEngine.Events.UnityAction invoke=()=>{if(lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;action();};b.onClick.AddListener(invoke);Label(r,label,Vector2.zero,size,18);var c=r.gameObject.AddComponent<BoxCollider>();c.size=new Vector3(size.x,size.y,12);var xr=r.gameObject.AddComponent<XRSimpleInteractable>();xr.selectEntered.AddListener(_=>invoke());return r;}
        void OnDestroy(){if(root)Destroy(root);}
    }
}
