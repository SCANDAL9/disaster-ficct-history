using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Generates crisp procedural Texture2D assets (brick pavers, porcelain tiles,
    /// corrugated roof, pleated curtains, signage, mural) so surfaces and signs
    /// match the reference photos without z-fighting or flat untextured blocks.
    /// </summary>
    public sealed class TextureGenerator
    {
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();

        public IReadOnlyDictionary<string, Texture2D> CachedTextures => _textures;

        public Texture2D GetBrickPaverTexture()
        {
            const string key = "Tex_BrickPaver";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = NewTex(key, size, size);
            int brickW = 32;
            int brickH = 16;

            for (int y = 0; y < size; y++)
            {
                int row = y / brickH;
                int localY = y % brickH;
                int xOffset = (row % 2) * (brickW / 2);

                for (int x = 0; x < size; x++)
                {
                    int shiftedX = (x + xOffset) % size;
                    int col = shiftedX / brickW;
                    int localX = shiftedX % brickW;

                    bool mortar = localX == 0 || localY == 0;
                    if (mortar)
                    {
                        tex.SetPixel(x, y, new Color(0.32f, 0.18f, 0.14f));
                    }
                    else
                    {
                        float hash = Hash01(col * 37 + row * 91);
                        float grain = (Hash01(x * 13 + y * 29) - 0.5f) * 0.05f;
                        float r = Mathf.Clamp01(0.64f + (hash - 0.5f) * 0.14f + grain);
                        float g = Mathf.Clamp01(0.28f + (hash - 0.5f) * 0.07f + grain * 0.6f);
                        float b = Mathf.Clamp01(0.20f + (hash - 0.5f) * 0.05f + grain * 0.5f);
                        tex.SetPixel(x, y, new Color(r, g, b));
                    }
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetPorcelainTileTexture()
        {
            const string key = "Tex_PorcelainTile";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = NewTex(key, size, size);
            int tile = 64;

            for (int y = 0; y < size; y++)
            {
                int ty = y / tile;
                int ly = y % tile;
                for (int x = 0; x < size; x++)
                {
                    int tx = x / tile;
                    int lx = x % tile;

                    bool grout = lx <= 1 || ly <= 1;
                    if (grout)
                    {
                        tex.SetPixel(x, y, new Color(0.56f, 0.58f, 0.60f));
                    }
                    else
                    {
                        float tileVar = (Hash01(tx * 17 + ty * 43) - 0.5f) * 0.03f;
                        float speckle = (Hash01(x * 7 + y * 19) - 0.5f) * 0.02f;
                        float v = Mathf.Clamp01(0.79f + tileVar + speckle);
                        tex.SetPixel(x, y, new Color(v, v + 0.01f, v + 0.02f));
                    }
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetCorrugatedRoofTexture()
        {
            const string key = "Tex_CorrugatedRoof";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = NewTex(key, size, size);
            for (int y = 0; y < size; y++)
            {
                bool sheetSeam = (y % 64) == 0;
                for (int x = 0; x < size; x++)
                {
                    float wave = Mathf.Sin((x / 16f) * Mathf.PI * 2f) * 0.08f;
                    float baseV = sheetSeam ? 0.56f : 0.71f + wave;
                    float noise = (Hash01(x * 11 + y * 23) - 0.5f) * 0.03f;
                    float v = Mathf.Clamp01(baseV + noise);
                    tex.SetPixel(x, y, new Color(v, v, v - 0.01f));
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetCurtainPleatTexture()
        {
            const string key = "Tex_RoyalBlueCurtain";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = NewTex(key, size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float fold = Mathf.Sin((x / 24f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float shade = 0.55f + fold * 0.45f;
                    tex.SetPixel(x, y, new Color(0.08f * shade, 0.24f * shade, 0.64f * shade));
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetNoiseSurfaceTexture(string key, Color baseColor, float variance)
        {
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 128;
            var tex = NewTex(key, size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (Hash01(x * 31 + y * 57) - 0.5f) * variance;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseColor.r + n),
                        Mathf.Clamp01(baseColor.g + n),
                        Mathf.Clamp01(baseColor.b + n)));
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetMonitorScreenTexture()
        {
            const string key = "Tex_MonitorScreen";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 128;
            const int h = 96;
            var tex = NewTex(key, w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = new Color(0.08f, 0.16f, 0.28f);
                    if (y < 10) c = new Color(0.05f, 0.08f, 0.14f); // taskbar
                    else if (x > 16 && x < 110 && y > 18 && y < 82)
                    {
                        c = new Color(0.12f, 0.15f, 0.22f); // editor window
                        if (y % 8 == 0 && x > 24 && x < 92)
                            c = new Color(0.32f, 0.55f, 0.78f); // code lines
                    }
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetMuralTexture()
        {
            const string key = "Tex_MuralFront";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 128;
            const int h = 256;
            var tex = NewTex(key, w, h);
            Vector2 center = new Vector2(0.5f, 0.42f);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)w;
                    float dist = Vector2.Distance(new Vector2(nx, ny), center);
                    Color deepBlue = new Color(0.07f, 0.16f, 0.42f);
                    Color skyBlue = new Color(0.16f, 0.38f, 0.72f);
                    Color gold = new Color(0.86f, 0.68f, 0.20f);

                    Color c = Color.Lerp(skyBlue, deepBlue, Mathf.Clamp01(dist * 1.9f));
                    if (dist < 0.22f && dist > 0.14f) c = Color.Lerp(c, gold, 0.85f);
                    if (dist < 0.09f) c = Color.Lerp(c, gold, 0.65f);
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        /// <summary>
        /// Renders crisp 5x7 pixel bitmap text onto a Texture2D so signs never mirror,
        /// never z-fight, and never bleed through walls like Unity's built-in TextMesh.
        /// </summary>
        public Texture2D GetSignTexture(string key, string text, Color background, Color foreground)
        {
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 256;
            const int h = 128;
            var tex = NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 4 || x >= w - 4 || y < 4 || y >= h - 4;
                    tex.SetPixel(x, y, border ? Color.Lerp(background, foreground, 0.25f) : background);
                }
            }

            string clean = text.ToUpperInvariant();
            int charCount = Mathf.Max(1, clean.Length);
            int scale = Mathf.Clamp((w - 32) / (charCount * 6), 3, 14);
            int totalTextW = charCount * 6 * scale - scale;
            int startX = (w - totalTextW) / 2;
            int startY = (h - 7 * scale) / 2;

            for (int i = 0; i < clean.Length; i++)
            {
                byte[] rows = GetGlyph5x7(clean[i]);
                int cx = startX + i * 6 * scale;
                for (int gy = 0; gy < 7; gy++)
                {
                    byte bits = rows[6 - gy]; // Texture Y=0 is bottom
                    for (int gx = 0; gx < 5; gx++)
                    {
                        if ((bits & (1 << (4 - gx))) == 0) continue;
                        DrawBlock(tex, cx + gx * scale, startY + gy * scale, scale, foreground);
                    }
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        private static Texture2D NewTex(string name, int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
        }

        private static void DrawBlock(Texture2D tex, int x0, int y0, int size, Color c)
        {
            for (int dy = 0; dy < size; dy++)
            {
                int py = y0 + dy;
                if (py < 0 || py >= tex.height) continue;
                for (int dx = 0; dx < size; dx++)
                {
                    int px = x0 + dx;
                    if (px >= 0 && px < tex.width) tex.SetPixel(px, py, c);
                }
            }
        }

        private static float Hash01(int n)
        {
            int x = (n << 13) ^ n;
            return 1.0f - ((x * (x * x * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824.0f;
        }

        private static byte[] GetGlyph5x7(char c)
        {
            switch (c)
            {
                case '0': return new byte[] { 0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E };
                case '1': return new byte[] { 0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E };
                case '2': return new byte[] { 0x0E, 0x11, 0x01, 0x06, 0x08, 0x10, 0x1F };
                case '3': return new byte[] { 0x1F, 0x02, 0x04, 0x06, 0x01, 0x11, 0x0E };
                case '4': return new byte[] { 0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02 };
                case '5': return new byte[] { 0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E };
                case '6': return new byte[] { 0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E };
                case '7': return new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 };
                case '8': return new byte[] { 0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E };
                case '9': return new byte[] { 0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C };
                case 'A': return new byte[] { 0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 };
                case 'B': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E };
                case 'C': return new byte[] { 0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E };
                case 'D': return new byte[] { 0x1C, 0x12, 0x11, 0x11, 0x11, 0x12, 0x1C };
                case 'E': return new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F };
                case 'I': return new byte[] { 0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E };
                case 'L': return new byte[] { 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F };
                case 'M': return new byte[] { 0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11 };
                case 'N': return new byte[] { 0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11 };
                case 'O': return new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E };
                case 'P': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10 };
                case 'R': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11 };
                case 'S': return new byte[] { 0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E };
                case 'U': return new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E };
                case 'V': return new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04 };
                case '-': return new byte[] { 0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00 };
                case 'Ñ': return new byte[] { 0x0E, 0x00, 0x19, 0x15, 0x13, 0x11, 0x11 };
                default: return new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
            }
        }
    }
}
