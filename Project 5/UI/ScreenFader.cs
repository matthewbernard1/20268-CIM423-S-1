using System.Collections;
using TMPro;
using UnityEngine;

namespace LateNightStudying
{
    /// <summary>
    /// Headset fade. Put it on a Canvas that is a child of the Main Camera
    /// (World Space, about 1 m in front so text is comfortable to read, scaled to cover the view), with:
    ///  - a full-size black Image with its own CanvasGroup (blackGroup)
    ///  - a TMP text drawn above it with its own CanvasGroup (messageGroup)
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] CanvasGroup blackGroup;
        [SerializeField] CanvasGroup messageGroup;
        [SerializeField] TMP_Text messageText;
        [SerializeField] bool fadeInOnStart = true;
        [SerializeField] float startFadeDuration = 1.5f;

        [Tooltip("Draw the fade and message over everything, so hands, controllers or nearby furniture can't hide them.")]
        [SerializeField] bool drawOnTop = true;

        void Awake()
        {
            if (drawOnTop)
            {
                foreach (var g in GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                {
                    Material m;
                    if (g is TMP_Text tmp) m = tmp.fontMaterial; // per-text instance
                    else { m = new Material(g.material); g.material = m; }
                    m.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
                }
            }
            if (blackGroup != null) blackGroup.alpha = fadeInOnStart ? 1f : 0f;
            if (messageGroup != null) messageGroup.alpha = 0f;
            foreach (var g in new[] { blackGroup, messageGroup })
                if (g != null) { g.interactable = false; g.blocksRaycasts = false; }
        }

        void Start()
        {
            if (fadeInOnStart) StartCoroutine(FadeFromBlack(startFadeDuration));
        }

        public IEnumerator FadeToBlack(float duration) => Fade(blackGroup, 1f, duration);
        public IEnumerator FadeFromBlack(float duration) => Fade(blackGroup, 0f, duration);

        public IEnumerator ShowMessage(string text, float duration)
        {
            if (messageText != null) messageText.text = text;
            yield return Fade(messageGroup, 1f, duration);
        }

        public IEnumerator HideMessage(float duration) => Fade(messageGroup, 0f, duration);

        static IEnumerator Fade(CanvasGroup group, float to, float duration)
        {
            if (group == null) yield break;
            float from = group.alpha;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            group.alpha = to;
        }
    }
}
