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

        public Texture2D GetBronzePlaqueTexture()
        {
            const string key = "Tex_BronzePlaque";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 256;
            const int h = 160;
            var tex = NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 8 || x >= w - 8 || y < 8 || y >= h - 8;
                    bool innerBevel = (x >= 6 && x <= 9) || (x >= w - 10 && x <= w - 7) ||
                                      (y >= 6 && y <= 9) || (y >= h - 10 && y <= h - 7);
                    float noise = (Hash01(x * 17 + y * 41) - 0.5f) * 0.04f;

                    if (border || innerBevel)
                    {
                        // Polished brass gold rim
                        float g = 0.68f + noise;
                        tex.SetPixel(x, y, new Color(g + 0.15f, g, g * 0.35f));
                    }
                    else
                    {
                        // Dark oxidized patinated bronze background with engraved simulated text lines
                        float b = 0.22f + noise;
                        Color bg = new Color(b + 0.08f, b + 0.02f, b * 0.4f);

                        // Simulated engraved text lines
                        bool isTextLine = (y >= 115 && y <= 122) || (y >= 92 && y <= 97) ||
                                          (y >= 75 && y <= 80) || (y >= 58 && y <= 63) ||
                                          (y >= 35 && y <= 40);
                        if (isTextLine && x > 28 && x < w - 28 && ((x / 3) % 2 == 0))
                        {
                            tex.SetPixel(x, y, new Color(0.82f, 0.70f, 0.28f)); // Inset gold lettering
                        }
                        else
                        {
                            tex.SetPixel(x, y, bg);
                        }
                    }
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetStudentTvTexture()
        {
            const string key = "Tex_StudentTv";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 256;
            const int h = 144;
            var tex = NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Dark navy header
                    if (y >= 118)
                    {
                        tex.SetPixel(x, y, new Color(0.08f, 0.22f, 0.55f));
                    }
                    // Bottom ticker bar
                    else if (y <= 24)
                    {
                        tex.SetPixel(x, y, new Color(0.12f, 0.38f, 0.82f));
                    }
                    // Main queue display area
                    else
                    {
                        bool isLeftBox = x < 124;
                        bool isRightBox = x > 132;
                        if (isLeftBox || isRightBox)
                        {
                            // Card background
                            bool cardBorder = (isLeftBox && (x == 12 || x == 123 || y == 28 || y == 114)) ||
                                              (isRightBox && (x == 133 || x == 244 || y == 28 || y == 114));
                            tex.SetPixel(x, y, cardBorder ? new Color(0.18f, 0.44f, 0.88f) : new Color(0.05f, 0.08f, 0.16f));
                        }
                        else
                        {
                            tex.SetPixel(x, y, new Color(0.02f, 0.04f, 0.08f));
                        }
                    }
                }
            }

            // Draw header text: UAGRM FICCT
            DrawSimpleText(tex, 20, 126, "FICCT - ATENCION AL ESTUDIANTE", Color.white, 1);
            // Draw current tickets
            DrawSimpleText(tex, 24, 75, "TURNO", new Color(0.4f, 0.7f, 1f), 1);
            DrawSimpleText(tex, 24, 45, "A-24", Color.yellow, 2);
            DrawSimpleText(tex, 144, 75, "VENTANILLA", new Color(0.4f, 0.7f, 1f), 1);
            DrawSimpleText(tex, 160, 45, "01", Color.green, 2);
            DrawSimpleText(tex, 16, 8, "SISTEMA DE GESTION DE TRAMITES Y CONSULTAS", Color.white, 1);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetDrinkCoolerTexture()
        {
            const string key = "Tex_DrinkCooler";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 128;
            const int h = 256;
            var tex = NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool frame = x < 6 || x >= w - 6 || y < 6 || y >= h - 6;
                    if (frame)
                    {
                        tex.SetPixel(x, y, new Color(0.78f, 0.10f, 0.12f)); // Red Coca-Cola/cooler frame
                    }
                    else if (y > 224)
                    {
                        // Illuminated top sign header
                        tex.SetPixel(x, y, new Color(0.92f, 0.15f, 0.18f));
                    }
                    else
                    {
                        // Interior shelves with cold beverage bottles and cans
                        int shelf = (y - 10) / 42;
                        int shelfY = (y - 10) % 42;
                        if (shelfY < 3)
                        {
                            tex.SetPixel(x, y, new Color(0.7f, 0.7f, 0.72f)); // Wire shelf
                        }
                        else
                        {
                            // Beverage bottles pattern
                            int col = (x - 8) / 16;
                            int colX = (x - 8) % 16;
                            if (colX >= 2 && colX <= 13 && shelfY < 36)
                            {
                                Color[] bottleColors =
                                {
                                    new Color(0.85f, 0.12f, 0.14f), // Coca-Cola red
                                    new Color(0.12f, 0.28f, 0.75f), // Pepsi/Powerade blue
                                    new Color(0.18f, 0.65f, 0.22f), // Sprite green
                                    new Color(0.92f, 0.55f, 0.10f), // Fanta orange
                                    new Color(0.88f, 0.88f, 0.92f), // Water light
                                    new Color(0.15f, 0.15f, 0.18f), // Coke zero
                                };
                                int cIdx = (col + shelf * 2) % bottleColors.Length;
                                float bottleShade = (colX == 2 || colX == 13) ? 0.65f : (colX >= 5 && colX <= 7 ? 1.25f : 1.0f);
                                Color bc = bottleColors[cIdx] * bottleShade;
                                bc.a = 1.0f;
                                tex.SetPixel(x, y, bc);
                            }
                            else
                            {
                                tex.SetPixel(x, y, new Color(0.12f, 0.16f, 0.20f)); // Dark cool interior
                            }
                        }
                    }
                }
            }

            DrawSimpleText(tex, 24, 235, "BEBIDAS", Color.white, 1);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetFireCabinetTexture()
        {
            const string key = "Tex_FireCabinet";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 128;
            const int h = 160;
            var tex = NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool redFrame = x < 12 || x >= w - 12 || y < 12 || y >= h - 12 ||
                                    (x >= 12 && x <= 16) || (x >= w - 16 && x <= w - 12) ||
                                    (y >= 12 && y <= 16) || (y >= h - 16 && y <= h - 12);
                    if (redFrame)
                    {
                        tex.SetPixel(x, y, new Color(0.78f, 0.12f, 0.12f));
                    }
                    else
                    {
                        // Glass inspection panel showing hose reel & extintor
                        float distCenter = Vector2.Distance(new Vector2(x, y), new Vector2(64, 75));
                        if (distCenter >= 20 && distCenter <= 38)
                        {
                            // Coiled fire hose
                            float rAngle = Mathf.Sin(distCenter * 0.8f) * 0.1f;
                            tex.SetPixel(x, y, new Color(0.85f + rAngle, 0.84f, 0.82f));
                        }
                        else if (distCenter < 20)
                        {
                            // Red reel center hub & brass nozzle
                            tex.SetPixel(x, y, new Color(0.82f, 0.65f, 0.22f));
                        }
                        else
                        {
                            tex.SetPixel(x, y, new Color(0.18f, 0.22f, 0.26f));
                        }
                    }
                }
            }

            DrawSimpleText(tex, 22, 138, "INCENDIO", Color.white, 1);
            DrawSimpleText(tex, 32, 22, "MANGUERA", Color.white, 1);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetGraniteTexture()
        {
            const string key = "Tex_GraniteSpeckled";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = NewTex(key, size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float h1 = Hash01(x * 19 + y * 73);
                    float h2 = Hash01(x * 47 + y * 31);
                    float h3 = Hash01((x / 2) * 53 + (y / 2) * 97);

                    Color c;
                    if (h1 > 0.88f)
                        c = new Color(0.92f, 0.92f, 0.95f); // White quartz flecks
                    else if (h2 > 0.80f)
                        c = new Color(0.12f, 0.12f, 0.14f); // Black biotite flakes
                    else if (h3 > 0.70f)
                        c = new Color(0.50f, 0.48f, 0.46f); // Grey feldspar
                    else
                        c = new Color(0.34f, 0.35f, 0.37f); // Medium granite matrix

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetElevatorInteriorTexture()
        {
            const string key = "Tex_ElevatorInterior";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = NewTex(key, size, size);

            for (int y = 0; y < size; y++)
            {
                bool seam = (y % 64) == 0 || (y % 64) == 1;
                for (int x = 0; x < size; x++)
                {
                    float brushNoise = (Hash01(x * 3 + y * 101) - 0.5f) * 0.05f;
                    float baseV = seam ? 0.42f : 0.78f + brushNoise;
                    tex.SetPixel(x, y, new Color(baseV, baseV + 0.01f, baseV + 0.02f));
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetElevatorButtonsTexture()
        {
            const string key = "Tex_ElevatorButtons";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 96;
            const int h = 256;
            var tex = NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Brushed stainless steel base
                    float n = (Hash01(x * 7 + y * 37) - 0.5f) * 0.04f;
                    float v = 0.72f + n;
                    tex.SetPixel(x, y, new Color(v, v, v));
                }
            }

            // Digital 7-segment floor display at top
            for (int y = 212; y <= 244; y++)
            {
                for (int x = 16; x <= 80; x++)
                {
                    tex.SetPixel(x, y, (x == 16 || x == 80 || y == 212 || y == 244) ? Color.black : new Color(0.04f, 0.04f, 0.06f));
                }
            }
            DrawSimpleText(tex, 40, 222, "PB", new Color(0.1f, 0.8f, 1f), 2);

            // Floor buttons: 4, 3, 2, 1, PB, -1
            string[] buttonLabels = { "4", "3", "2", "1", "PB", "-1" };
            for (int i = 0; i < buttonLabels.Length; i++)
            {
                int by = 180 - i * 28;
                DrawSimpleText(tex, 40, by, buttonLabels[i], Color.black, 1);
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetLibrarySignTexture()
        {
            const string key = "Tex_LibrarySign";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 512;
            const int h = 128;
            var tex = NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Clean ivory/white wall background matching photo 61
                    float n = (Hash01(x * 19 + y * 43) - 0.5f) * 0.02f;
                    tex.SetPixel(x, y, new Color(0.93f + n, 0.93f + n, 0.91f + n));
                }
            }

            // 3D Silver / chrome lettering with drop shadow matching photo 61
            Color silver = new Color(0.24f, 0.28f, 0.35f);
            DrawSimpleText(tex, 60, 84, "BIBLIOTECA ESPECIALIZADA", silver, 2);
            DrawSimpleText(tex, 24, 52, "LIC. MARIO GOMBER ZEBALLOS CRUZ", new Color(0.12f, 0.16f, 0.22f), 2);
            DrawSimpleText(tex, 160, 20, "F.I.C.C.T. - U.A.G.R.M.", new Color(0.18f, 0.38f, 0.72f), 2);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetWhiteboardTexture()
        {
            const string key = "Tex_WhiteboardDrawn";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 256;
            const int h = 128;
            var tex = NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool frame = x < 4 || x >= w - 4 || y < 4 || y >= h - 4;
                    tex.SetPixel(x, y, frame ? new Color(0.72f, 0.74f, 0.76f) : new Color(0.97f, 0.98f, 0.99f));
                }
            }

            // Simulated marker diagrams: blue flowchart boxes, red arrows, black equations
            DrawSimpleText(tex, 18, 98, "ARQUITECTURA DE SOFTWARE", new Color(0.10f, 0.25f, 0.65f), 1);
            DrawSimpleText(tex, 18, 76, "PATRONES Y MICROSERVICIOS", new Color(0.15f, 0.15f, 0.18f), 1);
            DrawSimpleText(tex, 18, 54, "1. DOMAIN MODEL", new Color(0.75f, 0.15f, 0.15f), 1);
            DrawSimpleText(tex, 18, 36, "2. CLEAN ARCHITECTURE", new Color(0.10f, 0.55f, 0.20f), 1);
            DrawSimpleText(tex, 18, 18, "3. CONTINUOUS DELIVERY", new Color(0.10f, 0.25f, 0.65f), 1);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetAccordionGrilleTexture()
        {
            const string key = "Tex_AccordionGrille";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 128;
            var tex = NewTex(key, size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Diamond folding scissor lattice
                    bool barA = (Mathf.Abs((x % 32) - (y % 32)) <= 2);
                    bool barB = (Mathf.Abs((x % 32) + (y % 32) - 32) <= 2);
                    bool vertical = (x % 32) <= 2;

                    if (barA || barB || vertical)
                    {
                        tex.SetPixel(x, y, new Color(0.85f, 0.86f, 0.88f, 1.0f)); // Galvanized steel
                    }
                    else
                    {
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f)); // Transparent cutout
                    }
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        private static void DrawSimpleText(Texture2D tex, int startX, int startY, string text, Color color, int scale)
        {
            string clean = text.ToUpperInvariant();
            for (int i = 0; i < clean.Length; i++)
            {
                byte[] rows = GetGlyph5x7(clean[i]);
                int cx = startX + i * 6 * scale;
                for (int gy = 0; gy < 7; gy++)
                {
                    byte bits = rows[6 - gy];
                    for (int gx = 0; gx < 5; gx++)
                    {
                        if ((bits & (1 << (4 - gx))) == 0) continue;
                        DrawBlock(tex, cx + gx * scale, startY + gy * scale, scale, color);
                    }
                }
            }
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
                case 'F': return new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10 };
                case 'G': return new byte[] { 0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F };
                case 'H': return new byte[] { 0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 };
                case 'I': return new byte[] { 0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E };
                case 'J': return new byte[] { 0x07, 0x02, 0x02, 0x02, 0x02, 0x12, 0x0C };
                case 'K': return new byte[] { 0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11 };
                case 'L': return new byte[] { 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F };
                case 'M': return new byte[] { 0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11 };
                case 'N': return new byte[] { 0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11 };
                case 'O': return new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E };
                case 'P': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10 };
                case 'Q': return new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D };
                case 'R': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11 };
                case 'S': return new byte[] { 0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E };
                case 'T': return new byte[] { 0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04 };
                case 'U': return new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E };
                case 'V': return new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04 };
                case 'W': return new byte[] { 0x11, 0x11, 0x11, 0x15, 0x15, 0x15, 0x0A };
                case 'X': return new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11 };
                case 'Y': return new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04 };
                case 'Z': return new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F };
                case '-': return new byte[] { 0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00 };
                case '.': return new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x0C, 0x0C };
                case ':': return new byte[] { 0x00, 0x0C, 0x0C, 0x00, 0x0C, 0x0C, 0x00 };
                case '#': return new byte[] { 0x0A, 0x0A, 0x1F, 0x0A, 0x1F, 0x0A, 0x0A };
                case '/': return new byte[] { 0x01, 0x02, 0x02, 0x04, 0x08, 0x08, 0x10 };
                case '!': return new byte[] { 0x04, 0x04, 0x04, 0x04, 0x00, 0x04, 0x04 };
                case '"': return new byte[] { 0x0A, 0x0A, 0x0A, 0x00, 0x00, 0x00, 0x00 };
                case '(': return new byte[] { 0x02, 0x04, 0x08, 0x08, 0x08, 0x04, 0x02 };
                case ')': return new byte[] { 0x08, 0x04, 0x02, 0x02, 0x02, 0x04, 0x08 };
                case '%': return new byte[] { 0x19, 0x19, 0x02, 0x04, 0x08, 0x13, 0x13 };
                case 'Ñ': return new byte[] { 0x0E, 0x00, 0x19, 0x15, 0x13, 0x11, 0x11 };
                default: return new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
            }
        }
    }
}
