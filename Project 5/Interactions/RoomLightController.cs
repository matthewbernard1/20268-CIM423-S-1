using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LateNightStudying
{
    /// <summary>
    /// Owns every light in the room. Starts dark; any LampSwitch turns them all on together.
    /// Lights must be Realtime or Mixed. Baked lights and URP Area Lights cannot change at runtime.
    /// </summary>
    public class RoomLightController : MonoBehaviour
    {
        public static RoomLightController Instance { get; private set; }

        [SerializeField] List<Light> lights = new();
        [Tooltip("Lamp shades or bulbs whose emission should switch on with the lights.")]
        [SerializeField] List<Renderer> emissiveRenderers = new();
        [SerializeField] Color emissionColor = new(1f, 0.85f, 0.6f);
        [SerializeField] float emissionIntensity = 2f;

        [Header("Ambient")]
        [SerializeField] Color darkAmbient = new(0.015f, 0.015f, 0.03f);
        [SerializeField] Color litAmbient = new(0.35f, 0.33f, 0.3f);
        [SerializeField] float darkReflectionIntensity = 0.05f;
        [SerializeField] float litReflectionIntensity = 1f;

        [Header("Find-me glow while the room is dark")]
        [Tooltip("Lamp shade emission while the room is off, so the lamps are easy to spot.")]
        [SerializeField] float darkGlowIntensity = 0.35f;
        [Tooltip("Small dim lights at each lamp, on only while the room is dark.")]
        [SerializeField] List<Light> darkGlowLights = new();
        [SerializeField] float glowPulseSpeed = 1.6f;
        [SerializeField, Range(0f, 1f)] float glowPulseAmount = 0.35f;

        [SerializeField] float fadeDuration = 0.8f;
        [SerializeField] bool startDark = true;

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        readonly Dictionary<Light, float> targetIntensity = new();
        readonly Dictionary<Light, float> glowIntensity = new();
        public bool IsOn { get; private set; }
        Coroutine fade;

        void Awake()
        {
            Instance = this;
            foreach (var l in lights)
                if (l != null) targetIntensity[l] = l.intensity;
            foreach (var l in darkGlowLights)
                if (l != null) glowIntensity[l] = l.intensity;

            RenderSettings.ambientMode = AmbientMode.Flat;
            if (startDark) Apply(0f);
            else { Apply(1f); IsOn = true; }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void TurnOn() => SetLights(true);
        public void TurnOff() => SetLights(false);
        public void Toggle() => SetLights(!IsOn);

        public void SetLights(bool on)
        {
            if (on == IsOn) return;
            IsOn = on;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(FadeRoutine(on ? 0f : 1f, on ? 1f : 0f));
        }

        IEnumerator FadeRoutine(float from, float to)
        {
            for (float t = 0; t < fadeDuration; t += Time.deltaTime)
            {
                Apply(Mathf.Lerp(from, to, t / fadeDuration));
                yield return null;
            }
            Apply(to);
            fade = null;
        }

        void Update()
        {
            // Gentle pulse on the lamps while the room is dark.
            if (fade == null && !IsOn) Apply(0f);
        }

        float Pulse => 1f - glowPulseAmount * 0.5f * (1f + Mathf.Sin(Time.time * glowPulseSpeed * Mathf.PI));

        /// <summary>0 = room dark, 1 = room fully lit (follows the fade).</summary>
        public float Level { get; private set; }

        void Apply(float k)
        {
            Level = k;
            float dark = 1f - k;
            foreach (var pair in glowIntensity)
            {
                if (pair.Key == null) continue;
                pair.Key.enabled = dark > 0.001f;
                pair.Key.intensity = pair.Value * dark * Pulse;
            }

            foreach (var pair in targetIntensity)
            {
                if (pair.Key == null) continue;
                pair.Key.enabled = k > 0.001f;
                pair.Key.intensity = pair.Value * k;
            }

            RenderSettings.ambientLight = Color.Lerp(darkAmbient, litAmbient, k);
            RenderSettings.reflectionIntensity = Mathf.Lerp(darkReflectionIntensity, litReflectionIntensity, k);

            var emission = emissionColor * Mathf.Lerp(darkGlowIntensity * Pulse, emissionIntensity, k);
            foreach (var r in emissiveRenderers)
            {
                if (r == null) continue;
                foreach (var mat in r.materials) // instanced, so the shared asset is untouched
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor(EmissionColorId, emission);
                }
            }
        }
    }
}
