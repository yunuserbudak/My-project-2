using UnityEngine;

namespace EkibenStation
{
    public static class EkibenTextureGenerator
    {
        private static Color QuantizeColor(Color c, int steps = 10)
        {
            c.r = Mathf.Round(c.r * steps) / steps;
            c.g = Mathf.Round(c.g * steps) / steps;
            c.b = Mathf.Round(c.b * steps) / steps;
            return c;
        }

        public static Texture2D CreateNormalMapFromHeight(float[,] height, float strength = 2.0f)
        {
            int width = height.GetLength(0);
            int heightPx = height.GetLength(1);
            Texture2D tex = new Texture2D(width, heightPx, TextureFormat.RGBA32, true, true);
            Color[] cols = new Color[width * heightPx];

            for (int y = 0; y < heightPx; y++)
            {
                int ym = (y - 1 + heightPx) % heightPx;
                int yp = (y + 1) % heightPx;
                for (int x = 0; x < width; x++)
                {
                    int xm = (x - 1 + width) % width;
                    int xp = (x + 1) % width;

                    float dx = (height[xp, y] - height[xm, y]) * strength;
                    float dy = (height[x, yp] - height[x, ym]) * strength;

                    Vector3 n = new Vector3(-dx, -dy, 1.0f).normalized;
                    float r = n.x * 0.5f + 0.5f;
                    float g = n.y * 0.5f + 0.5f;
                    float b = n.z * 0.5f + 0.5f;
                    cols[y * width + x] = new Color(r, g, b, r);
                }
            }

            tex.SetPixels(cols);
            tex.Apply(true, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        public static Texture2D CreateStoneCounterTexture(int width = 128, int height = 64)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];
            Color stoneMid = new Color(0.48f, 0.41f, 0.34f);   // #7A6957
            Color stoneDark = new Color(0.35f, 0.29f, 0.24f);  // #594A3D
            Color stoneLight = new Color(0.57f, 0.49f, 0.41f); // #917D69
            Color seamInk = new Color(0.18f, 0.14f, 0.11f);

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float n = Mathf.PerlinNoise(u * 12f, v * 8f);
                    Color c = n > 0.62f ? stoneLight : (n < 0.34f ? stoneDark : stoneMid);

                    // Pixel bevel along front counter edge and stone slab joints
                    bool slabJoint = (x == 36 || x == 92) || (x == 37 && y % 5 == 0);
                    bool crack = (x > 16 && x < 24 && Mathf.Abs(y - (10 + (x - 16) / 2)) <= 0) ||
                                 (x > 102 && x < 110 && Mathf.Abs(y - (18 - (x - 102) / 2)) <= 0);
                    if (slabJoint || crack) c = seamInk;
                    else if (y == 2 || y == 3) c = stoneLight;
                    else if (y <= 1 || y >= height - 1) c = seamInk;

                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        public static Texture2D CreateBrushedSteelTexture(int width = 64, int height = 64)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];
            Color steelMid = new Color(0.54f, 0.58f, 0.61f);
            Color steelDark = new Color(0.41f, 0.45f, 0.48f);
            Color steelHi = new Color(0.72f, 0.76f, 0.79f);

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float streak = Mathf.PerlinNoise(u * 4f, v * 36f);
                    Color c = streak > 0.68f ? steelHi : (streak < 0.32f ? steelDark : steelMid);
                    if (x == 0 || x == width - 1 || y == 0 || y == height - 1)
                        c = steelHi;
                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        public static Texture2D CreateOhitsuStaveTexture(int width = 128, int height = 64)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];
            Color cedarWarm = new Color(0.76f, 0.49f, 0.24f);
            Color cedarLight = new Color(0.86f, 0.61f, 0.34f);
            Color cedarDark = new Color(0.60f, 0.36f, 0.16f);
            Color staveSeam = new Color(0.24f, 0.15f, 0.08f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int staveIdx = x / 8;
                    int localX = x % 8;
                    float tone = ((staveIdx * 7) % 3) * 0.5f;
                    Color c = tone < 0.3f ? cedarWarm : (tone < 0.7f ? cedarLight : cedarDark);

                    // Vertical wood grain inside each stave
                    if ((y + staveIdx * 3) % 9 == 0 && localX == 3)
                        c = cedarDark;
                    if (localX == 0)
                        c = staveSeam;
                    else if (localX == 1)
                        c = cedarLight;

                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        public static Texture2D CreatePixelSteamTexture(int size = 16)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = d > 0.9f ? 0f : (d > 0.55f ? 0.45f : 0.90f);
                    cols[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        public static Texture2D CreateWoodTexture(Color baseColor, Color grainColor, int width = 128, int height = 128)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;

                    float warp = Mathf.PerlinNoise(u * 3.0f, v * 4.5f) * 6.0f;
                    float grain = Mathf.Sin(v * 26f + warp);
                    float t = Mathf.Clamp01(grain * 0.5f + 0.5f);

                    float seamDist = Mathf.Abs(Mathf.Repeat(v * 4f, 1f) - 0.5f);
                    Color c = Color.Lerp(baseColor, grainColor, t > 0.55f ? 0.65f : 0.15f);
                    if (seamDist > 0.47f)
                        c = Color.Lerp(c, grainColor * 0.45f, 0.8f);
                    c = QuantizeColor(c, 12);
                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        public static Texture2D CreateWoodNormalMap(int width = 128, int height = 128, float strength = 1.4f)
        {
            float[,] h = new float[width, height];
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float warp = Mathf.PerlinNoise(u * 3.0f, v * 4.5f) * 6.0f;
                    float grain = Mathf.Sin(v * 26f + warp) * 0.35f;
                    float seamDist = Mathf.Abs(Mathf.Repeat(v * 4f, 1f) - 0.5f);
                    h[x, y] = grain + (seamDist > 0.47f ? -0.6f : 0f);
                }
            }
            return CreateNormalMapFromHeight(h, strength);
        }

        public static Texture2D CreateConcretePaverTexture(int width = 128, int height = 128)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];
            Color baseCol = new Color(0.47f, 0.47f, 0.49f);
            Color darkCol = new Color(0.30f, 0.30f, 0.32f);

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float agg = Mathf.PerlinNoise(u * 24f, v * 24f) > 0.55f ? 1.05f : 0.92f;
                    float tileEdgeU = Mathf.Abs(Mathf.Repeat(u * 4f, 1f) - 0.5f);
                    float tileEdgeV = Mathf.Abs(Mathf.Repeat(v * 4f, 1f) - 0.5f);
                    bool isSeam = tileEdgeU > 0.465f || tileEdgeV > 0.465f;

                    Color c = isSeam ? darkCol : QuantizeColor(baseCol * agg, 10);
                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        public static Texture2D CreateConcreteNormalMap(int width = 128, int height = 128)
        {
            float[,] h = new float[width, height];
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float tileEdgeU = Mathf.Abs(Mathf.Repeat(u * 4f, 1f) - 0.5f);
                    float tileEdgeV = Mathf.Abs(Mathf.Repeat(v * 4f, 1f) - 0.5f);
                    h[x, y] = (tileEdgeU > 0.465f || tileEdgeV > 0.465f) ? -0.7f : 0f;
                }
            }
            return CreateNormalMapFromHeight(h, 1.8f);
        }

        public static Texture2D CreateTactilePaverTexture(int width = 64, int height = 64)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];
            Color yellowBase = new Color(0.90f, 0.74f, 0.14f);
            Color yellowHi = new Color(0.99f, 0.88f, 0.30f);
            Color borderShade = new Color(0.68f, 0.54f, 0.08f);

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float gx = Mathf.Repeat(u * 4f, 1f) - 0.5f;
                    float gy = Mathf.Repeat(v * 4f, 1f) - 0.5f;
                    float dotDist = Mathf.Sqrt(gx * gx + gy * gy);
                    bool isDot = dotDist < 0.25f;

                    bool isBorder = x <= 1 || x >= width - 2 || y <= 1 || y >= height - 2;
                    Color c = isBorder ? borderShade : (isDot ? yellowHi : yellowBase);
                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        public static Texture2D CreateTactileNormalMap(int width = 64, int height = 64)
        {
            float[,] h = new float[width, height];
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float gx = Mathf.Repeat(u * 4f, 1f) - 0.5f;
                    float gy = Mathf.Repeat(v * 4f, 1f) - 0.5f;
                    float dotDist = Mathf.Sqrt(gx * gx + gy * gy);
                    h[x, y] = dotDist < 0.25f ? 0.6f : 0f;
                }
            }
            return CreateNormalMapFromHeight(h, 2.2f);
        }

        public static Texture2D CreateWashiPaperTexture(Color tintColor, int width = 128, int height = 128)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];
            Color creamPaper = QuantizeColor(Color.Lerp(new Color(0.95f, 0.91f, 0.83f), tintColor, 0.22f), 12);
            Color bandColor = QuantizeColor(tintColor, 12);
            Color goldAccent = new Color(0.88f, 0.72f, 0.22f);
            Color sealRed = new Color(0.80f, 0.16f, 0.12f);

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    bool fleck = ((x * 13 + y * 29) % 41 == 0);
                    Color c = fleck ? creamPaper * 0.93f : creamPaper;

                    if ((v > 0.12f && v < 0.24f) || (v > 0.76f && v < 0.88f))
                        c = bandColor;

                    if (Mathf.Abs(v - 0.24f) < 0.015f || Mathf.Abs(v - 0.76f) < 0.015f)
                        c = goldAccent;

                    float dx = Mathf.Abs(u - 0.5f);
                    float dy = Mathf.Abs(v - 0.5f);
                    if (dx < 0.11f && dy < 0.11f)
                    {
                        bool border = dx > 0.088f || dy > 0.088f;
                        bool innerCross = (dx < 0.022f && dy < 0.07f) || (dy < 0.022f && dx < 0.07f);
                        if (border || innerCross) c = sealRed;
                    }

                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        public static Texture2D CreateCharGrillTexture(Color meatColor, Color charColor, int width = 64, int height = 64)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool stripe = ((x + y) % 10) < 3;
                    bool gloss = ((x * 7 + y * 11) % 23 == 0);
                    Color c = stripe ? charColor : meatColor;
                    if (gloss) c = Color.Lerp(c, Color.white, 0.25f);
                    c = QuantizeColor(c, 10);
                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        public static Texture2D CreateRiceTexture(Color riceColor, Color toastedSesameColor, int width = 64, int height = 64)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool grainShade = ((x * 5 + y * 3) % 7 == 0) || ((x + y * 2) % 9 == 0);
                    bool sesame = ((x * 17 + y * 31) % 59 == 0);
                    Color c = sesame ? toastedSesameColor : (grainShade ? riceColor * 0.88f : riceColor);
                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        public static Texture2D CreateRiceNormalMap(int width = 64, int height = 64)
        {
            float[,] h = new float[width, height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    h[x, y] = ((x * 5 + y * 3) % 7 == 0) ? 0.4f : 0f;
            return CreateNormalMapFromHeight(h, 1.5f);
        }

        public static Texture2D CreateTamagoTexture(int width = 64, int height = 64)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];
            Color eggGold = new Color(0.98f, 0.80f, 0.22f);
            Color eggSeam = new Color(0.80f, 0.54f, 0.10f);

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    cols[y * width + x] = (y % 9 <= 1) ? eggSeam : eggGold;

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        public static Texture2D CreateRenkonTexture(Color rootColor, Color holeColor, int width = 64, int height = 64)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];
            Color rimGlaze = Color.Lerp(rootColor, new Color(0.55f, 0.36f, 0.20f), 0.35f);

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    Vector2 p = new Vector2(u - 0.5f, v - 0.5f);
                    float r = p.magnitude;

                    Color c = r > 0.40f ? rimGlaze : rootColor;
                    if (r < 0.06f)
                    {
                        c = holeColor;
                    }
                    else
                    {
                        for (int i = 0; i < 7; i++)
                        {
                            float ang = i * (Mathf.PI * 2f / 7f);
                            Vector2 hc = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.22f;
                            if (Vector2.Distance(p, hc) < 0.07f) { c = holeColor; break; }
                        }
                    }

                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        public static Texture2D CreateNorenTexture(Color fabricColor, Color crestColor, int width = 64, int height = 96)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    bool weave = (x + y) % 4 == 0;
                    Color c = weave ? fabricColor * 0.94f : fabricColor;

                    if (v > 0.88f) c *= 0.80f;
                    if (v > 0.05f && v < 0.11f) c = crestColor * 0.92f;

                    float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.50f));
                    if (dist > 0.23f && dist < 0.30f) c = crestColor;
                    if (dist < 0.17f && (Mathf.Abs(v - 0.50f) < 0.04f || Mathf.Abs(u - 0.50f) < 0.05f)) c = crestColor;

                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        public static Texture2D CreateLanternTexture(Color paperColor, Color ribColor, int width = 64, int height = 64)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    bool isRib = (y % 6 == 0);
                    Color c = isRib ? Color.Lerp(paperColor, ribColor, 0.65f) : paperColor;

                    float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    if (dist < 0.15f && (Mathf.Abs(v - 0.5f) < 0.03f || Mathf.Abs(u - 0.5f) < 0.03f))
                        c = Color.Lerp(c, ribColor * 0.5f, 0.85f);

                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        public static Texture2D CreateStationSignTexture(int width = 128, int height = 40)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] cols = new Color[width * height];

            Color frameCol = new Color(0.14f, 0.10f, 0.08f);
            Color enamelWhite = new Color(0.95f, 0.93f, 0.86f);
            Color jnrGreen = new Color(0.12f, 0.50f, 0.24f);
            Color warmText = new Color(0.16f, 0.14f, 0.14f);

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    Color c = enamelWhite;

                    if (x <= 1 || x >= width - 2 || y <= 1 || y >= height - 2)
                        c = frameCol;
                    else if (v > 0.18f && v < 0.36f)
                    {
                        c = jnrGreen;
                        if (u > 0.80f && u < 0.90f && Mathf.Abs(v - 0.27f) < (0.90f - u) * 0.7f)
                            c = enamelWhite;
                    }
                    else if (v > 0.48f && v < 0.80f)
                    {
                        bool block1 = u > 0.34f && u < 0.46f && ((v > 0.70f && v < 0.75f) || (u > 0.39f && u < 0.41f) || (v > 0.53f && v < 0.65f && (u < 0.36f || u > 0.44f || Mathf.Abs(v - 0.59f) < 0.03f)));
                        bool block2 = u > 0.52f && u < 0.66f && ((v > 0.71f && v < 0.76f) || (v > 0.55f && v < 0.66f && (u < 0.545f || u > 0.635f || v > 0.63f || v < 0.575f)) || (u > 0.58f && u < 0.60f && v < 0.56f));
                        if (block1 || block2) c = warmText;
                    }

                    c.a = 1f;
                    cols[y * width + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        public static Texture2D CreateSoftParticleTexture(int size = 64)
        {
            return CreatePixelSteamTexture(16);
        }

        public static Sprite CreatePixelFrameSprite(int size = 32, int borderPx = 2, Color? topHighlight = null, Color? bottomShade = null)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];

            Color ink = new Color(0.14f, 0.10f, 0.08f, 1f);
            Color hi = topHighlight ?? new Color(1f, 0.97f, 0.92f, 1f);
            Color sh = bottomShade ?? new Color(0.76f, 0.72f, 0.68f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool cornerCut = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);
                    if (cornerCut)
                    {
                        cols[y * size + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }

                    bool outerDiag = ((x == 1 || x == size - 2) && (y == 1 || y == size - 2));
                    bool isBorder = outerDiag || x < borderPx || x >= size - borderPx || y < borderPx || y >= size - borderPx;
                    if (isBorder)
                    {
                        cols[y * size + x] = ink;
                    }
                    else if (y == size - borderPx - 1 || x == borderPx)
                    {
                        cols[y * size + x] = hi;
                    }
                    else if (y == borderPx || x == size - borderPx - 1)
                    {
                        cols[y * size + x] = sh;
                    }
                    else
                    {
                        cols[y * size + x] = Color.white;
                    }
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            int slice = borderPx + 4;
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(slice, slice, slice, slice)
            );
        }

        public static Sprite CreatePixelBarSprite(int size = 16)
        {
            return CreatePixelFrameSprite(size, 1, new Color(1f, 1f, 1f, 1f), new Color(0.80f, 0.80f, 0.80f, 1f));
        }

        public static Sprite CreateRoundedRectSprite(int size = 64, int cornerRadius = 14, int borderWidth = 2, Color? borderColor = null)
        {
            return CreatePixelFrameSprite(32, 2, null, null);
        }

        public static Sprite CreatePillSprite(int size = 48)
        {
            return CreatePixelBarSprite(16);
        }
    }
}
