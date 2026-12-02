using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>
    /// Click/pinch the desk chair to sit down in front of the computer, close enough to poke or
    /// pinch the screen. Moving, teleporting or clicking the chair again stands you up beside the chair.
    /// </summary>
    public class SeatController : InteractableTrigger
    {
        [Tooltip("Where the head goes when seated, blue arrow facing the monitor.")]
        [SerializeField] Transform seatedEye;
        [Tooltip("Floor spot beside the chair, clear of furniture, where the player stands up.")]
        [SerializeField] Transform standPoint;
        [SerializeField] string sitMessage = "Sitting at the desk. Move or teleport to get up.";

        public bool IsSeated { get; private set; }

        protected override void OnInteract(IXRSelectInteractor interactor)
        {
            if (IsSeated) StandUp();
            else Sit();
        }

        public void Sit()
        {
            var pose = PlayerPoseController.Instance;
            if (pose == null || seatedEye == null || IsSeated) return;
            IsSeated = true;
            var stand = standPoint != null ? standPoint.position : new Vector3(seatedEye.position.x, 0f, seatedEye.position.z);
            pose.EnterLowPose(seatedEye.position, seatedEye.forward, stand, () => IsSeated = false);
            Say(sitMessage, FeedbackTone.Info, 3f);
        }

        public void StandUp()
        {
            if (!IsSeated) return;
            PlayerPoseController.Instance?.StandUp();
            IsSeated = false;
        }
    }
}
