using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>Put on every lamp (short_lamp_1, tall_lamp_1, wall_lamp_1...). Any one turns on the whole room.</summary>
    public class LampSwitch : InteractableTrigger
    {
        [Tooltip("If checked, clicking a lamp while the room is lit turns everything off again.")]
        [SerializeField] bool allowTurnOff = false;
        [SerializeField] string onMessage = "Much better.";

        protected override void OnInteract(IXRSelectInteractor interactor)
        {
            var room = RoomLightController.Instance;
            if (room == null) return;

            if (room.IsOn)
            {
                if (allowTurnOff) room.TurnOff();
                return;
            }

            room.TurnOn();
            Tasks?.CompleteTask(TaskId.Lights, onMessage);
        }
    }
}
