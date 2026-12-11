using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Procedurally draws every placeholder sprite and imports it as crisp 16-PPU pixel art. The PNGs live in
    /// Assets/Art/*; final art can overwrite them (same file names and sizes) without touching any scene or prefab.
    /// </summary>
    public static class ArtGenerator
    {
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static Color32 H(string hex, byte a = 255) => PixelCanvas.Hex(hex, a);

        static readonly Dictionary<string, Vector2> pending = new Dictionary<string, Vector2>();

        public static string PathFor(string folder, string spriteName) => "Assets/Art/" + folder + "/" + spriteName + ".png";

        public static void GenerateAll()
        {
            pending.Clear();
            Player();
            StoneTiles();
            Backgrounds();
            Decor();
            Symbols();
            Mechanisms();
            Misc();
            Cities();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var kv in pending) ConfigureImport(kv.Key, kv.Value);
            AssetDatabase.SaveAssets();
            pending.Clear();
        }

        static void Save(PixelCanvas canvas, string folder, string spriteName, Vector2? pivot = null)
        {
            string assetPath = PathFor(folder, spriteName);
            string full = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            var tex = canvas.ToTexture();
            File.WriteAllBytes(full, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            pending[assetPath] = pivot ?? new Vector2(0.5f, 0.5f);
        }

        static void ConfigureImport(string assetPath, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------------------------------------ player

        static void Player()
        {
            for (int i = 0; i < 4; i++)
                Save(DrawPlayer(new[] { 2, 1, -1, -2 }[i], 0 + (i % 2)), "Characters", "player_swim_" + i);
            Save(DrawPlayer(1, 2), "Characters", "player_idle_0");
            Save(DrawPlayer(0, 3), "Characters", "player_idle_1");
            Save(DrawPlayer(0, 4), "Characters", "player_interact");
        }

        /// <summary>Explorer facing right. armMode: 0/1 swim arm positions, 2/3 idle, 4 reaching forward.</summary>
        static PixelCanvas DrawPlayer(int legKick, int armMode)
        {
            var c = new PixelCanvas(24, 16);
            Color32 suit = H("e8892b"), suitLight = H("ffb454"), suitDark = H("a24f1b");
            Color32 brass = H("c9a24a"), brassDark = H("8a6a28"), visor = H("8ff0ff"), visorDark = H("3aa6b8");
            Color32 tank = H("7a8c96"), tankLight = H("c3d3da"), flipper = H("1e4e5c"), flipperLight = H("2f8a9a");
            Color32 glove = H("f3e3c0");

            // legs and flippers trail to the left
            int yA = 7 + legKick / 2, yB = 9 - legKick / 2;
            c.Line(9, 7, 3, yA, suitDark, 2);
            c.Line(9, 9, 3, yB, suit, 2);
            c.Rect(0, yA - 2, 4, 4, flipper);
            c.Rect(0, yA + 1, 4, 1, flipperLight);
            c.Rect(0, yB - 1, 4, 4, flipper);
            c.Rect(0, yB + 2, 4, 1, flipperLight);

            // tank on the back
            c.Rect(6, 11, 7, 3, tank);
            c.Rect(6, 13, 7, 1, tankLight);
            c.Rect(13, 12, 3, 1, tankLight);

            // torso
            c.Ellipse(11, 8, 5.5f, 3.6f, suit);
            c.Rect(7, 5, 9, 2, suitDark);
            c.Rect(8, 11, 7, 1, suitLight);

            // arm
            switch (armMode)
            {
                case 0: c.Line(12, 7, 17, 5, suitDark, 2); c.Rect(17, 4, 2, 2, glove); break;
                case 1: c.Line(12, 7, 16, 9, suitDark, 2); c.Rect(16, 9, 2, 2, glove); break;
                case 2: c.Line(12, 6, 15, 4, suitDark, 2); c.Rect(15, 3, 2, 2, glove); break;
                case 3: c.Line(12, 6, 14, 3, suitDark, 2); c.Rect(14, 2, 2, 2, glove); break;
                default: c.Line(13, 8, 21, 8, suit, 2); c.Rect(21, 7, 3, 3, glove); c.Set(23, 8, suitLight); break;
            }

            // helmet
            c.Disc(17.5f, 8.5f, 4.2f, brass);
            c.Ellipse(19.2f, 8.6f, 2.4f, 2.8f, visorDark);
            c.Ellipse(19.5f, 8.8f, 1.9f, 2.3f, visor);
            c.Set(20, 10, Color.white);
            c.Set(15, 11, H("e6c46a"));
            c.Set(16, 5, brassDark);
            c.Set(17, 5, brassDark);
            return c;
        }

        // ----------------------------------------------------------------------------------------- stone & sand

        static void StoneTiles()
        {
            Save(DrawStone("3e505b", "222f38", "627882", 11), "Environment", "tile_stone_s1");
            Save(DrawStone("3a5750", "20322d", "5f8077", 23), "Environment", "tile_stone_s2");
            Save(DrawStone("3d4768", "212843", "6572a0", 37), "Environment", "tile_stone_s3");

            var sand = new PixelCanvas(16, 16, H("6f6851"));
            sand.Speckle(5, 0.25f, H("8c8267", 255));
            sand.Speckle(6, 0.12f, H("524c3b", 255));
            Save(sand, "Environment", "tile_sand");

            // seabed cap: irregular sandy top edge, drawn on transparent so it can sit on top of floors
            var cap = new PixelCanvas(16, 8);
            var rng = new System.Random(8);
            for (int x = 0; x < 16; x++)
            {
                int top = 4 + (int)(Math.Sin(x / 16f * Math.PI * 2) * 1.6f) + rng.Next(0, 2);
                for (int y = 0; y < top; y++) cap.Set(x, y, y >= top - 2 ? H("a89d7e") : H("8c8267"));
            }
            Save(cap, "Environment", "sand_cap", new Vector2(0.5f, 0f));
        }

        static PixelCanvas DrawStone(string baseHex, string mortarHex, string lightHex, int seed)
        {
            var c = new PixelCanvas(16, 16, H(baseHex));
            Color32 mortar = H(mortarHex), light = H(lightHex);
            c.Rect(0, 0, 16, 1, mortar);
            c.Rect(0, 8, 16, 1, mortar);
            for (int y = 1; y < 8; y++) { c.Set(0, y, mortar); c.Set(8, y, mortar); }
            for (int y = 9; y < 16; y++) { c.Set(4, y, mortar); c.Set(12, y, mortar); }
            c.Rect(1, 7, 7, 1, light);
            c.Rect(9, 7, 7, 1, light);
            c.Rect(5, 15, 7, 1, light);
            c.Rect(13, 15, 3, 1, light);
            c.Rect(0, 15, 4, 1, light);
            c.Speckle(seed, 0.18f, H(mortarHex, 160));
            c.Speckle(seed + 1, 0.08f, H(lightHex, 140));
            return c;
        }

        // ------------------------------------------------------------------------------------------- backgrounds

        struct StagePalette
        {
            public string skyTop, skyBottom, ray, far, mid, window;
        }

        static readonly StagePalette[] Palettes =
        {
            new StagePalette { skyTop = "0f5f78", skyBottom = "041a2b", ray = "7fe8ff", far = "0a3d54", mid = "0a2c3d", window = "2ad1c0" },
            new StagePalette { skyTop = "0b4a56", skyBottom = "03161d", ray = "6fe0c0", far = "08363f", mid = "072630", window = "35e0a8" },
            new StagePalette { skyTop = "10244f", skyBottom = "02060f", ray = "7fa0ff", far = "0c1e42", mid = "0a1632", window = "6ff0ff" },
        };

        static void Backgrounds()
        {
            for (int s = 0; s < 3; s++)
            {
                var p = Palettes[s];
                string id = "s" + (s + 1);

                var gradient = new PixelCanvas(2, 64);
                for (int y = 0; y < 64; y++)
                {
                    var col = PixelCanvas.Lerp(H(p.skyBottom), H(p.skyTop), y / 63f);
                    gradient.Set(0, y, col);
                    gradient.Set(1, y, col);
                }
                Save(gradient, "Environment", "bg_gradient_" + id);

                var far = new PixelCanvas(256, 216);
                var rng = new System.Random(100 + s);
                for (int k = 0; k < 6; k++) DrawRay(far, rng.Next(0, 256), rng.Next(14, 30), H(p.ray, (byte)rng.Next(10, 22)));
                for (int k = 0; k < 9; k++)
                {
                    int bx = rng.Next(0, 240), bw = rng.Next(10, 26), bh = rng.Next(30, 90);
                    int by = rng.Next(0, 120);
                    far.Rect(bx, by, bw, bh, H(p.far, 150));
                    far.Rect(bx + 2, by + bh, Math.Max(2, bw - 4), 6, H(p.far, 120));
                }
                Save(far, "Environment", "bg_far_" + id);

                var mid = new PixelCanvas(256, 144);
                DrawSilhouettes(mid, p, 200 + s);
                Save(mid, "Environment", "bg_mid_" + id, new Vector2(0.5f, 0f));
            }
        }

        static void DrawRay(PixelCanvas c, int cx, int halfWidth, Color32 color)
        {
            for (int x = -halfWidth; x <= halfWidth; x++)
            {
                float falloff = 1f - Mathf.Abs(x) / (float)halfWidth;
                var col = color;
                col.a = (byte)(color.a * falloff);
                for (int y = 0; y < c.Height; y++)
                {
                    int px = ((cx + x + (int)(y * 0.12f)) % c.Width + c.Width) % c.Width;
                    c.Blend(px, y, col);
                }
            }
        }

        static void DrawSilhouettes(PixelCanvas c, StagePalette p, int seed)
        {
            var rng = new System.Random(seed);
            Color32 body = H(p.mid), window = H(p.window, 200);
            int x = 4;
            while (x < 230)
            {
                int kind = rng.Next(0, 4);
                int w = rng.Next(10, 20);
                int h = rng.Next(40, 120);
                if (kind == 0) // column with capital
                {
                    c.Rect(x, 0, w, h, body);
                    c.Rect(x - 2, h, w + 4, 4, body);
                }
                else if (kind == 1) // arch
                {
                    int aw = 44;
                    c.Rect(x, 0, 9, h, body);
                    c.Rect(x + aw - 9, 0, 9, h, body);
                    c.Rect(x, h, aw, 8, body);
                    c.Ring(x + aw / 2f, h, aw / 2f - 1, 8, body);
                    w = aw;
                }
                else if (kind == 2) // tiered tower
                {
                    c.Rect(x, 0, w, h * 6 / 10, body);
                    c.Rect(x + 2, 0, w - 4, h, body);
                    c.Rect(x + w / 2 - 1, h, 3, 14, body);
                }
                else // broken wall
                {
                    c.Rect(x, 0, w + 8, h / 2, body);
                    c.Rect(x + 4, h / 2, w / 2, 6, body);
                }

                for (int k = 0; k < 3; k++)
                {
                    if (rng.NextDouble() < 0.5) c.Set(x + 2 + rng.Next(0, Math.Max(1, w - 3)), rng.Next(10, Math.Max(11, h - 4)), window);
                }
                x += w + rng.Next(6, 22);
            }
        }

        // ------------------------------------------------------------------------------------------------- decor

        static void Decor()
        {
            Color32 stone = H("4c5f69"), dark = H("2a3841"), light = H("7e949a"), moss = H("3b5a4b");

            var col = new PixelCanvas(16, 48);
            col.Rect(3, 4, 10, 38, stone);
            col.Rect(3, 4, 2, 38, light);
            col.Rect(11, 4, 2, 38, dark);
            col.Rect(1, 0, 14, 4, stone);
            col.Rect(1, 0, 14, 1, dark);
            col.Rect(1, 42, 14, 6, stone);
            col.Rect(1, 47, 14, 1, light);
            col.Rect(2, 42, 12, 1, dark);
            for (int y = 8; y < 40; y += 6) col.Rect(5, y, 6, 1, dark);
            col.Line(6, 30, 9, 24, dark);
            col.Speckle(3, 0.12f, H("1d2830", 170));
            col.Rect(3, 4, 10, 3, moss);
            Save(col, "Environment", "column", new Vector2(0.5f, 0f));

            var broken = new PixelCanvas(16, 24);
            broken.Rect(3, 3, 10, 14, stone);
            broken.Rect(3, 3, 2, 14, light);
            broken.Rect(11, 3, 2, 14, dark);
            broken.Rect(1, 0, 14, 3, stone);
            for (int x = 3; x < 13; x++) broken.Rect(x, 17 + ((x * 7) % 4), 1, 2, stone);
            broken.Rect(3, 3, 10, 3, moss);
            broken.Speckle(4, 0.12f, H("1d2830", 170));
            Save(broken, "Environment", "column_broken", new Vector2(0.5f, 0f));

            var arch = new PixelCanvas(48, 48);
            arch.Rect(0, 0, 8, 30, stone);
            arch.Rect(40, 0, 8, 30, stone);
            arch.Rect(0, 0, 2, 30, light);
            arch.Rect(32, 0, 2, 0, light);
            arch.Rect(0, 0, 8, 4, dark);
            arch.Rect(40, 0, 8, 4, dark);
            for (int y = 30; y < 48; y++)
            {
                for (int x = 0; x < 48; x++)
                {
                    float d = Mathf.Sqrt((x - 23.5f) * (x - 23.5f) + (y - 30f) * (y - 30f));
                    if (d <= 23.5f && d >= 15.5f) arch.Set(x, y, d >= 22.2f ? light : stone);
                }
            }
            arch.Speckle(6, 0.1f, H("1d2830", 170));
            Save(arch, "Environment", "arch", new Vector2(0.5f, 0f));

            var kelp = new PixelCanvas(8, 32);
            for (int y = 0; y < 32; y++)
            {
                int x = 3 + (int)Math.Round(Math.Sin(y / 5f) * 2);
                kelp.Set(x, y, H("2f7a5a"));
                kelp.Set(x + 1, y, H("3fa078"));
                if (y % 7 == 3) { kelp.Set(x - 1, y, H("2f7a5a")); kelp.Set(x + 2, y, H("3fa078")); }
            }
            Save(kelp, "Environment", "kelp", new Vector2(0.5f, 0f));

            var coral = new PixelCanvas(16, 16);
            Color32 coralA = H("c4607a"), coralB = H("e58aa0");
            coral.Line(8, 0, 8, 8, coralA, 2);
            coral.Line(8, 6, 3, 12, coralA, 2);
            coral.Line(8, 8, 13, 14, coralA, 2);
            coral.Line(8, 8, 8, 15, coralB, 1);
            coral.Disc(3, 12, 1.5f, coralB);
            coral.Disc(13, 14, 1.5f, coralB);
            coral.Disc(8, 15, 1.2f, coralB);
            Save(coral, "Environment", "coral", new Vector2(0.5f, 0f));

            var rubble = new PixelCanvas(24, 8);
            rubble.Ellipse(8, 3, 7, 3, stone);
            rubble.Ellipse(17, 3, 5, 2.5f, dark);
            rubble.Rect(4, 5, 5, 1, light);
            rubble.Speckle(9, 0.15f, H("1d2830", 170));
            Save(rubble, "Environment", "rubble", new Vector2(0.5f, 0f));

            var chain = new PixelCanvas(4, 24);
            for (int y = 0; y < 24; y += 3) { chain.Rect(1, y, 2, 2, H("5d6e75")); chain.Set(1, y + 1, H("8fa3a8")); }
            Save(chain, "Environment", "chain", new Vector2(0.5f, 1f));

            var statue = new PixelCanvas(24, 32);
            statue.Rect(4, 0, 16, 6, dark);
            statue.Rect(6, 6, 12, 14, stone);
            statue.Disc(12, 24, 6.5f, stone);
            statue.Rect(6, 6, 2, 14, light);
            statue.Rect(9, 24, 2, 2, H("0b1218"));
            statue.Rect(14, 24, 2, 2, H("0b1218"));
            statue.Set(9, 24, H("3fe6d2"));
            statue.Set(15, 24, H("3fe6d2"));
            statue.Rect(10, 19, 4, 1, dark);
            statue.Rect(6, 15, 12, 2, moss);
            statue.Speckle(12, 0.12f, H("1d2830", 170));
            Save(statue, "Environment", "statue", new Vector2(0.5f, 0f));

            var mural = new PixelCanvas(32, 24, H("3a4a54"));
            mural.Rect(0, 0, 32, 1, dark);
            mural.Rect(0, 23, 32, 1, dark);
            mural.Rect(0, 0, 1, 24, dark);
            mural.Rect(31, 0, 1, 24, dark);
            Color32 carve = H("5cd5c8", 200);
            for (int i = 0; i < 4; i++)
            {
                int cx = 4 + i * 8;
                mural.Disc(cx + 2, 15, 2f, carve);
                mural.Line(cx + 2, 13, cx + 2, 6, carve);
                mural.Line(cx + 2, 10, cx - 1, 7, carve);
                mural.Line(cx + 2, 10, cx + 5, 8, carve);
            }
            mural.Line(2, 3, 29, 3, carve);
            mural.Speckle(14, 0.15f, H("1d2830", 170));
            Save(mural, "Environment", "mural");

            var tower = new PixelCanvas(96, 192);
            Color32 body = H("0d2a3a"), win = H("52f0dc");
            tower.Rect(30, 0, 36, 120, body);
            tower.Rect(38, 120, 20, 40, body);
            tower.Rect(44, 160, 8, 32, body);
            tower.Rect(20, 0, 10, 60, body);
            tower.Rect(66, 0, 10, 80, body);
            tower.Rect(8, 0, 12, 36, body);
            tower.Rect(76, 0, 12, 48, body);
            var trng = new System.Random(77);
            for (int i = 0; i < 90; i++)
            {
                int wx = trng.Next(10, 86), wy = trng.Next(4, 150);
                if (tower.Get(wx, wy).a > 0) tower.Set(wx, wy, win);
            }
            tower.Rect(47, 170, 2, 18, win);
            Save(tower, "Environment", "tower_far", new Vector2(0.5f, 0f));

            var shaft = new PixelCanvas(32, 128);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 32; x++)
                {
                    float spread = 6f + (127 - y) * 0.1f;
                    float d = Mathf.Abs(x - 16 - (127 - y) * 0.05f) / spread;
                    if (d < 1f) shaft.Set(x, y, new Color32(190, 245, 255, (byte)(34 * (1f - d) * (y / 127f * 0.7f + 0.3f))));
                }
            Save(shaft, "Environment", "light_shaft", new Vector2(0.5f, 1f));
        }

        // ---------------------------------------------------------------------------------------------- symbols

        static readonly string[] SymbolNames = { "wave", "spiral", "eye", "anchor", "star" };

        static void Symbols()
        {
            for (int i = 0; i < SymbolNames.Length; i++)
                Save(DrawSymbol(i), "Mechanisms", "sym_" + SymbolNames[i]);
        }

        static PixelCanvas DrawSymbol(int id)
        {
            var c = new PixelCanvas(16, 16);
            Color32 main = H("7fffea"), shade = H("1fb3a4");
            switch (id)
            {
                case 0: // wave
                    for (int row = 0; row < 2; row++)
                    {
                        int prevX = 1, prevY = 0;
                        for (int x = 1; x <= 14; x++)
                        {
                            int y = (row == 0 ? 10 : 5) + Mathf.RoundToInt(2.5f * Mathf.Sin((x - 1) / 13f * Mathf.PI * 3f));
                            if (x > 1) c.Line(prevX, prevY, x, y, row == 0 ? main : shade, 2);
                            prevX = x; prevY = y;
                        }
                    }
                    break;
                case 1: // spiral
                {
                    int px = 8, py = 8;
                    for (float t = 0.2f; t < 3.6f * Mathf.PI; t += 0.18f)
                    {
                        float r = 0.8f + t * 0.62f;
                        int x = Mathf.RoundToInt(7.5f + Mathf.Cos(t) * r), y = Mathf.RoundToInt(7.5f + Mathf.Sin(t) * r);
                        c.Line(px, py, x, y, main, 2);
                        px = x; py = y;
                    }
                    break;
                }
                case 2: // eye
                    for (int x = 1; x <= 14; x++)
                    {
                        float k = (x - 7.5f) / 6.8f;
                        int half = Mathf.RoundToInt(5f * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)));
                        c.Rect(x, 8 + half - 1, 1, 2, main);
                        c.Rect(x, 8 - half - 1, 1, 2, main);
                    }
                    c.Disc(7.5f, 7.5f, 2.8f, main);
                    c.Disc(7.5f, 7.5f, 1.2f, H("0b3b3a"));
                    c.Set(9, 9, Color.white);
                    break;
                case 3: // anchor
                    c.Rect(7, 2, 2, 11, main);
                    c.Ring(7.5f, 13, 2.4f, 1.2f, main);
                    c.Rect(4, 9, 8, 2, main);
                    c.Line(2, 7, 4, 4, main, 2);
                    c.Line(4, 4, 7, 2, main, 2);
                    c.Line(13, 7, 11, 4, main, 2);
                    c.Line(11, 4, 8, 2, main, 2);
                    c.Rect(1, 7, 2, 2, main);
                    c.Rect(13, 7, 2, 2, main);
                    break;
                default: // star
                    c.Line(8, 1, 8, 14, main, 2);
                    c.Line(1, 8, 14, 8, main, 2);
                    c.Line(4, 4, 11, 11, shade, 1);
                    c.Line(4, 11, 11, 4, shade, 1);
                    c.Disc(7.5f, 7.5f, 2.2f, main);
                    c.Set(8, 8, Color.white);
                    break;
            }
            return c;
        }

        // ------------------------------------------------------------------------------------------- mechanisms

        static void Mechanisms()
        {
            Color32 stone = H("4c5f69"), dark = H("202c34"), light = H("86a0a6");
            Color32 turq = H("3fe6d2"), turqDark = H("1b8f86");

            // symbol ring base (rotates, so its five notches show the turn)
            var ring = new PixelCanvas(32, 32);
            ring.Disc(15.5f, 15.5f, 15.5f, dark);
            ring.Disc(15.5f, 15.5f, 14f, stone);
            ring.Ring(15.5f, 15.5f, 14f, 1.2f, light);
            ring.Disc(15.5f, 15.5f, 10.5f, dark);
            ring.Disc(15.5f, 15.5f, 9.5f, H("0e1a21"));
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.PI / 2f + k * Mathf.PI * 2f / 5f;
                int nx = Mathf.RoundToInt(15.5f + Mathf.Cos(a) * 12.3f), ny = Mathf.RoundToInt(15.5f + Mathf.Sin(a) * 12.3f);
                ring.Rect(nx - 1, ny - 1, 3, 3, k == 0 ? turq : turqDark);
            }
            ring.Speckle(21, 0.1f, H("1d2830", 150), 0, 0, 32, 32);
            Save(ring, "Mechanisms", "ring_base");

            var seal = new PixelCanvas(24, 24);
            seal.Disc(11.5f, 11.5f, 11.5f, dark);
            seal.Disc(11.5f, 11.5f, 10f, stone);
            seal.Ring(11.5f, 11.5f, 8f, 1f, turq);
            seal.Ring(11.5f, 11.5f, 4.5f, 1f, turqDark);
            seal.Disc(11.5f, 11.5f, 2f, turq);
            Save(seal, "Mechanisms", "seal_plate");

            var slab = new PixelCanvas(16, 16, H("33434d"));
            slab.Rect(0, 0, 16, 1, dark);
            slab.Rect(0, 15, 16, 1, H("5a7079"));
            slab.Rect(0, 0, 1, 16, dark);
            slab.Rect(15, 0, 1, 16, dark);
            slab.Rect(7, 2, 2, 12, turqDark);
            slab.Rect(3, 7, 10, 2, turqDark);
            slab.Rect(7, 7, 2, 2, turq);
            slab.Speckle(31, 0.15f, H("1b252c", 170));
            Save(slab, "Mechanisms", "gate_slab");

            Save(DrawValve(false), "Mechanisms", "valve_closed");
            Save(DrawValve(true), "Mechanisms", "valve_open");

            var pump = new PixelCanvas(32, 32);
            pump.Rect(2, 0, 28, 8, dark);
            pump.Rect(4, 8, 24, 18, stone);
            pump.Rect(4, 8, 3, 18, light);
            pump.Rect(10, 12, 12, 10, H("08161d"));
            pump.Disc(16, 17, 4.5f, turqDark);
            pump.Disc(16, 17, 3f, turq);
            pump.Set(15, 18, Color.white);
            pump.Rect(12, 26, 8, 6, dark);
            pump.Rect(14, 26, 4, 6, stone);
            pump.Rect(6, 22, 20, 1, dark);
            pump.Speckle(41, 0.12f, H("1d2830", 150));
            Save(pump, "Mechanisms", "pump", new Vector2(0.5f, 0f));

            var heart = new PixelCanvas(64, 64);
            heart.Disc(31.5f, 31.5f, 31f, dark);
            heart.Ring(31.5f, 31.5f, 30f, 3f, stone);
            heart.Ring(31.5f, 31.5f, 24f, 2f, light);
            heart.Ring(31.5f, 31.5f, 20f, 2f, turqDark);
            heart.Disc(31.5f, 31.5f, 17f, H("07141b"));
            heart.Disc(31.5f, 31.5f, 12f, turqDark);
            heart.Disc(31.5f, 31.5f, 8f, turq);
            heart.Disc(31.5f, 31.5f, 4f, H("d8fff8"));
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                heart.Line(31 + Mathf.RoundToInt(Mathf.Cos(a) * 13), 31 + Mathf.RoundToInt(Mathf.Sin(a) * 13),
                           31 + Mathf.RoundToInt(Mathf.Cos(a) * 22), 31 + Mathf.RoundToInt(Mathf.Sin(a) * 22), turq, 1);
            }
            Save(heart, "Mechanisms", "heart_core");

            var conduit = new PixelCanvas(24, 40);
            conduit.Rect(2, 0, 20, 5, dark);
            conduit.Rect(2, 35, 20, 5, dark);
            conduit.Rect(5, 5, 14, 30, H("0c1c24"));
            conduit.Rect(5, 5, 2, 30, light);
            conduit.Rect(17, 5, 2, 30, dark);
            conduit.Rect(8, 7, 8, 26, turqDark);
            conduit.Rect(10, 7, 4, 26, turq);
            conduit.Rect(11, 9, 1, 22, H("d8fff8"));
            conduit.Rect(0, 3, 24, 2, stone);
            conduit.Rect(0, 35, 24, 2, stone);
            Save(conduit, "Mechanisms", "conduit", new Vector2(0.5f, 0f));

            var vent = new PixelCanvas(16, 16);
            vent.Rect(1, 1, 14, 14, stone);
            vent.Rect(1, 1, 14, 1, dark);
            for (int y = 3; y < 14; y += 3) vent.Rect(3, y, 10, 1, dark);
            vent.Rect(1, 14, 14, 1, light);
            Save(vent, "Mechanisms", "vent");

            var turbine = new PixelCanvas(24, 24);
            turbine.Disc(11.5f, 11.5f, 11f, dark);
            turbine.Disc(11.5f, 11.5f, 9.5f, H("101c23"));
            for (int k = 0; k < 4; k++)
            {
                if (k == 2) continue; // one blade snapped off
                float a = k * Mathf.PI / 2f + 0.5f;
                turbine.Line(12, 12, 12 + Mathf.RoundToInt(Mathf.Cos(a) * 9), 12 + Mathf.RoundToInt(Mathf.Sin(a) * 9), stone, 3);
            }
            turbine.Disc(11.5f, 11.5f, 2.5f, light);
            Save(turbine, "Mechanisms", "turbine");

            var terminal = new PixelCanvas(16, 24);
            terminal.Rect(2, 0, 12, 20, stone);
            terminal.Disc(8, 20, 6f, stone);
            terminal.Rect(2, 0, 2, 20, light);
            terminal.Rect(12, 0, 2, 20, dark);
            terminal.Rect(0, 0, 16, 3, dark);
            for (int y = 6; y < 19; y += 3) terminal.Rect(5, y, 6 - (y % 2) * 2, 1, turq);
            terminal.Set(8, 22, turq);
            terminal.Speckle(51, 0.12f, H("1d2830", 150));
            Save(terminal, "Mechanisms", "terminal", new Vector2(0.5f, 0f));

            var pillar = new PixelCanvas(16, 40);
            pillar.Rect(3, 3, 10, 30, stone);
            pillar.Rect(3, 3, 2, 30, light);
            pillar.Rect(11, 3, 2, 30, dark);
            pillar.Rect(1, 0, 14, 3, dark);
            pillar.Rect(0, 33, 16, 7, stone);
            pillar.Rect(0, 39, 16, 1, light);
            pillar.Rect(0, 33, 16, 1, dark);
            pillar.Rect(4, 25, 8, 8, H("111d24"));
            pillar.Rect(4, 25, 8, 1, dark);
            pillar.Speckle(61, 0.12f, H("1d2830", 150));
            Save(pillar, "Mechanisms", "pillar", new Vector2(0.5f, 0f));

            var cpOff = new PixelCanvas(16, 24);
            DrawCheckpoint(cpOff, false);
            Save(cpOff, "Mechanisms", "checkpoint_off", new Vector2(0.5f, 0f));
            var cpOn = new PixelCanvas(16, 24);
            DrawCheckpoint(cpOn, true);
            Save(cpOn, "Mechanisms", "checkpoint_on", new Vector2(0.5f, 0f));
        }

        static void DrawCheckpoint(PixelCanvas c, bool on)
        {
            Color32 stone = H("4c5f69"), dark = H("202c34");
            c.Rect(3, 0, 10, 5, stone);
            c.Rect(3, 0, 10, 1, dark);
            c.Rect(5, 5, 6, 2, dark);
            Color32 body = on ? H("3fe6d2") : H("3a5560");
            Color32 shine = on ? H("d8fff8") : H("6c8591");
            Color32 edge = on ? H("1b8f86") : H("22343c");
            for (int y = 0; y < 14; y++)
            {
                float half = 5f * (1f - Mathf.Abs(y - 6.5f) / 7.5f) + 1f;
                c.Rect(8 - Mathf.RoundToInt(half), 8 + y, Mathf.RoundToInt(half) * 2, 1, body);
                c.Set(8 - Mathf.RoundToInt(half), 8 + y, edge);
            }
            c.Rect(7, 12, 1, 6, shine);
        }

        static PixelCanvas DrawValve(bool open)
        {
            var c = new PixelCanvas(16, 16);
            Color32 pipe = H("3a4a54"), pipeLight = H("5a7079"), metal = H("8a9aa3"), dark = H("1e2a31");
            Color32 turq = H("3fe6d2");
            c.Rect(0, 5, 16, 6, pipe);
            c.Rect(0, 10, 16, 1, pipeLight);
            c.Rect(0, 5, 16, 1, dark);
            c.Rect(5, 3, 6, 10, pipe);
            c.Rect(5, 12, 6, 1, pipeLight);
            c.Ring(7.5f, 7.5f, 6.2f, 1.6f, metal);
            c.Disc(7.5f, 7.5f, 4.5f, dark);
            if (open)
            {
                c.Line(4, 4, 11, 11, metal, 2);
                c.Line(4, 11, 11, 4, metal, 2);
                c.Disc(7.5f, 7.5f, 2.2f, turq);
            }
            else
            {
                c.Line(7, 2, 7, 13, metal, 2);
                c.Line(2, 7, 13, 7, metal, 2);
                c.Disc(7.5f, 7.5f, 2.2f, H("5c6b73"));
            }
            return c;
        }

        // ----------------------------------------------------------------------------------------------- misc

        static void Misc()
        {
            Save(new PixelCanvas(1, 1, Color.white), "Mechanisms", "pixel");

            var glow = new PixelCanvas(64, 64);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 32f;
                    if (d < 1f) glow.Set(x, y, new Color32(255, 255, 255, (byte)(255 * Mathf.Pow(1f - d, 2.2f))));
                }
            Save(glow, "Mechanisms", "glow");

            var bubble = new PixelCanvas(6, 6);
            bubble.Ring(2.5f, 2.5f, 2.6f, 1f, new Color32(210, 250, 255, 230));
            bubble.Set(1, 4, Color.white);
            bubble.Set(2, 4, new Color32(255, 255, 255, 220));
            Save(bubble, "Mechanisms", "bubble");

            var dash = new PixelCanvas(10, 2, Color.white);
            dash.Set(0, 0, Clear); dash.Set(0, 1, Clear); dash.Set(9, 0, Clear); dash.Set(9, 1, Clear);
            Save(dash, "Mechanisms", "dash");

            var pulse = new PixelCanvas(5, 3, Color.white);
            pulse.Set(0, 0, Clear); pulse.Set(0, 2, Clear); pulse.Set(4, 0, Clear); pulse.Set(4, 2, Clear);
            Save(pulse, "Mechanisms", "pulse");

            var pipeH = new PixelCanvas(16, 16);
            pipeH.Rect(0, 4, 16, 8, H("2d3d47"));
            pipeH.Rect(0, 4, 16, 1, H("19242b"));
            pipeH.Rect(0, 11, 16, 1, H("55707b"));
            pipeH.Rect(0, 8, 16, 1, H("3a4f5a"));
            pipeH.Rect(7, 3, 2, 10, H("44606b"));
            Save(pipeH, "Mechanisms", "pipe_h");

            var joint = new PixelCanvas(16, 16);
            joint.Rect(2, 2, 12, 12, H("2d3d47"));
            joint.Rect(2, 2, 12, 1, H("19242b"));
            joint.Rect(2, 13, 12, 1, H("55707b"));
            joint.Disc(7.5f, 7.5f, 3f, H("44606b"));
            joint.Disc(7.5f, 7.5f, 1.5f, H("1b8f86"));
            Save(joint, "Mechanisms", "pipe_joint");

            var vignette = new PixelCanvas(256, 144);
            for (int y = 0; y < 144; y++)
                for (int x = 0; x < 256; x++)
                {
                    float nx = (x - 127.5f) / 127.5f, ny = (y - 71.5f) / 71.5f;
                    float d = Mathf.Clamp01((Mathf.Sqrt(nx * nx * 0.7f + ny * ny * 1.1f) - 0.45f) / 0.75f);
                    vignette.Set(x, y, new Color32(1, 8, 16, (byte)(215 * d * d)));
                }
            Save(vignette, "UI", "vignette");

            var beam = new PixelCanvas(32, 180);
            for (int y = 0; y < 180; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Mathf.Abs(x - 15.5f) / 15.5f;
                    beam.Set(x, y, new Color32(140, 255, 240, (byte)(150 * Mathf.Pow(1f - d, 2f) * (0.4f + 0.6f * y / 179f))));
                }
            Save(beam, "Environment", "beam");
        }

        // ---------------------------------------------------------------------------------------------- cities

        // The ending skyline fills the whole 480x270 view (the game's reference resolution), with the Heart's tower in the middle.
        const int CityW = 480, CityH = 270, CityGround = 33;

        static List<RectInt> CityTowers()
        {
            var towers = new List<RectInt>();
            var rng = new System.Random(555);
            int x = 9;
            while (x < CityW - 30)
            {
                int w = rng.Next(15, 36);
                int h = rng.Next(36, 96);
                if (x > 195 && x < 285) h = 60 + (int)(120 * (1f - Mathf.Abs(x + w / 2f - CityW / 2f) / 60f));
                towers.Add(new RectInt(x, CityGround, w, h));
                x += w + rng.Next(3, 10);
            }
            return towers;
        }

        /// <summary>Regenerates only the skyline art of the endings (used when the ending visuals change).</summary>
        public static void GenerateCitiesOnly()
        {
            pending.Clear();
            Cities();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var kv in pending) ConfigureImport(kv.Key, kv.Value);
            AssetDatabase.SaveAssets();
            pending.Clear();
        }

        static void Cities()
        {
            var dark = new PixelCanvas(CityW, CityH);
            for (int y = 0; y < CityH; y++)
            {
                var col = PixelCanvas.Lerp(H("02070d"), H("0b2538"), y / (float)(CityH - 1));
                for (int x = 0; x < CityW; x++) dark.Set(x, y, col);
            }
            var towers = CityTowers();
            foreach (var t in towers)
            {
                dark.Rect(t.x, t.y, t.width, t.height, H("0f2f3f"));
                dark.Rect(t.x + t.width / 2 - 1, t.y + t.height, 3, 9, H("0f2f3f"));
                dark.Rect(t.x, t.y + t.height - 1, t.width, 1, H("1c4a5e"));
            }
            dark.Rect(0, 0, CityW, CityGround, H("0a1a22"));
            dark.Speckle(5, 0.3f, H("152f3a", 255), 0, 0, CityW, CityGround);
            Save(dark, "Environment", "city_dark");

            var lit = new PixelCanvas(CityW, CityH);
            var rng = new System.Random(556);
            foreach (var t in towers)
            {
                for (int wy = t.y + 3; wy < t.y + t.height - 3; wy += 4)
                    for (int wx = t.x + 2; wx < t.x + t.width - 2; wx += 4)
                        if (rng.NextDouble() < 0.6) lit.Rect(wx, wy, 2, 2, rng.NextDouble() < 0.8 ? H("52f0dc") : H("f2d27a"));
                lit.Rect(t.x, t.y + t.height - 1, t.width, 1, H("7ffff0"));
            }
            lit.Rect(CityW / 2 - 1, CityGround, 3, CityH - CityGround, H("d8fff8", 200));
            Save(lit, "Environment", "city_lit");

            // the light that rises from the Heart's tower; its sprite is as tall as the view
            var beam = new PixelCanvas(48, CityH);
            for (int y = 0; y < CityH; y++)
                for (int x = 0; x < 48; x++)
                {
                    float d = Mathf.Abs(x - 23.5f) / 23.5f;
                    beam.Set(x, y, new Color32(140, 255, 240, (byte)(150 * Mathf.Pow(1f - d, 2f) * (0.4f + 0.6f * y / (CityH - 1f)))));
                }
            Save(beam, "Environment", "beam");
        }
    }
}
