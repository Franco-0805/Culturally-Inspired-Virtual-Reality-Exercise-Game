using UnityEngine;
namespace CulturalRoaming
{
    /// <summary>Night-only lighting for the Chinese courtyard and arena approach.</summary>
    public sealed class ChineseStreetLampLighting : MonoBehaviour
    {
        public float nightIntensity=4.2f;
        Light lamp; Renderer[] surfaces; MaterialPropertyBlock properties;
        CulturalRoamingModule module; IslandDayNightCycle cycle;
        void Start(){module=FindObjectOfType<CulturalRoamingModule>();cycle=FindObjectOfType<IslandDayNightCycle>();lamp=GetComponentInChildren<Light>();surfaces=GetComponentsInChildren<Renderer>();properties=new MaterialPropertyBlock();}
        void LateUpdate()
        {
            if(!lamp||!cycle)return;
            float hour=cycle.CurrentHour;
            float dusk=hour>=12?Mathf.SmoothStep(0,1,Mathf.InverseLerp(17.25f,18.5f,hour)):1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,6.5f,hour));
            float brightness=module&&module.InChinese?dusk:0;
            lamp.intensity=nightIntensity*brightness;lamp.enabled=brightness>.001f;
            foreach(var surface in surfaces){surface.GetPropertyBlock(properties);properties.SetColor("_EmissionColor",new Color(1,.8f,.52f)*brightness*1.8f);surface.SetPropertyBlock(properties);}
        }
        void OnDisable(){if(lamp)lamp.enabled=false;}
    }
}
