using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace LateNightStudying
{
    /// <summary>
    /// Put on an empty "SpawnPoint" in the bed. Its position is where the player's HEAD starts
    /// (sitting up in bed, low like the original project) and its blue Z arrow is the facing direction.
    /// The first time they move or teleport they stand up at <see cref="standPoint"/> beside the bed.
    /// </summary>
    public class PlayerSpawnOnBed : MonoBehaviour
    {
        [SerializeField] XROrigin xrOrigin;
        [Tooltip("Floor spot beside the bed, clear of furniture, where the player stands up.")]
        [SerializeField] Transform standPoint;
        [Tooltip("Seconds to wait for headset tracking to report a pose before placing anyway.")]
        [SerializeField] float trackingTimeout = 2f;

        IEnumerator Start()
        {
            if (xrOrigin == null) xrOrigin = FindAnyObjectByType<XROrigin>();
            if (xrOrigin == null || xrOrigin.Camera == null) yield break;

            float t = 0f;
            while (xrOrigin.Camera.transform.localPosition == Vector3.zero && t < trackingTimeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Recenter();
        }

        [ContextMenu("Recenter Now")]
        public void Recenter()
        {
            var pose = xrOrigin != null ? xrOrigin.GetComponent<PlayerPoseController>() : null;
            if (pose != null)
            {
                var stand = standPoint != null ? standPoint.position : new Vector3(transform.position.x, 0f, transform.position.z);
                pose.EnterLowPose(transform.position, transform.forward, stand);
            }
            else if (xrOrigin != null)
            {
                xrOrigin.MatchOriginUpCameraForward(Vector3.up, Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized);
                xrOrigin.MoveCameraToWorldLocation(transform.position);
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.12f);
            Gizmos.DrawRay(transform.position, transform.forward * 0.5f);
            if (standPoint != null) { Gizmos.color = Color.green; Gizmos.DrawWireSphere(standPoint.position, 0.2f); }
        }
    }
}
