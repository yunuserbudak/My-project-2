using System.Collections.Generic;
using UnityEngine;

namespace EkibenStation
{
    public static class EkibenPixelArtIcons
    {
        private static readonly Dictionary<string, Sprite> Cache = new();
        private static readonly Color InkColor = new Color(0.14f, 0.10f, 0.08f, 1f);

        public static Sprite GetIcon(string foodId)
        {
            if (string.IsNullOrEmpty(foodId)) return null;
            if (Cache.TryGetValue(foodId, out Sprite cached) && cached != null)
                return cached;

            Sprite created = BuildFoodIcon(foodId);
            Cache[foodId] = created;
            return created;
        }

        private static Sprite BuildFoodIcon(string foodId)
        {
            const int S = 24;
            Color[,] grid = new Color[S, S]; // default alpha = 0

            void SetPx(int x, int y, Color c)
            {
                if (x >= 1 && x < S - 1 && y >= 1 && y < S - 1)
                    grid[x, y] = c;
            }

            void FillEllipse(float cx, float cy, float rx, float ry, Color baseC, Color? hi = null, Color? sh = null)
            {
                for (int y = 1; y < S - 1; y++)
                {
                    for (int x = 1; x < S - 1; x++)
                    {
                        float nx = (x - cx) / rx;
                        float ny = (y - cy) / ry;
                        if (nx * nx + ny * ny <= 1f)
                        {
                            Color c = baseC;
                            if (hi.HasValue && ny > 0.35f) c = hi.Value;
                            else if (sh.HasValue && ny < -0.45f) c = sh.Value;
                            SetPx(x, y, c);
                        }
                    }
                }
            }

            void FillRect(int x0, int y0, int x1, int y1, Color baseC, Color? hi = null, Color? sh = null)
            {
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        Color c = baseC;
                        if (hi.HasValue && y >= y1 - 1) c = hi.Value;
                        else if (sh.HasValue && y <= y0 + 1) c = sh.Value;
                        SetPx(x, y, c);
                    }
                }
            }

            EkibenDatabase.Foods.TryGetValue(foodId, out FoodItem item);
            Color c1 = item != null ? item.primaryColor : Color.white;
            Color c2 = item != null ? item.secondaryColor : Color.gray;
            Color hi1 = Color.Lerp(c1, Color.white, 0.32f);
            Color sh1 = Color.Lerp(c1, InkColor, 0.35f);

            switch (foodId)
            {
                // --- RICE ---
                case "rice_white":
                case "rice_takikomi":
                case "rice_barley":
                case "rice_chestnut":
                    // Wooden bowl / ohitsu base + fluffy rice mound
                    FillEllipse(11.5f, 13.5f, 7.5f, 5.2f, c1, hi1, sh1);
                    FillRect(5, 5, 18, 10, new Color(0.76f, 0.48f, 0.22f), new Color(0.88f, 0.62f, 0.34f), new Color(0.52f, 0.30f, 0.12f));
                    FillRect(5, 7, 18, 7, new Color(0.28f, 0.32f, 0.36f)); // iron hoop
                    // Seasoning / chestnuts / sesame
                    if (foodId == "rice_chestnut")
                    {
                        FillEllipse(9f, 14f, 1.8f, 1.5f, new Color(0.92f, 0.72f, 0.20f));
                        FillEllipse(14f, 15f, 1.8f, 1.5f, new Color(0.88f, 0.64f, 0.16f));
                    }
                    else
                    {
                        SetPx(9, 15, c2); SetPx(12, 16, c2); SetPx(14, 14, c2); SetPx(10, 12, c2); SetPx(15, 16, c2);
                    }
                    break;

                // --- MAINS ---
                case "main_salmon":
                    // Tapered orange salmon fillet + grill bars + 2 lotus slices
                    for (int x = 4; x <= 19; x++)
                    {
                        int top = 16 - Mathf.Abs(x - 10) / 3;
                        int bot = 9 + (x > 13 ? (x - 13) / 2 : 0);
                        for (int y = bot; y <= top; y++)
                        {
                            bool stripe = ((x + y) % 4 == 0) && y < top;
                            Color c = stripe ? new Color(0.55f, 0.22f, 0.12f) : (y == top ? new Color(0.75f, 0.78f, 0.82f) : c1);
                            SetPx(x, y, c);
                        }
                    }
                    SetPx(8, 15, hi1); SetPx(11, 15, hi1);
                    break;

                case "main_chicken":
                case "main_beef":
                case "main_gyutan":
                    // Glazed meat slices + scallion dots
                    FillEllipse(11.5f, 11.5f, 7.5f, 5.2f, c1, hi1, sh1);
                    for (int x = 6; x <= 17; x += 3)
                    {
                        for (int y = 8; y <= 14; y++) SetPx(x, y, sh1);
                    }
                    SetPx(9, 14, new Color(0.28f, 0.82f, 0.25f));
                    SetPx(10, 15, new Color(0.28f, 0.82f, 0.25f));
                    SetPx(14, 13, new Color(0.28f, 0.82f, 0.25f));
                    break;

                case "main_cod":
                    FillRect(5, 8, 18, 15, c1, hi1, sh1);
                    SetPx(8, 13, new Color(0.55f, 0.36f, 0.14f));
                    SetPx(13, 12, new Color(0.55f, 0.36f, 0.14f));
                    SetPx(16, 14, new Color(0.28f, 0.78f, 0.26f));
                    break;

                // --- SIDE 1 ---
                case "side1_tamago":
                    // 3 staggered golden rolled omelet blocks with spiral dots
                    FillRect(4, 7, 11, 13, c1, hi1, sh1);
                    FillRect(8, 9, 15, 15, c1, hi1, sh1);
                    FillRect(12, 11, 19, 17, c1, hi1, sh1);
                    SetPx(7, 10, c2); SetPx(11, 12, c2); SetPx(15, 14, c2);
                    break;

                case "side1_ikura":
                    FillEllipse(11.5f, 11f, 7f, 5f, new Color(0.12f, 0.18f, 0.12f));
                    int[] ix = { 8, 11, 14, 9, 12, 15, 10, 13 };
                    int[] iy = { 10, 10, 10, 12, 13, 12, 14, 14 };
                    for (int i = 0; i < ix.Length; i++)
                    {
                        FillEllipse(ix[i], iy[i], 1.7f, 1.7f, c1, new Color(1f, 0.75f, 0.55f));
                    }
                    break;

                case "side1_shiitake":
                    FillEllipse(11.5f, 12.5f, 7.2f, 5.5f, c1, hi1, sh1);
                    for (int d = -3; d <= 3; d++)
                    {
                        SetPx(11 + d, 13, new Color(0.84f, 0.74f, 0.56f));
                        SetPx(11, 13 + d, new Color(0.84f, 0.74f, 0.56f));
                    }
                    break;

                case "side1_tofu":
                    FillRect(5, 7, 11, 14, c1, hi1, sh1);
                    FillRect(12, 9, 18, 16, c1, hi1, sh1);
                    FillRect(6, 12, 10, 14, c2);
                    FillRect(13, 14, 17, 16, c2);
                    break;

                case "side1_peas":
                    for (int p = -1; p <= 1; p++)
                    {
                        FillEllipse(11.5f + p * 3.5f, 11.5f + p * 1.2f, 2.2f, 6.2f, c1, hi1, sh1);
                    }
                    break;

                // --- SIDE 2 ---
                case "side2_lotus":
                    // Scalloped lotus root disk with 7 holes
                    FillEllipse(11.5f, 11.5f, 7.2f, 7.2f, c1, hi1, sh1);
                    Color hole = new Color(0.35f, 0.22f, 0.14f);
                    SetPx(11, 11, hole);
                    SetPx(11, 15, hole); SetPx(11, 7, hole);
                    SetPx(7, 11, hole); SetPx(15, 11, hole);
                    SetPx(8, 14, hole); SetPx(14, 8, hole);
                    break;

                case "side2_kombu":
                    FillRect(5, 7, 10, 16, c1, hi1, sh1);
                    FillRect(13, 7, 18, 16, c1, hi1, sh1);
                    FillRect(5, 11, 10, 12, new Color(0.90f, 0.82f, 0.62f));
                    FillRect(13, 11, 18, 12, new Color(0.90f, 0.82f, 0.62f));
                    break;

                case "side2_bamboo":
                    for (int y = 6; y <= 17; y++)
                    {
                        int halfW = (18 - y) / 2 + 1;
                        FillRect(11 - halfW, y, 11 + halfW, y, y % 3 == 0 ? c2 : c1);
                    }
                    break;

                case "side2_chili":
                    FillEllipse(9f, 11f, 2.4f, 6f, c1, hi1, sh1);
                    FillEllipse(14f, 12f, 2.4f, 6f, c1, hi1, sh1);
                    break;

                case "side2_sweetpotato":
                    FillEllipse(8.5f, 10f, 4f, 3.5f, c1, hi1, sh1);
                    FillEllipse(14.5f, 13f, 4f, 3.5f, c1, hi1, sh1);
                    SetPx(8, 11, InkColor); SetPx(14, 14, InkColor); SetPx(15, 12, InkColor);
                    break;

                // --- PICKLES ---
                case "pickle_takuan":
                    FillEllipse(8.5f, 11f, 3.8f, 5.2f, c1, hi1, sh1);
                    FillEllipse(13.5f, 12f, 3.8f, 5.2f, c1, hi1, sh1);
                    break;

                case "pickle_umeboshi":
                    FillEllipse(11.5f, 11.5f, 6.2f, 5.8f, c1, hi1, sh1);
                    SetPx(11, 14, new Color(0.42f, 0.14f, 0.10f));
                    SetPx(9, 13, hi1);
                    break;

                case "pickle_ginger":
                    for (int i = 0; i < 6; i++)
                    {
                        int rx = 6 + i * 2;
                        FillRect(rx, 7 + (i % 3) * 2, rx + 2, 14 + (i % 2) * 2, i % 2 == 0 ? c1 : hi1);
                    }
                    break;

                default:
                    // Wasabi / Mustard greens lush leaf cluster
                    FillEllipse(9.5f, 11f, 4.8f, 5.5f, c1, hi1, sh1);
                    FillEllipse(14.5f, 12f, 4.5f, 5.2f, Color.Lerp(c1, new Color(0.55f, 0.18f, 0.55f), 0.25f), hi1, sh1);
                    break;
            }

            // Apply 1px dark espresso pixel ink outline around all filled pixels
            Color[] texCols = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    if (grid[x, y].a > 0.1f)
                    {
                        texCols[y * S + x] = grid[x, y];
                    }
                    else
                    {
                        bool adj = (x > 0 && grid[x - 1, y].a > 0.1f) ||
                                   (x < S - 1 && grid[x + 1, y].a > 0.1f) ||
                                   (y > 0 && grid[x, y - 1].a > 0.1f) ||
                                   (y < S - 1 && grid[x, y + 1].a > 0.1f);
                        texCols[y * S + x] = adj ? InkColor : new Color(0f, 0f, 0f, 0f);
                    }
                }
            }

            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.SetPixels(texCols);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);

            return Sprite.Create(tex, new Rect(0f, 0f, S, S), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
