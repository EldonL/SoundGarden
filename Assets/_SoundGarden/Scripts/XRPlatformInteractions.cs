using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;

namespace SoundGarden
{
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class XRPlatformInteractions : MonoBehaviour
    {
        [SerializeField] Behaviour[] picoBehaviours = System.Array.Empty<Behaviour>();
        [SerializeField] Behaviour[] questBehaviours = System.Array.Empty<Behaviour>();
        [SerializeField] GameObject picoRig;
        [SerializeField] GameObject questRig;
        [SerializeField] Collider picoOnlyCollider;
        [SerializeField] Collider sharedGrabCollider;
        [SerializeField] bool questColliderIsTrigger;

        void Awake()
        {
            var loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
            if (loader) Apply(loader);
            else StartCoroutine(WaitForLoader());
        }

        IEnumerator WaitForLoader()
        {
            // XR normally initializes before the first scene. Deferred initialization
            // can take a few frames, so leave both setups disabled until it completes.
            XRLoader loader;
            do
            {
                yield return null;
                loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
            } while (!loader);
            Apply(loader);
        }

        void Apply(XRLoader loader)
        {
            string type = loader.GetType().FullName;
            // SoundGarden's Android targets use native PICO and Meta OpenXR.
            bool pico = type == "ByteDance.PICO.XR.PXR_Loader";
            bool quest = type == "UnityEngine.XR.OpenXR.OpenXRLoader" ||
                type == "Unity.XR.Oculus.OculusLoader";
            if (!pico && !quest)
            {
                Debug.LogWarning($"SoundGarden has no interaction setup for XR loader '{type}'.", this);
                return;
            }

            if (sharedGrabCollider) sharedGrabCollider.isTrigger = quest && questColliderIsTrigger;
            if (picoOnlyCollider) picoOnlyCollider.enabled = pico;
            SetEnabled(picoBehaviours, pico);
            SetEnabled(questBehaviours, quest);
            if (picoRig) picoRig.SetActive(pico);
            if (questRig) questRig.SetActive(quest);
        }

        static void SetEnabled(Behaviour[] behaviours, bool enabled)
        {
            foreach (var behaviour in behaviours)
                if (behaviour) behaviour.enabled = enabled;
        }
    }
}
