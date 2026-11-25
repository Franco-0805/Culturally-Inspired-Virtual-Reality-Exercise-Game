using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    /// <summary>Displays a short historical note while an XR ray hovers over a portrait.</summary>
    public sealed class ChinesePortraitExhibit : MonoBehaviour
    {
        struct Entry
        {
            public string ObjectName, Title, Text;
            public Entry(string name, string title, string text) { ObjectName=name; Title=title; Text=text; }
        }
        static readonly Entry[] Entries = {
            // https://www.chnmuseum.cn/zp/zpml/gmww/202104/t20210406_249552.shtml
            new Entry("Portrait Frame", "Sun Yat-sen", "Sun Yat-sen advanced China’s democratic revolution and advocated the Three Principles of the People: nationalism, democracy, and people’s livelihood. In 1912, he became the provisional president of the Republic of China. He made important contributions to ending imperial rule and establishing a republican form of government in China."),
            // Lushan speech (1937): https://edata.nlpi.edu.tw/CNH/event/event.aspx?ID=0000429
            // Youth Army appeal (1944): https://presidentialcck.drnh.gov.tw/article.php?access=PATA00006%2Fade795dd
            // Wartime overview: https://www.mnd.gov.tw/en/informationservices/publication/70697
            new Entry("Portrait Frame 2", "Chiang Kai-shek — Leadership and Resolve in a Nation’s Darkest Hour", "Chiang Kai-shek was a political and military leader of the Republic of China. As commander-in-chief of the National Revolutionary Army, he led the Northern Expedition, helping bring much of China under the Nationalist government. He later led the Nationalist government and Chinese forces in resisting Japan’s invasion.\n\nAt a moment when the Chinese nation faced an existential threat, Chiang delivered his Lushan address on 17 July 1937, declaring:\n\n<b>“如果战端一开，那就是地无分南北，年无分老幼，无论何人，皆有守土抗战之责任，皆应抱定牺牲一切之决心。”</b>\n\n<i>“If war breaks out, everyone, regardless of region or age, has a responsibility to defend the homeland and must be prepared to sacrifice everything.”</i>\n\nIn 1944, as the war remained severe, the Nationalist government called on educated young people to enlist under the rallying cry:\n\n<b>“一寸山河一寸血，十万青年十万军。”</b>\n\n<i>“Every inch of our homeland demands sacrifice; a hundred thousand youths become a hundred thousand soldiers.”</i>\n\nUnder his leadership, China sustained its resistance as an Allied nation and achieved victory alongside its allies in 1945. His wartime story also honours the countless soldiers and civilians whose courage and sacrifice helped defend China’s sovereignty and national survival."),
            // https://www.president.gov.tw/Page/85
            new Entry("Portrait Frame 3", "Chiang Ching-kuo (1910–1988)", "Chiang Ching-kuo was a political leader of the Republic of China. He promoted the Ten Major Construction Projects, supporting economic development and improving people’s lives. In his later years, he used his political authority to advance reforms, lifting martial law and easing restrictions on political parties and the press, laying the groundwork for Taiwan’s democratization.\n\nThis transition is sometimes described as “ending authoritarian rule through authoritarian power.” Taiwan’s path toward democracy also offered people in mainland China a vision of another possible future for Chinese society. Chiang also opened the way for people in Taiwan to visit relatives on the mainland, allowing families separated for decades to reunite.")
        };
        CulturalRoamingModule module;string visibleObject;float readingSeconds;
        Canvas panel; RawImage historicalPhoto;
        TextMeshProUGUI heading, description;
        readonly Dictionary<XRBaseInteractable,Entry> entries = new Dictionary<XRBaseInteractable,Entry>();
        readonly Dictionary<IXRHoverInteractor,XRBaseInteractable> hover = new Dictionary<IXRHoverInteractor,XRBaseInteractable>();
        public int RegisteredCount => entries.Count;
        public string VisibleTitle => panel && panel.gameObject.activeSelf ? heading.text : null;

        public void Initialize(CulturalRoamingModule owner)
        {
            module=owner;
            var zone=FindObjectOfType<BuddhistPrayerZone>();
            BuildPanel(zone ? zone.scriptureFont : null);
            foreach (var e in Entries)
            {
                var frame=GameObject.Find(e.ObjectName);
                var renderer=frame ? frame.GetComponentInChildren<Renderer>() : null;
                if (!renderer) { Debug.LogWarning("Portrait exhibit missing: "+e.ObjectName); continue; }
                var collider=frame.AddComponent<BoxCollider>();
                var b=renderer.bounds;
                var min=Vector3.one*float.PositiveInfinity; var max=Vector3.one*float.NegativeInfinity;
                for(int x=0;x<2;x++) for(int y=0;y<2;y++) for(int z=0;z<2;z++) {
                    var p=frame.transform.InverseTransformPoint(new Vector3(x==0?b.min.x:b.max.x,y==0?b.min.y:b.max.y,z==0?b.min.z:b.max.z));
                    min=Vector3.Min(min,p); max=Vector3.Max(max,p);
                }
                collider.center=(min+max)*.5f; collider.size=max-min;
                var target=frame.AddComponent<XRSimpleInteractable>(); target.colliders.Clear(); target.colliders.Add(collider);
                entries[target]=e; target.hoverEntered.AddListener(OnHoverEnter); target.hoverExited.AddListener(OnHoverExit);
            }
        }
        void BuildPanel(TMP_FontAsset font)
        {
            var obj=new GameObject("Portrait information",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            panel=obj.GetComponent<Canvas>(); panel.renderMode=RenderMode.WorldSpace;
            var rect=(RectTransform)obj.transform; rect.sizeDelta=new Vector2(720,310); rect.localScale=Vector3.one*.00060f;
            var bg=obj.AddComponent<Image>(); bg.color=new Color(.04f,.075f,.075f,.94f); bg.raycastTarget=false;
            heading=CreateText(rect,"Portrait title",font,34,new Vector2(24,-18),new Vector2(-24,-66));
            heading.color=new Color(.93f,.77f,.46f); heading.fontStyle=FontStyles.Bold;heading.enableAutoSizing=true;heading.fontSizeMin=23;heading.fontSizeMax=34;
            description=CreateText(rect,"Portrait description",font,26,new Vector2(24,-76),new Vector2(-24,-22),true);
            description.color=new Color(.96f,.95f,.89f); description.enableAutoSizing=true; description.fontSizeMin=16; description.fontSizeMax=26;
            var photoObject=new GameObject("Chiang historical photograph",typeof(RectTransform),typeof(RawImage));
            photoObject.transform.SetParent(rect,false);historicalPhoto=photoObject.GetComponent<RawImage>();historicalPhoto.texture=Resources.Load<Texture2D>("ChiangKaiShek_HistoricalPhoto");historicalPhoto.raycastTarget=false;
            var photoRect=(RectTransform)photoObject.transform;photoRect.anchorMin=photoRect.anchorMax=new Vector2(0,1);photoRect.pivot=new Vector2(0,1);photoRect.anchoredPosition=new Vector2(24,-86);photoRect.sizeDelta=new Vector2(280,364);photoObject.SetActive(false);
            obj.SetActive(false);
        }
        static TextMeshProUGUI CreateText(RectTransform parent,string name,TMP_FontAsset font,float size,Vector2 topLeft,Vector2 bottomRight,bool body=false)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)); var r=(RectTransform)obj.transform; r.SetParent(parent,false);
            r.anchorMin=new Vector2(0,body?0:1); r.anchorMax=Vector2.one;
            r.offsetMin=new Vector2(topLeft.x,body?bottomRight.y:topLeft.y+bottomRight.y); r.offsetMax=new Vector2(bottomRight.x,topLeft.y);
            var text=obj.GetComponent<TextMeshProUGUI>(); if(font)text.font=font; text.fontSize=size; text.enableWordWrapping=true; text.raycastTarget=false; text.alignment=TextAlignmentOptions.TopLeft; return text;
        }
        void OnHoverEnter(HoverEnterEventArgs args)
        {
            if (!module || !module.InChinese || !(args.interactableObject is XRBaseInteractable target) || !entries.TryGetValue(target,out var e)) return;
            hover[args.interactorObject]=target; ShowEntry(e); panel.gameObject.SetActive(true);
        }
        void ShowEntry(Entry e)
        {
            if(visibleObject!=e.ObjectName){visibleObject=e.ObjectName;readingSeconds=0;}
            heading.text=e.Title;description.text=e.Text;bool chiang=e.ObjectName=="Portrait Frame 2";
            ((RectTransform)panel.transform).sizeDelta=new Vector2(chiang?1040:720,chiang?850:e.ObjectName=="Portrait Frame 3"?500:310);
            description.rectTransform.offsetMin=new Vector2(chiang?326:24,-22);
            historicalPhoto.gameObject.SetActive(chiang&&historicalPhoto.texture);
        }
        void OnHoverExit(HoverExitEventArgs args)
        {
            // XR may report the new hover before the old portrait's exit for the same ray.
            // Do not discard the newer target when that delayed exit arrives.
            if (!hover.TryGetValue(args.interactorObject, out var current) || current != args.interactableObject)
                return;
            hover.Remove(args.interactorObject);
            foreach (var entry in hover.Values) if(entry && entries.TryGetValue(entry,out var e)) { ShowEntry(e); return; }
            if(panel)panel.gameObject.SetActive(false);visibleObject=null;readingSeconds=0;
        }
        void LateUpdate()
        {
            if(!panel || !panel.gameObject.activeSelf)return;
            if(!module || !module.InChinese || !module.origin || !module.origin.Camera) { hover.Clear();visibleObject=null;readingSeconds=0;panel.gameObject.SetActive(false);return; }
            readingSeconds+=Time.deltaTime;if(readingSeconds>=5)module.ChineseScore.Portrait(visibleObject);
            var camera=module.origin.Camera.transform; panel.transform.position=camera.TransformPoint(.19f,.10f,.70f); panel.transform.rotation=camera.rotation;
        }
        void OnDestroy()
        {
            foreach(var target in entries.Keys) if(target) { target.hoverEntered.RemoveListener(OnHoverEnter); target.hoverExited.RemoveListener(OnHoverExit); }
            if(panel)Destroy(panel.gameObject);
        }
    }
}
