using System;
using UnityEngine;

namespace BeneathTheTide
{
    [Serializable]
    public class VfxEntry
    {
        public string id;
        public Sprite[] frames;
        public float fps = 12f;
        public bool loop;
        public int sortingOrder = 22;
    }

    /// <summary>
    /// The effect sheets from the art package (activation pulse, dust, debris, pressure warning ...), filled by the editor
    /// builder and loaded from Resources/VfxLibrary. Gameplay code asks for effects by id and does nothing if one is missing.
    /// </summary>
    public class VfxLibrary : ScriptableObject
    {
        public VfxEntry[] entries;

        static VfxLibrary instance;

        public static VfxLibrary Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<VfxLibrary>("VfxLibrary");
                return instance;
            }
        }

        public VfxEntry Find(string id)
        {
            if (entries == null) return null;
            foreach (var e in entries)
            {
                if (e != null && e.id == id && e.frames != null && e.frames.Length > 0) return e;
            }
            return null;
        }
    }

    public static class Vfx
    {
        /// <summary>
        /// Spawns an effect at a world position. One-shots destroy themselves; looping effects are returned so the caller
        /// can destroy them (return value is null when the effect does not exist).
        /// </summary>
        public static SpriteAnimator Play(string id, Vector2 position, float scale = 1f)
        {
            var lib = VfxLibrary.Instance;
            var entry = lib != null ? lib.Find(id) : null;
            if (entry == null) return null;

            var go = new GameObject("Vfx_" + id);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = entry.sortingOrder;
            sr.sprite = entry.frames[0];
            var anim = go.AddComponent<SpriteAnimator>();
            anim.target = sr;
            anim.destroyOnFinish = !entry.loop;
            anim.Play(entry.frames, entry.fps, entry.loop);
            return anim;
        }
    }
}
