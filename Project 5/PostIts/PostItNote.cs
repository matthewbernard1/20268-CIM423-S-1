using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LateNightStudying
{
    /// <summary>
    /// One post-it. Built in code by PostItNote.Create(). Handles:
    ///  - the "slap onto the wall" entrance (flies in from the viewer, lands, squashes, thwap sound)
    ///  - hover: the note peels up a few millimetres, straightens and brightens, with a soft blip
    ///  - tap/click: a wiggle, a paper rustle and an optional callback (hints on the task board)
    ///  - done: a marker check mark is drawn on and the text is struck through
    ///  - room lighting: dims while the room is dark, because UI is unlit and would otherwise glow
    /// Works with ray, pinch and poke through the XR UI input module, and with a mouse in the editor.
    /// </summary>
    public class PostItNote : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public event Action<PostItNote> Clicked;

        RectTransform visual;
        Image paper, stamp;
        TMP_Text label;
        Color paperColor;
        string text;
        float tilt, size;
        bool hovered, done, landed, interactive = true;
        float hoverK;
        Coroutine wiggle;
        readonly System.Collections.Generic.List<Image> tapes = new();

        [Tooltip("Brightness while the room is dark.")]
        public float darkBrightness = 0.28f;
        public bool followRoomLight = true;

        public bool IsLanded => landed;
        public string Text => text;

        /// <summary>Builds a note as a child of a canvas (or a RectTransform inside one).</summary>
        public static PostItNote Create(Transform parent, string text, Color color, float size, float tilt, float maxFont = 28f, bool interactive = true)
        {
            var go = new GameObject("PostIt", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(size, size);

            var note = go.AddComponent<PostItNote>();
            note.Build(text, color, size, tilt, maxFont, interactive);
            return note;
        }

        void Build(string t, Color color, float s, float tiltDeg, float maxFont, bool canInteract)
        {
            text = t; paperColor = color; size = s; tilt = tiltDeg; interactive = canInteract;

            visual = NewRect("Visual", transform);
            visual.sizeDelta = new Vector2(s, s);
            visual.localRotation = Quaternion.Euler(0, 0, tilt);

            paper = NewRect("Paper", visual).gameObject.AddComponent<Image>();
            paper.sprite = PostItArt.Note;
            paper.rectTransform.sizeDelta = Vector2.one * (s / PostItArt.NoteFill);
            paper.raycastTarget = interactive;
            paper.color = color;

            var lt = NewRect("Text", visual);
            lt.sizeDelta = new Vector2(s * 0.84f, s * 0.70f);
            lt.anchoredPosition = new Vector2(0, -s * 0.05f); // sit below the glue strip
            label = lt.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = t;
            label.color = PostItArt.Ink;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 6f;
            label.fontSizeMax = maxFont;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            label.lineSpacing = -8f;

            stamp = NewRect("Check", visual).gameObject.AddComponent<Image>();
            stamp.sprite = PostItArt.Check;
            stamp.rectTransform.sizeDelta = Vector2.one * s * 0.55f;
            stamp.rectTransform.anchoredPosition = new Vector2(s * 0.24f, -s * 0.22f);
            stamp.color = PostItArt.MarkerGreen;
            stamp.raycastTarget = false;
            stamp.enabled = false;
        }

        static RectTransform NewRect(string n, Transform parent)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Adds a strip of masking tape across the top (for wide or heavy notes).</summary>
        public void AddTape(Vector2 offset, float width, float angle)
        {
            var tape = NewRect("Tape", visual).gameObject.AddComponent<Image>();
            tape.sprite = PostItArt.Tape;
            tape.raycastTarget = false;
            tape.rectTransform.sizeDelta = new Vector2(width, width * 0.3f);
            tape.rectTransform.anchoredPosition = offset;
            tape.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            tapes.Add(tape);
        }

        public void SetSize(Vector2 wh)
        {
            ((RectTransform)transform).sizeDelta = wh;
            visual.sizeDelta = wh;
            paper.rectTransform.sizeDelta = wh / PostItArt.NoteFill;
            label.rectTransform.sizeDelta = new Vector2(wh.x * 0.88f, wh.y * 0.72f);
            label.rectTransform.anchoredPosition = new Vector2(0, -wh.y * 0.04f);
        }

        public void SetText(string t)
        {
            text = t;
            label.text = done ? $"<s>{t}</s>" : t;
        }

        public TMP_Text Label => label;

        /// <summary>Hide until StickOn() plays.</summary>
        public void HideForEntrance()
        {
            landed = false;
            visual.gameObject.SetActive(false);
        }

        /// <summary>Show instantly with no animation or sound.</summary>
        public void ShowInstant()
        {
            visual.gameObject.SetActive(true);
            visual.localPosition = Vector3.zero;
            visual.localScale = Vector3.one;
            visual.localRotation = Quaternion.Euler(0, 0, tilt);
            landed = true;
        }

        /// <summary>
        /// The entrance: the note starts ~12 cm toward the viewer, bigger and tipped back,
        /// accelerates onto the surface (ease-in, like a hand pressing it on), then squashes and settles.
        /// </summary>
        public IEnumerator StickOn(float flyTime = 0.26f, float volume = 1f)
        {
            visual.gameObject.SetActive(true);
            var from = new Vector3(UnityEngine.Random.Range(-20f, 20f), UnityEngine.Random.Range(-10f, 30f), -120f);
            var fromRot = Quaternion.Euler(-28f, UnityEngine.Random.Range(-12f, 12f), tilt + UnityEngine.Random.Range(-14f, 14f));
            var toRot = Quaternion.Euler(0, 0, tilt);

            for (float t = 0; t < flyTime; t += Time.deltaTime)
            {
                float k = t / flyTime;
                float e = k * k; // ease-in: speeds up into the wall
                visual.localPosition = Vector3.LerpUnclamped(from, Vector3.zero, e);
                visual.localRotation = Quaternion.SlerpUnclamped(fromRot, toRot, e);
                visual.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, e);
                yield return null;
            }
            visual.localPosition = Vector3.zero;
            visual.localRotation = toRot;
            landed = true;
            GameAudio.PlayAt(Sfx.Stick, transform.position, volume);

            // Squash and settle.
            const float settle = 0.16f;
            for (float t = 0; t < settle; t += Time.deltaTime)
            {
                float k = t / settle;
                float s = 1f - 0.07f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f);
                visual.localScale = new Vector3(1f / s, s, 1f);
                yield return null;
            }
            visual.localScale = Vector3.one;
        }

        public void SetDone(bool isDone, bool animate = true)
        {
            if (done == isDone) return;
            done = isDone;
            label.text = done ? $"<s>{text}</s>" : text;
            if (done)
            {
                stamp.enabled = true;
                if (animate && gameObject.activeInHierarchy)
                {
                    StartCoroutine(StampIn());
                    GameAudio.PlayAt(Sfx.Pen, transform.position, 0.9f);
                }
            }
            else
            {
                stamp.enabled = false;
                if (animate) Wiggle();
            }
        }

        IEnumerator StampIn()
        {
            var rt = stamp.rectTransform;
            const float d = 0.22f;
            for (float t = 0; t < d; t += Time.deltaTime)
            {
                float k = t / d;
                // Overshoot a little, like the marker was pressed hard.
                float s = Mathf.LerpUnclamped(1.8f, 1f, 1f - Mathf.Pow(1f - k, 3f) * 1.1f);
                rt.localScale = Vector3.one * s;
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-25f, -6f, k));
                yield return null;
            }
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.Euler(0, 0, -6f);
            Wiggle();
        }

        public void Wiggle()
        {
            if (!gameObject.activeInHierarchy) return;
            if (wiggle != null) StopCoroutine(wiggle);
            wiggle = StartCoroutine(WiggleRoutine());
        }

        IEnumerator WiggleRoutine()
        {
            const float d = 0.45f;
            for (float t = 0; t < d; t += Time.deltaTime)
            {
                float k = t / d;
                float a = Mathf.Sin(k * Mathf.PI * 5f) * 6f * (1f - k); // damped wobble
                visual.localRotation = Quaternion.Euler(0, 0, tilt + a);
                yield return null;
            }
            visual.localRotation = Quaternion.Euler(0, 0, tilt);
            wiggle = null;
        }

        // ---------- pointer (ray / pinch / poke / mouse) ----------
        // Two routes reach the same three methods below:
        //  - UI events (XR UI input module: ray + trigger, poke on the canvas, mouse in the editor)
        //  - an XR Simple Interactable on a thin box collider (grip/grab, pinch, near touch, ray + grip),
        //    added by EnableXRSelect(). Whichever fires first wins; a short debounce stops a double click.

        public void OnPointerEnter(PointerEventData e) => SetHovered(true);
        public void OnPointerExit(PointerEventData e) => SetHovered(false);
        public void OnPointerClick(PointerEventData e) => Press();

        float lastPress = -10f;
        int xrHovers;

        public void SetHovered(bool on)
        {
            if (on && (!interactive || !landed)) return;
            if (on && !hovered) GameAudio.PlayAt(Sfx.Hover, transform.position, 0.8f);
            hovered = on;
        }

        public void Press()
        {
            if (!interactive || !landed) return;
            if (Time.unscaledTime - lastPress < 0.4f) return;
            lastPress = Time.unscaledTime;
            GameAudio.PlayAt(Sfx.Rustle, transform.position);
            Wiggle();
            Clicked?.Invoke(this);
        }

        /// <summary>
        /// Makes the note usable with any XR input, not just UI clicks: a box collider sticking out a few
        /// centimetres toward the player plus an XR Simple Interactable. Grip, grab, pinch, trigger-select and
        /// reaching out to touch the note all count as a press. `padding` makes the target bigger than the note.
        /// </summary>
        public XRSimpleInteractable EnableXRSelect(float padding = 20f, float depth = 60f)
        {
            var size = ((RectTransform)transform).sizeDelta + Vector2.one * padding * 2f;
            var col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, depth);
            col.center = new Vector3(0f, 0f, -depth * 0.5f); // toward the player (canvas +Z points into the wall)
            var xi = gameObject.AddComponent<XRSimpleInteractable>();
            xi.hoverEntered.AddListener(e => { if (!IsSocket(e.interactorObject)) { xrHovers++; SetHovered(true); } });
            xi.hoverExited.AddListener(e => { if (!IsSocket(e.interactorObject)) { xrHovers = Mathf.Max(0, xrHovers - 1); if (xrHovers == 0) SetHovered(false); } });
            xi.selectEntered.AddListener(e => { if (!IsSocket(e.interactorObject)) Press(); });
            return xi;
        }

        static bool IsSocket(UnityEngine.XR.Interaction.Toolkit.Interactors.IXRInteractor i) =>
            i is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor;

        void LateUpdate()
        {
            if (visual == null || !landed) return;

            // Hover: ease toward "peeled up" (closer to the viewer, slightly bigger, brighter).
            hoverK = Mathf.MoveTowards(hoverK, hovered ? 1f : 0f, Time.deltaTime * 7f);
            float h = Mathf.SmoothStep(0f, 1f, hoverK);
            if (wiggle == null && !IsAnimatingStamp)
            {
                visual.localPosition = new Vector3(0, 0, -10f * h);
                visual.localScale = Vector3.one * (1f + 0.07f * h);
                visual.localRotation = Quaternion.Euler(-8f * h, 0, Mathf.Lerp(tilt, tilt * 0.3f, h));
            }

            float lit = 1f;
            if (followRoomLight)
            {
                var room = RoomLightController.Instance;
                lit = Mathf.Lerp(darkBrightness, 1f, room != null ? room.Level : 1f);
            }
            float b = lit * (1f + 0.12f * h);
            paper.color = new Color(paperColor.r * b, paperColor.g * b, paperColor.b * b, 1f);
            label.color = new Color(PostItArt.Ink.r * lit, PostItArt.Ink.g * lit, PostItArt.Ink.b * lit, 1f);
            var m = PostItArt.MarkerGreen;
            stamp.color = new Color(m.r * lit, m.g * lit, m.b * lit, 0.92f);
            foreach (var tp in tapes) tp.color = new Color(lit, lit, lit, 1f);
        }

        bool IsAnimatingStamp => stamp.enabled && stamp.rectTransform.localScale.x > 1.001f;
    }
}
