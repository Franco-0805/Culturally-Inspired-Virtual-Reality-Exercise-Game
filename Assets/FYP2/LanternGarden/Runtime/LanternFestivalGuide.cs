using System.Linq;
using FYP2.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
namespace FYP2.Lantern
{
    public sealed class LanternFestivalGuide:MonoBehaviour
    {
        public LanternGardenGame game;
        public Transform npc;
        public FestivalTorch torch;
        public Canvas guidePanel;
        public TMP_Text guidance;
        public Button takeButton,recallButton,adaptiveModeButton;
        public bool CanUseTorch=>torch&&torch.IsCarried;
        public void TakeTorch()
        {
            if(!game.flow.AcceptsGameplay)return;
            var hand=game.playerRig.GetComponentsInChildren<ActionBasedController>(true).FirstOrDefault(c=>c.name=="Left Controller");
            if(hand)torch.Equip(hand.transform);
            Refresh();
        }
        void Start()
        {
            if (torch && torch.transform.parent)
            {
                var stand = torch.transform.parent.Find("Torch stand");
                if (stand) stand.gameObject.AddComponent<LanternTorchDisplay>().Fit(torch);
            }
            game.flow.Changed+=Phase;SessionLanguage.Changed+=Refresh;
            takeButton.onClick.AddListener(TakeTorch);recallButton.onClick.AddListener(()=>{torch.ReturnToStand();Refresh();});
            if(adaptiveModeButton)adaptiveModeButton.onClick.AddListener(()=>{game.SetAdaptiveStreakMode(!game.AdaptiveStreakMode);Refresh();});
            Refresh();
        }
        void OnDestroy(){if(game&&game.flow)game.flow.Changed-=Phase;SessionLanguage.Changed-=Refresh;}
        void Phase(SessionPhase phase){if(phase==SessionPhase.Briefing)torch.ReturnToStand();Refresh();}
        void Update()
        {
            bool close=Vector3.ProjectOnPlane(game.head.position-npc.position,Vector3.up).magnitude<5.5f;
            bool show=(game.flow.Phase==SessionPhase.Playing||game.flow.Phase==SessionPhase.Briefing)&&close;
            if(guidePanel.gameObject.activeSelf!=show)guidePanel.gameObject.SetActive(show);
            if(Time.frameCount%15==0)Refresh();
        }
        public void Refresh()
        {
            if(!guidance)return;
            var next=game.stations.FirstOrDefault(s=>!s.Solved);
            guidance.text=CanUseTorch?
                SessionLanguage.Text("Your torch is ready.\nFind lantern "+(next?next.stationNumber.ToString("00"):"—")+" and touch its glowing wick.\nKeep the torch for all three rounds.","火把已领取。\n寻找 "+(next?next.stationNumber.ToString("00"):"—")+" 号灯笼，用火焰碰发光的灯芯。\n三轮答题都可以使用这支火把。"):
                SessionLanguage.Text("Welcome to the lantern festival.\nTake the torch, then visit three lanterns.\nSolve each riddle to light it.","欢迎来到灯会。\n先领取火把，再寻找三盏灯笼。\n答对谜题，就能将它点亮。");
            takeButton.gameObject.SetActive(!CanUseTorch);takeButton.interactable=game.flow.AcceptsGameplay;
            recallButton.gameObject.SetActive(CanUseTorch);
            GardenUI.Label(takeButton,SessionLanguage.Text("TAKE TORCH · LEFT HAND","领取火把 · 左手"));
            GardenUI.Label(recallButton,SessionLanguage.Text("RETURN TORCH TO STAND","将火把放回支架"));
            if(adaptiveModeButton)
            {
                bool canSwitch=game.SolvedCount==0&&game.TotalAttempts==0;
                adaptiveModeButton.gameObject.SetActive(canSwitch);
                GardenUI.Label(adaptiveModeButton,game.AdaptiveStreakMode
                    ?SessionLanguage.Text("MODE: IRT ADAPTIVE (42 RIDDLES) → CLASSIC","模式：IRT 自适应 42 题库 → 切回经典")
                    :SessionLanguage.Text("MODE: CLASSIC 3-ROUND → TRY IRT ADAPTIVE","模式：经典三轮 → 切换 IRT 自适应挑战"));
            }
        }
    }
}
