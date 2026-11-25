using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace FYP2.TaiChi
{
    // Keep editor controller translation usable without an on-screen help banner.
    public sealed class TaiChiSimulatorHelp : MonoBehaviour
    {
        public TMP_FontAsset font;
        void OnEnable()
        {
            // A script reload can leave the previous version's runtime canvas alive.
            var oldBanner=transform.Find("Simulator position controls");
            if(oldBanner){oldBanner.gameObject.SetActive(false);Destroy(oldBanner.gameObject);}
        }
        void Start()
        {
#if UNITY_EDITOR
            var simulator = FindObjectOfType<XRDeviceSimulator>();
            if (simulator)
            {
                simulator.axis2DTargets = XRDeviceSimulator.Axis2DTargets.Position;
                simulator.keyboardTranslateSpace = XRDeviceSimulator.Space.Screen;
            }
#endif
            enabled = false;
        }
    }
}
