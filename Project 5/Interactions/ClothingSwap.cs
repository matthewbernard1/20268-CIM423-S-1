using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>
    /// Put on ShirtStackTwo_01 (4). The hanger starts empty. Selecting this stack reveals
    /// FormalShirt_01 on the CoatHanger_01 in the exact pose you set up in the scene.
    /// Place FormalShirt_01 where you want it in the editor; this script only hides and shows it.
    /// </summary>
    public class ClothingSwap : InteractableTrigger
    {
        [Tooltip("FormalShirt_01, already posed on the hanger in the scene.")]
        [SerializeField] GameObject formalShirt;
        [Tooltip("Optionally hide this shirt stack once picked, as if the shirt came from it.")]
        [SerializeField] bool hideStackWhenPicked = false;
        [SerializeField] string pickedMessage = "Perfect. That's tomorrow's outfit sorted.";

        bool swapped;

        protected override void Awake()
        {
            base.Awake();
            if (formalShirt != null) formalShirt.SetActive(false);
            else Debug.LogWarning("[ClothingSwap] Assign FormalShirt_01.", this);
        }

        protected override void OnInteract(IXRSelectInteractor interactor)
        {
            if (swapped) return;
            swapped = true;

            if (formalShirt != null) formalShirt.SetActive(true);
            if (hideStackWhenPicked)
            {
                // Hide the visuals and collider, but keep this script alive.
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
                foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            }
            Tasks?.CompleteTask(TaskId.Clothes, pickedMessage);
        }
    }
}
