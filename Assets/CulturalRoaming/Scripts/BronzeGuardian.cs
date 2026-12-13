using UnityEngine;

namespace CulturalRoaming
{
    // Original visual rig, choreography, and cast-bronze feedback for the arena opponent.
    public sealed class BronzeGuardian : MonoBehaviour
    {
        public enum Form { Mountain, Wind, Awakened }
        public Form CurrentForm { get; private set; }
        public float Tempo => CurrentForm == Form.Mountain ? .92f : CurrentForm == Form.Wind ? 1.12f : 1.32f;
        public string Title => CurrentForm == Form.Mountain ? "STILL AS A MOUNTAIN" :
            CurrentForm == Form.Wind ? "SWIFT AS WIND" : "GOLDEN AWAKENING";

        Material bronze;
        AudioSource voice;
        AudioClip chime;
        GameObject visual;
        GuardianMotion motion;
        ArenaDuel duel;
        float pulse, wakeTime;
        bool awake, greeted;
        internal GuardianMotion Motion => motion;

        public void Initialize(ArenaDuel owner, Transform stage)
        {
            duel = owner;
            foreach(var original in GetComponentsInChildren<SkinnedMeshRenderer>())original.enabled=false;
            visual=Instantiate(Resources.Load<GameObject>("ArenaCombat/ShaolinGuardian"),transform,false);
            visual.name="Authored Shaolin Guardian";
            var scale=transform.lossyScale;
            visual.transform.localScale=new Vector3(1/scale.x,1/scale.y,1/scale.z);
            foreach(var animation in visual.GetComponentsInChildren<Animation>())animation.enabled=false;
            foreach(var animator in visual.GetComponentsInChildren<Animator>())animator.enabled=false;
            var shader = Resources.Load<Shader>("ArenaCombat/BronzeGuardian");
            bronze = new Material(shader);
            foreach(var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>())skin.sharedMaterial=bronze;
            motion = new GuardianMotion(transform, visual.transform);
            GetComponent<MonkHitFlash>()?.RefreshRenderers();
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1;
            voice.minDistance = 3;
            voice.maxDistance = 17;
            const int rate = 24000;
            var samples = new float[rate];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float w = 2 * Mathf.PI * 232 * t;
                samples[i] = (.42f * Mathf.Sin(w) + .22f * Mathf.Sin(w * 2.71f) +
                    .16f * Mathf.Sin(w * 4.16f) * Mathf.Exp(-12 * t)) * Mathf.Exp(-5 * t);
            }
            chime = AudioClip.Create("Cast bronze resonance", rate, 1, rate, false);
            chime.SetData(samples, 0);
        }

        public void Awaken()
        {
            awake = true;
            motion.Play(GuardianMotion.Action.Guard,.20f);
            CurrentForm = Form.Mountain;
            wakeTime = Time.time;
            Ring(.84f, .78f);
        }

        public void Impact(float energy)
        {
            var next = energy <= 35 ? Form.Awakened : energy <= 70 ? Form.Wind : Form.Mountain;
            bool changed = next != CurrentForm;
            CurrentForm = next;
            Ring(changed ? Tempo : 1.55f, changed ? .95f : .38f);
        }

        public void ReturnSalute()
        {
            awake = false;
            greeted = true;
            motion.Play(GuardianMotion.Action.Salute,.23f,1.65f,true);
            CurrentForm = Form.Mountain;
            Ring(.78f, .58f);
        }

        void Ring(float pitch, float volume)
        {
            pulse = 1;
            voice.pitch = pitch;
            voice.PlayOneShot(chime, volume);
        }

        void LateUpdate()
        {
            if (!duel) return;
            if (!awake && duel.ReadyForRound)
            {
                if (duel.NearArena && !greeted)
                {
                    greeted = true;
                    motion.Play(GuardianMotion.Action.Salute,.23f,1.65f,true);
                }
                else if (!duel.NearArena && greeted)
                {
                    greeted = false;
                    motion.Play(GuardianMotion.Action.Guard);
                }
            }

            motion.Update(Time.deltaTime);

            duel.UpdateOpponentPanel();
            pulse = Mathf.MoveTowards(pulse, 0, Time.deltaTime * 2);
            float light = awake ? .35f + .42f * (int)CurrentForm + .12f * Mathf.Sin((Time.time - wakeTime) * 4 * Tempo) : 0;
            bronze.SetFloat("_Glow", light + pulse);
        }

        void OnDestroy()
        {
            if(visual)Destroy(visual);
            motion?.Dispose();
            Destroy(bronze);
            Destroy(chime);
        }
    }
}
