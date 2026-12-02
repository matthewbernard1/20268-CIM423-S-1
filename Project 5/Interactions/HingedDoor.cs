using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>
    /// Click/pinch to swing a door open or shut (fridge, cupboard, closet).
    /// Put this on an empty "Hinge" pivot placed on the door's hinge edge, with the door mesh
    /// as its child. The XR Simple Interactable can sit on the door or handle collider below it.
    /// </summary>
    public class HingedDoor : InteractableTrigger
    {
        [SerializeField] Vector3 localHingeAxis = Vector3.up;
        [SerializeField] float openAngle = -100f;
        [SerializeField] float degreesPerSecond = 220f;
        [SerializeField] bool startOpen = false;

        public UnityEvent onOpened;
        public UnityEvent onClosed;

        Quaternion closedRot, openRot;
        float current, target; // 0 = closed, 1 = open

        public bool IsOpen => target > 0.5f;
        /// <summary>0 = shut, 1 = fully open, following the swing animation.</summary>
        public float OpenAmount => current;

        protected override void Awake()
        {
            base.Awake();
            closedRot = transform.localRotation;
            openRot = closedRot * Quaternion.AngleAxis(openAngle, localHingeAxis.normalized);
            current = target = startOpen ? 1f : 0f;
            transform.localRotation = startOpen ? openRot : closedRot;
        }

        protected override void OnInteract(IXRSelectInteractor interactor) => Toggle();

        public void Toggle()
        {
            target = IsOpen ? 0f : 1f;
            (IsOpen ? onOpened : onClosed)?.Invoke();
        }

        public void Open() { if (!IsOpen) Toggle(); }
        public void Close() { if (IsOpen) Toggle(); }

        void Update()
        {
            if (Mathf.Approximately(current, target)) return;
            float step = degreesPerSecond / Mathf.Max(1f, Mathf.Abs(openAngle)) * Time.deltaTime;
            current = Mathf.MoveTowards(current, target, step);
            transform.localRotation = Quaternion.Slerp(closedRot, openRot, Mathf.SmoothStep(0f, 1f, current));
        }
    }
}
