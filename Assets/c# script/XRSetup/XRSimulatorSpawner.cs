using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#endif

public class XRSimulatorSpawner : MonoBehaviour
{
    public GameObject xrSimulatorPrefab;
    [SerializeField] private float editorBodySpeedMultiplier;

    void Awake()
    {
#if UNITY_EDITOR
        var simulatorObject = GameObject.Find("XR Device Simulator");
        if (simulatorObject == null && xrSimulatorPrefab != null)
            simulatorObject = Instantiate(xrSimulatorPrefab);

        if (editorBodySpeedMultiplier > 0f && simulatorObject != null &&
            simulatorObject.TryGetComponent(out XRDeviceSimulator simulator))
            simulator.keyboardBodyTranslateMultiplier = editorBodySpeedMultiplier;
#endif
    }
}
