using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LateNightStudying
{
    /// <summary>
    /// Put on the monitor (Table_Computer_01_Setup). Click/pinch powers it on and shows a
    /// world-space email canvas. The Send button marks the Email task done.
    /// </summary>
    public class ComputerController : InteractableTrigger
    {
        [Header("Screen")]
        [Tooltip("World-space Canvas sitting just in front of the monitor glass.")]
        [SerializeField] Canvas screenCanvas;
        [SerializeField] GameObject blackScreen;

        [Header("Email UI")]
        [SerializeField] GameObject composePanel;
        [SerializeField] GameObject sentPanel;
        [SerializeField] Button sendButton;
        [SerializeField] TMP_Text statusText;
        [SerializeField] string sendingText = "Sending...";
        [SerializeField] string sentText = "Sent!";
        [SerializeField] float fakeSendDelay = 0.8f;

        [Header("Seat")]
        [Tooltip("Optional: sits the player at the desk when the computer is switched on.")]
        [SerializeField] SeatController seat;
        [SerializeField] float standUpAfterSent = 2.5f;

        public bool IsOn { get; private set; }
        bool sent;

        protected override void Awake()
        {
            base.Awake();
            if (screenCanvas != null)
            {
                // XR rays, pinches and pokes need this raycaster to hit uGUI.
                if (screenCanvas.GetComponent<TrackedDeviceGraphicRaycaster>() == null)
                    screenCanvas.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
                screenCanvas.gameObject.SetActive(false);
            }
            if (sentPanel != null) sentPanel.SetActive(false);
            if (statusText != null) statusText.text = "";
            if (blackScreen != null) blackScreen.SetActive(true);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (sendButton != null) sendButton.onClick.AddListener(Send);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (sendButton != null) sendButton.onClick.RemoveListener(Send);
        }

        protected override void OnInteract(IXRSelectInteractor interactor)
        {
            if (seat != null && !seat.IsSeated && !sent) seat.Sit();
            if (IsOn) return; // stays on once booted, so the UI can't be closed by accident
            IsOn = true;
            if (blackScreen != null) blackScreen.SetActive(false);
            if (screenCanvas != null) screenCanvas.gameObject.SetActive(true);
            if (composePanel != null) composePanel.SetActive(true);
        }

        public void Send()
        {
            if (!IsOn || sent) return;
            sent = true;
            if (sendButton != null) sendButton.interactable = false;
            if (statusText != null) statusText.text = sendingText;
            Invoke(nameof(FinishSend), fakeSendDelay);
        }

        void FinishSend()
        {
            if (composePanel != null) composePanel.SetActive(false);
            if (sentPanel != null) sentPanel.SetActive(true);
            if (statusText != null) statusText.text = sentText;
            Tasks?.CompleteTask(TaskId.Email, "Email sent.");
            if (seat != null) Invoke(nameof(StandUp), standUpAfterSent);
        }

        void StandUp() { if (seat != null) seat.StandUp(); }
    }
}
