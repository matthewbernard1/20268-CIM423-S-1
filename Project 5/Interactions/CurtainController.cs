using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LateNightStudying
{
    /// <summary>
    /// Curtains over the new window between Fridge_01 and dresser_3.
    /// Each panel slides sideways and bunches up (scale) when open. Click or pinch toggles.
    /// </summary>
    public class CurtainController : InteractableTrigger
    {
        [Serializable]
        public class Panel
        {
            public Transform transform;
            [Tooltip("Local-space offset applied when open (e.g. -0.6 on X for the left panel).")]
            public Vector3 openOffset = new(-0.6f, 0f, 0f);
            [Tooltip("Width multiplier when open, so the fabric bunches up.")]
            [Range(0.1f, 1f)] public float openWidthScale = 0.35f;
            [HideInInspector] public Vector3 closedPos;
            [HideInInspector] public Vector3 closedScale;
        }

        [SerializeField] Panel[] panels = Array.Empty<Panel>();
        [SerializeField] bool startClosed = true;
        [SerializeField] float duration = 0.9f;
        [Tooltip("Which local axis is the curtain's width.")]
        [SerializeField] int widthAxis = 0;

        float current, target; // 0 closed, 1 open
        public bool IsOpen => target > 0.5f;

        protected override void Awake()
        {
            base.Awake();
            foreach (var p in panels)
            {
                if (p.transform == null) continue;
                p.closedPos = p.transform.localPosition;
                p.closedScale = p.transform.localScale;
            }
            current = target = startClosed ? 0f : 1f;
            Apply(current);
        }

        protected override void OnInteract(IXRSelectInteractor interactor)
        {
            target = IsOpen ? 0f : 1f;
            if (IsOpen) Tasks?.CompleteTask(TaskId.Curtains, "Let some moonlight in.");
        }

        void Update()
        {
            if (Mathf.Approximately(current, target)) return;
            current = Mathf.MoveTowards(current, target, Time.deltaTime / Mathf.Max(0.01f, duration));
            Apply(Mathf.SmoothStep(0, 1, current));
        }

        void Apply(float k)
        {
            foreach (var p in panels)
            {
                if (p.transform == null) continue;
                p.transform.localPosition = p.closedPos + p.openOffset * k;
                var s = p.closedScale;
                s[widthAxis] = Mathf.Lerp(p.closedScale[widthAxis], p.closedScale[widthAxis] * p.openWidthScale, k);
                p.transform.localScale = s;
            }
        }
    }
}
