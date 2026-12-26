using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CulturalRoaming
{
    [RequireComponent(typeof(Light))]
    public sealed class IslandDayNightCycle : MonoBehaviour
    {
        [Range(0f, 24f)] public float startHour = 8f;
        [Min(10f)] public float fullDaySeconds = 480f;
        public bool cyclePaused;

        [SerializeField, Range(0f, 24f)] float currentHour = 8f;
        Light sun;
        CulturalRoamingModule module;
        CulturalRoamingHud hud;
        readonly List<Light> chineseLights=new List<Light>();
        readonly List<float> chineseLightIntensities=new List<float>();
        Material runtimeSkybox;
        Material originalSkybox;
        Color originalAmbientSky, originalAmbientEquator, originalAmbientGround;
        float originalAmbientIntensity, originalReflectionIntensity;
        Quaternion originalRotation;
        Color originalSunColor;
        float originalSunIntensity;
        Light originalRenderSun;
        LightShadows originalShadows;
        GameObject moon;
        Light moonLight;
        Material moonMaterial, lunarSurface;
        Vector3 moonDirection;
        readonly List<Light> streetLights = new List<Light>();
        readonly List<GameObject> streetBulbs = new List<GameObject>();
        readonly List<Light> interiorLights = new List<Light>();

        float appliedChineseNight = -1f;
        bool? appliedLampState;

        public float CurrentHour => currentHour;

        void Start() { module = FindObjectOfType<CulturalRoamingModule>(); hud=FindObjectOfType<CulturalRoamingHud>(); }

        public void RestartDay()
        {
            currentHour = Mathf.Repeat(startHour, 24f);
            Apply();
        }

        void OnEnable()
        {
            sun = GetComponent<Light>();
            currentHour = Mathf.Repeat(startHour, 24f);
            originalSkybox = RenderSettings.skybox;
            originalAmbientSky = RenderSettings.ambientSkyColor;
            originalAmbientEquator = RenderSettings.ambientEquatorColor;
            originalAmbientGround = RenderSettings.ambientGroundColor;
            originalAmbientIntensity = RenderSettings.ambientIntensity;
            originalReflectionIntensity = RenderSettings.reflectionIntensity;
            originalRotation = transform.rotation;
            originalSunColor = sun.color;
            originalSunIntensity = sun.intensity;
            originalShadows = sun.shadows;
            originalRenderSun = RenderSettings.sun;
            if (originalSkybox && originalSkybox.HasProperty("_Exposure"))
            {
                runtimeSkybox = new Material(originalSkybox) { name = "Island Day Night Sky (Runtime)" };
                RenderSettings.skybox = runtimeSkybox;
            }
            RenderSettings.sun = sun;
            appliedChineseNight = -1f;
            appliedLampState = null;
            BuildNightLighting();
            Apply();
        }

        void Update()
        {
            if(module&&module.InChinese){if(!hud)hud=FindObjectOfType<CulturalRoamingHud>();if(hud){currentHour=Mathf.Repeat(hud.ChineseMinutes/60f,24f);Apply();}return;}
            if (cyclePaused || fullDaySeconds <= 0f || (module && (!module.InMalay || module.IsResting))) return;
            currentHour = Mathf.Repeat(currentHour + Time.deltaTime * 24f / fullDaySeconds, 24f);
            Apply();
        }

        void LateUpdate()
        {
            if (moon && module && module.origin && module.origin.Camera)
                moon.transform.position = module.origin.Camera.transform.position + moonDirection * 120f;
        }

        void BuildNightLighting()
        {
            moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moon.name = "Moon (Night Sky)";
            moon.transform.localScale = Vector3.one * 9f;
            var moonCollider = moon.GetComponent<Collider>();
            if (moonCollider) Destroy(moonCollider);
            moonMaterial = new Material(Shader.Find("Standard"));
            moonMaterial.name = "Moon Glow (Runtime)";
            moonMaterial.color = new Color(.85f, .91f, 1f);
            moonMaterial.EnableKeyword("_EMISSION");
            moonMaterial.SetColor("_EmissionColor", new Color(.7f, .78f, 1f) * 2f);
            var lunarTemplate=Resources.Load<Material>("ChineseMoonSurface");
            lunarSurface=lunarTemplate?new Material(lunarTemplate):new Material(moonMaterial);
            moon.GetComponent<Renderer>().sharedMaterial=lunarSurface;
            moon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            moonLight = new GameObject("Moonlight").AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.color = new Color(.53f, .65f, 1f);
            moonLight.shadows = LightShadows.Soft;
            moonLight.shadowStrength=.45f;moonLight.shadowBias=.05f;moonLight.shadowNormalBias=.2f;

            BuildChineseNightLighting();
            var owner = FindObjectOfType<CulturalRoamingModule>();
            if (!owner || !owner.malayArea) return;
            foreach (var lamp in owner.malayArea.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("Street_Lamp_7") &&
                            (!t.parent || !t.parent.name.StartsWith("Street_Lamp_7"))))
            {
                var renderers = lamp.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
                if (renderers.Length == 0) continue;
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                Vector3 bulbPosition = new Vector3(bounds.center.x, bounds.max.y - .15f, bounds.center.z);
                var light = new GameObject("Night Street Light").AddComponent<Light>();
                light.transform.SetParent(lamp, true);
                light.transform.position = bulbPosition;
                light.type = LightType.Point;
                light.range = 10f;
                light.color = new Color(1f, .78f, .48f);
                light.shadows = LightShadows.None;
                streetLights.Add(light);

                var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                glow.name = "Street Lamp Glow";
                glow.transform.SetParent(lamp, true);
                glow.transform.position = bulbPosition;
                glow.transform.localScale = Vector3.one * .16f;
                var collider = glow.GetComponent<Collider>();
                if (collider) Destroy(collider);
                glow.GetComponent<Renderer>().material = moonMaterial;
                glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                streetBulbs.Add(glow);
            }

            var all = owner.malayArea.GetComponentsInChildren<Transform>(true);
            var chandelier = all.FirstOrDefault(t => t.name.StartsWith("Chandelier to Sketchfab"));
            if (chandelier)
                AddInteriorLight(chandelier, "Mosque Chandelier Light",
                    chandelier.position + Vector3.down * 1.3f, 13f, 5f);
            var restaurant = all.FirstOrDefault(t => t.name == "Traditional Malay House - Restaurant");
            if (restaurant) AddRoomLights(restaurant, "Restaurant Night Light", 2);
            var beachHouse = all.FirstOrDefault(t => t.name == "Beach House");
            if (beachHouse) AddRoomLights(beachHouse, "Beach House Night Light", 1);
            var kapak = all.FirstOrDefault(t => t.name == "Traditional Throwing Area");
            if (kapak) AddKapakLights(kapak);
        }

        void BuildChineseNightLighting()
        {
            var root=GameObject.Find("Chinese track");if(!root)return;
            foreach(var prop in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Toro_LP")||t.name=="ChineseLamp")){
                var renderers=prop.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();if(renderers.Length==0)continue;
                var b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);
                ChineseLight(prop,"Chinese lantern night light",new Vector3(b.center.x,Mathf.Lerp(b.min.y,b.max.y,.65f),b.center.z),6f,1.8f);
            }
            foreach(var name in new[]{"HZ116","Low Big House","Vegetarian Refectory"}){
                var room=GameObject.Find(name);if(!room)continue;var rs=room.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
                for(int i=0;i<2;i++)ChineseLight(room.transform,name+" warm night light "+i,new Vector3(b.center.x+(i==0?-2.5f:2.5f),b.min.y+2.5f,b.center.z),9f,2.5f);
            }
            var stage=GameObject.Find("Ancient Chinese Arena");if(stage)foreach(float z in new[]{-41f,-32f})ChineseLight(stage.transform,"Arena night light",new Vector3(547.3f,10f,z),13f,2.4f);
        }
        void ChineseLight(Transform parent,string name,Vector3 position,float range,float intensity){var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(parent,true);light.transform.position=position;light.type=LightType.Point;light.color=new Color(1,.72f,.4f);light.range=range;light.shadows=LightShadows.None;light.intensity=0;chineseLights.Add(light);chineseLightIntensities.Add(intensity);}

        void AddKapakLights(Transform area)
        {
            var targets = area.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled && r.name.StartsWith("archery target"))
                .OrderBy(r => r.bounds.center.x).ToArray();
            if (targets.Length == 0) return;

            var bounds = targets[0].bounds;
            foreach (var target in targets.Skip(1)) bounds.Encapsulate(target.bounds);
            // Targets face the throwing line (-Z). Two downward-facing, shadowless
            // spotlights illuminate their faces without putting a light in the axe path.
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? bounds.min.x - .75f : bounds.max.x + .75f;
                var position = new Vector3(x, bounds.max.y + 2.3f, bounds.center.z - 3f);
                var light = new GameObject("Kapak Target Night Light " + (i + 1)).AddComponent<Light>();
                light.transform.SetParent(area, true);
                light.transform.position = position;
                light.transform.rotation = Quaternion.LookRotation(bounds.center - position, Vector3.up);
                light.type = LightType.Spot;
                light.spotAngle = 85f;
                light.range = Mathf.Max(10f, Vector3.Distance(position, bounds.center) + 3f);
                light.color = new Color(1f, .8f, .58f);
                light.intensity = 4f;
                light.shadows = LightShadows.None;
                interiorLights.Add(light);
            }
        }

        void AddRoomLights(Transform room, string name, int count)
        {
            var renderers = room.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            bool longX = bounds.size.x >= bounds.size.z;
            float spacing = (longX ? bounds.extents.x : bounds.extents.z) * .4f;
            for (int i = 0; i < count; i++)
            {
                float offset = count == 1 ? 0f : (i == 0 ? -spacing : spacing);
                var position = bounds.center;
                position.y = bounds.min.y + Mathf.Min(2.6f, bounds.size.y * .55f);
                if (longX) position.x += offset; else position.z += offset;
                AddInteriorLight(room, name + " " + (i + 1), position, 9f, 3.5f);
            }
        }

        void AddInteriorLight(Transform parent, string name, Vector3 position, float range, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, true);
            light.transform.position = position;
            light.type = LightType.Point;
            light.range = range;
            light.color = new Color(1f, .8f, .58f);
            light.shadows = LightShadows.None;
            light.intensity = 0f;
            interiorLights.Add(light);
            light.intensity = intensity;
        }

        void Apply()
        {
            // 06:00 sunrise, 12:00 overhead, 18:00 sunset.
            float elevation = (currentHour - 6f) * 15f;
            transform.rotation = Quaternion.Euler(elevation, -35f, 0f);
            float daylight = Mathf.Clamp01((Mathf.Sin(elevation * Mathf.Deg2Rad) + .08f) * 4f);
            float night = Mathf.Clamp01((.25f - daylight) * 4f);
            float warm = 1f - Mathf.Clamp01(Mathf.Abs(currentHour - 12f) / 6f);
            sun.intensity = Mathf.Lerp(.015f, 1.1f, daylight);
            sun.color = Color.Lerp(new Color(1f, .55f, .32f), new Color(1f, .92f, .79f), warm);
#if UNITY_ANDROID && !UNITY_EDITOR
            sun.shadows = LightShadows.None;
#else
            sun.shadows = daylight > .04f ? LightShadows.Soft : LightShadows.None;
#endif
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(.035f, .055f, .11f), new Color(.65f, .76f, .85f), daylight);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.045f, .055f, .09f), new Color(.55f, .58f, .52f), daylight);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(.02f, .025f, .045f), new Color(.3f, .26f, .19f), daylight);
            RenderSettings.ambientIntensity = Mathf.Lerp(.45f, 1f, daylight);
            RenderSettings.reflectionIntensity = Mathf.Lerp(.15f, 1f, daylight);
            if (runtimeSkybox) runtimeSkybox.SetFloat("_Exposure", Mathf.Lerp(.12f, 1.3f, daylight));
            float moonAngle = (currentHour - 18f) * Mathf.PI / 12f;
            moonDirection = new Vector3(Mathf.Cos(moonAngle), Mathf.Sin(moonAngle), .25f).normalized;
            if (moon && moon.activeSelf != (night > .08f)) moon.SetActive(night > .08f);
            if (moonLight)
            {
                moonLight.intensity = (module&&module.InChinese?.5f:.18f) * night;
                moonLight.color = module&&module.InChinese?new Color(.66f,.75f,1f):new Color(.53f,.65f,1f);
#if UNITY_ANDROID && !UNITY_EDITOR
                moonLight.shadows = LightShadows.None;
#else
                moonLight.shadows=module&&module.InChinese?LightShadows.Soft:LightShadows.None;
#endif
                moonLight.transform.rotation = Quaternion.LookRotation(-moonDirection, Vector3.up);
            }
            float chineseNight=module&&module.InChinese?1-Mathf.SmoothStep(0,1,daylight):0;
            // Lantern brightness changes during twilight. Street and room lights are binary.
            if (appliedChineseNight != chineseNight)
            {
                appliedChineseNight = chineseNight;
                for (int i=0; i<chineseLights.Count; i++)
                    if (chineseLights[i]) chineseLights[i].intensity = chineseLightIntensities[i] * chineseNight;
            }
            bool lightsOn = currentHour >= 18f || currentHour < 6f;
            if (appliedLampState == lightsOn) return;
            appliedLampState = lightsOn;
            foreach (var light in streetLights) if (light) light.intensity = lightsOn ? 3f : 0f;
            foreach (var light in interiorLights) if (light) light.enabled = lightsOn;
            foreach (var glow in streetBulbs) if (glow) glow.SetActive(lightsOn);
        }

        void OnDisable()
        {
            if (!sun) return;
            transform.rotation = originalRotation;
            sun.color = originalSunColor;
            sun.intensity = originalSunIntensity;
            sun.shadows = originalShadows;
            RenderSettings.sun = originalRenderSun;
            RenderSettings.ambientSkyColor = originalAmbientSky;
            RenderSettings.ambientEquatorColor = originalAmbientEquator;
            RenderSettings.ambientGroundColor = originalAmbientGround;
            RenderSettings.ambientIntensity = originalAmbientIntensity;
            RenderSettings.reflectionIntensity = originalReflectionIntensity;
            if (runtimeSkybox)
            {
                RenderSettings.skybox = originalSkybox;
                Destroy(runtimeSkybox);
            }
            if (moon) Destroy(moon);
            if (moonLight) Destroy(moonLight.gameObject);
            foreach (var light in streetLights) if (light) Destroy(light.gameObject);
            foreach (var light in interiorLights) if (light) Destroy(light.gameObject);
            foreach (var glow in streetBulbs) if (glow) Destroy(glow);
            foreach(var light in chineseLights)if(light)Destroy(light.gameObject);chineseLights.Clear();chineseLightIntensities.Clear();
            streetLights.Clear();
            interiorLights.Clear();
            streetBulbs.Clear();
            if (moonMaterial) Destroy(moonMaterial);
            if(lunarSurface)Destroy(lunarSurface);
        }
    }
}
