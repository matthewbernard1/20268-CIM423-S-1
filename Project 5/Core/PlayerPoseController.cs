using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace LateNightStudying
{
    /// <summary>
    /// Lives on the XR Origin. Puts the player's head at a fixed low spot (sitting up in bed,
    /// sitting at the desk). The first time they move or teleport they stand up at a safe "stand point"
    /// on the floor beside it, with collisions switched straight back on, so they can never walk through walls.
    /// </summary>
    public class PlayerPoseController : MonoBehaviour
    {
        public static PlayerPoseController Instance { get; private set; }

        [SerializeField] XROrigin origin;

        CharacterController cc;
        XRBodyTransformer body;
        GravityProvider gravity;
        LocomotionProvider[] providers;

        bool low;
        Vector3 standPoint;
        Action onStood;

        public bool IsLow => low;

        void Awake()
        {
            Instance = this;
            if (origin == null) origin = GetComponent<XROrigin>();
            cc = origin.GetComponent<CharacterController>();
            body = origin.GetComponentInChildren<XRBodyTransformer>(true);
            gravity = origin.GetComponentInChildren<GravityProvider>(true);
            providers = origin.GetComponentsInChildren<LocomotionProvider>(true);
            foreach (var p in providers) p.locomotionStarted += OnLocomotionStarted;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var p in providers) if (p != null) p.locomotionStarted -= OnLocomotionStarted;
        }

        /// <summary>Put the head at <paramref name="eyeWorld"/>, facing <paramref name="forward"/>.</summary>
        /// <param name="standPointWorld">Floor spot (clear of furniture) where the player ends up when they get up.</param>
        public void EnterLowPose(Vector3 eyeWorld, Vector3 forward, Vector3 standPointWorld, Action stoodUp = null)
        {
            if (low) onStood = null;
            SetPhysics(false);
            low = true;
            standPoint = standPointWorld;
            onStood = stoodUp;
            PlaceHead(eyeWorld, forward);
        }

        public void PlaceHead(Vector3 eyeWorld, Vector3 forward)
        {
            var flat = Vector3.ProjectOnPlane(forward, Vector3.up);
            if (flat.sqrMagnitude > 0.0001f) origin.MatchOriginUpCameraForward(Vector3.up, flat.normalized);
            origin.MoveCameraToWorldLocation(eyeWorld);
        }

        public void StandUp()
        {
            if (!low) return;
            low = false;
            // Head over the stand point, feet on the floor, then collisions back on immediately.
            var head = origin.Camera.transform.position;
            var p = origin.transform.position;
            p += new Vector3(standPoint.x - head.x, 0f, standPoint.z - head.z);
            p.y = standPoint.y;
            origin.transform.position = p;
            SetPhysics(true);
            var cb = onStood; onStood = null;
            cb?.Invoke();
        }

        void OnLocomotionStarted(LocomotionProvider provider)
        {
            if (!low) return;
            if (provider is SnapTurnProvider || provider is ContinuousTurnProvider || provider is GravityProvider) return;
            StandUp();
        }

        void SetPhysics(bool on)
        {
            if (body != null) body.useCharacterControllerIfExists = on;
            if (cc != null) cc.enabled = on;
            if (gravity != null) gravity.enabled = on;
        }
    }
}
