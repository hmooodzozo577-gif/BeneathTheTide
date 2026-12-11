// Beneath the Tide (مدينة تحت المد) - art package import helper.
//
// Adapted from the importer delivered with the art package. Changes: the package lives in Assets/Art/Package/, extra slicing
// for two sheets that ship without a sidecar (the conduit pulse grid and the title logo, whose Arabic line is misspelled in
// the supplied image), and a batch entry point. Sidecar rectangles are TOP-LEFT origin; Unity wants BOTTOM-LEFT.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    public static class ArtImporter
    {
        const string ArtRoot = ArtDb.Root;

        [Serializable] class Manifest { public Entry[] assets; }

        [Serializable]
        class Entry
        {
            public string file, kind, pivot, sidecar;
            public int width, height, frames, ppu;
            public bool import_to_unity;
            public int[] border; // left, bottom, right, top
        }

        [Serializable] class Slice { public string name; public int x, y, w, h; public float[] pivot; }
        [Serializable] class Sidecar { public Slice[] slices; }

        /// <summary>Sheets that the package ships without slicing data. Rectangles are top-left origin like the sidecars.</summary>
        static List<Slice> ExtraSlices(string file, int width, int height)
        {
            if (file == "Mechanisms/Conduits/conduit_active_pulse.png")
            {
                // 15 conduit masks (columns) x 4 animation frames (rows) of 16 px tiles
                var list = new List<Slice>();
                for (int row = 0; row < height / 16; row++)
                    for (int col = 0; col < width / 16; col++)
                        list.Add(new Slice { name = "conduit_active_pulse_f" + row + "_m" + (col + 1), x = col * 16, y = row * 16, w = 16, h = 16, pivot = new[] { 0.5f, 0.5f } });
                return list;
            }
            if (file == "UI/title_logo.png")
            {
                // only the English lettering (top 26 rows); the Arabic line in the supplied logo reads "مدينة تحت الد"
                return new List<Slice> { new Slice { name = "title_logo_en", x = 0, y = 0, w = width, h = 26, pivot = new[] { 0.5f, 0.5f } } };
            }
            return null;
        }

        static Vector2 Pivot(string p)
        {
            switch (p)
            {
                case "bottom": return new Vector2(0.5f, 0f);
                case "top": return new Vector2(0.5f, 1f);
                case "top_left": return new Vector2(0f, 1f);
                case "bottom_left": return Vector2.zero;
                default: return new Vector2(0.5f, 0.5f);
            }
        }

        [MenuItem("Beneath the Tide/Art/Apply import settings from manifest")]
        public static void ApplyAll()
        {
            var path = ArtRoot + "asset_manifest.json";
            if (!File.Exists(path)) { Debug.LogError("asset_manifest.json not found at " + path); return; }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
            int ok = 0, failed = 0;
            foreach (var e in manifest.assets)
            {
                if (!e.import_to_unity) continue;
                try { Apply(e); ok++; }
                catch (Exception ex) { failed++; Debug.LogError(e.file + ": " + ex.Message); }
            }
            ArtDb.ClearCache();
            AssetDatabase.Refresh();
            Debug.Log("Beneath the Tide: configured " + ok + " package textures, " + failed + " failed.");
        }

        public static void ApplyAllBatch()
        {
            try { ApplyAll(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Apply(Entry e)
        {
            var path = ArtRoot + e.file;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) throw new Exception("not found; copy the package to " + ArtRoot + " first");

            var extra = ExtraSlices(e.file, e.width, e.height);
            bool multiple = extra != null || (e.frames > 1 && !string.IsNullOrEmpty(e.sidecar));
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = multiple ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            ti.spritePixelsPerUnit = e.ppu > 0 ? e.ppu : 16;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 8192;                    // tide_wipe_480x270.png is 3840 wide
            ti.wrapMode = e.kind == "parallax layer" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            if (!multiple)
            {
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = Pivot(e.pivot);
                if (e.border != null && e.border.Length == 4)
                    s.spriteBorder = new Vector4(e.border[0], e.border[1], e.border[2], e.border[3]);
            }
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();

            if (multiple) SliceSheet(ti, e, extra);
        }

        static void SliceSheet(TextureImporter ti, Entry e, List<Slice> extra)
        {
            List<Slice> slices;
            if (extra != null) slices = extra;
            else slices = JsonUtility.FromJson<Sidecar>(File.ReadAllText(ArtRoot + e.sidecar)).slices.ToList();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();

            // keep sprite IDs stable across re-imports so scene and animation references do not break
            var existing = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            var rects = new List<SpriteRect>();
            foreach (var sl in slices)
            {
                rects.Add(new SpriteRect
                {
                    name = sl.name,
                    rect = new Rect(sl.x, e.height - sl.y - sl.h, sl.w, sl.h),
                    alignment = SpriteAlignment.Custom,
                    pivot = sl.pivot != null && sl.pivot.Length == 2 ? new Vector2(sl.pivot[0], sl.pivot[1]) : Pivot(e.pivot),
                    spriteID = existing.TryGetValue(sl.name, out var id) ? id : GUID.Generate()
                });
            }
            dp.SetSpriteRects(rects.ToArray());
            var ids = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            ids.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            dp.Apply();
            ti.SaveAndReimport();
        }
    }
}
#endif
