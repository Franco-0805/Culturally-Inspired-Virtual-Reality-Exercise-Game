using FYP2.LocalData;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FYP2.Hub
{
    public sealed class CulturalPortal:MonoBehaviour
    {
        public string gameId,sceneName,titleEn,titleZh,descriptionEn,descriptionZh,durationEn;
        public Transform approach,returnSpawn;
        public CulturalHubController hub;
        public Canvas confirmation;
        public TMP_Text status,description,title;
        public Button enterButton,cancelButton;
        public float activationDistance=2.6f;
        public bool IsOpen=>confirmation&&confirmation.gameObject.activeSelf;
        public bool IsAvailable => Application.CanStreamedLevelBeLoaded(sceneName);
        bool dismissed;
        void Start(){enterButton.onClick.AddListener(Confirm);cancelButton.onClick.AddListener(Cancel);Refresh();confirmation.gameObject.SetActive(false);SessionLanguage.Changed+=Refresh;LocalGameDatabase.Changed+=Refresh;}
        void OnDestroy(){SessionLanguage.Changed-=Refresh;LocalGameDatabase.Changed-=Refresh;}
        void Update()
        {
            if(!hub||!hub.head||SceneTravel.IsBusy)return;
            float distance=Vector2.Distance(new Vector2(hub.head.position.x,hub.head.position.z),new Vector2(approach.position.x,approach.position.z));
            if(distance>activationDistance+.6f){dismissed=false;if(IsOpen)confirmation.gameObject.SetActive(false);return;}
            bool show=distance<activationDistance&&!dismissed&&!hub.HasModal;
            if(confirmation.gameObject.activeSelf!=show)
            {
                if(show){var forward=Vector3.ProjectOnPlane(hub.head.forward,Vector3.up).normalized;if(forward.sqrMagnitude<.1f)forward=Vector3.forward;confirmation.transform.SetPositionAndRotation(hub.head.position+forward*1.8f+Vector3.down*.03f,Quaternion.LookRotation(forward));}
                confirmation.gameObject.SetActive(show);
            }
        }
        public void Refresh()
        {
            if(title)title.text=SessionLanguage.Text(titleEn,titleZh);
            if(description)description.text=SessionLanguage.Text(descriptionEn,descriptionZh)+"\n\n"+SessionLanguage.Text("About "+durationEn,"预计 "+durationEn);
            if(status){try{status.text=LocalGameDatabase.CompletedCount(gameId)>0?SessionLanguage.Text("VISITED · Play again anytime","已体验 · 随时可以再玩"):SessionLanguage.Text("Ready to explore","可以开始体验");}catch(System.Exception){status.text=SessionLanguage.Text("Play available · local saving unavailable","可以体验 · 本地存档暂不可用");}}
            if(enterButton)GardenUI.Label(enterButton,SessionLanguage.Text("ENTER EXPERIENCE","进入体验"));
            if(cancelButton)GardenUI.Label(cancelButton,SessionLanguage.Text("KEEP EXPLORING","继续游园"));
        }
        public void Confirm()
        {
            if(!IsOpen||hub.HasModal)return;
            EnterExperience();
        }
        internal void EnterExperience()
        {
            if(SceneTravel.IsBusy || !IsAvailable)return;
            if(gameId=="silat"||gameId==SceneTravel.CulturalRoamingPortalId)
                HubPrototypeReturn.Begin(sceneName,hub.font);
            SceneTravel.Load(sceneName,gameId);
        }
        public void Cancel(){dismissed=true;confirmation.gameObject.SetActive(false);}
    }
}
