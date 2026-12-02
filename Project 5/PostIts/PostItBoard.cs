using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LateNightStudying
{
    /// <summary>
    /// The to-do list as a cork board on the wall. When the night starts the post-its are slapped on
    /// one at a time (a header strip, then one note per task). Completing a task draws a check mark on
    /// its note; undoing it (pillows taken back off the bed) rubs it out. Tapping a note gives a hint.
    /// Place this object where the board should hang; its blue Z arrow must point INTO the wall.
    /// </summary>
    public class PostItBoard : MonoBehaviour
    {
        [Header("Size (millimetres)")]
        [SerializeField] Vector2 boardSize = new(780f, 600f);
        [SerializeField] float noteSize = 150f;
        [SerializeField] int columns = 4;

        [Header("Text")]
        [SerializeField] string headerText = "<b>TONIGHT'S TO-DO</b>\n<size=70%>(then, finally, sleep)</size>";
        [SerializeField] string allDoneText = "<b>ALL DONE!</b>\nBed is unlocked.\nGo. To. Sleep.";

        [Header("Timing")]
        [SerializeField] float firstNoteDelay = 0.8f;
        [SerializeField] float gapBetweenNotes = 0.42f;

        readonly Dictionary<TaskId, PostItNote> notes = new();
        PostItNote header;
        RectTransform root;
        bool sequenceDone;

        void Awake() => BuildBoard();

        void Start()
        {
            var tm = TaskManager.Instance;
            if (tm != null)
            {
                BuildNotes(tm);
                tm.TaskStateChanged += OnTaskStateChanged;
                tm.AllTasksCompleted += OnAllDone;
            }
            GameFlow.WhenStarted(() => { if (this != null) StartCoroutine(StickSequence()); });
        }

        void OnDestroy()
        {
            var tm = TaskManager.Instance;
            if (tm == null) return;
            tm.TaskStateChanged -= OnTaskStateChanged;
            tm.AllTasksCompleted -= OnAllDone;
        }

        void BuildBoard()
        {
            // The canvas lives on a child, so this object can be a plain Transform you move around in the editor.
            var go = new GameObject("BoardCanvas", typeof(RectTransform));
            go.layer = gameObject.layer;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.AddComponent<TrackedDeviceGraphicRaycaster>();
            root = (RectTransform)go.transform;
            root.SetParent(transform, false);
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            root.sizeDelta = boardSize;
            root.localScale = Vector3.one * 0.001f; // 1 canvas unit = 1 mm

            // Wooden frame, then cork inset, both dimmed with the room.
            var frame = MakeImage("Frame", root, PostItArt.Frame, boardSize, new Color(0.42f, 0.27f, 0.16f));
            frame.type = Image.Type.Sliced;
            var cork = MakeImage("Cork", root, PostItArt.Cork, boardSize - new Vector2(44f, 44f), Color.white);
            cork.type = Image.Type.Tiled;
            cork.pixelsPerUnitMultiplier = 0.6f;
            go.AddComponent<LitGraphics>().Add(frame).Add(cork);
        }

        static Image MakeImage(string n, Transform parent, Sprite sprite, Vector2 size, Color color)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = size;
            return img;
        }

        void BuildNotes(TaskManager tm)
        {
            var rng = new System.Random(42); // same "random" tilts every run
            float Tilt(float range) => (float)(rng.NextDouble() * 2 - 1) * range;

            header = PostItNote.Create(root, headerText, PostItArt.Yellow, noteSize, Tilt(1.5f), 40f, interactive: false);
            header.SetSize(new Vector2(boardSize.x * 0.58f, 92f));
            ((RectTransform)header.transform).anchoredPosition = new Vector2(0f, boardSize.y * 0.5f - 85f);
            header.AddTape(new Vector2(-boardSize.x * 0.27f, 38f), 110f, 18f);
            header.AddTape(new Vector2(boardSize.x * 0.27f, 38f), 110f, -14f);
            header.HideForEntrance();

            int i = 0;
            int rows = Mathf.CeilToInt(tm.Tasks.Count / (float)columns);
            float cellW = (boardSize.x - 70f) / columns;
            float gridTop = boardSize.y * 0.5f - 150f;
            float cellH = (gridTop + boardSize.y * 0.5f - 30f) / Mathf.Max(1, rows);

            foreach (var task in tm.Tasks)
            {
                int c = i % columns, r = i / columns;
                var color = PostItArt.Palette[i % PostItArt.Palette.Length];
                var note = PostItNote.Create(root, task.label, color, noteSize, Tilt(6f));
                var pos = new Vector2(-boardSize.x * 0.5f + 35f + cellW * (c + 0.5f), gridTop - cellH * (r + 0.5f));
                pos += new Vector2(Tilt(10f), Tilt(8f)); // hand-placed, not a spreadsheet
                ((RectTransform)note.transform).anchoredPosition = pos;
                note.HideForEntrance();
                var id = task.id;
                note.Clicked += _ => ShowHint(id);
                note.EnableXRSelect(8f);
                notes[id] = note;
                i++;
            }
        }

        IEnumerator StickSequence()
        {
            yield return new WaitForSeconds(firstNoteDelay);
            yield return header.StickOn(0.3f);
            foreach (var pair in notes)
            {
                yield return new WaitForSeconds(gapBetweenNotes);
                yield return pair.Value.StickOn();
                // A task finished while the notes were still going up gets its check right away.
                if (TaskManager.Instance != null && TaskManager.Instance.IsComplete(pair.Key)) pair.Value.SetDone(true);
            }
            sequenceDone = true;
        }

        void OnTaskStateChanged(TaskId id, bool done)
        {
            if (!notes.TryGetValue(id, out var note)) return;
            if (note.IsLanded) note.SetDone(done);
            // Not landed yet: StickSequence checks the state when it lands.
        }

        void OnAllDone() => StartCoroutine(AllDoneNote());

        IEnumerator AllDoneNote()
        {
            while (!sequenceDone) yield return null;
            yield return new WaitForSeconds(0.6f);
            var note = PostItNote.Create(root, allDoneText, PostItArt.Pink, 190f, 9f, 30f, interactive: false);
            // Slapped half over the frame corner, the way you would when you're in a hurry.
            ((RectTransform)note.transform).anchoredPosition = new Vector2(boardSize.x * 0.5f - 70f, boardSize.y * 0.5f - 60f);
            note.HideForEntrance();
            yield return note.StickOn(0.3f, 1.2f);
            note.Wiggle();
        }

        void ShowHint(TaskId id)
        {
            var tm = TaskManager.Instance;
            if (tm == null) return;
            if (tm.IsComplete(id)) { tm.ShowMessage("Already done. Look at you go.", FeedbackTone.Success, 2f); return; }
            tm.ShowMessage(Hint(id), FeedbackTone.Info, 3.5f);
        }

        static string Hint(TaskId id) => id switch
        {
            TaskId.Lights => "Any lamp works. They glow softly so you can find them in the dark.",
            TaskId.Television => "The TV is across from the bed. Give it a tap.",
            TaskId.Book => "The architecture book is in the dresser drawer. Into the backpack it goes.",
            TaskId.Email => "The computer is on the desk. Just hit Send.",
            TaskId.Drink => "Fridge. A drink, not a snack. Be strong.",
            TaskId.Clothes => "Closet. You need something formal for tomorrow.",
            TaskId.Curtains => "The curtains are over the sofa. Let the moon in.",
            TaskId.Pillows => "The pillows go back on the bed, right where they belong.",
            _ => "You've got this."
        };
    }
}
