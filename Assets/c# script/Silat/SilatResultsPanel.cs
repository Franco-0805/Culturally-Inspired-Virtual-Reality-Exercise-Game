using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Silat
{
    /// <summary>Runtime result view for the head-and-hands-only prototype score.</summary>
    public sealed class SilatResultsPanel : MonoBehaviour
    {
        public SilatActivation station;
        public GameObject root;
        public TMP_Text score;
        public TMP_Text accuracy;
        public TMP_Text synchronization;
        public TMP_Text trackingNote;
        public Button trainAgain;
        public Button continueButton;
        SilatScoreHistory history;

        void Awake()
        {
            if (trainAgain) trainAgain.onClick.AddListener(TrainAgain);
            if (continueButton) continueButton.onClick.AddListener(ContinueToStart);
        }
        void OnDestroy()
        {
            if (trainAgain) trainAgain.onClick.RemoveListener(TrainAgain);
            if (continueButton) continueButton.onClick.RemoveListener(ContinueToStart);
        }
        public void Show(float total, float accuracyScore, float syncScore, int trackedSamples,float coverage=1f,bool hasSync=true,bool measuredSpan=true,bool saveFailed=false,string scoreScope="Hand-position estimate.")
        {
            if (root) root.SetActive(true);
            if (history == null && root && continueButton && accuracy) history = new SilatScoreHistory(this);
            history?.Hide();
            if (score) score.text = trackedSamples>0?$"{Mathf.RoundToInt(total)}<size=30>/100</size>":"--<size=30>/100</size>";
            if (accuracy) accuracy.text = trackedSamples>0?$"ACCURACY     {Mathf.RoundToInt(accuracyScore)}%":"ACCURACY     --";
            if (synchronization) synchronization.text = trackedSamples>0&&hasSync?$"SYNCHRONIZATION     {Mathf.RoundToInt(syncScore)}%":"SYNCHRONIZATION     --";
            if (trackingNote)
            {
                string span = measuredSpan ? "Arm span calibrated." : "Arm span estimated.";
                string menu = station && station.UsesBareHands ? " Look at a button and pinch." : "";
                trackingNote.text = trackedSamples > 0
                    ? $"{scoreScope} Tracking coverage {coverage:P0}.\n{span}{menu}"
                    : $"Insufficient tracking data ({coverage:P0} coverage). Please try again.{menu}";
            }
            if (trackingNote && saveFailed) trackingNote.text = "This score could not be saved. " + trackingNote.text;
        }
        public void Hide()
        {
            history?.Hide();
            if (root) root.SetActive(false);
        }
        void TrainAgain()
        {
            Hide();
            if (station && station.training) station.training.TryBegin();
        }
        void ContinueToStart()
        {
            Hide();
            if (station) station.ResetSession();
        }
    }
}
