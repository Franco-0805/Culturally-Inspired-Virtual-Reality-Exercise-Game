using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
namespace CulturalRoaming
{
    public sealed class ChineseResultsPanel : MonoBehaviour
    {
        CulturalRoamingModule module;GameObject panel;TMP_Text title,body,pageLabel;string summary,reasons,unfinished;int page;
        public bool IsVisible=>panel&&panel.activeSelf;
        public void Initialize(CulturalRoamingModule owner)
        {
            module=owner;panel=Canvas("Chinese Track Results",new Vector2(760,660),new Vector3(0,.16f,1.25f),.0012f);
            var background=panel.AddComponent<Image>();background.color=new Color(.025f,.06f,.055f,.98f);background.raycastTarget=false;
            title=Label(panel.transform,"CHINESE TRACK COMPLETE",new Vector2(0,280),new Vector2(700,55),30);
            body=Label(panel.transform,"",new Vector2(0,0),new Vector2(680,475),22);body.alignment=TextAlignmentOptions.TopLeft;body.enableAutoSizing=true;body.fontSizeMin=17;body.fontSizeMax=22;
            pageLabel=Label(panel.transform,"",new Vector2(0,-251),new Vector2(400,32),17);
            Button(panel.transform,"PREVIOUS",new Vector2(-245,-292),new Vector2(180,45),()=>{page=(page+2)%3;Refresh();});
            Button(panel.transform,"CLOSE",new Vector2(0,-292),new Vector2(180,45),Hide);
            Button(panel.transform,"NEXT",new Vector2(245,-292),new Vector2(180,45),()=>{page=(page+1)%3;Refresh();});
            panel.SetActive(false);
        }
        GameObject Canvas(string name,Vector2 size,Vector3 position,float scale){var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(TrackedDeviceGraphicRaycaster));var r=(RectTransform)go.transform;r.SetParent(module.origin.Camera.transform,false);r.sizeDelta=size;r.localPosition=position;r.localScale=Vector3.one*scale;var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.WorldSpace;c.worldCamera=module.origin.Camera;c.sortingOrder=360;return go;}
        public void Show(){summary=module.ChineseScore.Breakdown();reasons=module.ChineseScore.Reasons();unfinished=module.ChineseScore.Unfinished();page=0;Refresh();panel.SetActive(true);}
        void Refresh(){title.enableAutoSizing=true;title.fontSizeMin=19;title.fontSizeMax=28;title.text=$"{module.ChineseScore.Status}   |   KARMA {module.ChineseScore.Total}";body.text=page==0?summary:page==1?reasons:unfinished;pageLabel.text=page==0?"1 / 3   KARMA SUMMARY":page==1?"2 / 3   KARMA GAINS & DEDUCTIONS":"3 / 3   COMPLETED & UNFINISHED";}
        public void Hide(){if(panel)panel.SetActive(false);}
        void Update(){if(IsVisible&&Keyboard.current!=null&&(Keyboard.current.escapeKey.wasPressedThisFrame||Keyboard.current.enterKey.wasPressedThisFrame))Hide();}
        static TMP_Text Label(Transform parent,string text,Vector2 pos,Vector2 size,float font){var go=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchoredPosition=pos;r.sizeDelta=size;var t=go.GetComponent<TextMeshProUGUI>();t.text=text;t.fontSize=font;t.color=new Color(.95f,.91f,.8f);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
        static void Button(Transform parent,string text,Vector2 pos,Vector2 size,UnityEngine.Events.UnityAction action){var go=new GameObject(text,typeof(RectTransform),typeof(Image),typeof(Button),typeof(BoxCollider),typeof(XRSimpleInteractable));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchoredPosition=pos;r.sizeDelta=size;go.GetComponent<Image>().color=new Color(.14f,.33f,.25f);go.GetComponent<Button>().onClick.AddListener(action);go.GetComponent<BoxCollider>().size=new Vector3(size.x,size.y,12);go.GetComponent<XRSimpleInteractable>().selectEntered.AddListener(_=>action());Label(r,text,Vector2.zero,size,18);}
        void OnDestroy(){if(panel)Destroy(panel);}
    }
}
