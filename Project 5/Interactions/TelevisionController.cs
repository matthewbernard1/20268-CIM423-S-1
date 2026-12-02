using UnityEngine;
using UnityEngine.Video;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>TV starts off. Click or pinch turns it on, and again turns it off.</summary>
    public class TelevisionController : InteractableTrigger
    {
        [SerializeField] Renderer screenRenderer;
        [Tooltip("Index of the screen in the renderer's material slots.")]
        [SerializeField] int screenMaterialIndex = 0;
        [SerializeField] Material offMaterial;
        [SerializeField] Material onMaterial;
        [Tooltip("Optional: a VideoPlayer that renders to onMaterial's texture.")]
        [SerializeField] VideoPlayer videoPlayer;
        [Tooltip("Optional: a soft light in front of the screen for the TV glow.")]
        [SerializeField] Light screenGlow;
        [SerializeField] AudioSource tvAudio;
        [Tooltip("Text/graphics shown on the screen while the TV is on (the 3 AM message).")]
        [SerializeField] GameObject onScreenContent;

        public bool IsOn { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            SetPower(false);
        }

        protected override void OnInteract(IXRSelectInteractor interactor)
        {
            SetPower(!IsOn);
            if (IsOn) Tasks?.CompleteTask(TaskId.Television, "TV on.");
        }

        public void SetPower(bool on)
        {
            IsOn = on;
            if (screenRenderer != null)
            {
                var mats = screenRenderer.sharedMaterials;
                if (screenMaterialIndex < mats.Length)
                {
                    mats[screenMaterialIndex] = on ? onMaterial : offMaterial;
                    screenRenderer.sharedMaterials = mats;
                }
            }
            if (videoPlayer != null) { if (on) videoPlayer.Play(); else videoPlayer.Stop(); }
            if (screenGlow != null) screenGlow.enabled = on;
            if (onScreenContent != null) onScreenContent.SetActive(on);
            if (tvAudio != null) { if (on) tvAudio.Play(); else tvAudio.Stop(); }
        }
    }
}
