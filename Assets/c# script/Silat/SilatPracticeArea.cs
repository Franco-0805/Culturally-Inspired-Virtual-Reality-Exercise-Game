using UnityEngine;

namespace Silat
{
    // A visual room-scale boundary. Never moves or clamps the tracked headset.
    [DefaultExecutionOrder(-100)]
    public sealed class SilatPracticeArea : MonoBehaviour
    {
        public SilatActivation station;
        public Vector2 size = new Vector2(2, 2);
        public Renderer[] border = new Renderer[0];
        public bool IsPaused { get; private set; }
        string previousTitle, previousInstruction, previousProgress;
        MaterialPropertyBlock properties;
        public Quaternion Facing => Quaternion.Euler(0, transform.eulerAngles.y, 0);
        public Vector3 Anchor(float eyeY) => new Vector3(transform.position.x, eyeY, transform.position.z);
        public bool Contains(Vector3 head, float inset = 0)
        {
            var local = Quaternion.Inverse(Facing) * (head - transform.position);
            return Mathf.Abs(local.x) <= size.x * .5f - inset && Mathf.Abs(local.z) <= size.y * .5f - inset;
        }
        void Update()
        {
            if (!station || !station.head) return;
            bool active = (station.training && station.training.IsRunning) ||
                station.CurrentPhase == SilatActivation.Phase.Countdown ||
                station.CurrentPhase == SilatActivation.Phase.Holding ||
                station.CurrentPhase == SilatActivation.Phase.WarmingUp;
            bool outside = active && !Contains(station.head.position, IsPaused ? .08f : 0);
            if (outside != IsPaused)
            {
                IsPaused = outside;
                if (outside)
                {
                    previousTitle = station.title.text; previousInstruction = station.instruction.text;
                    previousProgress = station.progressLabel.text;
                }
                else
                {
                    station.title.text = previousTitle; station.instruction.text = previousInstruction;
                    station.progressLabel.text = previousProgress;
                }
                if (station.coach) station.coach.Paused = outside || !station.HasFocus;
            }
            if(outside && station.coach)station.coach.Paused=true;
            properties = properties ?? new MaterialPropertyBlock();
            properties.SetColor("_Color", outside ? new Color(1, .25f, .08f) : new Color(.25f, .65f, .55f));
            foreach (var renderer in border) if (renderer) renderer.SetPropertyBlock(properties);
        }
        public void ShowPrompt()
        {
            station.title.text = "RETURN TO YOUR MAT";
            station.instruction.text = "Move back inside the practice mat. Training resumes when you return.";
            station.progressLabel.text = "PAUSED / OUTSIDE PRACTICE AREA";
        }
        void OnDisable()
        {
            if (IsPaused && station && station.coach) station.coach.Paused = !station.HasFocus;
            IsPaused = false;
        }
    }
}
