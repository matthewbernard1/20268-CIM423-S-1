using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LateNightStudying
{
    public enum FeedbackTone { Info, Success, Error }

    /// <summary>
    /// A small world-space sign that floats in front of the player ("Wrong book", "Sent", etc.).
    /// Put it on a world-space Canvas with a CanvasGroup. It gently follows the head.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class FeedbackPopup : MonoBehaviour
    {
        [SerializeField] TMP_Text messageText;
        [SerializeField] Image background;
        [SerializeField] Color infoColor = new(0.1f, 0.12f, 0.18f, 0.85f);
        [SerializeField] Color successColor = new(0.1f, 0.35f, 0.2f, 0.9f);
        [SerializeField] Color errorColor = new(0.45f, 0.1f, 0.1f, 0.9f);

        [Header("Follow")]
        [SerializeField] Transform head;
        [SerializeField] float distance = 0.9f;
        [SerializeField] float heightOffset = -0.15f;
        [SerializeField] float followSmoothing = 6f;
        [SerializeField] float fadeTime = 0.2f;

        CanvasGroup group;
        Coroutine routine;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            if (head == null && Camera.main != null) head = Camera.main.transform;
        }

        public void Show(string message, FeedbackTone tone = FeedbackTone.Info, float duration = 2.5f)
        {
            if (messageText != null) messageText.text = message;
            if (background != null)
                background.color = tone switch
                {
                    FeedbackTone.Success => successColor,
                    FeedbackTone.Error => errorColor,
                    _ => infoColor
                };

            GameAudio.Play(tone switch
            {
                FeedbackTone.Success => Sfx.Success,
                FeedbackTone.Error => Sfx.Error,
                _ => Sfx.Pop
            }, tone == FeedbackTone.Info ? 0.7f : 1f);

            SnapToHead();
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(ShowRoutine(duration));
        }

        IEnumerator ShowRoutine(float duration)
        {
            yield return Fade(1f);
            yield return new WaitForSeconds(duration);
            yield return Fade(0f);
        }

        IEnumerator Fade(float to)
        {
            float from = group.alpha;
            for (float t = 0; t < fadeTime; t += Time.deltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / fadeTime);
                yield return null;
            }
            group.alpha = to;
        }

        void LateUpdate()
        {
            if (head == null || group.alpha <= 0f) return;
            GetTargetPose(out var pos, out var rot);
            float k = 1f - Mathf.Exp(-followSmoothing * Time.deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, pos, k), Quaternion.Slerp(transform.rotation, rot, k));
        }

        void SnapToHead()
        {
            if (head == null) return;
            GetTargetPose(out var pos, out var rot);
            transform.SetPositionAndRotation(pos, rot);
        }

        void GetTargetPose(out Vector3 pos, out Quaternion rot)
        {
            var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 0.001f) fwd = head.up;
            fwd.Normalize();
            pos = head.position + fwd * distance + Vector3.up * heightOffset;
            rot = Quaternion.LookRotation(fwd, Vector3.up);
        }
    }
}
