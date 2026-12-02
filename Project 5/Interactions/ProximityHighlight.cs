using UnityEngine;

namespace LateNightStudying
{
    /// <summary>
    /// Makes a small object (the door handle) softly light up as the player's head gets close,
    /// so it's easy to spot without glowing from across the room.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class ProximityHighlight : MonoBehaviour
    {
        [SerializeField] Color glowColor = new(1f, 0.82f, 0.5f);
        [SerializeField] float maxGlow = 0.6f;
        [Tooltip("Starts glowing inside this distance (m).")]
        [SerializeField] float range = 2.2f;
        [Tooltip("Full glow inside this distance (m).")]
        [SerializeField] float fullAt = 0.7f;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        Material[] mats;
        Transform head;

        void Start()
        {
            mats = GetComponent<Renderer>().materials; // instanced
            foreach (var m in mats) m.EnableKeyword("_EMISSION");
            if (Camera.main != null) head = Camera.main.transform;
        }

        void Update()
        {
            if (head == null) { if (Camera.main != null) head = Camera.main.transform; else return; }
            float d = Vector3.Distance(head.position, transform.position);
            float k = 1f - Mathf.InverseLerp(fullAt, range, d);
            var e = glowColor * (maxGlow * k * k);
            foreach (var m in mats) m.SetColor(EmissionId, e);
        }
    }
}
