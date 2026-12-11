using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Lookup into the imported art package (Assets/Art/Package). Names follow the package: a file path relative to the
    /// package root ("Mechanisms/Valves/valve_states.png") and, for sprite sheets, the slice name from its sidecar
    /// ("valve_active"). Every method returns null / an empty array when the art is not imported, so builders can fall
    /// back to the generated placeholders instead of failing.
    /// </summary>
    public static class ArtDb
    {
        public const string Root = "Assets/Art/Package/";

        [Serializable] class SidecarSlice { public string name; public int x, y, w, h, mask; }
        [Serializable] class Sidecar { public SidecarSlice[] slices; }

        static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();

        public static void ClearCache() => sheets.Clear();

        public static bool Available => AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "asset_manifest.json") != null
                                        && Single("Environment/Props/pillar_full_64.png") != null;

        public static Sprite Single(string file)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(Root + file);
        }

        /// <summary>All sprites of a sheet, in the order of its sidecar (or alphabetical when it has none).</summary>
        public static Sprite[] Sheet(string file)
        {
            if (sheets.TryGetValue(file, out var cached) && cached.All(s => s != null)) return cached;

            var all = AssetDatabase.LoadAllAssetsAtPath(Root + file).OfType<Sprite>().ToList();
            if (all.Count == 0) return new Sprite[0];

            var ordered = new List<Sprite>();
            var sidecarPath = Root + Path.ChangeExtension(file, ".json");
            if (File.Exists(sidecarPath))
            {
                var sidecar = JsonUtility.FromJson<Sidecar>(File.ReadAllText(sidecarPath));
                if (sidecar != null && sidecar.slices != null)
                {
                    foreach (var slice in sidecar.slices)
                    {
                        var s = all.FirstOrDefault(sp => sp.name == slice.name);
                        if (s != null) ordered.Add(s);
                    }
                }
            }
            if (ordered.Count == 0) ordered = all.OrderBy(s => s.name, StringComparer.Ordinal).ToList();

            var result = ordered.ToArray();
            sheets[file] = result;
            return result;
        }

        public static Sprite Slice(string file, string sliceName)
        {
            return Sheet(file).FirstOrDefault(s => s.name == sliceName);
        }

        /// <summary>Slices whose name starts with a prefix (e.g. an animation's frames), in sidecar order.</summary>
        public static Sprite[] Frames(string file, string prefix)
        {
            return Sheet(file).Where(s => s.name.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
        }

        /// <summary>Blob-47 tile lookup: neighbour bitmask -> sprite, read from the tileset's sidecar.</summary>
        public static Dictionary<int, Sprite> BlobTiles(string file)
        {
            var map = new Dictionary<int, Sprite>();
            var sidecarPath = Root + Path.ChangeExtension(file, ".json");
            if (!File.Exists(sidecarPath)) return map;
            var sidecar = JsonUtility.FromJson<Sidecar>(File.ReadAllText(sidecarPath));
            if (sidecar == null || sidecar.slices == null) return map;

            var sprites = Sheet(file);
            foreach (var slice in sidecar.slices)
            {
                var s = sprites.FirstOrDefault(sp => sp.name == slice.name);
                if (s != null) map[slice.mask] = s;
            }
            return map;
        }

        static readonly Dictionary<string, Texture2D> pixelCache = new Dictionary<string, Texture2D>();

        /// <summary>
        /// World units of fully transparent rows at the bottom of a sprite. The package pads most props with a few empty rows, so a
        /// bottom-pivot prop placed on the ground would otherwise hover that much above it.
        /// </summary>
        public static float BottomPadUnits(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return 0f;
            string path = AssetDatabase.GetAssetPath(sprite.texture);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return 0f;

            if (!pixelCache.TryGetValue(path, out var tex) || tex == null)
            {
                tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(path));
                pixelCache[path] = tex;
            }

            var r = sprite.rect;
            int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y), w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
            int pad = 0;
            for (int row = 0; row < h; row++)
            {
                bool any = false;
                for (int col = 0; col < w && !any; col++)
                    if (tex.GetPixel(x0 + col, y0 + row).a > 0.02f) any = true;
                if (any) break;
                pad++;
            }
            return pad / sprite.pixelsPerUnit;
        }

        /// <summary>First available sprite out of several candidate (file, slice) pairs; used to keep builders readable.</summary>
        public static Sprite FirstOrNull(params Sprite[] candidates)
        {
            foreach (var c in candidates) if (c != null) return c;
            return null;
        }
    }
}
