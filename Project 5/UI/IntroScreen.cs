using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LateNightStudying
{
    /// <summary>
    /// The opening card: a big post-it that slaps into view in front of the player with the story,
    /// the controls, and a "Start the night" post-it button (hover lifts it, a hand-drawn arrow points at it).
    /// Pressing it whooshes the card away and starts the night: music fades in, the task board fills up
    /// and the first instruction ("turn on a lamp") appears. It comes back every time the dream loop restarts the room.
    /// </summary>
    public class IntroScreen : MonoBehaviour
    {
        [SerializeField] float distance = 1.05f;
        [SerializeField] float heightOffset = 0.02f;
        [SerializeField] float showDelay = 1.4f;
        [Tooltip("Re-centre the card if the player looks this far away from it (degrees).")]
        [SerializeField] float followAngle = 35f;

        [Header("Text")]
        [SerializeField] string title = "Late Night Studying";
        [SerializeField, TextArea] string story =
            "It's 2:47 AM. Your architecture project is due at 9.\n" +
            "Before you can finally sleep, get the room ready for tomorrow.\n" +
            "Your to-do list is on the <b>post-it board</b> by the desk.";
        [SerializeField, TextArea] string controls =
            "<b>Trigger / pinch:</b>  use things\n" +
            "<b>Grip / grab:</b>  pick things up\n" +
            "<b>Tap a post-it:</b>  get a hint";
        [SerializeField] string buttonText = "<b>START\nTHE NIGHT</b>";

        static readonly Vector2 CardSize = new(760f, 600f);

        Transform head;
        RectTransform card, arrow;
        CanvasGroup group;
        bool shown, dismissed;
        PostItNote startButton;
        float arrowBaseX;

        void Start()
        {
            head = Camera.main != null ? Camera.main.transform : null;
            Build();
            group.alpha = 0f;
            StartCoroutine(Entrance());
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10;
            gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();
            var root = (RectTransform)transform;
            root.sizeDelta = CardSize + new Vector2(120f, 120f);
            root.localScale = Vector3.one * 0.001f;

            card = Rect("Card", root, CardSize);
            card.localRotation = Quaternion.Euler(0, 0, -1.5f);
            Img("Paper", card, PostItArt.Note, CardSize / PostItArt.NoteFill, PostItArt.Yellow);
            Img("Tape L", card, PostItArt.Tape, new Vector2(170f, 50f), Color.white).rectTransform.anchoredPosition = new Vector2(-290f, 292f);
            Img("Tape R", card, PostItArt.Tape, new Vector2(170f, 50f), Color.white).rectTransform.anchoredPosition = new Vector2(290f, 292f);
            card.Find("Tape L").localRotation = Quaternion.Euler(0, 0, 20f);
            card.Find("Tape R").localRotation = Quaternion.Euler(0, 0, -16f);

            Text("Title", card, title, 64f, new Vector2(700f, 90f), new Vector2(0f, 215f), FontStyles.Bold);
            Text("Story", card, story, 25f, new Vector2(690f, 160f), new Vector2(0f, 90f), FontStyles.Normal);
            Text("Controls", card, controls, 26f, new Vector2(400f, 150f), new Vector2(-150f, -150f), FontStyles.Normal, TextAlignmentOptions.Left)
                .color = new Color(0.2f, 0.2f, 0.32f);

            // Start button: its own post-it, so it has the same hover-peel and wiggle as the board notes.
            var button = PostItNote.Create(card, buttonText, PostItArt.Pink, 190f, 4f, 34f);
            button.followRoomLight = false;
            ((RectTransform)button.transform).anchoredPosition = new Vector2(255f, -165f);
            button.ShowInstant();
            button.Clicked += _ => Dismiss();
            startButton = button;

            // Easy mode for every rig: the button AND the whole card are XR targets, so grip, grab, pinch,
            // trigger-select or simply reaching out and touching anywhere on the card starts the night.
            button.EnableXRSelect(40f);
            var hit = Rect("Hitbox", card, CardSize);
            var col = hit.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(CardSize.x, CardSize.y, 40f);
            col.center = new Vector3(0f, 0f, -20f);
            var xi = hit.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            xi.hoverEntered.AddListener(_ => button.SetHovered(true));   // hovering the card lights up the button
            xi.hoverExited.AddListener(_ => button.SetHovered(false));
            xi.selectEntered.AddListener(_ => button.Press());

            // Hand-drawn arrow leading the eye to the button, with a hint underneath.
            arrow = Img("Arrow", card, PostItArt.Arrow, new Vector2(150f, 88f), PostItArt.Ink).rectTransform;
            arrow.anchoredPosition = new Vector2(85f, -120f);
            arrow.localRotation = Quaternion.Euler(0, 0, -18f);
            arrowBaseX = arrow.anchoredPosition.x;
            Text("Hint", card, "<i>grab, pinch or trigger\n(or press A / Enter)</i>", 20f, new Vector2(200f, 60f), new Vector2(80f, -235f), FontStyles.Normal)
                .color = new Color(0.35f, 0.3f, 0.3f);
        }

        static RectTransform Rect(string n, Transform parent, Vector2 size)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            return rt;
        }

        static Image Img(string n, Transform parent, Sprite s, Vector2 size, Color c)
        {
            var img = Rect(n, parent, size).gameObject.AddComponent<Image>();
            img.sprite = s;
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        static TMP_Text Text(string n, Transform parent, string text, float size, Vector2 box, Vector2 pos, FontStyles style,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Rect(n, parent, box);
            rt.anchoredPosition = pos;
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = PostItArt.Ink;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        IEnumerator Entrance()
        {
            yield return new WaitForSeconds(showDelay); // after the fade from black and the bed recentre
            SnapInFrontOfHead();
            shown = true;

            // Same "slap on" feel as the post-its, but for the whole card.
            const float fly = 0.32f;
            for (float t = 0; t < fly; t += Time.deltaTime)
            {
                float e = (t / fly) * (t / fly);
                card.localPosition = new Vector3(0f, Mathf.Lerp(-80f, 0f, e), Mathf.Lerp(-260f, 0f, e));
                card.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, e);
                group.alpha = Mathf.Clamp01(t / fly * 2f);
                yield return null;
            }
            card.localPosition = Vector3.zero;
            card.localScale = Vector3.one;
            group.alpha = 1f;
            GameAudio.PlayAt(Sfx.Stick, transform.position, 1.2f);
        }

        void Update()
        {
            if (!shown || dismissed) return;

            // Backup shortcuts: Enter/Space on a keyboard (XR simulator), A/B/X/Y or menu on any controller.
            if (ShortcutPressed() && startButton != null) startButton.Press();

            // Arrow nudges toward the button, like it's saying "this one".
            float k = Mathf.Sin(Time.time * 4f);
            arrow.anchoredPosition = new Vector2(arrowBaseX + 10f * Mathf.Max(0f, k), arrow.anchoredPosition.y);

            if (head == null) return;
            GetTargetPose(out var pos, out var rot);
            var toCard = Vector3.ProjectOnPlane(transform.position - head.position, Vector3.up);
            var look = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (Vector3.Angle(toCard, look) > followAngle || Mathf.Abs(transform.position.y - pos.y) > 0.15f) following = true;
            if (following)
            {
                float s = 1f - Mathf.Exp(-4f * Time.deltaTime);
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, pos, s), Quaternion.Slerp(transform.rotation, rot, s));
                if (Vector3.Distance(transform.position, pos) < 0.02f) following = false;
            }
        }

        bool following;

        static bool ShortcutPressed()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                return true;
            foreach (var device in UnityEngine.InputSystem.InputSystem.devices)
            {
                if (device is not UnityEngine.InputSystem.XR.XRController) continue;
                foreach (var name in new[] { "primaryButton", "secondaryButton", "menuButton" })
                    if (device.TryGetChildControl(name) is UnityEngine.InputSystem.Controls.ButtonControl b && b.wasPressedThisFrame)
                        return true;
            }
            return false;
        }

        void SnapInFrontOfHead()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return;
            GetTargetPose(out var pos, out var rot);
            transform.SetPositionAndRotation(pos, rot);
        }

        void GetTargetPose(out Vector3 pos, out Quaternion rot)
        {
            var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.ProjectOnPlane(head.up, Vector3.up);
            fwd.Normalize();
            pos = head.position + fwd * distance + Vector3.up * heightOffset;
            rot = Quaternion.LookRotation(fwd, Vector3.up);
        }

        [ContextMenu("Start the night")]
        public void Dismiss()
        {
            if (dismissed) return;
            dismissed = true;
            StartCoroutine(Exit());
        }

        IEnumerator Exit()
        {
            GameAudio.Play(Sfx.Whoosh);
            const float d = 0.55f;
            for (float t = 0; t < d; t += Time.deltaTime)
            {
                float k = t / d, e = k * k;
                card.localPosition = new Vector3(e * 140f, e * 420f, e * -60f);
                card.localRotation = Quaternion.Euler(0, 0, -1.5f + e * 25f);
                group.alpha = 1f - e;
                yield return null;
            }
            GameFlow.Begin();
            Destroy(gameObject);
        }
    }
}
