using UnityEngine;
using UnityEngine.UI;

namespace LateNightStudying
{
    /// <summary>
    /// Makes world-space UI (like the yellow checklist note) follow the room lighting:
    /// dim while the room is dark, full brightness once the lamps are on.
    /// UI is unlit by default, so without this it glows in a dark room.
    /// </summary>
    public class RoomLitTint : MonoBehaviour
    {
        [SerializeField] Graphic[] graphics;
        [Tooltip("Brightness while the room is dark (1 = unchanged).")]
        [SerializeField, Range(0f, 1f)] float darkBrightness = 0.22f;

        Color[] original;

        void Awake()
        {
            original = new Color[graphics.Length];
            for (int i = 0; i < graphics.Length; i++) if (graphics[i] != null) original[i] = graphics[i].color;
        }

        void LateUpdate()
        {
            var room = RoomLightController.Instance;
            float k = Mathf.Lerp(darkBrightness, 1f, room != null ? room.Level : 1f);
            for (int i = 0; i < graphics.Length; i++)
            {
                if (graphics[i] == null) continue;
                var c = original[i];
                graphics[i].color = new Color(c.r * k, c.g * k, c.b * k, c.a);
            }
        }
    }
}
