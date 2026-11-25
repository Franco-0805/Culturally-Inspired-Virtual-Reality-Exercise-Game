using UnityEngine;
public class SceneTeleport:MonoBehaviour
{
    public string sceneName;
    public void ConfirmTravel(){FYP2.Hub.SceneTravel.Load(sceneName);}
}
