using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LateNightStudying
{
    /// <summary>
    /// A trigger zone where a pillow belongs on the bed. Bring a pillow near (while holding it or not)
    /// and it is taken from the hand and glides into place: no dropping, no ghost preview.
    /// When every PillowSpot holds a pillow, the Pillows task completes. Grab one off again and it un-completes.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PillowSpot : MonoBehaviour
    {
        static readonly List<PillowSpot> AllSpots = new();

        /// <summary>Time.time of the last pillow snap (the bed ignores clicks right after one).</summary>
        public static float LastSnapTime { get; private set; } = -999f;

        [Tooltip("Leave empty to accept any pillow. Otherwise must match PillowItem.pillowId.")]
        [SerializeField] string acceptedPillowId = "";
        [SerializeField] float snapDuration = 0.18f;
        [SerializeField] AudioSource snapAudio;

        PillowItem occupant;
        PillowItem ignoreUntilExit; // the pillow just pulled out of this spot
        bool snapping;

        public bool IsFilled => occupant != null && !snapping;

        void Awake() => GetComponent<Collider>().isTrigger = true;
        void OnEnable() => AllSpots.Add(this);
        void OnDisable() => AllSpots.Remove(this);

        void OnTriggerEnter(Collider other) => TryTake(other);
        void OnTriggerStay(Collider other) => TryTake(other);

        void OnTriggerExit(Collider other)
        {
            var p = other.GetComponentInParent<PillowItem>();
            if (p != null && p == ignoreUntilExit) ignoreUntilExit = null;
        }

        void TryTake(Collider other)
        {
            if (occupant != null) return;
            var p = other.GetComponentInParent<PillowItem>();
            if (p == null || p == ignoreUntilExit || p.CurrentSpot != null) return;
            if (!string.IsNullOrEmpty(acceptedPillowId) && p.PillowId != acceptedPillowId) return;
            StartCoroutine(Snap(p));
        }

        IEnumerator Snap(PillowItem p)
        {
            occupant = p;
            snapping = true;
            LastSnapTime = Time.time;
            p.CurrentSpot = this;

            var grab = p.Grab;
            if (grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            p.SetPhysics(false);

            var t = p.transform;
            Vector3 startPos = t.position;
            Quaternion startRot = t.rotation;
            for (float e = 0; e < snapDuration; e += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - e / snapDuration, 3f); // fast, then eases in
                t.SetPositionAndRotation(Vector3.Lerp(startPos, transform.position, k), Quaternion.Slerp(startRot, transform.rotation, k));
                yield return null;
            }
            t.SetPositionAndRotation(transform.position, transform.rotation);
            snapping = false;
            LastSnapTime = Time.time;
            if (snapAudio != null) snapAudio.Play();
            Evaluate();
        }

        /// <summary>Called by PillowItem when the player grabs it off this spot.</summary>
        public void Release(PillowItem p)
        {
            if (occupant != p) return;
            StopAllCoroutines();
            snapping = false;
            occupant = null;
            ignoreUntilExit = p;
            p.CurrentSpot = null;
            Evaluate();
        }

        static void Evaluate()
        {
            var tm = TaskManager.Instance;
            if (tm == null || AllSpots.Count == 0) return;
            bool all = AllSpots.TrueForAll(s => s.IsFilled);
            tm.SetTaskState(TaskId.Pillows, all, all ? "Pillows back in place." : null);
        }
    }
}
