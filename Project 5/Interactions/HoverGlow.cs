using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LateNightStudying
{
    /// <summary>
    /// Hover feedback for anything you can use: while a ray, hand or finger hovers the object it warms up
    /// (brighter base colour plus a soft emissive glow) and makes a tiny blip. It goes back to normal on exit.
    /// Put it next to any XR interactable (simple or grab).
    /// </summary>
    public class HoverGlow : MonoBehaviour
    {
        [SerializeField] XRBaseInteractable interactable;
        [SerializeField] Color glowColor = new(1f, 0.8f, 0.5f);
        [SerializeField, Range(0f, 1f)] float glowStrength = 0.3f;
        [SerializeField, Range(1f, 1.6f)] float brighten = 1.22f;
        [SerializeField] float fadeSpeed = 10f;
        [SerializeField] bool hoverSound = true;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        class Slot { public Material mat; public int colorProp; public Color baseColor; public Color added; public bool hadEmission; }

        readonly List<Slot> slots = new();
        int hovers;
        float k, applied = -1f;
        bool collected;

        void Awake()
        {
            if (interactable == null) interactable = GetComponentInChildren<XRBaseInteractable>();
            if (interactable == null) interactable = GetComponentInParent<XRBaseInteractable>();
        }

        void OnEnable()
        {
            if (interactable == null) return;
            interactable.hoverEntered.AddListener(OnHoverEnter);
            interactable.hoverExited.AddListener(OnHoverExit);
        }

        void OnDisable()
        {
            if (interactable != null)
            {
                interactable.hoverEntered.RemoveListener(OnHoverEnter);
                interactable.hoverExited.RemoveListener(OnHoverExit);
            }
            hovers = 0; k = 0f; Apply(0f);
        }

        void OnHoverEnter(HoverEnterEventArgs args)
        {
            // Sockets (pillow spots) hover too; only react to the player.
            if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor) return;
            hovers++;
            if (hovers == 1 && hoverSound) GameAudio.PlayAt(Sfx.Hover, transform.position, 0.7f);
        }

        void OnHoverExit(HoverExitEventArgs args)
        {
            if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor) return;
            hovers = Mathf.Max(0, hovers - 1);
        }

        void Update()
        {
            k = Mathf.MoveTowards(k, hovers > 0 ? 1f : 0f, Time.deltaTime * fadeSpeed);
            if (!Mathf.Approximately(k, applied)) Apply(k);
        }

        void Collect()
        {
            collected = true;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                foreach (var m in r.materials) // instanced copies, so the shared assets are untouched
                {
                    int prop = m.HasProperty(BaseColorId) ? BaseColorId : m.HasProperty(ColorId) ? ColorId : -1;
                    var s = new Slot { mat = m, colorProp = prop };
                    if (prop != -1) s.baseColor = m.GetColor(prop);
                    s.hadEmission = m.HasProperty(EmissionId);
                    slots.Add(s);
                }
            }
        }

        void Apply(float t)
        {
            applied = t;
            if (!collected) { if (t <= 0f) return; Collect(); }
            float e = Mathf.SmoothStep(0f, 1f, t);
            foreach (var s in slots)
            {
                if (s.mat == null) continue;
                if (s.colorProp != -1)
                {
                    var c = s.baseColor * Mathf.Lerp(1f, brighten, e);
                    c.a = s.baseColor.a;
                    s.mat.SetColor(s.colorProp, c);
                }
                if (s.hadEmission)
                {
                    // Add/remove only our own share, so scripts that also drive emission (the lamps) keep theirs.
                    if (e > 0f) s.mat.EnableKeyword("_EMISSION");
                    var add = glowColor * (glowStrength * e);
                    s.mat.SetColor(EmissionId, s.mat.GetColor(EmissionId) - s.added + add);
                    s.added = add;
                }
            }
        }
    }
}
