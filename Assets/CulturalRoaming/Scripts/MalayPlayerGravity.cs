using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace CulturalRoaming
{
    // The XR move provider already moves the CharacterController and knows about locomotion locks.
    // Enable its gravity only for the Malay track so other tracks retain their own settings.
    public sealed class MalayPlayerGravity : MonoBehaviour
    {
        struct ProviderSettings
        {
            public ContinuousMoveProviderBase provider;
            public bool flying, gravity;
            public ContinuousMoveProviderBase.GravityApplicationMode mode;
        }

        CulturalRoamingModule module;
        ProviderSettings[] settings;
        bool applied;
        CharacterController playerController;
        float originalStepOffset;

        public void Initialize(CulturalRoamingModule owner)
        {
            module = owner;
            playerController = owner.origin.GetComponent<CharacterController>();
            if (playerController) originalStepOffset = playerController.stepOffset;
            var providers = owner.origin.GetComponentsInChildren<ContinuousMoveProviderBase>(true);
            settings = new ProviderSettings[providers.Length];
            for (var i = 0; i < providers.Length; ++i)
                settings[i] = new ProviderSettings { provider = providers[i], flying = providers[i].enableFly,
                    gravity = providers[i].useGravity, mode = providers[i].gravityApplicationMode };
        }

        void Update()
        {
            if (!module || settings == null) return;
            bool active = module.InMalay && !module.IsTravelling;
            if (active == applied) return;
            if (!active) { Restore(); return; }

            ContinuousMoveProviderBase gravityProvider = null;
            foreach (var item in settings)
                if (item.provider && item.provider.isActiveAndEnabled) { gravityProvider = item.provider; break; }
            if (!gravityProvider) return;

            foreach (var item in settings)
            {
                if (!item.provider) continue;
                item.provider.enableFly = false;
                item.provider.useGravity = item.provider == gravityProvider;
                if (item.provider == gravityProvider)
                    item.provider.gravityApplicationMode = ContinuousMoveProviderBase.GravityApplicationMode.Immediately;
            }
            // A 0.5 m auto-step lifts the capsule into the mosque doorway lintel.
            // Keep a modest step height while retaining normal stairs and gravity.
            if (playerController) playerController.stepOffset = .25f;
            applied = true;
        }

        void Restore()
        {
            if (!applied) return;
            foreach (var item in settings)
            {
                if (!item.provider) continue;
                item.provider.enableFly = item.flying;
                item.provider.useGravity = item.gravity;
                item.provider.gravityApplicationMode = item.mode;
            }
            if (playerController) playerController.stepOffset = originalStepOffset;
            applied = false;
        }

        void OnDisable() { Restore(); }
    }
}
