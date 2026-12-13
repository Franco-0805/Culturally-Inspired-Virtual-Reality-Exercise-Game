using System.Collections.Generic;
using UnityEngine;

namespace FYP2.Lantern
{
    /// <summary>
    /// Thermal-buoyancy Kongming Sky Lantern flight physics and courtyard firefly atmosphere.
    /// Launching a lit sky lantern after each solved riddle adds joyful festival spectacle
    /// while capping active instances to preserve 90 FPS PCVR performance (NFR-01).
    /// </summary>
    public sealed class KongmingLanternFlight : MonoBehaviour
    {
        const int MaxActiveLanterns = 12;
        const float MaxAltitude = 28f;

        static readonly List<KongmingLanternFlight> Active = new List<KongmingLanternFlight>();

        float velocityY;
        float age;
        float swayPhase;
        float swayAmp;
        Vector3 windDrift;
        Vector3 baseScale;
        Light warmLight;

        public static KongmingLanternFlight Launch(GameObject prefab, Vector3 origin, Texture2D paperTexture = null)
        {
            Active.RemoveAll(item => !item);
            while (Active.Count >= MaxActiveLanterns)
            {
                var oldest = Active[0];
                Active.RemoveAt(0);
                if (oldest) Destroy(oldest.gameObject);
            }

            GameObject go;
            if (prefab)
            {
                go = Instantiate(prefab, origin, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                go.name = "Released Kongming Sky Lantern";
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Released Kongming Sky Lantern";
                go.transform.position = origin;
                go.transform.localScale = new Vector3(0.32f, 0.38f, 0.32f);
                var col = go.GetComponent<Collider>();
                if (col) Destroy(col);
            }

            var mat = new Material(Shader.Find("Standard") ?? Shader.Find("Unlit/Color"));
            mat.color = new Color(1f, 0.88f, 0.68f);
            if (paperTexture) mat.mainTexture = paperTexture;
            mat.SetFloat("_Glossiness", 0.14f);
            mat.EnableKeyword("_EMISSION");
            if (paperTexture) mat.SetTexture("_EmissionMap", paperTexture);
            mat.SetColor("_EmissionColor", new Color(1.65f, 0.92f, 0.42f));
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("Paper") || r.name.Contains("Body") || r.name.Contains("Flame") || !prefab)
                    r.sharedMaterial = mat;
            }

            var flight = go.AddComponent<KongmingLanternFlight>();
            flight.baseScale = go.transform.localScale;
            flight.velocityY = 0.45f;
            flight.swayPhase = Random.Range(0f, Mathf.PI * 2f);
            flight.swayAmp = Random.Range(0.14f, 0.28f);
            flight.windDrift = new Vector3(Random.Range(-0.22f, 0.22f), 0f, Random.Range(0.12f, 0.35f));

            var lightGo = new GameObject("SkyLanternGlow");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = Vector3.up * 0.25f;
            flight.warmLight = lightGo.AddComponent<Light>();
            flight.warmLight.type = LightType.Point;
            flight.warmLight.color = new Color(1f, 0.65f, 0.22f);
            flight.warmLight.intensity = 1.6f;
            flight.warmLight.range = 4.5f;
            flight.warmLight.shadows = LightShadows.None;

            Active.Add(flight);
            return flight;
        }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            age += dt;
            // Thermal buoyancy acceleration opposed by quadratic air drag -> terminal rise ~1.25 m/s
            const float buoyancyAccel = 0.55f;
            const float dragCoeff = 0.35f;
            velocityY += (buoyancyAccel - dragCoeff * velocityY * Mathf.Abs(velocityY)) * dt;

            Vector3 sway = new Vector3(
                Mathf.Sin(age * 1.15f + swayPhase) * swayAmp,
                0f,
                Mathf.Cos(age * 0.92f + swayPhase) * swayAmp);
            transform.position += (Vector3.up * velocityY + windDrift + sway) * dt;
            transform.Rotate(0f, 9f * dt, 0f, Space.World);

            if (warmLight)
                warmLight.intensity = (1.45f + 0.25f * Mathf.Sin(age * 7.5f + swayPhase)) * Mathf.Clamp01(1f - (transform.position.y - 16f) / 12f);

            if (transform.position.y > 22f)
            {
                float fade = Mathf.Clamp01(1f - (transform.position.y - 22f) / (MaxAltitude - 22f));
                transform.localScale = baseScale * Mathf.Max(0.05f, fade);
            }
            if (transform.position.y >= MaxAltitude || age > 35f)
            {
                Active.Remove(this);
                Destroy(gameObject);
            }
        }
    }

    /// <summary>
    /// Gentle golden courtyard fireflies ambient particle system for the Lantern Festival night.
    /// </summary>
    public sealed class LanternFirefliesVfx : MonoBehaviour
    {
        Material fireflyMat;
        Texture2D disc;

        public static LanternFirefliesVfx Install(Transform parent, Vector3 center)
        {
            var go = new GameObject("Courtyard Fireflies");
            go.transform.SetParent(parent, false);
            go.transform.position = center + Vector3.up * 2.2f;
            var vfx = go.AddComponent<LanternFirefliesVfx>();
            vfx.Build();
            return vfx;
        }

        void Build()
        {
            disc = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                float a = Mathf.Clamp01(1f - d);
                disc.SetPixel(x, y, new Color(1f, 0.92f, 0.58f, a * a * a));
            }
            disc.Apply(false, true);

            var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            fireflyMat = new Material(shader) { name = "Courtyard firefly glow" };
            fireflyMat.mainTexture = disc;
            fireflyMat.SetFloat("_Mode", 2f);
            fireflyMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            fireflyMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            fireflyMat.SetInt("_ZWrite", 0);
            fireflyMat.EnableKeyword("_ALPHABLEND_ON");
            fireflyMat.renderQueue = 3000;

            var ps = gameObject.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.11f);
            main.startColor = new Color(1f, 0.86f, 0.42f, 0.78f);
            main.maxParticles = 45;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 8f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(11f, 3.2f, 11f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.4f;

            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = fireflyMat;
        }

        void OnDestroy()
        {
            if (fireflyMat) Destroy(fireflyMat);
            if (disc) Destroy(disc);
        }
    }
}
