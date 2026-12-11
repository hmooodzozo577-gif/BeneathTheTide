using System.IO;
using UnityEditor;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Makes comfortable copies of the package's far background layers. Those layers use ordered dither (a fine checker of two
    /// colours) for their gradients; shown at 4x it flickers and tires the eyes. A small box blur turns the dither into smooth
    /// gradients while keeping the shapes. The originals in Assets/Art/Package are never touched; the copies live in
    /// Assets/Art/Soft and are rebuilt when the original changes.
    /// </summary>
    public static class SoftArt
    {
        const string Folder = "Assets/Art/Soft";

        public static Sprite Get(string packageFile, int passes)
        {
            string src = ArtDb.Root + packageFile;
            if (!File.Exists(src)) return null;

            string dst = Folder + "/" + Path.GetFileNameWithoutExtension(packageFile) + "_soft" + passes + ".png";
            if (!File.Exists(dst) || File.GetLastWriteTimeUtc(dst) < File.GetLastWriteTimeUtc(src))
            {
                Directory.CreateDirectory(Path.GetFullPath(Folder));
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(src));
                var blurred = Blur(tex.GetPixels32(), tex.width, tex.height, passes);
                var outTex = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                outTex.SetPixels32(blurred);
                File.WriteAllBytes(Path.GetFullPath(dst), outTex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(outTex);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(dst) as TextureImporter;
            if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spritePixelsPerUnit != 16f))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(dst);
        }

        /// <summary>3x3 box blur on premultiplied colour; wraps sideways so the tiled layers stay seamless, clamps vertically.</summary>
        static Color32[] Blur(Color32[] px, int w, int h, int passes)
        {
            var cur = new float[w * h * 4];
            for (int i = 0; i < px.Length; i++)
            {
                float a = px[i].a / 255f;
                cur[i * 4 + 0] = px[i].r / 255f * a;
                cur[i * 4 + 1] = px[i].g / 255f * a;
                cur[i * 4 + 2] = px[i].b / 255f * a;
                cur[i * 4 + 3] = a;
            }

            var next = new float[cur.Length];
            for (int pass = 0; pass < passes; pass++)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float r = 0f, g = 0f, b = 0f, a = 0f;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int yy = Mathf.Clamp(y + dy, 0, h - 1);
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int xx = (x + dx + w) % w;
                                int k = (yy * w + xx) * 4;
                                r += cur[k]; g += cur[k + 1]; b += cur[k + 2]; a += cur[k + 3];
                            }
                        }
                        int o = (y * w + x) * 4;
                        next[o] = r / 9f; next[o + 1] = g / 9f; next[o + 2] = b / 9f; next[o + 3] = a / 9f;
                    }
                var swap = cur; cur = next; next = swap;
            }

            var result = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                float a = cur[i * 4 + 3];
                if (a < 0.002f) { result[i] = new Color32(0, 0, 0, 0); continue; }
                result[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(cur[i * 4] / a * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(cur[i * 4 + 1] / a * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(cur[i * 4 + 2] / a * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
            }
            return result;
        }
    }
}
