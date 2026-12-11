using System;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>Tiny software canvas used to draw the placeholder pixel art. Origin is bottom-left, like Unity textures.</summary>
    public class PixelCanvas
    {
        public readonly int Width;
        public readonly int Height;
        readonly Color32[] pixels;

        public PixelCanvas(int width, int height, Color32? fill = null)
        {
            Width = width;
            Height = height;
            pixels = new Color32[width * height];
            if (fill.HasValue)
            {
                for (int i = 0; i < pixels.Length; i++) pixels[i] = fill.Value;
            }
        }

        public static Color32 Hex(string hex, byte alpha = 255)
        {
            hex = hex.TrimStart('#');
            return new Color32(
                Convert.ToByte(hex.Substring(0, 2), 16),
                Convert.ToByte(hex.Substring(2, 2), 16),
                Convert.ToByte(hex.Substring(4, 2), 16),
                alpha);
        }

        public static Color32 Lerp(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, Mathf.Clamp01(t));

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public void Set(int x, int y, Color32 c)
        {
            if (InBounds(x, y)) pixels[y * Width + x] = c;
        }

        public Color32 Get(int x, int y) => InBounds(x, y) ? pixels[y * Width + x] : new Color32(0, 0, 0, 0);

        /// <summary>Alpha-blends a colour over what is already there.</summary>
        public void Blend(int x, int y, Color32 c)
        {
            if (!InBounds(x, y)) return;
            var dst = pixels[y * Width + x];
            float a = c.a / 255f;
            float outA = a + dst.a / 255f * (1f - a);
            if (outA <= 0f) return;
            byte r = (byte)((c.r * a + dst.r * (dst.a / 255f) * (1f - a)) / outA);
            byte g = (byte)((c.g * a + dst.g * (dst.a / 255f) * (1f - a)) / outA);
            byte b = (byte)((c.b * a + dst.b * (dst.a / 255f) * (1f - a)) / outA);
            pixels[y * Width + x] = new Color32(r, g, b, (byte)(outA * 255f));
        }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++)
                    Set(i, j, c);
        }

        public void Line(int x0, int y0, int x1, int y1, Color32 c, int thickness = 1)
        {
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                if (thickness <= 1) Set(x0, y0, c);
                else Rect(x0 - thickness / 2, y0 - thickness / 2, thickness, thickness, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        public void Disc(float cx, float cy, float r, Color32 c)
        {
            for (int y = Mathf.FloorToInt(cy - r - 1); y <= Mathf.CeilToInt(cy + r + 1); y++)
                for (int x = Mathf.FloorToInt(cx - r - 1); x <= Mathf.CeilToInt(cx + r + 1); x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) Set(x, y, c);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int y = Mathf.FloorToInt(cy - ry - 1); y <= Mathf.CeilToInt(cy + ry + 1); y++)
                for (int x = Mathf.FloorToInt(cx - rx - 1); x <= Mathf.CeilToInt(cx + rx + 1); x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                }
        }

        public void Ring(float cx, float cy, float r, float thickness, Color32 c)
        {
            float inner = r - thickness;
            for (int y = Mathf.FloorToInt(cy - r - 1); y <= Mathf.CeilToInt(cy + r + 1); y++)
                for (int x = Mathf.FloorToInt(cx - r - 1); x <= Mathf.CeilToInt(cx + r + 1); x++)
                {
                    float d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    if (d2 <= r * r && d2 >= inner * inner) Set(x, y, c);
                }
        }

        /// <summary>Randomly lightens or darkens opaque pixels for a worn, hand-painted feel.</summary>
        public void Speckle(int seed, float chance, Color32 tint, int x0 = 0, int y0 = 0, int w = -1, int h = -1)
        {
            var rng = new System.Random(seed);
            if (w < 0) w = Width;
            if (h < 0) h = Height;
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                {
                    if (rng.NextDouble() > chance) continue;
                    var dst = Get(x, y);
                    if (dst.a == 0) continue;
                    Set(x, y, Lerp(dst, tint, tint.a / 255f));
                }
        }

        /// <summary>Adds a one-pixel outline on transparent pixels that touch opaque ones.</summary>
        public void Outline(Color32 c)
        {
            var copy = (Color32[])pixels.Clone();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (copy[y * Width + x].a != 0) continue;
                    bool near = false;
                    for (int oy = -1; oy <= 1 && !near; oy++)
                        for (int ox = -1; ox <= 1 && !near; ox++)
                        {
                            int nx = x + ox, ny = y + oy;
                            if (nx >= 0 && ny >= 0 && nx < Width && ny < Height && copy[ny * Width + nx].a != 0) near = true;
                        }
                    if (near) pixels[y * Width + x] = c;
                }
        }

        /// <summary>Draws a glyph from ASCII rows (top row first). '#' = primary colour, '+' = secondary colour.</summary>
        public void Glyph(string[] rows, int x, int y, Color32 primary, Color32 secondary)
        {
            for (int r = 0; r < rows.Length; r++)
            {
                int py = y + rows.Length - 1 - r;
                for (int col = 0; col < rows[r].Length; col++)
                {
                    char ch = rows[r][col];
                    if (ch == '#') Set(x + col, py, primary);
                    else if (ch == '+') Set(x + col, py, secondary);
                }
            }
        }

        public Texture2D ToTexture()
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.filterMode = FilterMode.Point;
            tex.Apply();
            return tex;
        }
    }
}
