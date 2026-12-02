using UnityEngine;

namespace LateNightStudying
{
    /// <summary>
    /// Hides a note's canvas while every watched door is shut (the joke inside the fridge),
    /// and shows it again as soon as one of them swings open.
    /// </summary>
    public class ShowWhileOpen : MonoBehaviour
    {
        [SerializeField] HingedDoor[] doors;
        [Tooltip("How far a door must be open (0..1) before the note shows.")]
        [SerializeField, Range(0f, 1f)] float threshold = 0.2f;

        Canvas canvas;
        Collider[] colliders;

        public void Watch(HingedDoor[] watched) => doors = watched;

        void Awake()
        {
            canvas = GetComponent<Canvas>();
            colliders = GetComponentsInChildren<Collider>(true);
        }

        void LateUpdate()
        {
            bool open = false;
            if (doors != null)
                foreach (var d in doors)
                    if (d != null && d.OpenAmount > threshold) { open = true; break; }
            if (canvas != null && canvas.enabled != open) canvas.enabled = open;
            foreach (var c in colliders) if (c != null) c.enabled = open;
        }
    }
}
