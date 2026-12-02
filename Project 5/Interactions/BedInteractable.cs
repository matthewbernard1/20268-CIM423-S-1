using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>
    /// "Go to bed". Put on a sleep trigger on the bed (e.g. the duvet collider, not the pillows).
    /// Locked until every required task, including pillows, is done. The player then has to make
    /// a fresh, deliberate click on the bed: a pinch that was still held from placing a pillow won't count.
    /// </summary>
    public class BedInteractable : InteractableTrigger
    {
        [SerializeField] DreamResetSequence dreamSequence;
        [SerializeField] string lockedHeader = "Not yet. Still to do:";
        [SerializeField] string readyMessage = "All done. Click the bed to go to sleep.";
        [Tooltip("Clicks within this many seconds of a pillow snapping are ignored (the pinch that was still held).")]
        [SerializeField] float freshClickDelay = 0.6f;
        [SerializeField] string clickAgainMessage = "Click the bed again to go to sleep.";
        [Tooltip("Optional glow or prompt that appears once the bed unlocks.")]
        [SerializeField] GameObject unlockedIndicator;

        bool started;

        void Start()
        {
            if (unlockedIndicator != null) unlockedIndicator.SetActive(false);
            if (Tasks != null) Tasks.AllTasksCompleted += OnAllDone;
        }

        void OnDestroy()
        {
            if (Tasks != null) Tasks.AllTasksCompleted -= OnAllDone;
        }

        void OnAllDone()
        {
            if (unlockedIndicator != null) unlockedIndicator.SetActive(true);
            Invoke(nameof(ShowReady), 2.5f);
        }

        void ShowReady()
        {
            if (!started && Tasks != null && Tasks.AllTasksDone) Say(readyMessage, FeedbackTone.Success, 4f);
        }

        protected override void OnInteract(IXRSelectInteractor interactor)
        {
            if (started || Tasks == null) return;

            // Ignore the pinch/trigger that was still held while a pillow snapped onto the bed.
            if (Time.time - PillowSpot.LastSnapTime < freshClickDelay)
            {
                if (Tasks.AllTasksDone) Say(clickAgainMessage, FeedbackTone.Info, 3f);
                return;
            }

            if (!Tasks.AllTasksDone)
            {
                Say($"{lockedHeader}\n{Tasks.RemainingTasksSummary()}", FeedbackTone.Error, 4f);
                return;
            }

            started = true;
            if (dreamSequence != null) dreamSequence.Play();
            else Debug.LogError("[BedInteractable] Assign the DreamResetSequence.", this);
        }
    }
}
