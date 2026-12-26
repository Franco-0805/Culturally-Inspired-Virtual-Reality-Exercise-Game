using UnityEngine;

namespace CulturalRoaming
{
    /// <summary>Keep a separate safe floor position for each visit to either terrain.</summary>
    public sealed class ChineseFallRecovery : MonoBehaviour
    {
        CulturalRoamingModule module;
        Terrain mountain, island, active;
        Vector3 lastFloor;
        bool hasFloor;
        float nextSample;
        readonly RaycastHit[] hits = new RaycastHit[24];

        public void Initialize(CulturalRoamingModule owner)
        {
            module = owner;
            mountain = owner.chineseArea ? owner.chineseArea.transform.root.GetComponentInChildren<Terrain>(true) : null;
            island = owner.malayArea ? owner.malayArea.GetComponentInChildren<Terrain>(true) : null;
        }

        void Update()
        {
            if (!module || module.IsTravelling || !module.origin || !module.origin.Camera)
            {
                active = null;
                return;
            }
            var terrain = module.InChinese ? mountain : module.InMalay ? island : null;
            if (!terrain || !terrain.terrainData) { active = null; return; }
            if (active != terrain)
            {
                active = terrain;
                nextSample = 0;
                hasFloor = false;
            }

            Vector3 eye = module.origin.Camera.transform.position;
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            bool within = eye.x >= origin.x && eye.x <= origin.x + size.x &&
                          eye.z >= origin.z && eye.z <= origin.z + size.z;
            if (!within)
            {
                if (eye.y < origin.y - 3f) Recover();
                return;
            }
            float ground = terrain.SampleHeight(eye) + origin.y;
            if (eye.y < ground - 2f) { Recover(); return; }
            if (Time.time < nextSample || eye.y < ground + .4f) return;
            nextSample = Time.time + .2f;
            int count = Physics.RaycastNonAlloc(eye,Vector3.down,hits,3f,~0,QueryTriggerInteraction.Ignore);
            float height = module.origin.CameraInOriginSpaceHeight;
            float nearest = float.PositiveInfinity;
            for (int i=0;i<count;i++)
            {
                var h = hits[i];
                if (h.distance >= nearest || h.distance < .35f || h.normal.y < .68f ||
                    Mathf.Abs(height-h.distance) > .24f || h.rigidbody ||
                    h.collider.transform.IsChildOf(module.origin.transform)) continue;
                nearest = h.distance;
                lastFloor = h.point;
                hasFloor = true;
            }
        }

        void Recover()
        {
            var spawn = module.InChinese ? module.chineseSpawn : module.malaySpawn;
            if (!hasFloor && !spawn) return;
            // Preserve the live tracked height even if the previous sample was crouched.
            var floor = hasFloor ? lastFloor : spawn.position;
            var target = floor + Vector3.up * (module.origin.CameraInOriginSpaceHeight + .04f);
            var controllers = module.origin.GetComponentsInChildren<CharacterController>();
            try
            {
                for (int i=0;i<controllers.Length;i++)
                {
                    if (!controllers[i].enabled) controllers[i] = null;
                    else controllers[i].enabled = false;
                }
                module.origin.MoveCameraToWorldLocation(target);
                Physics.SyncTransforms();
            }
            finally
            {
                foreach(var c in controllers) if(c) c.enabled = true;
            }
        }
    }
}
