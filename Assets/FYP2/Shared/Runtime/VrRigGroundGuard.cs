using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

namespace FYP2.Shared
{
    /// <summary>
    /// Prevents VR XR Origin + CharacterController rigs from collapsing to zero height on frame 0,
    /// tunneling through thin boardwalk/pavilion floor colliders on scene-load deltaTime spikes,
    /// or getting wedged underground on scene transitions (e.g., Cultural Roaming <-> Main Menu).
    /// </summary>
    public sealed class VrRigGroundGuard : MonoBehaviour
    {
        static VrRigGroundGuard instance;

        readonly List<(ContinuousMoveProviderBase provider, bool originalGravity)> pausedGravity =
            new List<(ContinuousMoveProviderBase, bool)>();
        float gravityResumeTime;
        bool restoringGravity;
        XROrigin activeOrigin;
        CharacterController activeController;
        readonly RaycastHit[] groundHits = new RaycastHit[16];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("FYP2_VrRigGroundGuard");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<VrRigGroundGuard>();
        }

        void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            BindSceneRig();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BindSceneRig();
        }

        void BindSceneRig()
        {
            pausedGravity.Clear();
            restoringGravity = false;
            // Roaming owns its rig, spawn and fall recovery. Its raised platforms
            // and overhead props must not be treated as a new floor by this guard.
            if (SceneManager.GetActiveScene().name == FYP2.Hub.SceneTravel.CulturalRoamingScene)
            {
                activeOrigin = null;
                activeController = null;
                return;
            }
            activeOrigin = FindObjectOfType<XROrigin>();
            activeController = activeOrigin ? activeOrigin.GetComponent<CharacterController>() : null;

            foreach (var driver in FindObjectsOfType<CharacterControllerDriver>(true))
            {
                if (driver.minHeight < 1.0f)
                {
                    driver.minHeight = 1.0f;
                }
            }

            if (activeController != null)
            {
                if (activeController.height < 1.0f) activeController.height = 1.36f;
                if (activeController.skinWidth > 0.05f) activeController.skinWidth = 0.04f;
                Vector3 c = activeController.center;
                float minCenterY = activeController.height * 0.5f + activeController.skinWidth;
                if (c.y < minCenterY)
                {
                    c.y = minCenterY;
                    activeController.center = c;
                }
            }

            // Suppress gravity during the initial 0.65s scene-load frame hitch window so a large deltaTime
            // never drives CharacterController straight through thin mesh/box floor colliders.
            foreach (var mp in FindObjectsOfType<ContinuousMoveProviderBase>(true))
            {
                if (mp.useGravity)
                {
                    pausedGravity.Add((mp, true));
                    mp.useGravity = false;
                }
            }
            if (pausedGravity.Count > 0)
            {
                gravityResumeTime = Time.unscaledTime + 0.65f;
                restoringGravity = true;
            }
        }

        void LateUpdate()
        {
            if (restoringGravity && Time.unscaledTime >= gravityResumeTime)
            {
                restoringGravity = false;
                for (int i = 0; i < pausedGravity.Count; i++)
                {
                    var entry = pausedGravity[i];
                    if (entry.provider != null) entry.provider.useGravity = entry.originalGravity;
                }
                pausedGravity.Clear();
            }

            if (!activeOrigin || !activeController || !activeController.enabled) return;
            Transform rig = activeOrigin.transform;
            Transform head = activeOrigin.Camera ? activeOrigin.Camera.transform : rig;

            // Keep driver minimum height enforced even if reconfigured at runtime.
            var driver = activeOrigin.GetComponent<CharacterControllerDriver>();
            if (driver && driver.minHeight < 1.0f) driver.minHeight = 1.0f;

            // Check walkable floor surface under the player's horizontal position (probe from 1.9m above feet, staying under pavilion roofs).
            Vector3 probeOrigin = new Vector3(head.position.x, rig.position.y + 1.9f, head.position.z);
            int count = Physics.RaycastNonAlloc(probeOrigin, Vector3.down, groundHits, 6.0f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            bool foundFloor = false;
            float bestFloorY = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (!hit.collider || hit.collider.transform.IsChildOf(rig)) continue;
                // Only accept reasonably walkable upward-facing surfaces (ignore walls/steep roofs)
                if (hit.normal.y < 0.55f) continue;
                // Ignore high ceiling roofs (> 1.85m above current rig feet)
                if (hit.point.y > rig.position.y + 1.85f) continue;
                if (hit.point.y > bestFloorY)
                {
                    bestFloorY = hit.point.y;
                    foundFloor = true;
                }
            }

            bool clippedUnderFloor = foundFloor && (bestFloorY > rig.position.y + 0.14f);
            bool fellIntoVoid = rig.position.y < -2.0f;

            if (clippedUnderFloor || fellIntoVoid)
            {
                float targetY = foundFloor ? (bestFloorY + 0.04f) : 0.05f;
                if (fellIntoVoid && !foundFloor)
                {
                    // Fallback wide raycast from sky if rig already dropped deep into void
                    int skyCount = Physics.RaycastNonAlloc(new Vector3(head.position.x, 12f, head.position.z), Vector3.down, groundHits, 30f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < skyCount; i++)
                    {
                        var hit = groundHits[i];
                        if (!hit.collider || hit.collider.transform.IsChildOf(rig) || hit.normal.y < 0.55f) continue;
                        if (hit.point.y < 4.0f && hit.point.y > bestFloorY)
                        {
                            bestFloorY = hit.point.y;
                            foundFloor = true;
                        }
                    }
                    if (foundFloor) targetY = bestFloorY + 0.04f;
                }

                activeController.enabled = false;
                Vector3 pos = rig.position;
                pos.y = targetY;
                rig.position = pos;
                Vector3 localHead = rig.InverseTransformPoint(head.position);
                float safeHeight = Mathf.Clamp(localHead.y > 0.5f ? localHead.y : 1.55f, 1.0f, 2.2f);
                activeController.height = safeHeight;
                activeController.center = new Vector3(localHead.x, safeHeight * 0.5f + activeController.skinWidth, localHead.z);
                Physics.SyncTransforms();
                activeController.enabled = true;
            }
        }
    }
}
