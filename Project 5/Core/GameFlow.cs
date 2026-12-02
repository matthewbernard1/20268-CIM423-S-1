using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LateNightStudying
{
    /// <summary>
    /// Tiny "has the night started yet?" switch. The intro screen calls Begin();
    /// the task board, the start message and the music wait for it.
    /// If the scene has no intro screen, TaskManager calls Begin() itself.
    /// </summary>
    public static class GameFlow
    {
        public static bool Started { get; private set; }

        static event Action started;

        /// <summary>Runs the callback now if the night has started, otherwise when it does.</summary>
        public static void WhenStarted(Action callback)
        {
            if (callback == null) return;
            if (Started) callback();
            else started += callback;
        }

        public static void Begin()
        {
            if (Started) return;
            Started = true;
            var cb = started;
            started = null;
            cb?.Invoke();
        }

        /// <summary>Called by TaskManager.Awake (runs first), so every fresh load of the room starts at the intro.</summary>
        public static void ResetForNewScene()
        {
            Started = false;
            started = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Started = false;
            started = null;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        static void OnSceneUnloaded(Scene _)
        {
            Started = false;
            started = null;
        }
    }
}
