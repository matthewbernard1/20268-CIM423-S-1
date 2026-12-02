using Unity.XR.CoreUtils;
using UnityEngine;

namespace LateNightStudying
{
    /// <summary>
    /// Stops the player's head going through walls and furniture, including when they physically
    /// lean or walk in their real room (which the character controller can't prevent).
    /// Each frame, if the head overlaps solid scenery, the whole rig is nudged back out horizontally.
    /// Put it on the XR Origin.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class HeadWallGuard : MonoBehaviour
    {
        [SerializeField] XROrigin origin;
        [SerializeField] float headRadius = 0.15f;
        [SerializeField] LayerMask solidLayers = ~0;

        readonly Collider[] hits = new Collider[16];
        SphereCollider probe;

        void Awake()
        {
            if (origin == null) origin = GetComponent<XROrigin>();
            var go = new GameObject("HeadWallProbe");
            go.transform.SetParent(transform, false);
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            probe = go.AddComponent<SphereCollider>();
            probe.isTrigger = true;
            probe.radius = headRadius;
        }

        void LateUpdate()
        {
            if (origin == null || origin.Camera == null) return;
            var head = origin.Camera.transform.position;
            probe.transform.position = head;

            int n = Physics.OverlapSphereNonAlloc(head, headRadius, hits, solidLayers, QueryTriggerInteraction.Ignore);
            Vector3 push = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i];
                if (c == probe || c.transform.IsChildOf(origin.transform)) continue;
                if (c.attachedRigidbody != null) continue; // books, pillows, drinks: not walls
                if (Physics.ComputePenetration(probe, head, Quaternion.identity, c, c.transform.position, c.transform.rotation, out var dir, out var dist))
                {
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.0001f) push += dir.normalized * dist;
                }
            }
            if (push.sqrMagnitude <= 0f)
            {
                lastSafeHead = head;
                hasSafe = true;
                return;
            }

            // Prefer going back to where the head was last clear (always the room side of a wall),
            // unless that spot is far away (e.g. right after a teleport).
            if (hasSafe)
            {
                var back = lastSafeHead - head; back.y = 0f;
                if (back.sqrMagnitude < 0.6f * 0.6f && Vector3.Dot(back, push) <= 0f) push = back;
            }
            origin.transform.position += push;
        }

        Vector3 lastSafeHead;
        bool hasSafe;
    }
}
