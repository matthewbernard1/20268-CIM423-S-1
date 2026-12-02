using UnityEngine;

namespace LateNightStudying
{
    /// <summary>
    /// Keeps an object glued to another one without parenting (parenting a canvas under scaled furniture
    /// can skew it). Records the pose relative to the target once, then follows it every frame.
    /// </summary>
    public class StickToTransform : MonoBehaviour
    {
        Transform target;
        Vector3 localPos;
        Quaternion localRot;

        public void Attach(Transform t)
        {
            target = t;
            localPos = t.InverseTransformPoint(transform.position);
            localRot = Quaternion.Inverse(t.rotation) * transform.rotation;
        }

        void LateUpdate()
        {
            if (target == null) return;
            transform.SetPositionAndRotation(target.TransformPoint(localPos), target.rotation * localRot);
        }
    }
}
