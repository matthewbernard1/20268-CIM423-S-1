using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Random = UnityEngine.Random;

namespace LateNightStudying
{
    /// <summary>
    /// The room's sense of humour.
    ///  1. Reward notes: when a task completes, a post-it with a joke is slapped onto the object you just used,
    ///     on the side facing you (found by casting a ray from your head to the object), and it stays stuck to it
    ///     even if that part moves (the fridge door, the drawer).
    ///  2. Room notes: funny notes already stuck around the room on things that have nothing to do with the tasks,
    ///     waiting to be found once the lights come on.
    /// </summary>
    public class JokeNotes : MonoBehaviour
    {
        [Serializable]
        public class RoomNote
        {
            [TextArea] public string text;
            [Tooltip("Roughly where the note goes. It snaps onto the nearest surface behind this point.")]
            public Vector3 position;
            [Tooltip("Which way the surface faces (out toward the room).")]
            public Vector3 normal = Vector3.forward;
            public float tilt;
        }

        [Serializable]
        public class AnchorOverride
        {
            public TaskId task;
            public Transform target;
        }

        [SerializeField] float rewardNoteSize = 120f;
        [SerializeField] float roomNoteSize = 125f;
        [SerializeField] float rewardDelay = 0.7f;
        [Tooltip("Optional: force a reward note onto a specific object for a task.")]
        [SerializeField] List<AnchorOverride> anchorOverrides = new();
        [SerializeField] List<RoomNote> roomNotes = DefaultRoomNotes();

        [Tooltip("Where the pillow joke goes: on the wall above the headboard, never on the bed itself.")]
        [SerializeField] Vector3 pillowNotePosition = new(4.55f, 1.30f, -5.50f);
        [SerializeField] Vector3 pillowNoteNormal = Vector3.forward;

        readonly HashSet<TaskId> rewarded = new();
        readonly Dictionary<ChoiceItem, PostItNote> wrongOutfitNotes = new();
        Vector3? drinkSpot;          // where the correct drink sat, remembered before it is taken
        Transform fridgeRoot;
        Transform head;
        int colorIndex;

        // Where on the object the note should land, relative to its bounds as seen from the player:
        // u = left/right (-1..1), v = down/up (-1..1).
        static readonly Dictionary<TaskId, Vector2> Placement = new()
        {
            { TaskId.Lights, new Vector2(0f, 0.35f) },
            { TaskId.Television, new Vector2(0.72f, 0.62f) }, // top corner of the screen, classic
            { TaskId.Book, new Vector2(0f, 0.1f) },
            { TaskId.Email, new Vector2(0.62f, 0.7f) },       // corner of the monitor
            { TaskId.Drink, new Vector2(0f, 0.25f) },
            { TaskId.Clothes, new Vector2(0f, 0.25f) },
            { TaskId.Curtains, new Vector2(0f, -0.35f) },
            { TaskId.Pillows, new Vector2(0f, 0f) },
        };

        static readonly Dictionary<TaskId, string[]> Jokes = new()
        {
            { TaskId.Lights, new[] {
                "Let there be light.\nAnd then, homework.",
                "Lamp: 1\nDarkness: 0",
                "Electric bill:\nfuture me's problem." } },
            { TaskId.Television, new[] {
                "Background noise for \"focus.\"\nVery productive.",
                "Just one episode.\n(It was not one episode.)",
                "Nobody is watching this.\nNot even you." } },
            { TaskId.Book, new[] {
                "Packed!\nReading it is a\ntomorrow problem.",
                "2 kg of guilt,\nnow portable.",
                "The book is in the bag.\nThe knowledge is not." } },
            { TaskId.Email, new[] {
                "Sent at 2 AM.\nProfessional?\nDebatable.",
                "No take-backs.\nDon't check for typos.",
                "\"Per my last email...\"\n(there was no last email)" } },
            { TaskId.Drink, new[] {
                "Juice > hot dog.\nThis is growth.",
                "Hydrated AND\nresisted the taco.\nA hero.",
                "Snacks: 0\nWillpower: 1" } },
            { TaskId.Clothes, new[] {
                "Dress for the grade\nyou want.",
                "Ironed? It's dark.\nNobody will know.",
                "Formal shirt:\nready. You: not quite." } },
            { TaskId.Curtains, new[] {
                "Hi moon.\nDon't tell my professor\nI'm still up.",
                "Moonlight:\nfree studio lighting.",
                "The moon has seen\nyour sleep schedule.\nIt's worried." } },
            { TaskId.Pillows, new[] {
                "Pillow fort:\nofficially\ndecommissioned.",
                "Bed status:\n100% sleepable.",
                "The pillows are back.\nNow you have no excuses." } },
        };

        static readonly string[] WrongOutfitJokes =
        {
            "WRONG OUTFIT.\nIt's a presentation,\nnot a sleepover.",
            "Wrong outfit!\nThe professor will\nnotice. They always do.",
            "Nope. Wrong outfit.\nThink \"formal,\"\nnot \"laundry day.\"",
            "Wrong outfit.\nCute, though.",
        };

        static List<RoomNote> DefaultRoomNotes() => new()
        {
            new() { text = "Outside world:\n0 deadlines.\nSuspicious.", position = new Vector3(2.35f, 1.45f, 5.90f), normal = Vector3.back, tilt = -4f },
            new() { text = "Narnia:\nnot included.\n(I checked twice.)", position = new Vector3(6.30f, 1.50f, -2.36f), normal = Vector3.forward, tilt = 5f },
            new() { text = "Top drawer: socks.\nBottom drawer:\nregrets.", position = new Vector3(6.19f, 1.02f, -1.20f), normal = Vector3.left, tilt = -3f },
            new() { text = "Alarm: 7:00\nSnooze: 7:45\nPanic: 8:10", position = new Vector3(2.42f, 0.44f, -5.04f), normal = Vector3.forward, tilt = 3f },
            new() { text = "Dream big.\nBut sleep first.", position = new Vector3(3.76f, 1.45f, -5.50f), normal = Vector3.forward, tilt = -2f },
            new() { text = "Midnight snack\ncommittee is\nNOT in session.", position = new Vector3(5.44f, 0.55f, 4.05f), normal = Vector3.left, tilt = 4f },
            new() { text = "Wi-Fi password:\ngotosleep\n(all lowercase)", position = new Vector3(1.10f, 1.45f, 2.85f), normal = Vector3.right, tilt = -5f },
            new() { text = "The remote is in\nthe couch. It is\nALWAYS in the couch.", position = new Vector3(4.60f, 0.34f, -1.88f), normal = Vector3.back, tilt = 2f },
        };

        void Start()
        {
            head = Camera.main != null ? Camera.main.transform : null;
            foreach (var n in roomNotes) PlaceRoomNote(n);
            if (TaskManager.Instance != null) TaskManager.Instance.TaskCompleted += OnTaskCompleted;
            ChoiceItem.WrongPicked += OnWrongPick;

            foreach (var c in FindObjectsByType<ChoiceItem>(FindObjectsInactive.Exclude))
                if (c.Task == TaskId.Drink && c.IsCorrect) drinkSpot = c.transform.position;
            var door = FindAnyObjectByType<HingedDoor>();
            if (door != null) fridgeRoot = door.transform.root;
        }

        void OnDestroy()
        {
            if (TaskManager.Instance != null) TaskManager.Instance.TaskCompleted -= OnTaskCompleted;
            ChoiceItem.WrongPicked -= OnWrongPick;
        }

        // ---------- wrong outfit ----------

        void OnWrongPick(ChoiceItem item)
        {
            if (item == null || item.Task != TaskId.Clothes) return;
            if (wrongOutfitNotes.TryGetValue(item, out var existing) && existing != null)
            {
                existing.Wiggle(); // picked the same wrong one again: the note shakes at you
                GameAudio.PlayAt(Sfx.Rustle, existing.transform.position);
                return;
            }
            StartCoroutine(WrongOutfitNote(item));
        }

        IEnumerator WrongOutfitNote(ChoiceItem item)
        {
            wrongOutfitNotes[item] = null; // reserve, so a double pick doesn't spawn two
            yield return new WaitForSeconds(0.35f);
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null || !TryPlaceOn(item.transform, new Vector2(0f, 0.2f), out var pos, out var normal, out var stuckTo)) yield break;
            var text = WrongOutfitJokes[Random.Range(0, WrongOutfitJokes.Length)];
            var note = SpawnNote(text, pos, normal, stuckTo, 105f, Random.Range(-10f, 10f), PostItArt.Pink);
            wrongOutfitNotes[item] = note;
            note.HideForEntrance();
            yield return note.StickOn(0.22f, 1.1f);
        }

        // ---------- room notes ----------

        void PlaceRoomNote(RoomNote n)
        {
            var normal = n.normal.sqrMagnitude > 0.001f ? n.normal.normalized : Vector3.forward;
            var pos = n.position;
            // Snap to the real surface just behind the authored point, if there is one.
            if (Physics.Raycast(pos + normal * 0.15f, -normal, out var hit, 0.17f, ~0, QueryTriggerInteraction.Ignore)
                && Vector3.Dot(hit.normal, normal) > 0.7f)
            {
                pos = hit.point;
                normal = hit.normal;
            }
            var note = SpawnNote(n.text, pos, normal, null, roomNoteSize, n.tilt);
            note.ShowInstant();
        }

        // ---------- reward notes ----------

        void OnTaskCompleted(TaskId id)
        {
            if (!rewarded.Add(id)) return; // one per task, even if pillows go on and off the bed
            StartCoroutine(Reward(id));
        }

        IEnumerator Reward(TaskId id)
        {
            // The hung-up formal shirt stays clean: no reward note on it.
            if (id == TaskId.Clothes) yield break;

            yield return new WaitForSeconds(rewardDelay); // let the success popup land first
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null || !Jokes.TryGetValue(id, out var lines)) yield break;
            var text = lines[Random.Range(0, lines.Length)];
            PostItNote note;

            if (id == TaskId.Pillows)
            {
                // Never on the bed itself: on the wall above the headboard instead.
                var n = pillowNoteNormal.normalized;
                var p = pillowNotePosition;
                if (Physics.Raycast(p + n * 0.15f, -n, out var wall, 0.3f, ~0, QueryTriggerInteraction.Ignore)) { p = wall.point; n = wall.normal; }
                note = SpawnNote(text, p, n, null, rewardNoteSize, Random.Range(-6f, 6f));
            }
            else if (id == TaskId.Drink && drinkSpot.HasValue && fridgeRoot != null)
            {
                // Left on the shelf where the juice was, so it only shows while the fridge is open.
                // Face out through the fridge's front: the doors' hinges sit on the front, so
                // (average hinge position - fridge centre) points out of the fridge.
                var doors = fridgeRoot.GetComponentsInChildren<HingedDoor>();
                var front = Vector3.zero;
                foreach (var d in doors) front += d.transform.position;
                TryGetBounds(fridgeRoot, out var fb);
                var outDir = Vector3.ProjectOnPlane(front / Mathf.Max(1, doors.Length) - fb.center, Vector3.up);
                var n = Mathf.Abs(outDir.x) > Mathf.Abs(outDir.z) ? new Vector3(Mathf.Sign(outDir.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(outDir.z));
                note = SpawnNote(text, drinkSpot.Value + Vector3.up * 0.04f - n * 0.06f, n, fridgeRoot, rewardNoteSize, Random.Range(-6f, 6f));
                note.transform.parent.gameObject.AddComponent<ShowWhileOpen>().Watch(fridgeRoot.GetComponentsInChildren<HingedDoor>());
            }
            else
            {
                var anchor = FindAnchor(id);
                if (anchor == null || !TryPlaceOn(anchor, Placement.TryGetValue(id, out var uv) ? uv : Vector2.zero, out var pos, out var normal, out var stuckTo))
                    yield break;
                note = SpawnNote(text, pos, normal, stuckTo, rewardNoteSize, Random.Range(-8f, 8f));
            }
            note.HideForEntrance();
            yield return note.StickOn(0.24f, 1.1f);
        }

        /// <summary>
        /// Finds the best spot on the anchor: cast from the player's head toward a point on the anchor's bounds
        /// (offset by uv). Take the nearest hit on the anchor itself; walls and the player's own hands are skipped.
        /// Objects without colliders fall back to the side of their bounds that faces the player.
        /// </summary>
        bool TryPlaceOn(Transform anchor, Vector2 uv, out Vector3 pos, out Vector3 normal, out Transform stuckTo)
        {
            pos = default; normal = default; stuckTo = anchor;
            if (!TryGetBounds(anchor, out var b)) return false;

            var toObj = b.center - head.position;
            var flat = Vector3.ProjectOnPlane(toObj, Vector3.up);
            if (flat.sqrMagnitude < 1e-4f) flat = head.forward;
            var right = Vector3.Cross(Vector3.up, flat.normalized);
            float lateral = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(right.x), 0, Mathf.Abs(right.z))));
            var target = b.center + right * (uv.x * lateral * 0.9f) + Vector3.up * (uv.y * b.extents.y * 0.9f);

            var dir = target - head.position;
            float best = float.MaxValue;
            foreach (var h in Physics.RaycastAll(head.position, dir.normalized, dir.magnitude + 1f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!h.collider.transform.IsChildOf(anchor) || h.distance >= best) continue;
                best = h.distance;
                pos = h.point;
                normal = h.normal;
                stuckTo = h.collider.transform;
            }
            if (best < float.MaxValue) return true;

            // No collider: use the face of the bounds that points at the player (rooms are axis-aligned).
            var away = -flat.normalized;
            var axis = Mathf.Abs(away.x) > Mathf.Abs(away.z) ? new Vector3(Mathf.Sign(away.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(away.z));
            normal = axis;
            pos = target;
            if (axis.x != 0) pos.x = b.center.x + axis.x * b.extents.x;
            else pos.z = b.center.z + axis.z * b.extents.z;
            return true;
        }

        static bool TryGetBounds(Transform t, out Bounds b)
        {
            b = default;
            bool any = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any;
        }

        Transform FindAnchor(TaskId id)
        {
            foreach (var o in anchorOverrides)
                if (o.task == id && o.target != null) return o.target;

            Transform Nearest<T>() where T : Component
            {
                Transform bestT = null; float bestD = float.MaxValue;
                foreach (var c in FindObjectsByType<T>(FindObjectsInactive.Exclude))
                {
                    float d = (c.transform.position - head.position).sqrMagnitude;
                    if (d < bestD) { bestD = d; bestT = c.transform; }
                }
                return bestT;
            }

            switch (id)
            {
                case TaskId.Lights: return Nearest<LampSwitch>();          // the lamp you just switched on
                case TaskId.Television: return Nearest<TelevisionController>();
                case TaskId.Book: { var z = Nearest<BackpackDropZone>(); return z != null && z.parent != null ? z.parent : z; }
                case TaskId.Email: return Nearest<ComputerController>();
                case TaskId.Drink: { var d = Nearest<HingedDoor>(); return d != null ? d.root : null; } // the whole fridge
                case TaskId.Clothes:
                {
                    var shirt = GameObject.Find("FormalShirt_01"); // the shirt now hanging up
                    return shirt != null ? shirt.transform : Nearest<ClothingSwap>();
                }
                case TaskId.Curtains: return Nearest<CurtainController>();
                case TaskId.Pillows: { var bed = Nearest<BedInteractable>(); return bed != null && bed.parent != null ? bed.parent : bed; }
            }
            return null;
        }

        // ---------- shared ----------

        PostItNote SpawnNote(string text, Vector3 pos, Vector3 normal, Transform stuckTo, float size, float tilt, Color? colorOverride = null)
        {
            var go = new GameObject("JokeNote", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.AddComponent<TrackedDeviceGraphicRaycaster>();
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(size, size);
            rt.localScale = Vector3.one * 0.001f;

            // Canvas +Z must point INTO the surface for the text to read correctly.
            var up = Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.9f && head != null
                ? Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized // lying flat (bed): text faces the player
                : Vector3.up;
            if (up.sqrMagnitude < 0.01f) up = Vector3.forward;
            rt.SetPositionAndRotation(pos + normal * 0.004f, Quaternion.LookRotation(-normal, up));

            if (stuckTo != null) go.AddComponent<StickToTransform>().Attach(stuckTo);

            var color = colorOverride ?? PostItArt.Palette[colorIndex++ % PostItArt.Palette.Length];
            var note = PostItNote.Create(rt, text, color, size, tilt, 24f);
            return note;
        }
    }
}
