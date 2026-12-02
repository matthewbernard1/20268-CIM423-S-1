using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>
    /// Drawer that you can either click/pinch to toggle, or grab and pull along one axis.
    /// Put it on the moving drawer object together with an XR Simple Interactable.
    /// Parent the books to this object so they ride along.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class SlidingDrawer : MonoBehaviour
    {
        [Tooltip("Direction the drawer opens, in the parent's local space.")]
        [SerializeField] Vector3 localOpenAxis = Vector3.forward;
        [Tooltip("How far it opens, in the parent's local units.")]
        [SerializeField] float openDistance = 0.35f;
        [SerializeField] float animateSpeed = 1.2f;
        [Tooltip("A select that moves the drawer less than this counts as a click.")]
        [SerializeField] float clickThreshold = 0.02f;
        [SerializeField] bool startOpen = false;
        [SerializeField] AudioSource slideAudio;

        public UnityEvent onOpened;
        public UnityEvent onClosed;

        XRSimpleInteractable interactable;
        Vector3 closedLocalPos;
        Vector3 axis;
        float offset, target;
        bool dragging;
        float dragStartOffset, dragStartAlong, maxDragDelta;
        IXRSelectInteractor dragInteractor;
        bool wasOpen;

        public bool IsOpen => offset > openDistance * 0.5f;

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            closedLocalPos = transform.localPosition;
            axis = localOpenAxis.normalized;
            offset = target = startOpen ? openDistance : 0f;
            wasOpen = startOpen;
            ApplyOffset();
        }

        void OnEnable()
        {
            interactable.selectEntered.AddListener(OnSelectEntered);
            interactable.selectExited.AddListener(OnSelectExited);
        }

        void OnDisable()
        {
            interactable.selectEntered.RemoveListener(OnSelectEntered);
            interactable.selectExited.RemoveListener(OnSelectExited);
        }

        public void Toggle() => target = target > 0.5f * openDistance ? 0f : openDistance;
        public void Open() => target = openDistance;
        public void Close() => target = 0f;

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            dragInteractor = args.interactorObject;
            dragging = true;
            dragStartOffset = offset;
            dragStartAlong = AlongAxis(InteractorPosition());
            maxDragDelta = 0f;
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (args.interactorObject != dragInteractor) return;
            dragging = false;
            dragInteractor = null;

            if (maxDragDelta < clickThreshold)
            {
                // Treat as a click or pinch-tap: toggle from where we started.
                offset = dragStartOffset;
                target = dragStartOffset > 0.5f * openDistance ? 0f : openDistance;
            }
            else
            {
                // Pulled by hand: snap to the nearer end.
                target = offset > 0.5f * openDistance ? openDistance : 0f;
            }
            if (slideAudio != null) slideAudio.Play();
        }

        void Update()
        {
            if (dragging && dragInteractor != null)
            {
                float delta = AlongAxis(InteractorPosition()) - dragStartAlong;
                maxDragDelta = Mathf.Max(maxDragDelta, Mathf.Abs(delta));
                if (maxDragDelta >= clickThreshold)
                    offset = Mathf.Clamp(dragStartOffset + delta, 0f, openDistance);
            }
            else
            {
                offset = Mathf.MoveTowards(offset, target, animateSpeed * Time.deltaTime);
            }

            ApplyOffset();

            bool open = IsOpen;
            if (open != wasOpen)
            {
                wasOpen = open;
                (open ? onOpened : onClosed)?.Invoke();
            }
        }

        Vector3 InteractorPosition() => dragInteractor.GetAttachTransform(interactable).position;

        float AlongAxis(Vector3 worldPos)
        {
            var parent = transform.parent;
            var local = parent != null ? parent.InverseTransformPoint(worldPos) : worldPos;
            return Vector3.Dot(local - closedLocalPos, axis);
        }

        void ApplyOffset() => transform.localPosition = closedLocalPos + axis * offset;
    }
}
