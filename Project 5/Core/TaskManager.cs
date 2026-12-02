using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace LateNightStudying
{
    public enum TaskId
    {
        Lights,
        Television,
        Book,
        Email,
        Drink,
        Clothes,
        Curtains,
        Pillows
    }

    [Serializable]
    public class TaskEntry
    {
        public TaskId id;
        public string label;
        [Tooltip("If unchecked, this task shows on the list but is not needed to unlock the bed.")]
        public bool required = true;
        [NonSerialized] public bool done;

        public TaskEntry(TaskId id, string label, bool required = true)
        {
            this.id = id;
            this.label = label;
            this.required = required;
        }
    }

    /// <summary>
    /// Central task tracker. Every interactive object reports here with CompleteTask(...).
    /// Drives the checklist UI, the feedback popup and the bed unlock.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class TaskManager : MonoBehaviour
    {
        public static TaskManager Instance { get; private set; }

        [SerializeField] List<TaskEntry> tasks = DefaultTasks();

        [Header("UI")]
        [Tooltip("Optional world-space checklist text (e.g. a sticky note on the desk).")]
        [SerializeField] TMP_Text checklistText;
        [SerializeField] FeedbackPopup popup;
        [SerializeField] string checklistTitle = "Before the big project:";
        [SerializeField] string doneMark = "<color=#7CFC9A>[x]</color>";
        [SerializeField] string todoMark = "<color=#999999>[  ]</color>";

        [Header("Messages")]
        [SerializeField] string pillowsReminder = "Almost done. Put the pillows back on the bed.";
        [SerializeField] string allDoneMessage = "Everything's ready for tomorrow.";

        [Header("Events")]
        public UnityEvent<TaskId> onTaskCompleted;
        public UnityEvent onAllTasksCompleted;

        public event Action<TaskId> TaskCompleted;
        /// <summary>Fires whenever a task is ticked OR un-ticked (the post-it board listens to this).</summary>
        public event Action<TaskId, bool> TaskStateChanged;
        public event Action AllTasksCompleted;

        public IReadOnlyList<TaskEntry> Tasks => tasks;

        bool allDoneFired;

        public bool AllTasksDone => tasks.All(t => !t.required || t.done);
        public IEnumerable<TaskEntry> RemainingTasks => tasks.Where(t => t.required && !t.done);

        static List<TaskEntry> DefaultTasks() => new()
        {
            new(TaskId.Lights, "Turn on the lights"),
            new(TaskId.Television, "Turn on the TV"),
            new(TaskId.Book, "Pack the architecture book"),
            new(TaskId.Email, "Send the email"),
            new(TaskId.Drink, "Grab a drink"),
            new(TaskId.Clothes, "Lay out tomorrow's shirt"),
            new(TaskId.Curtains, "Open the curtains"),
            new(TaskId.Pillows, "Put the pillows back"),
        };

        void Reset() => tasks = DefaultTasks();

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[TaskManager] Duplicate TaskManager destroyed.", this);
                Destroy(this);
                return;
            }
            Instance = this;
            GameFlow.ResetForNewScene();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        [SerializeField] string startMessage = "It's late... turn on a lamp.";
        [SerializeField] float startMessageDelay = 2f;

        void Start()
        {
            RefreshChecklist();
            // With an intro card, the night (and the first instruction) starts when the player presses Start.
            if (FindAnyObjectByType<IntroScreen>() == null) GameFlow.Begin();
            GameFlow.WhenStarted(() =>
            {
                if (this != null && !string.IsNullOrEmpty(startMessage)) Invoke(nameof(ShowStartMessage), startMessageDelay);
            });
        }

        void ShowStartMessage() => ShowMessage(startMessage, FeedbackTone.Info, 4f);

        public bool IsComplete(TaskId id) => Find(id)?.done ?? false;

        public void CompleteTask(TaskId id, string message = null) => SetTaskState(id, true, message);

        /// <summary>Set a task done or not done (pillows can be taken back off the bed, for example).</summary>
        public void SetTaskState(TaskId id, bool done, string message = null)
        {
            var entry = Find(id);
            if (entry == null)
            {
                Debug.LogWarning($"[TaskManager] Task {id} is not in the task list.", this);
                return;
            }
            if (entry.done == done) return;

            entry.done = done;
            RefreshChecklist();
            TaskStateChanged?.Invoke(id, done);

            if (!done) return;

            if (!string.IsNullOrEmpty(message)) ShowMessage(message, FeedbackTone.Success);
            TaskCompleted?.Invoke(id);
            onTaskCompleted?.Invoke(id);
            EvaluateCompletion();
        }

        void EvaluateCompletion()
        {
            if (AllTasksDone)
            {
                if (allDoneFired) return;
                allDoneFired = true;
                ShowMessage(allDoneMessage, FeedbackTone.Success, 4f);
                AllTasksCompleted?.Invoke();
                onAllTasksCompleted?.Invoke();
                return;
            }

            // Everything except the pillows is done: remind the player.
            var remaining = RemainingTasks.ToList();
            if (remaining.Count == 1 && remaining[0].id == TaskId.Pillows)
                ShowMessage(pillowsReminder, FeedbackTone.Info, 4f);
        }

        public string RemainingTasksSummary()
        {
            var sb = new StringBuilder();
            foreach (var t in RemainingTasks) sb.Append("• ").AppendLine(t.label);
            return sb.ToString().TrimEnd();
        }

        public void ShowMessage(string message, FeedbackTone tone = FeedbackTone.Info, float duration = 2.5f)
        {
            if (popup != null) popup.Show(message, tone, duration);
            else Debug.Log($"[TaskManager] {message}");
        }

        void RefreshChecklist()
        {
            if (checklistText == null) return;
            var sb = new StringBuilder();
            sb.AppendLine($"<b>{checklistTitle}</b>");
            foreach (var t in tasks)
            {
                var mark = t.done ? doneMark : todoMark;
                var label = t.done ? $"<s>{t.label}</s>" : t.label;
                sb.AppendLine($"{mark} {label}");
            }
            checklistText.text = sb.ToString();
        }

        TaskEntry Find(TaskId id) => tasks.FirstOrDefault(t => t.id == id);
    }
}
