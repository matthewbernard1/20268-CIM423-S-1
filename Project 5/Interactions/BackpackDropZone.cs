using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LateNightStudying
{
    /// <summary>
    /// A trigger volume over the backpack's opening (child of backpack_2).
    /// When the correct book enters, held or dropped, it gets pulled out of the hand,
    /// shrinks into the bag, disappears and completes the Book task.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BackpackDropZone : MonoBehaviour
    {
        [SerializeField] Transform stowPoint;
        [SerializeField] float stowDuration = 0.35f;
        [SerializeField] string wrongItemMessage = "Wrong book, that's not the one for the project.";
        [SerializeField] string packedMessage = "Book packed!";
        [SerializeField] AudioSource stowAudio;
        [Tooltip("Optional glow shown while the correct book hovers over the bag.")]
        [SerializeField] GameObject highlight;

        bool packed;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (stowPoint == null) stowPoint = transform;
            if (highlight != null) highlight.SetActive(false);
        }

        void OnTriggerEnter(Collider other)
        {
            if (packed) return;
            var book = other.GetComponentInParent<BookItem>();
            if (book == null) return;

            if (!book.IsCorrect)
            {
                TaskManager.Instance?.ShowMessage(wrongItemMessage, FeedbackTone.Error);
                return;
            }
            if (highlight != null) highlight.SetActive(true);
            StartCoroutine(Stow(book));
        }

        void OnTriggerExit(Collider other)
        {
            if (highlight != null && other.GetComponentInParent<BookItem>() != null) highlight.SetActive(false);
        }

        IEnumerator Stow(BookItem book)
        {
            packed = true;
            var grab = book.Grab;

            // Pull it out of the hand or controller that's holding it.
            if (grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            grab.enabled = false;

            if (book.TryGetComponent<Rigidbody>(out var rb)) { rb.isKinematic = true; rb.useGravity = false; }
            foreach (var c in book.GetComponentsInChildren<Collider>()) c.enabled = false;

            var t = book.transform;
            Vector3 startPos = t.position, startScale = t.localScale;
            for (float e = 0; e < stowDuration; e += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, e / stowDuration);
                t.position = Vector3.Lerp(startPos, stowPoint.position, k);
                t.localScale = Vector3.Lerp(startScale, startScale * 0.1f, k);
                yield return null;
            }

            book.gameObject.SetActive(false);
            if (highlight != null) highlight.SetActive(false);
            if (stowAudio != null) stowAudio.Play();
            TaskManager.Instance?.CompleteTask(TaskId.Book, packedMessage);
        }
    }
}
