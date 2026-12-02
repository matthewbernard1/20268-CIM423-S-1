using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LateNightStudying
{
    /// <summary>Dims a set of UI graphics with the room lights (UI is unlit, so it would glow in the dark otherwise).</summary>
    public class LitGraphics : MonoBehaviour
    {
        [Range(0f, 1f)] public float darkBrightness = 0.28f;
        readonly List<(Graphic g, Color c)> items = new();

        public LitGraphics Add(Graphic g)
        {
            if (g != null) items.Add((g, g.color));
            return this;
        }

        void LateUpdate()
        {
            var room = RoomLightController.Instance;
            float k = Mathf.Lerp(darkBrightness, 1f, room != null ? room.Level : 1f);
            foreach (var (g, c) in items)
                if (g != null) g.color = new Color(c.r * k, c.g * k, c.b * k, c.a);
        }
    }
}
