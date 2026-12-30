using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace SoundGarden
{
    // Used only on the PICO variant of the CornerStone demonstration targets.
    public sealed class PicoDemoInputFilter : MonoBehaviour, IXRSelectFilter
    {
        [SerializeField] bool pokeOnly;
        [SerializeField] Collider touchCollider;
        [SerializeField] Renderer buttonVisual;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock properties;
        XRSimpleInteractable button;

        public bool canProcess => isActiveAndEnabled;

        public void ConfigurePoke(Renderer visual)
        {
            pokeOnly = true;
            buttonVisual = visual;
        }

        public void ConfigureTouch(Collider collider) => touchCollider = collider;

        void OnEnable()
        {
            if (!pokeOnly || !TryGetComponent(out button)) return;
            button.selectEntered.AddListener(OnPressed);
            button.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            if (!button) return;
            button.selectEntered.RemoveListener(OnPressed);
            button.selectExited.RemoveListener(OnReleased);
            SetPressed(false);
        }

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable target)
        {
            if (pokeOnly) return interactor is XRPokeInteractor;
            if (interactor.IsSelecting(target)) return true;
            if (interactor is not NearFarInteractor hand ||
                hand.nearInteractionCaster is not InteractionCasterBase caster || !caster.castOrigin || !touchCollider)
                return false;

            Vector3 handPosition = caster.castOrigin.position;
            return (touchCollider.ClosestPoint(handPosition) - handPosition).sqrMagnitude <= .035f * .035f;
        }

        void OnPressed(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args) => SetPressed(true);
        void OnReleased(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs args) => SetPressed(false);

        void SetPressed(bool pressed)
        {
            if (!buttonVisual) return;
            var material = buttonVisual.sharedMaterial;
            if (!material || !material.HasProperty(BaseColor)) return;
            properties ??= new MaterialPropertyBlock();
            buttonVisual.GetPropertyBlock(properties);
            properties.SetColor(BaseColor, pressed ? new Color(.12f, .9f, .61f) : material.GetColor(BaseColor));
            buttonVisual.SetPropertyBlock(properties);
        }
    }
}
