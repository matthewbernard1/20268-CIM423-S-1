using UnityEngine;

namespace LateNightStudying
{
    /// <summary>
    /// Draws every UI graphic for the post-it system pixel by pixel at startup, so nothing is stock Unity UI:
    /// a post-it with a lifted bottom edge and soft shadow, cork, masking tape, a marker check mark,
    /// a hand-drawn arrow and a wood frame. Textures are white/greyscale so one sprite can be tinted any colour.
    /// </summary>
    public static class PostItArt
    {
        public static readonly Color Yellow = new(1f, 0.91f, 0.42f);
        public static readonly Color Pink = new(1f, 0.64f, 0.76f);
        public static readonly Color Blue = new(0.58f, 0.84f, 1f);
        public static readonly Color Green = new(0.70f, 0.95f, 0.58f);
        public static readonly Color Orange = new(1f, 0.74f, 0.42f);
        public static readonly Color[] Palette = { Yellow, Pink, Blue, Green, Orange };
        public static readonly Color Ink = new(0.13f, 0.13f, 0.22f);
        public static readonly Color MarkerGreen = new(0.10f, 0.55f, 0.25f);

        /// <summary>The note fills this fraction of the note sprite; the rest is shadow margin.</summary>
        public const float NoteFill = 256f / 320f;

        static Sprite note, cork, tape, check, arrow, frame;

        public static Sprite Note => note != null ? note : note = MakeNote();
        public static Sprite Cork => cork != null ? cork : cork = MakeCork();
        public static Sprite Tape => tape != null ? tape : tape = MakeTape();
        public static Sprite Check => check != null ? check : check = MakeCheck();
        public static Sprite Arrow => arrow != null ? arrow : arrow = MakeArrow();
        public static Sprite Frame => frame != null ? frame : frame = MakeFrame();

        static Texture2D NewTex(int w, int h, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            return t;
        }

        static Sprite Finish(Texture2D t, Color[] px, Vector4 border = default)
        {
            t.SetPixels(px);
            t.Apply(true, true); // mipmaps for clean minification in VR, then free the CPU copy
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        static float Smooth(float e0, float e1, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(e0, e1, x));

        /// <summary>Signed-ish distance from a point to an axis-aligned rectangle (0 inside).</summary>
        static float RectDist(float x, float y, float x0, float y0, float x1, float y1)
        {
            float dx = Mathf.Max(x0 - x, 0f, x - x1);
            float dy = Mathf.Max(y0 - y, 0f, y - y1);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static Sprite MakeNote()
        {
            const int S = 320, x0 = 32, x1 = 288, y0 = 40, y1 = 296;
            var t = NewTex(S, S);
            var px = new Color[S * S];
            var rng = new System.Random(3);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float v = (y - y0) / 256f;          // 0 bottom .. 1 top of the note
                bool inside = x >= x0 && x < x1 && y >= y0 && y < y1;
                if (inside)
                {
                    float shade = 0.965f + 0.035f * v;
                    if (v > 0.83f) shade *= 0.975f;                      // glue strip has a slightly different sheen
                    if (Mathf.Abs(v - 0.83f) < 0.004f) shade *= 0.96f;   // faint edge of the glue strip
                    if (v < 0.16f) shade *= Mathf.Lerp(0.84f, 1f, v / 0.16f); // bottom edge curls away from the wall
                    float edge = Mathf.Min(x - x0, x1 - 1 - x);
                    if (edge < 2) shade *= 0.93f;
                    shade += ((float)rng.NextDouble() - 0.5f) * 0.02f;   // paper grain
                    px[y * S + x] = new Color(shade, shade, shade, 1f);
                }
                else
                {
                    // Shadow: glued at the top, so it falls further from the wall toward the bottom.
                    float lift = Mathf.Clamp01(1f - (y - y0) / 256f);
                    float d = RectDist(x, y, x0 + 4 + 6 * lift, y0 - 4 - 12 * lift, x1 + 2 + 6 * lift, y1 - 6);
                    float a = 0.42f * (1f - Smooth(0f, 13f + 8f * lift, d));
                    px[y * S + x] = new Color(0, 0, 0, a);
                }
            }
            return Finish(t, px);
        }

        static Sprite MakeCork()
        {
            const int S = 256;
            var t = NewTex(S, S, TextureWrapMode.Repeat);
            var px = new Color[S * S];
            var rng = new System.Random(9);
            var base1 = new Color(0.74f, 0.55f, 0.34f);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                // Tileable noise: sample Perlin on a torus-ish wrap by blending offsets.
                float u = x / (float)S, w = y / (float)S;
                float n = Tile(u, w, 6f) * 0.5f + Tile(u, w, 22f) * 0.3f + Tile(u, w, 60f) * 0.2f;
                float k = 0.78f + 0.4f * n;
                if (rng.NextDouble() < 0.035) k *= 0.62f;      // dark granules
                else if (rng.NextDouble() < 0.02) k *= 1.18f;  // light flecks
                px[y * S + x] = new Color(base1.r * k, base1.g * k, base1.b * k, 1f);
            }
            return Finish(t, px);
        }

        static float Tile(float u, float v, float scale)
        {
            float a = Mathf.PerlinNoise(u * scale, v * scale);
            float b = Mathf.PerlinNoise((u - 1f) * scale, v * scale);
            float c = Mathf.PerlinNoise(u * scale, (v - 1f) * scale);
            float d = Mathf.PerlinNoise((u - 1f) * scale, (v - 1f) * scale);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static Sprite MakeTape()
        {
            const int W = 160, H = 48;
            var t = NewTex(W, H);
            var px = new Color[W * H];
            var rng = new System.Random(17);
            // Torn, zig-zag ends.
            var leftEdge = new float[H]; var rightEdge = new float[H];
            for (int y = 0; y < H; y++) { leftEdge[y] = 4 + (float)rng.NextDouble() * 8; rightEdge[y] = W - 4 - (float)rng.NextDouble() * 8; }
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                bool inside = x > leftEdge[y] && x < rightEdge[y] && y > 3 && y < H - 3;
                float a = inside ? 0.78f : 0f;
                float k = 0.93f + ((float)rng.NextDouble() - 0.5f) * 0.05f + (y % 7 == 0 ? -0.02f : 0f);
                px[y * W + x] = new Color(0.96f * k, 0.92f * k, 0.80f * k, a);
            }
            return Finish(t, px);
        }

        static Sprite MakeCheck() =>
            Stroke(128, 128, 11f, new Vector2(18, 66), new Vector2(48, 30), new Vector2(112, 108));

        static Sprite MakeArrow()
        {
            // A loose curved shaft with an open "V" head, like it was drawn in marker.
            const int W = 240, H = 140;
            var shaft = new Vector2[12];
            for (int i = 0; i < shaft.Length; i++)
            {
                float k = i / 11f;
                shaft[i] = new Vector2(Mathf.Lerp(20, 210, k), 40 + Mathf.Sin(k * Mathf.PI) * 55);
            }
            var px = new Color[W * H];
            DrawPolyline(px, W, H, 9f, shaft);
            DrawPolyline(px, W, H, 9f, new[] { new Vector2(172, 78), new Vector2(212, 40), new Vector2(160, 26) });
            return Finish(NewTex(W, H), px);
        }

        static Sprite Stroke(int w, int h, float width, params Vector2[] pts)
        {
            var px = new Color[w * h];
            DrawPolyline(px, w, h, width, pts);
            return Finish(NewTex(w, h), px);
        }

        static void DrawPolyline(Color[] px, int w, int h, float width, Vector2[] pts)
        {
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = float.MaxValue;
                for (int i = 0; i < pts.Length - 1; i++) d = Mathf.Min(d, SegDist(p, pts[i], pts[i + 1]));
                // Marker look: slightly soft edge, a touch darker in the middle of the stroke.
                float a = Mathf.Clamp01(width * 0.5f - d + 0.75f);
                if (a <= 0f) continue;
                float core = Mathf.Lerp(0.85f, 1f, Mathf.Clamp01(d / (width * 0.5f)));
                var c = px[y * w + x];
                float na = Mathf.Max(c.a, a);
                px[y * w + x] = new Color(core, core, core, na);
            }
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * k);
        }

        static Sprite MakeFrame()
        {
            // 9-sliced rounded wooden frame: lighter top-left bevel, darker bottom-right, with grain.
            const int S = 96, R = 14, B = 30;
            var t = NewTex(S, S);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float cx = Mathf.Clamp(x, R, S - 1 - R), cy = Mathf.Clamp(y, R, S - 1 - R);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                float a = Mathf.Clamp01(R - d + 0.5f);
                float edge = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                float bevel = edge < 6 ? ((x + y) > S ? 1.12f : 0.82f) : 1f;
                float grain = 0.92f + 0.08f * Mathf.Sin(y * 0.9f + Mathf.Sin(x * 0.15f) * 2f);
                float k = bevel * grain;
                px[y * S + x] = new Color(k, k, k, a);
            }
            return Finish(t, px, new Vector4(B, B, B, B));
        }
    }
}
