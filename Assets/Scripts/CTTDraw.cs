using System.Collections.Generic;
using UnityEngine;

namespace CatchTheTroublemaker
{
    /// <summary>
    /// All art is generated procedurally at runtime: no external sprites or
    /// image imports are needed, so the project stays self-contained.
    /// </summary>
    public static class CTTDraw
    {
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static Material spriteMaterial;

        /// <summary>Unlit sprite material that works on both Built-in and URP 2D.</summary>
        public static Material SpriteMaterial
        {
            get
            {
                if (spriteMaterial != null) return spriteMaterial;
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                    ?? Shader.Find("Sprites/Default");
                if (shader != null) spriteMaterial = new Material(shader);
                return spriteMaterial;
            }
        }

        public static Sprite Coin()
        {
            if (Sprites.ContainsKey("coin")) return Sprites["coin"];
            var tex = NewTexture(48, 48);
            var px = new Color32[48 * 48];
            // Cartoon coin: bold outline + bright face + shine.
            FillCircle(px, 48, 48, 24, 24, 20, new Color32(70, 35, 10, 255));
            FillCircle(px, 48, 48, 24, 24, 18, CTTConfig.Parse("#f2a900"));
            FillCircle(px, 48, 48, 24, 25, 15, CTTConfig.Parse("#ffe24a"));
            FillCircle(px, 48, 48, 24, 24, 11, new Color32(255, 236, 120, 255));
            FillCircle(px, 48, 48, 18, 30, 4, new Color32(255, 255, 245, 235));
            FillCircle(px, 48, 48, 29, 18, 2, new Color32(255, 255, 245, 180));
            // Simple "$" mark.
            FillRoundedRect(px, 48, 48, 23, 15, 2, 18, 1, new Color32(180, 110, 0, 220));
            FillRoundedRect(px, 48, 48, 19, 18, 10, 2, 1, new Color32(180, 110, 0, 220));
            FillRoundedRect(px, 48, 48, 19, 23, 10, 2, 1, new Color32(180, 110, 0, 220));
            FillRoundedRect(px, 48, 48, 19, 28, 10, 2, 1, new Color32(180, 110, 0, 220));
            return Store("coin", tex, px);
        }

        public static Sprite Wall()
        {
            if (Sprites.ContainsKey("wall")) return Sprites["wall"];
            var tex = NewTexture(32, 32);
            var px = new Color32[32 * 32];
            FillRoundedRect(px, 32, 32, 1, 1, 30, 30, 7, CTTConfig.Parse("#334275"));
            FillRoundedRect(px, 32, 32, 3, 3, 26, 26, 5, CTTConfig.Parse("#2b3768"));
            return Store("wall", tex, px);
        }

        public static Sprite Shape(string shape)
        {
            string key = "shape-" + shape;
            if (Sprites.ContainsKey(key)) return Sprites[key];
            const int size = 48;
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            Color32 white = Color.white;

            if (shape == "square")
            {
                FillRoundedRect(px, size, size, 3, 3, 42, 42, 9, white);
            }
            else if (shape == "triangle")
            {
                FillPolygon(px, size, size, new[]
                {
                    new Vector2(24, 43), new Vector2(7, 10), new Vector2(41, 10),
                }, white);
            }
            else // star
            {
                var points = new Vector2[10];
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                    float r = i % 2 == 0 ? 20f : 9f;
                    points[i] = new Vector2(24f + Mathf.Cos(a) * r, 24f + Mathf.Sin(a) * r);
                }
                FillPolygon(px, size, size, points, white);
            }
            return Store(key, tex, px);
        }

        private struct MapThemePalette
        {
            public Color32 floorA, floorB, path, wall, wallTop, wallLine, accent, accent2, outline;
            public string name;
        }

        private static MapThemePalette PaletteFor(string theme)
        {
            switch ((theme ?? "urban").ToLowerInvariant())
            {
                case "rural":
                    return new MapThemePalette
                    {
                        name = "rural",
                        floorA = Hex32("#8fd86a"), floorB = Hex32("#7ac857"),
                        path = Hex32("#d8c08a"), wall = Hex32("#c96a3a"), wallTop = Hex32("#f0a06a"),
                        wallLine = Hex32("#8a3f1f"), accent = Hex32("#fff59a"), accent2 = Hex32("#f7a8c4"), outline = Hex32("#3a2a1a"),
                    };
                case "park":
                    return new MapThemePalette
                    {
                        name = "park",
                        floorA = Hex32("#7edc78"), floorB = Hex32("#66c766"),
                        path = Hex32("#ead7a8"), wall = Hex32("#4fa85a"), wallTop = Hex32("#8be08a"),
                        wallLine = Hex32("#2f6f3a"), accent = Hex32("#ff9ad1"), accent2 = Hex32("#ffe36e"), outline = Hex32("#2a3a22"),
                    };
                case "spring":
                    return new MapThemePalette
                    {
                        name = "spring",
                        floorA = Hex32("#97e68a"), floorB = Hex32("#7fd676"),
                        path = Hex32("#f2e3bf"), wall = Hex32("#7bbf6a"), wallTop = Hex32("#b8f0a0"),
                        wallLine = Hex32("#4f8a45"), accent = Hex32("#ffb3d9"), accent2 = Hex32("#fff08a"), outline = Hex32("#355033"),
                    };
                case "summer":
                    return new MapThemePalette
                    {
                        name = "summer",
                        floorA = Hex32("#ffe06a"), floorB = Hex32("#f6cf4f"),
                        path = Hex32("#f4e6b0"), wall = Hex32("#4ec2d8"), wallTop = Hex32("#9be8f5"),
                        wallLine = Hex32("#1f7f9a"), accent = Hex32("#ff8a7a"), accent2 = Hex32("#7dffb2"), outline = Hex32("#5a4a1a"),
                    };
                case "autumn":
                    return new MapThemePalette
                    {
                        name = "autumn",
                        floorA = Hex32("#f2b45e"), floorB = Hex32("#e39a4a"),
                        path = Hex32("#e8cf9a"), wall = Hex32("#b05a2a"), wallTop = Hex32("#e08a55"),
                        wallLine = Hex32("#6f2f18"), accent = Hex32("#d9483b"), accent2 = Hex32("#ffd166"), outline = Hex32("#4a2a18"),
                    };
                case "winter":
                    return new MapThemePalette
                    {
                        name = "winter",
                        floorA = Hex32("#dff3ff"), floorB = Hex32("#cbe8fb"),
                        path = Hex32("#eef8ff"), wall = Hex32("#7aa7d8"), wallTop = Hex32("#c8e6ff"),
                        wallLine = Hex32("#3f6796"), accent = Hex32("#ffffff"), accent2 = Hex32("#9ad7ff"), outline = Hex32("#2f4a66"),
                    };
                case "urban":
                default:
                    return new MapThemePalette
                    {
                        name = "urban",
                        floorA = Hex32("#bfc7d6"), floorB = Hex32("#aeb8ca"),
                        path = Hex32("#e6dfcf"), wall = Hex32("#6a74a8"), wallTop = Hex32("#9aa6de"),
                        wallLine = Hex32("#3a416e"), accent = Hex32("#ffe06a"), accent2 = Hex32("#7ad7ff"), outline = Hex32("#2a2e4a"),
                    };
            }
        }

        private static Color32 Hex32(string hex)
        {
            Color c = CTTConfig.Parse(hex);
            return new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), 255);
        }

        private static Color32 Blend(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32(
                (byte)(a.r + (b.r - a.r) * t),
                (byte)(a.g + (b.g - a.g) * t),
                (byte)(a.b + (b.b - a.b) * t),
                255);
        }

        public static Texture2D BuildMap(CTTMap map, bool highContrast)
        {
            const int cell = 16;
            int w = map.cols * cell;
            int h = map.rows * cell;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[w * h];
            MapThemePalette pal = PaletteFor(map != null ? map.theme : "urban");

            Color32 floorA = highContrast ? new Color32(0, 0, 0, 255) : pal.floorA;
            Color32 floorB = highContrast ? new Color32(18, 18, 18, 255) : pal.floorB;
            Color32 wall = highContrast ? new Color32(255, 255, 255, 255) : pal.wall;
            Color32 wallTop = highContrast ? new Color32(220, 220, 220, 255) : pal.wallTop;
            Color32 wallLine = highContrast ? new Color32(0, 0, 0, 255) : pal.wallLine;
            Color32 outline = highContrast ? new Color32(255, 255, 255, 255) : pal.outline;
            Color32 accent = highContrast ? new Color32(120, 120, 120, 255) : pal.accent;
            Color32 accent2 = highContrast ? new Color32(160, 160, 160, 255) : pal.accent2;

            for (int i = 0; i < px.Length; i++) px[i] = floorA;

            for (int r = 0; r < map.rows; r++)
            {
                for (int c = 0; c < map.cols; c++)
                {
                    int y = (map.rows - 1 - r) * cell;
                    int x = c * cell;
                    bool isWall = r * map.cols + c < map.tiles.Length && map.tiles[r * map.cols + c] == '1';

                    if (!isWall)
                    {
                        // Cartoon floor: checker + little themed details.
                        Color32 baseCol = ((c + r) & 1) == 0 ? floorA : floorB;
                        FillRect(px, w, h, x, y, cell, cell, baseCol);
                        // soft highlight
                        FillRect(px, w, h, x + 1, y + cell - 3, cell - 2, 2, Blend(baseCol, Color.white, 0.12f));

                        int hash = (c * 73856093) ^ (r * 19349663);
                        if (!highContrast)
                        {
                            if (pal.name == "urban")
                            {
                                if ((hash & 7) == 0) FillRect(px, w, h, x + 7, y + 2, 2, 12, Blend(pal.path, baseCol, 0.35f));
                                if ((hash & 15) == 1) FillRect(px, w, h, x + 2, y + 7, 12, 2, Blend(pal.path, baseCol, 0.35f));
                            }
                            else if (pal.name == "rural" || pal.name == "park" || pal.name == "spring" || pal.name == "summer")
                            {
                                if ((hash & 15) == 0) { FillCircle(px, w, h, x + 4, y + 4, 1, accent); FillCircle(px, w, h, x + 11, y + 10, 1, accent2); }
                                if ((hash & 31) == 3) FillRect(px, w, h, x + 7, y + 3, 1, 3, Blend(wallLine, baseCol, 0.5f));
                            }
                            else if (pal.name == "autumn")
                            {
                                if ((hash & 7) == 0) FillCircle(px, w, h, x + 4 + (hash & 3), y + 4 + ((hash >> 2) & 3), 1, ((hash & 16) == 0) ? accent : accent2);
                                if ((hash & 31) == 2) FillCircle(px, w, h, x + 10, y + 9, 2, Blend(accent, baseCol, 0.15f));
                            }
                            else if (pal.name == "winter")
                            {
                                if ((hash & 7) == 0) FillCircle(px, w, h, x + 4, y + 5, 1, Color.white);
                                if ((hash & 15) == 1) FillCircle(px, w, h, x + 11, y + 10, 1, accent2);
                            }
                        }
                        else
                        {
                            FillCircle(px, w, h, x + cell / 2, y + cell / 2, 1, new Color32(120, 120, 120, 255));
                        }
                    }
                    else
                    {
                        // Cartoon wall/obstacle block with outline and themed top.
                        FillRect(px, w, h, x, y, cell, cell, floorA);
                        FillRoundedRect(px, w, h, x + 1, y + 1, cell - 2, cell - 2, 3, wall);
                        FillRoundedRect(px, w, h, x + 2, y + cell - 6, cell - 4, 4, 2, wallTop);
                        // outline
                        DrawRectOutline(px, w, h, x + 1, y + 1, cell - 2, cell - 2, outline);

                        int hash = (c * 91573) ^ (r * 32771);
                        if (!highContrast)
                        {
                            if (pal.name == "urban")
                            {
                                // windows
                                Color32 win = ((hash & 3) == 0) ? accent2 : accent;
                                FillRect(px, w, h, x + 4, y + 4, 2, 2, win);
                                FillRect(px, w, h, x + 9, y + 4, 2, 2, ((hash & 1) == 0) ? accent2 : Blend(wallLine, win, 0.4f));
                                FillRect(px, w, h, x + 4, y + 8, 2, 2, ((hash & 2) == 0) ? accent : accent2);
                            }
                            else if (pal.name == "rural")
                            {
                                // fence/wood planks
                                FillRect(px, w, h, x + 5, y + 2, 1, 11, wallLine);
                                FillRect(px, w, h, x + 10, y + 2, 1, 11, wallLine);
                                FillRect(px, w, h, x + 3, y + 8, 10, 1, wallLine);
                            }
                            else if (pal.name == "park" || pal.name == "spring")
                            {
                                // bush/hedge blobs
                                FillCircle(px, w, h, x + 5, y + 6, 2, Blend(wallTop, accent2, 0.1f));
                                FillCircle(px, w, h, x + 10, y + 5, 2, Blend(wall, Color.white, 0.08f));
                                FillCircle(px, w, h, x + 8, y + 9, 2, wallTop);
                            }
                            else if (pal.name == "summer")
                            {
                                // beach hut / bright block
                                FillRect(px, w, h, x + 4, y + 3, 8, 2, accent);
                                FillRect(px, w, h, x + 4, y + 7, 8, 2, Color.white);
                            }
                            else if (pal.name == "autumn")
                            {
                                // tree stump / crate
                                FillRect(px, w, h, x + 4, y + 3, 8, 2, wallLine);
                                FillRect(px, w, h, x + 7, y + 5, 2, 5, Blend(wallLine, wallTop, 0.3f));
                            }
                            else if (pal.name == "winter")
                            {
                                // icy block / snow cap
                                FillRoundedRect(px, w, h, x + 3, y + 9, 10, 4, 2, Color.white);
                                FillRect(px, w, h, x + 5, y + 4, 2, 2, accent2);
                                FillRect(px, w, h, x + 9, y + 6, 2, 2, Color.white);
                            }
                        }
                    }
                }
            }

            // Bold cartoon border around the whole map.
            Color32 border = highContrast ? new Color32(255, 255, 255, 255) : outline;
            DrawRectOutline(px, w, h, 0, 0, w, h, border);
            DrawRectOutline(px, w, h, 1, 1, w - 2, h - 2, border);

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static void FillRect(Color32[] px, int w, int h, int x0, int y0, int rw, int rh, Color32 color)
        {
            int x1 = Mathf.Clamp(x0, 0, w);
            int y1 = Mathf.Clamp(y0, 0, h);
            int x2 = Mathf.Clamp(x0 + rw, 0, w);
            int y2 = Mathf.Clamp(y0 + rh, 0, h);
            for (int y = y1; y < y2; y++)
                for (int x = x1; x < x2; x++)
                    px[y * w + x] = color;
        }

        private static void DrawRectOutline(Color32[] px, int w, int h, int x0, int y0, int rw, int rh, Color32 color)
        {
            for (int x = x0; x < x0 + rw; x++)
            {
                Set(px, w, h, x, y0, color);
                Set(px, w, h, x, y0 + rh - 1, color);
            }
            for (int y = y0; y < y0 + rh; y++)
            {
                Set(px, w, h, x0, y, color);
                Set(px, w, h, x0 + rw - 1, y, color);
            }
        }

        private static Texture2D NewTexture(int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

        private static Sprite Store(string key, Texture2D tex, Color32[] px)
        {
            tex.SetPixels32(px);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            Sprites[key] = sprite;
            return sprite;
        }

        private static void Set(Color32[] px, int w, int h, int x, int y, Color32 color)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            px[y * w + x] = color;
        }

        private static void FillCircle(Color32[] px, int w, int h, int cx, int cy, float radius, Color32 color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - radius));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radius));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - radius));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radius));
            float r2 = radius * radius;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    if (dx * dx + dy * dy <= r2) Set(px, w, h, x, y, color);
                }
            }
        }

        private static void FillRoundedRect(Color32[] px, int w, int h, int x0, int y0, int rw, int rh, float radius, Color32 color)
        {
            for (int y = y0; y < y0 + rh; y++)
            {
                for (int x = x0; x < x0 + rw; x++)
                {
                    float nx = Mathf.Clamp(x, x0 + radius, x0 + rw - radius);
                    float ny = Mathf.Clamp(y, y0 + radius, y0 + rh - radius);
                    float dx = x - nx;
                    float dy = y - ny;
                    if (dx * dx + dy * dy <= radius * radius) Set(px, w, h, x, y, color);
                }
            }
        }

        private static void FillPolygon(Color32[] px, int w, int h, Vector2[] points, Color32 color)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool inside = false;
                    for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                    {
                        if ((points[i].y > y) != (points[j].y > y) &&
                            x < (points[j].x - points[i].x) * (y - points[i].y) /
                                (points[j].y - points[i].y) + points[i].x)
                        {
                            inside = !inside;
                        }
                    }
                    if (inside) Set(px, w, h, x, y, color);
                }
            }
        }
    }
}
