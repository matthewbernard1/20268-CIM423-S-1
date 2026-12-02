using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace LateNightStudying
{
    /// <summary>
    /// Edit-time helper to bring the furniture packs onto one palette.
    /// 1. Remaps: swap every use of a pack material (e.g. the Low-Poly pack's wood) for your room
    ///    material, across all renderers under the listed roots.
    /// 2. Overrides: force specific renderers (Handle_01) onto one material in every slot.
    /// Right-click the component header, then "Apply Room Palette". Undo works.
    /// </summary>
    public class RoomPaletteApplier : MonoBehaviour
    {
        [Serializable]
        public class MaterialRemap
        {
            public Material from;
            public Material to;
        }

        [Serializable]
        public class RendererOverride
        {
            public Renderer renderer;
            public Material material;
            [Tooltip("Also apply to child renderers (handles are often split into parts).")]
            public bool includeChildren = true;
        }

        [Tooltip("Furniture roots to recolor: desk, Fridge_01, dresser_3, dresser_4, Cupboard_a_01, bed tables...")]
        [SerializeField] List<GameObject> furnitureRoots = new();
        [SerializeField] List<MaterialRemap> remaps = new();
        [Tooltip("E.g. Handle_01 to M_Silver_Metal.")]
        [SerializeField] List<RendererOverride> overrides = new();

#if UNITY_EDITOR
        [ContextMenu("Apply Room Palette")]
        void Apply()
        {
            var lookup = new Dictionary<Material, Material>();
            foreach (var r in remaps)
                if (r.from != null && r.to != null) lookup[r.from] = r.to;

            int changed = 0;
            foreach (var root in furnitureRoots)
            {
                if (root == null) continue;
                foreach (var rend in root.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = rend.sharedMaterials;
                    bool dirty = false;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != null && lookup.TryGetValue(mats[i], out var to)) { mats[i] = to; dirty = true; }
                    if (!dirty) continue;
                    Undo.RecordObject(rend, "Apply Room Palette");
                    rend.sharedMaterials = mats;
                    changed++;
                }
            }

            foreach (var o in overrides)
            {
                if (o.renderer == null || o.material == null) continue;
                var targets = o.includeChildren ? o.renderer.GetComponentsInChildren<Renderer>(true) : new[] { o.renderer };
                foreach (var rend in targets)
                {
                    Undo.RecordObject(rend, "Apply Material Override");
                    var mats = rend.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = o.material;
                    rend.sharedMaterials = mats;
                    changed++;
                }
            }
            Debug.Log($"[RoomPaletteApplier] Updated {changed} renderers.", this);
        }

        [ContextMenu("List Materials Used By Roots")]
        void ListMaterials()
        {
            var seen = new HashSet<Material>();
            foreach (var root in furnitureRoots)
                if (root != null)
                    foreach (var rend in root.GetComponentsInChildren<Renderer>(true))
                        foreach (var m in rend.sharedMaterials)
                            if (m != null && seen.Add(m))
                                Debug.Log($"{m.name}  ({AssetDatabase.GetAssetPath(m)})", m);
        }
#endif
    }
}
