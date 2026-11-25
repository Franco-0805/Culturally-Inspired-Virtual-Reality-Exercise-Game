using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FYP2.LocalData;
using FYP2.Shared;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace FYP2.Hub
{
    public sealed class CulturalHubController:MonoBehaviour
    {
        public Transform rig,head;
        public TMP_FontAsset font;
        public VirtualKeyboard keyboard;
        public CulturalPortal[] portals;
        public Transform welcomeAnchor;
        public Transform entranceSpawn;
        public bool HasModal=>modal&&modal.gameObject.activeSelf;
        public TMP_Text guideText,playerText;
        Canvas modal;
        TMP_Text progressHeading, progressSummary;
        readonly List<TMP_Text> progressNames = new List<TMP_Text>();
        readonly List<TMP_Text> progressCounts = new List<TMP_Text>();
        Transform page;
        TMP_Text feedback;
        readonly List<Button> dynamicButtons=new List<Button>();
        int profilePage;
        void Start(){SessionLanguage.Changed+=Refresh;LocalGameDatabase.Changed+=Refresh;StartCoroutine(Prepare());}
        IEnumerator Prepare()
        {
            yield return null;
            if(!XRSettings.isDeviceActive){var origin=rig.GetComponent<XROrigin>();if(origin){origin.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Device;origin.CameraYOffset=1.65f;origin.CameraFloorOffsetObject.transform.localPosition=Vector3.up*1.65f;}}
            yield return null;
            var returning=portals.FirstOrDefault(p=>p.gameId==SceneTravel.LastPortalId);
            SessionRig.Recenter(rig,head,returning?returning.returnSpawn.position:entranceSpawn?entranceSpawn.position:new Vector3(0,.04f,-11.6f),returning?returning.returnSpawn.eulerAngles.y:entranceSpawn?entranceSpawn.eulerAngles.y:0);
            Refresh();
            if(!ReturnToMainMenuButton.ReturnDirectlyToMainMenu)ShowProfiles();
            ReturnToMainMenuButton.ReturnDirectlyToMainMenu=false;
        }
        void OnDestroy(){SessionLanguage.Changed-=Refresh;LocalGameDatabase.Changed-=Refresh;}
        public void Refresh()
        {
            try
            {
                var profile=LocalGameDatabase.ActiveProfile;
                RefreshProgress(profile.id);
                if(playerText)playerText.text=SessionLanguage.Text("PLAYER · ","玩家 · ")+profile.name+SessionLanguage.Text("\nSaved locally on this computer","\n进度保存在本机");
                var order=new[]{"lantern_riddle","tai_chi","dragonboat","wau_flying"};
                string next=order.FirstOrDefault(id=>LocalGameDatabase.CompletedCount(id)==0);
                var portal=portals.FirstOrDefault(p=>p.gameId==next);
                if(guideText)guideText.text=SessionLanguage.Text("CHOOSE YOUR NEXT EXPERIENCE","选择你的下一段体验")+"\n\n"+(portal?SessionLanguage.Text("Suggested next: "+portal.titleEn,"建议下一站："+portal.titleZh):SessionLanguage.Text("You have visited every open experience.","你已体验所有开放项目。"))+"\n\n"+SessionLanguage.Text("Follow the themed signs. Walk closer, then confirm to enter.\nYou can visit in any order.","跟随主题路牌，走近后确认进入。\n所有体验都可以自由选择顺序。");
            }
            catch(Exception)
            {
                if(guideText)guideText.text=SessionLanguage.Text("Local storage is unavailable. Check that the application save folder is writable.","本地存档暂不可用，请检查应用存档目录的写入权限。");
                if (progressSummary) progressSummary.text = SessionLanguage.Text("Progress unavailable", "暂时无法读取进度");
                foreach (var count in progressCounts) count.text = "—";
            }
        }

        void BuildProgressBoard()
        {
            var board = GardenUI.Canvas("Game progress board", welcomeAnchor, new Vector2(960, 1050), 1, Camera.main, font);
            board.transform.localPosition = new Vector3(-1150, 0, -100);
            var root = board.transform;
            GardenUI.Box("Frame", root, Vector2.zero, new Vector2(960, 1050), new Color(.23f, .12f, .07f));
            GardenUI.Box("Board", root, Vector2.zero, new Vector2(936, 1026), new Color(.10f, .068f, .045f));
            GardenUI.Box("Gold edge", root, new Vector2(0, 492), new Vector2(900, 5), GardenUI.Gold);
            progressHeading = GardenUI.Text("Heading", root, "", new Vector2(0, 406), new Vector2(880, 110), 72, font, GardenUI.Paper);
            progressSummary = GardenUI.Text("Summary", root, "", new Vector2(0, 310), new Vector2(880, 66), 42, font, GardenUI.Gold);

            for (int i = 0; i <= portals.Length; i++)
            {
                float y = 201 - i * 122;
                GardenUI.Box("Row", root, new Vector2(0, y), new Vector2(864, 104), new Color(.16f, .11f, .08f));
                progressNames.Add(GardenUI.Text("Module", root, "", new Vector2(-131, y), new Vector2(550, 88), 44, font, GardenUI.Paper, TextAlignmentOptions.Left));
                progressCounts.Add(GardenUI.Text("Play count", root, "", new Vector2(269, y), new Vector2(270, 88), 39, font, GardenUI.Muted, TextAlignmentOptions.Right));
            }
        }

        void RefreshProgress(string profileId)
        {
            if (!welcomeAnchor) return;
            if (!progressHeading) BuildProgressBoard();
            progressHeading.text = SessionLanguage.Text("GAME PROGRESS", "游戏进度");
            int played = 0;
            for (int i = 0; i < progressCounts.Count; i++)
            {
                var portal = i < portals.Length ? portals[i] : null;
                progressNames[i].text = portal
                    ? SessionLanguage.Text(portal.titleEn, portal.titleZh)
                    : SessionLanguage.Text("Clothing Experience", "换装体验");
                int count = LocalGameDatabase.ModulePlayCount(profileId, portal ? portal.gameId : "clothing");
                if (count > 0) played++;
                progressCounts[i].text = count == 0
                    ? SessionLanguage.Text("Not played", "未体验")
                    : SessionLanguage.Text(count == 1 ? "1 play" : count + " plays", count + " 次");
                progressCounts[i].color = count == 0 ? GardenUI.Muted : GardenUI.Gold;
            }
            progressSummary.text = SessionLanguage.Text(
                $"{played} / {progressCounts.Count} modules played", $"已体验 {played} / {progressCounts.Count} 个模块");
        }
        void Page(string title)
        {
            if(!modal)
            {
                modal=GardenUI.Canvas("Cultural Park menu",transform,new Vector2(1000,760),.0018f,Camera.main,font);
                GardenUI.Box("Translucent panel",modal.transform,Vector2.zero,new Vector2(1000,760),new Color(.035f,.065f,.07f,.9f),true);
                GardenUI.Box("Gold edge",modal.transform,new Vector2(0,377),new Vector2(1000,5),GardenUI.Gold);
            }
            modal.gameObject.SetActive(true);
            if(page)Destroy(page.gameObject);page=new GameObject("Menu page",typeof(RectTransform)).transform;page.SetParent(modal.transform,false);
            var f=Vector3.ProjectOnPlane(head.forward,Vector3.up).normalized;if(f.sqrMagnitude<.1f)f=Vector3.forward;
            modal.transform.SetPositionAndRotation(head.position+f*2.1f+Vector3.down*.05f,Quaternion.LookRotation(f));
            GardenUI.Text("Heading",page,title,new Vector2(0,313),new Vector2(880,80),42,font,GardenUI.Paper);
            feedback=GardenUI.Text("Feedback",page,"",new Vector2(0,-230),new Vector2(870,90),25,font,GardenUI.Gold);
            var close=GardenUI.Button("Close",page,SessionLanguage.Text("BACK TO THE PARK","返回游园"),new Vector2(0,-320),new Vector2(860,52),font);close.onClick.AddListener(CloseMenu);
            if(keyboard)keyboard.Hide();
        }
        public void CloseMenu(){if(modal)modal.gameObject.SetActive(false);if(keyboard)keyboard.Hide();}
        public void ShowProfiles()
        {
            Page(SessionLanguage.Text("WELCOME TO CULTURAL PARK","欢迎来到文化游园"));
            GardenUI.Text("Hint",page,SessionLanguage.Text("Choose a local player, or create one.\nNo email, password or internet connection is needed.","选择或创建本地玩家档案。\n无需邮箱、密码或网络连接。"),new Vector2(0,225),new Vector2(880,100),27,font,GardenUI.Muted);
            List<PlayerProfile> profiles;
            try{profiles=LocalGameDatabase.Profiles();}catch(Exception){feedback.text=SessionLanguage.Text("Local saving is unavailable. You can still return to the park and play.","本地存档暂不可用。仍可返回游园继续体验。");return;}
            profilePage=Mathf.Clamp(profilePage,0,Mathf.Max(0,(profiles.Count-1)/4));
            for(int i=0;i<Mathf.Min(4,profiles.Count-profilePage*4);i++)
            {
                var p=profiles[profilePage*4+i];var b=GardenUI.Button("Choose "+p.id,page,p.name+(p.id==LocalGameDatabase.ActiveProfile.id?SessionLanguage.Text(" · CURRENT"," · 当前"):""),new Vector2(i%2==0?-215:215,122-(i/2)*67),new Vector2(410,56),font);
                b.onClick.AddListener(()=>{LocalGameDatabase.SelectProfile(p.id);CloseMenu();Refresh();});
            }
            if(profiles.Count>4){var b=GardenUI.Button("Next players",page,SessionLanguage.Text("MORE PLAYERS","更多玩家"),new Vector2(0,-12),new Vector2(860,44),font);b.onClick.AddListener(()=>{profilePage=(profilePage+1)%((profiles.Count+3)/4);ShowProfiles();});}
            var input=Input(page,new Vector2(-120,-103),new Vector2(610,58),SessionLanguage.Text("New player name","新玩家昵称"),false);
            var create=GardenUI.Button("Create player",page,SessionLanguage.Text("CREATE","创建"),new Vector2(326,-103),new Vector2(230,58),font,true);
            create.onClick.AddListener(()=>{try{LocalGameDatabase.CreateProfile(input.text);CloseMenu();Refresh();}catch(Exception e){feedback.text=e.Message;}});
            var language=GardenUI.Button("Language",page,SessionLanguage.IsChinese?"ENGLISH":"中文",new Vector2(0,-176),new Vector2(860,45),font);language.onClick.AddListener(()=>{SessionLanguage.SetChinese(!SessionLanguage.IsChinese);ShowProfiles();});
        }
        public void ShowHistory()
        {
            Page(SessionLanguage.Text("YOUR RECENT EXPERIENCES","你的近期体验"));
            var records=LocalGameDatabase.History(null,8);string text=SessionLanguage.Text("Player: ","玩家：")+LocalGameDatabase.ActiveProfile.name+"\n\n";
            foreach(var r in records){var p=portals.FirstOrDefault(x=>x.gameId==r.gameId);text+=(p?SessionLanguage.Text(p.titleEn,p.titleZh):r.gameId)+"   "+r.score+SessionLanguage.Text(" pts · "," 分 · ")+Mathf.RoundToInt(r.durationSeconds)+" s\n";}
            if(records.Count==0)text+=SessionLanguage.Text("Your completed games will appear here.","完成游戏后，成绩会显示在这里。");
            GardenUI.Text("Records",page,text,new Vector2(0,20),new Vector2(870,450),29,font,GardenUI.Paper,TextAlignmentOptions.TopLeft);
        }
        public void ShowSettings()
        {
            Page(SessionLanguage.Text("SETTINGS & LOCAL DATA","设置与本地数据"));
            var lang=GardenUI.Button("Language",page,SessionLanguage.IsChinese?"SWITCH TO ENGLISH":"切换至中文",new Vector2(0,210),new Vector2(860,55),font);lang.onClick.AddListener(()=>{SessionLanguage.SetChinese(!SessionLanguage.IsChinese);ShowSettings();});
            var volume=LocalGameDatabase.Config("global_settings");
            GardenUI.Text("Volume",page,SessionLanguage.Text("Wau music volume","风筝音乐音量")+" "+Mathf.RoundToInt(((float?)volume["current_bgm_volume"]??.5f)*100)+"%",new Vector2(-240,125),new Vector2(420,50),27,font,GardenUI.Paper);
            GardenUI.Button("Quiet",page,"−",new Vector2(130,125),new Vector2(110,50),font).onClick.AddListener(()=>{float v=Mathf.Clamp01(((float?)volume["current_bgm_volume"]??.5f)-.1f);LocalGameDatabase.SetConfig("global_settings",new Newtonsoft.Json.Linq.JObject{{"current_bgm_volume",v}});ShowSettings();});
            GardenUI.Button("Louder",page,"+",new Vector2(270,125),new Vector2(110,50),font).onClick.AddListener(()=>{float v=Mathf.Clamp01(((float?)volume["current_bgm_volume"]??.5f)+.1f);LocalGameDatabase.SetConfig("global_settings",new Newtonsoft.Json.Linq.JObject{{"current_bgm_volume",v}});ShowSettings();});
            var backup=GardenUI.Button("Backup",page,SessionLanguage.Text("EXPORT DATABASE BACKUP","导出数据库备份"),new Vector2(0,30),new Vector2(860,55),font);backup.onClick.AddListener(()=>Export(true));
            var csv=GardenUI.Button("CSV",page,SessionLanguage.Text("EXPORT RESULTS CSV","导出成绩 CSV"),new Vector2(0,-42),new Vector2(860,55),font);csv.onClick.AddListener(()=>Export(false));
            var clothes=GardenUI.Button("Clothing",page,SessionLanguage.Text("VISIT CLOTHING EXPERIENCE","进入换装体验"),new Vector2(0,-116),new Vector2(860,55),font);clothes.onClick.AddListener(()=>SceneTravel.Load("Change clothes scene","clothing"));
            var content=GardenUI.Button("Local content",page,SessionLanguage.Text("EXHIBIT TEXT","展项文字"),new Vector2(-220,-184),new Vector2(420,45),font);content.onClick.AddListener(()=>ShowContent("wau_introduction"));
            GardenUI.Button("Wau settings",page,SessionLanguage.Text("WAU SETTINGS","风筝设置"),new Vector2(220,-184),new Vector2(420,45),font).onClick.AddListener(ShowWauSettings);
        }
        public void ShowWauSettings()
        {
            Page(SessionLanguage.Text("WAU EXPERIENCE SETTINGS","风筝体验设置"));var data=LocalGameDatabase.Config("global_settings");
            float interval=(float?)data["spawn_interval"]??3;
            GardenUI.Text("Interval",page,SessionLanguage.Text("Target interval: ","目标生成间隔：")+interval.ToString("0.0")+" s",new Vector2(-130,200),new Vector2(600,60),30,font,GardenUI.Paper);
            GardenUI.Button("Faster targets",page,"−",new Vector2(240,200),new Vector2(100,55),font).onClick.AddListener(()=>{LocalGameDatabase.SetConfig("global_settings",new Newtonsoft.Json.Linq.JObject{{"spawn_interval",Mathf.Clamp(interval-.5f,1,5)}});ShowWauSettings();});
            GardenUI.Button("Slower targets",page,"+",new Vector2(355,200),new Vector2(100,55),font).onClick.AddListener(()=>{LocalGameDatabase.SetConfig("global_settings",new Newtonsoft.Json.Linq.JObject{{"spawn_interval",Mathf.Clamp(interval+.5f,1,5)}});ShowWauSettings();});
            int track=Mathf.Clamp((int?)data["current_bgm_index"]??1,1,3);
            GardenUI.Button("Music track",page,SessionLanguage.Text("Music: ","音乐：")+new[]{"Gamelan","Festive","Off"}[track-1],new Vector2(0,100),new Vector2(860,60),font).onClick.AddListener(()=>{LocalGameDatabase.SetConfig("global_settings",new Newtonsoft.Json.Linq.JObject{{"current_bgm_index",track%3+1}});ShowWauSettings();});
            var ids=new[]{"wau_introduction","hari_raya_greeting","cny_greeting","deepavali_greeting"};int selected=Array.IndexOf(ids,(string)data["current_active_festival"]);selected=Mathf.Max(0,selected);
            GardenUI.Button("Active exhibit",page,SessionLanguage.Text("Exhibit: ","展项：")+new[]{"Wau","Hari Raya","Chinese New Year","Deepavali"}[selected],new Vector2(0,0),new Vector2(860,60),font).onClick.AddListener(()=>{LocalGameDatabase.SetConfig("global_settings",new Newtonsoft.Json.Linq.JObject{{"current_active_festival",ids[(selected+1)%4]}});ShowWauSettings();});
            GardenUI.Text("Local hint",page,SessionLanguage.Text("These settings are stored on this computer and applied when you enter Wau Flying.","设置保存在本机，进入风筝场景时生效。"),new Vector2(0,-115),new Vector2(860,130),28,font,GardenUI.Muted);
        }
        void Export(bool database){try{var path=database?LocalGameDatabase.ExportBackup():LocalGameDatabase.ExportResultsCsv();feedback.text=SessionLanguage.Text("Exported to the application save folder / Exports.","已导出到应用存档目录的 Exports 文件夹。");Debug.Log("Cultural Park export: "+path);}catch(Exception){feedback.text=SessionLanguage.Text("Export failed. Please check folder permissions.","导出失败，请检查目录权限。");}}
        public void ShowContent(string id)
        {
            Page(SessionLanguage.Text("LOCAL EXHIBIT SETTINGS","本地展项设置"));
            var ids=new[]{"wau_introduction","hari_raya_greeting","cny_greeting","deepavali_greeting"};
            for(int i=0;i<ids.Length;i++){string key=ids[i];var b=GardenUI.Button("Config "+i,page,new[]{"WAU","HARI RAYA","CNY","DEEPAVALI"}[i],new Vector2(-330+i*220,220),new Vector2(205,45),font);b.onClick.AddListener(()=>ShowContent(key));}
            var data=LocalGameDatabase.Config(id);var en=Input(page,new Vector2(0,70),new Vector2(860,170),"English exhibit text",true);en.text=(string)data["active_EN"]??"";
            var my=Input(page,new Vector2(0,-115),new Vector2(860,170),"Malay exhibit text",true);my.text=(string)data["active_MY"]??"";
            var save=GardenUI.Button("Save local content",page,SessionLanguage.Text("SAVE LOCALLY","保存到本机"),new Vector2(0,-230),new Vector2(860,50),font,true);
            feedback.rectTransform.anchoredPosition=new Vector2(0,-276);feedback.rectTransform.sizeDelta=new Vector2(870,40);feedback.fontSize=22;
            save.onClick.AddListener(()=>{LocalGameDatabase.SetConfig(id,new Newtonsoft.Json.Linq.JObject{{"active_EN",en.text},{"active_MY",my.text}});feedback.text=SessionLanguage.Text("Saved on this computer.","已保存在本机。");if(keyboard)keyboard.Hide();});
        }
        TMP_InputField Input(Transform parent,Vector2 position,Vector2 size,string hint,bool multiline)
        {
            var image=GardenUI.Box("Player input",parent,position,size,new Color(.14f,.20f,.21f,.98f),true);var field=image.gameObject.AddComponent<TMP_InputField>();
            var viewport=new GameObject("Viewport",typeof(RectTransform),typeof(RectMask2D));viewport.transform.SetParent(image.transform,false);var rect=(RectTransform)viewport.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(14,8);rect.offsetMax=new Vector2(-14,-8);
            var text=GardenUI.Text("Input text",viewport.transform,"",Vector2.zero,size-new Vector2(30,16),28,font,GardenUI.Paper,multiline?TextAlignmentOptions.TopLeft:TextAlignmentOptions.Left);
            var placeholder=GardenUI.Text("Placeholder",viewport.transform,hint,Vector2.zero,size-new Vector2(30,16),27,font,GardenUI.Muted,multiline?TextAlignmentOptions.TopLeft:TextAlignmentOptions.Left);
            field.textViewport=rect;field.textComponent=text;field.placeholder=placeholder;field.targetGraphic=image;field.characterLimit=multiline?1000:32;field.lineType=multiline?TMP_InputField.LineType.MultiLineNewline:TMP_InputField.LineType.SingleLine;
            field.onSelect.AddListener(_=>{if(keyboard)keyboard.Show(field);});return field;
        }
    }
}
