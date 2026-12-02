using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>
    /// Base class for "click or pinch" objects.
    /// It listens to the interactable's Select event. In XRI 3 controllers (trigger/grip),
    /// hand pinch (Near-Far interactor) and finger poke (Poke interactor) all fire Select,
    /// so subclasses get dual input support without any extra code.
    /// </summary>
    public abstract class InteractableTrigger : MonoBehaviour
    {
        [Tooltip("Interactable to listen to. Leave empty to use the one on this object or its children.")]
        [SerializeField] XRBaseInteractable interactable;
        [Tooltip("Ignore repeat selects within this many seconds (stops a pinch registering twice).")]
        [SerializeField] float cooldown = 0.35f;
        [SerializeField] AudioSource feedbackAudio;

        float lastInteractTime = -999f;

        protected XRBaseInteractable Interactable => interactable;

        protected virtual void Awake()
        {
            if (interactable == null) interactable = GetComponentInChildren<XRBaseInteractable>();
            if (interactable == null)
                Debug.LogError($"[{GetType().Name}] No XR interactable found. Add an XR Simple Interactable or XR Grab Interactable.", this);
        }

        protected virtual void OnEnable()
        {
            if (interactable != null) interactable.selectEntered.AddListener(HandleSelectEntered);
        }

        protected virtual void OnDisable()
        {
            if (interactable != null) interactable.selectEntered.RemoveListener(HandleSelectEntered);
        }

        void HandleSelectEntered(SelectEnterEventArgs args)
        {
            // Sockets also "select". Only react to the player's hands or controllers.
            if (args.interactorObject is XRSocketInteractor) return;
            if (Time.time - lastInteractTime < cooldown) return;
            lastInteractTime = Time.time;

            if (feedbackAudio != null) feedbackAudio.Play();
            else GameAudio.PlayAt(Sfx.Click, transform.position);
            OnInteract(args.interactorObject);
        }

        /// <summary>Lets UnityEvents or other scripts trigger the interaction directly.</summary>
        public void Interact() => OnInteract(null);

        protected abstract void OnInteract(IXRSelectInteractor interactor);

        protected static TaskManager Tasks => TaskManager.Instance;

        protected static void Say(string msg, FeedbackTone tone = FeedbackTone.Info, float duration = 2.5f)
        {
            if (string.IsNullOrEmpty(msg)) return;
            if (TaskManager.Instance != null) TaskManager.Instance.ShowMessage(msg, tone, duration);
        }
    }
}
