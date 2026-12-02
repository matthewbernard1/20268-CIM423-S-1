using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>
    /// Put on each book in the lower drawer, together with an XR Grab Interactable and Rigidbody.
    /// The correct (architecture) book has to be carried into the BackpackDropZone.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class BookItem : MonoBehaviour
    {
        [SerializeField] bool isCorrectBook = false;
        [SerializeField] string correctPickupMessage = "That's the one. Put it in your backpack.";
        [SerializeField] string wrongBookMessage = "Wrong book!";
        [Tooltip("Stays kinematic inside the drawer until first grabbed, so it rides with the drawer.")]
        [SerializeField] bool enablePhysicsAfterFirstRelease = true;

        public bool IsCorrect => isCorrectBook;
        public XRGrabInteractable Grab { get; private set; }

        Rigidbody body;

        void Awake()
        {
            Grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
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
            if (args.interactorObject is XRSocketInteractor) return;
            var tm = TaskManager.Instance;
            if (tm == null) return;
            if (isCorrectBook) tm.ShowMessage(correctPickupMessage, FeedbackTone.Info, 3f);
            else tm.ShowMessage(wrongBookMessage, FeedbackTone.Error);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            if (!enablePhysicsAfterFirstRelease || body == null || args.isCanceled) return;
            // By now XRGrabInteractable has restored the pre-grab (kinematic) state and re-parented
            // the book to the drawer. Override both so a dropped book falls instead of floating.
            body.isKinematic = false;
            body.useGravity = true;
            transform.SetParent(null, true); // leave the drawer once it's been taken out
        }
    }
}
