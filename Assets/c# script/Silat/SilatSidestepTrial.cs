using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Silat
{
    [DefaultExecutionOrder(1400)]
    public sealed class SilatSidestepTrial:MonoBehaviour
    {
        public SilatActivation station;
        public SilatTrainingRoutine trial;
        public SilatTrainingRoutine punchTrial;
        public SilatTrainingRoutine combinationTrial;
        Button button,punchButton,combinationButton;
        SilatTrainingRoutine savedRoutine;
        SilatTrainingRoutine[] savedPractice;
        bool selected;
        Vector2 position,size;
        TMP_Text mainLabel;
        float originalFontSize;
        bool? lastLayout;
        void Start()
        {
            var original=(RectTransform)station.startButton.transform;
            position=original.anchoredPosition;size=original.sizeDelta;
            mainLabel=station.startButton.GetComponentInChildren<TMP_Text>();if(mainLabel)originalFontSize=mainLabel.fontSize;
            button=Instantiate(station.startButton,original.parent);button.name="Try Blender Sidestep";
            button.onClick=new Button.ButtonClickedEvent();button.onClick.AddListener(SelectTrial);
            var text=button.GetComponentInChildren<TMP_Text>();if(text){text.text="TRY SIDESTEP";text.fontSize=26;}
            button.gameObject.SetActive(false);
            if(punchTrial)
            {
                punchButton=Instantiate(station.startButton,original.parent);punchButton.name="Try Blender Punch";
                punchButton.onClick=new Button.ButtonClickedEvent();punchButton.onClick.AddListener(SelectPunch);
                var label=punchButton.GetComponentInChildren<TMP_Text>();if(label){label.text="TRY PUNCH";label.fontSize=24;}
                punchButton.gameObject.SetActive(false);
            }
            if(combinationTrial)
            {
                combinationButton=Instantiate(station.startButton,original.parent);combinationButton.name="Try Silat Combo";
                combinationButton.onClick=new Button.ButtonClickedEvent();combinationButton.onClick.AddListener(SelectCombination);
                var label=combinationButton.GetComponentInChildren<TMP_Text>();if(label){label.text="TRY COMBO";label.fontSize=22;}
                combinationButton.gameObject.SetActive(false);
            }
        }
        public void SelectTrial()
        {
            Select(trial);
        }
        public void SelectPunch(){Select(punchTrial);}
        public void SelectCombination(){Select(combinationTrial,1);}
        void Select(SilatTrainingRoutine routine,int repeats=3)
        {
            if(selected||!routine||station.training.CurrentStage!=SilatTrainingSession.Stage.Ready)return;
            savedRoutine=station.training.routine;savedPractice=station.training.practiceRoutines;selected=true;
            station.training.routine=routine;
            station.training.practiceRoutines=new SilatTrainingRoutine[repeats];
            for(int i=0;i<repeats;i++)station.training.practiceRoutines[i]=routine;
            if(!station.training.TryBegin())Restore();
        }
        void Update()
        {
            if(!button)return;
            if(selected&&station.training.CurrentStage==SilatTrainingSession.Stage.Unavailable)Restore();
            bool show=station.training.CurrentStage==SilatTrainingSession.Stage.Ready;
            // All four button transforms depend only on whether the trial menu is open.
            if (lastLayout == show) return;
            lastLayout = show;
            button.gameObject.SetActive(show);
            var original=(RectTransform)station.startButton.transform;
            if(combinationButton)
            {
                original.sizeDelta=show?new Vector2(200,size.y):size;
                original.anchoredPosition=show?position+Vector2.left*315:position;
                if(mainLabel){mainLabel.fontSize=show?22:originalFontSize;mainLabel.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,show?190:size.x-10);}
                LayoutTrial(button,show,-105);
                LayoutTrial(punchButton,show,105);
                LayoutTrial(combinationButton,show,315);
                return;
            }
            float width=punchButton?220:310;
            if(mainLabel)mainLabel.fontSize=show&&punchButton?24:originalFontSize;
            original.sizeDelta=show?new Vector2(width,size.y):size;
            original.anchoredPosition=show&&!punchButton?position+Vector2.left*190:position;
            var rect=(RectTransform)button.transform;rect.sizeDelta=new Vector2(width,size.y);
            rect.anchoredPosition=position+(punchButton?Vector2.left*245:Vector2.right*190);
            if(punchButton)
            {
                punchButton.gameObject.SetActive(show);
                var punchRect=(RectTransform)punchButton.transform;punchRect.sizeDelta=new Vector2(width,size.y);punchRect.anchoredPosition=position+Vector2.right*245;
            }
        }
        void OnEnable() { lastLayout = null; }
        void LayoutTrial(Button target,bool show,float x)
        {
            if(!target)return;
            target.gameObject.SetActive(show);
            var rect=(RectTransform)target.transform;rect.sizeDelta=new Vector2(200,size.y);rect.anchoredPosition=position+Vector2.right*x;
            var label=target.GetComponentInChildren<TMP_Text>();if(label){label.fontSize=22;label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,190);}
        }
        void Restore(){if(!selected)return;station.training.routine=savedRoutine;station.training.practiceRoutines=savedPractice;selected=false;}
        void OnDestroy(){Restore();if(button)Destroy(button.gameObject);if(punchButton)Destroy(punchButton.gameObject);if(combinationButton)Destroy(combinationButton.gameObject);}
    }
}
