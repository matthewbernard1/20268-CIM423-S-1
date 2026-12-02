using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

namespace LateNightStudying
{
    /// <summary>
    /// Ending: quick fade to black, the player is put back in bed exactly where the game started,
    /// the room fades back in, "It must have been a dream..." appears, then a slow fade to black and
    /// the scene reloads, which puts every task back to its starting state.
    /// </summary>
    public class DreamResetSequence : MonoBehaviour
    {
        [SerializeField] ScreenFader fader;
        [Tooltip("The bed spawn point; the player is returned here before the message.")]
        [SerializeField] PlayerSpawnOnBed bedSpawn;
        [SerializeField] string dreamText = "It must have been a dream...";
        [SerializeField] float quickFadeOut = 0.6f;
        [SerializeField] float fadeBackIn = 1.2f;
        [SerializeField] float lieDownDelay = 0.6f;
        [SerializeField] float textHold = 3f;
        [SerializeField] float fadeToBlack = 2.5f;
        [SerializeField] float blackHold = 1.5f;
        [SerializeField] AudioSource endingAudio;
        [Tooltip("Optional: disabled during the ending so the player can't keep interacting.")]
        [SerializeField] XRInteractionManager interactionManager;

        bool playing;

        public void Play()
        {
            if (playing) return;
            playing = true;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            if (interactionManager != null) interactionManager.enabled = false;
            FreezeLocomotion();
            if (endingAudio != null) endingAudio.Play();
            if (GameAudio.Instance != null)
            {
                GameAudio.Instance.FadeAllLoops(3f);
                GameAudio.Play(Sfx.Dream, 0.9f);
            }

            // 1) Back into bed, hidden behind a quick fade.
            if (fader != null) yield return fader.FadeToBlack(quickFadeOut);
            if (bedSpawn != null) bedSpawn.Recenter();
            yield return null;
            if (fader != null) yield return fader.FadeFromBlack(fadeBackIn);

            // 2) The twist, then fade out and restart.
            yield return new WaitForSeconds(lieDownDelay);
            if (fader != null)
            {
                yield return fader.ShowMessage(dreamText, 1f);
                yield return new WaitForSeconds(textHold);
                yield return fader.FadeToBlack(fadeToBlack);
                yield return fader.HideMessage(1f);
            }
            yield return new WaitForSeconds(blackHold);

            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name); // fallback in the editor if not in the build list
        }

        static void FreezeLocomotion()
        {
            // Stop move/teleport during the ending so the player stays in bed.
            var origin = FindAnyObjectByType<XROrigin>();
            if (origin == null) return;
            var loco = origin.transform.Find("Locomotion");
            if (loco != null) loco.gameObject.SetActive(false);
            // Hide the pointer rays so they don't show through the fade.
            foreach (var line in origin.GetComponentsInChildren<LineRenderer>()) line.enabled = false;
            foreach (var visual in origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual>()) visual.enabled = false;
            foreach (var curve in origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.CurveVisualController>()) curve.enabled = false;
        }
    }
}
