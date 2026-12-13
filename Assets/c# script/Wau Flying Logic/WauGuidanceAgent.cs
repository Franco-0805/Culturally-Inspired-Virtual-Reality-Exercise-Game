/// <summary>Chooses the guide's next-step advice from the current Wau round state.</summary>
public static class WauGuidanceAgent
{
    public enum Stage { Arrival, Assembly, Outside, Ready, Launch, Landing, RoundFinished }

    public static string NextStep(Stage stage)
    {
        switch (stage)
        {
            case Stage.Arrival:
                return "Follow the stone path into Padang Wau. Build your Wau at the workbench.";
            case Stage.Outside:
                return "Follow me out through the gate to the outdoor launch stand.";
            case Stage.Launch:
                return "Aim at the Wau on its outdoor stand and select it to launch.";
            case Stage.Landing:
                return "Visit the woman by the pavilion for your scores. Replay once the Wau lands.";
            case Stage.RoundFinished:
                return "Visit the woman by the pavilion for your scores, or select Play to fly again.";
            default:
                return "Aim at the floating Play button to prepare the Wau.";
        }
    }
}
