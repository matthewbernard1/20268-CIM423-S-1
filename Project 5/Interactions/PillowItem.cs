using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LateNightStudying
{
    /// <summary>Marks Pillow objects so PillowSpots recognise them, and handles their physics.</summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PillowItem : MonoBehaviour
    {
        [SerializeField] string pillowId = "";
        public string PillowId => pillowId;
        public XRGrabInteractable Grab { get; private set; }
        public PillowSpot CurrentSpot { get; set; }

        Rigidbody body;

        void Awake()
        {
            Grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
        }

        void OnEnable()
        {
            Grab.selectEntered.AddListener(OnGrabbed);
            Grab.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            Grab.selectEntered.RemoveListener(OnGrabbed);
            Grab.selectExited.RemoveListener(OnReleased);
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            if (CurrentSpot != null) CurrentSpot.Release(this);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            // A cancel means a PillowSpot took it out of the hand; leave it kinematic.
            if (args.isCanceled || CurrentSpot != null) return;
            SetPhysics(true);
        }

        public void SetPhysics(bool on)
        {
            if (body == null) return;
            if (!on) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
            body.isKinematic = !on;
            body.useGravity = on;
        }
    }
}
