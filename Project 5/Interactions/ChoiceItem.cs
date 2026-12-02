using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>
    /// Generic "pick the right one" target. Use for fridge items (the correct drink vs. food)
    /// and for the wrong shirt stacks in the closet.
    /// </summary>
    public class ChoiceItem : InteractableTrigger
    {
        [SerializeField] TaskId task = TaskId.Drink;
        [SerializeField] bool isCorrect = false;
        [SerializeField] string correctMessage = "Ahh, refreshing.";
        [SerializeField] string wrongMessage = "Not that one.";
        [Tooltip("Hide the object once the correct choice is made (e.g. the drink is 'taken').")]
        [SerializeField] bool hideOnCorrect = false;

        public UnityEvent onCorrect;
        public UnityEvent onWrong;

        /// <summary>Raised for any wrong pick in the scene (the joke notes listen for wrong outfits).</summary>
        public static event System.Action<ChoiceItem> WrongPicked;

        public TaskId Task => task;
        public bool IsCorrect => isCorrect;

        protected override void OnInteract(IXRSelectInteractor interactor)
        {
            if (Tasks != null && Tasks.IsComplete(task)) return;

            if (!isCorrect)
            {
                Say(wrongMessage, FeedbackTone.Error);
                onWrong?.Invoke();
                WrongPicked?.Invoke(this);
                return;
            }

            Tasks?.CompleteTask(task, correctMessage);
            onCorrect?.Invoke();
            if (hideOnCorrect) gameObject.SetActive(false);
        }
    }
}
