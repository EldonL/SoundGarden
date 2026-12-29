using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SoundGarden
{
    // Extends the existing XRI Select reader without replacing its native pinch path.
    public sealed class FistSelectReader : MonoBehaviour, IXRInputButtonReader, IXRSelectFilter
    {
        [SerializeField] MonoBehaviour nativeSelectReader;
        [SerializeField] bool rightHand;

        const float CloseThreshold = .70f;
        const float ReleaseThreshold = .45f;
        const float Reach = .14f;
        readonly List<XRHandSubsystem> subsystems = new();
        NearFarInteractor interactor;
        XRGrabInteractable fistTarget;
        Transform trackingSpace;
        XRHandSubsystem hands;
        float nextSearch;
        float acquireUntil;
        bool closeArmed, fistClosed;
        bool nativeSelecting, selecting, pressed, released;
        int sampledFrame = -1;

        IXRInputButtonReader Native => nativeSelectReader as IXRInputButtonReader;
        public bool canProcess => isActiveAndEnabled;

        void OnEnable()
        {
            interactor = GetComponentInParent<NearFarInteractor>();
            var origin = GetComponentInParent<XROrigin>();
            trackingSpace = origin && origin.CameraFloorOffsetObject
                ? origin.CameraFloorOffsetObject.transform : null;
            if (interactor) interactor.selectFilters.Add(this);
            sampledFrame = -1;
        }

        void OnDisable()
        {
            if (interactor) interactor.selectFilters.Remove(this);
            closeArmed = fistClosed = nativeSelecting = selecting = pressed = released = false;
            fistTarget = null;
        }

        // XRI may query the reader several times in a frame.
        void Sample()
        {
            if (sampledFrame == Time.frameCount) return;
            sampledFrame = Time.frameCount;
            bool previouslySelecting = selecting;
            nativeSelecting = Native?.ReadIsPerformed() ?? false;
            UpdateFist();
            selecting = nativeSelecting || fistTarget != null;
            pressed = !previouslySelecting && selecting;
            released = previouslySelecting && !selecting;
        }

        void UpdateFist()
        {
            if ((hands == null || !hands.running) && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 1f;
                SubsystemManager.GetSubsystems(subsystems);
                hands = subsystems.Find(subsystem => subsystem.running);
            }

            if (hands == null || !hands.running || !trackingSpace || !interactor)
            {
                closeArmed = fistClosed = false;
                fistTarget = null;
                return;
            }

            var hand = rightHand ? hands.rightHand : hands.leftHand;
            if (!hand.isTracked || !hand.GetJoint(XRHandJointID.Palm).TryGetPose(out var palm) ||
                !TryCurl(hand, XRHandJointID.MiddleProximal, XRHandJointID.MiddleIntermediate,
                    XRHandJointID.MiddleDistal, XRHandJointID.MiddleTip, out float middle) ||
                !TryCurl(hand, XRHandJointID.RingProximal, XRHandJointID.RingIntermediate,
                    XRHandJointID.RingDistal, XRHandJointID.RingTip, out float ring) ||
                !TryCurl(hand, XRHandJointID.LittleProximal, XRHandJointID.LittleIntermediate,
                    XRHandJointID.LittleDistal, XRHandJointID.LittleTip, out float little))
            {
                closeArmed = fistClosed = false;
                fistTarget = null;
                return;
            }

            float curl = (middle + ring + little) / 3f;
            if (curl <= ReleaseThreshold)
            {
                closeArmed = true;
                fistClosed = false;
                fistTarget = null;
                return;
            }

            if (closeArmed && curl >= CloseThreshold)
            {
                closeArmed = false;
                fistClosed = true;
                acquireUntil = Time.unscaledTime + .22f;
            }

            if (!fistClosed) return;

            Vector3 palmWorld = trackingSpace.TransformPoint(palm.position);
            if (fistTarget)
            {
                if (interactor.interactablesSelected.Contains(fistTarget)) return;
                if (Time.unscaledTime <= acquireUntil && fistTarget.isActiveAndEnabled &&
                    interactor.interactablesHovered.Contains(fistTarget) &&
                    DistanceToGrabSquared(fistTarget, palmWorld) <= Reach * Reach) return;
                fistTarget = null;
            }

            // Transfer an existing pinch hold to the fist without selecting another object.
            if (interactor.hasSelection)
            {
                foreach (var selected in interactor.interactablesSelected)
                {
                    if (selected is XRGrabInteractable grab && grab.isActiveAndEnabled &&
                        DistanceToGrabSquared(grab, palmWorld) <= Reach * Reach)
                    {
                        fistTarget = grab;
                        return;
                    }
                }
                return;
            }

            if (Time.unscaledTime > acquireUntil) return;
            float nearest = Reach * Reach;
            foreach (var hovered in interactor.interactablesHovered)
            {
                if (hovered is not XRGrabInteractable grab || !grab.isActiveAndEnabled) continue;
                if (!interactor.CanSelect((IXRSelectInteractable)grab) || !grab.IsSelectableBy((IXRSelectInteractor)interactor)) continue;
                float distance = DistanceToGrabSquared(grab, palmWorld);
                if (distance > nearest) continue;
                nearest = distance;
                fistTarget = grab;
            }
        }

        static float DistanceToGrabSquared(XRGrabInteractable grab, Vector3 palm)
        {
            float nearest = float.PositiveInfinity;
            foreach (var collider in grab.colliders)
            {
                if (!collider || !collider.enabled || !collider.gameObject.activeInHierarchy) continue;
                Vector3 point = collider is MeshCollider mesh && !mesh.convex
                    ? collider.bounds.ClosestPoint(palm)
                    : collider.ClosestPoint(palm);
                nearest = Mathf.Min(nearest, (point - palm).sqrMagnitude);
            }
            return nearest;
        }

        static bool TryCurl(XRHand hand, XRHandJointID proximal, XRHandJointID intermediate,
            XRHandJointID distal, XRHandJointID tip, out float curl)
        {
            curl = 0f;
            if (!hand.GetJoint(proximal).TryGetPose(out var a) ||
                !hand.GetJoint(intermediate).TryGetPose(out var b) ||
                !hand.GetJoint(distal).TryGetPose(out var c) ||
                !hand.GetJoint(tip).TryGetPose(out var d))
                return false;

            Vector3 first = b.position - a.position;
            Vector3 second = c.position - b.position;
            Vector3 third = d.position - c.position;
            if (first.sqrMagnitude < 1e-8f || second.sqrMagnitude < 1e-8f || third.sqrMagnitude < 1e-8f)
                return false;

            curl = Mathf.Clamp01((Vector3.Angle(first, second) + Vector3.Angle(second, third)) / 120f);
            return true;
        }

        public bool Process(IXRSelectInteractor source, IXRSelectInteractable target)
        {
            Sample();
            return nativeSelecting || !fistTarget || ReferenceEquals(target, fistTarget);
        }

        public bool ReadIsPerformed() { Sample(); return selecting; }
        public bool ReadWasPerformedThisFrame() { Sample(); return pressed; }
        public bool ReadWasCompletedThisFrame() { Sample(); return released; }
        public float ReadValue() { TryReadValue(out float value); return value; }

        public bool TryReadValue(out float value)
        {
            Sample();
            if (fistTarget)
            {
                value = 1f;
                return true;
            }
            value = 0f;
            return Native != null && Native.TryReadValue(out value);
        }
    }
}

