using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Koddan üretilen dokular: parçacık, zincir zırh, zemin, taş, ahşap.</summary>
    public static class Tex
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D New(int w, int h, bool mip = true, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, mip) { wrapMode = wrap, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            return t;
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        public static float ValueNoise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        public static float Fbm(float x, float y, int seed, int oct = 4)
        {
            float s = 0, amp = 0.5f, f = 1;
            for (int i = 0; i < oct; i++) { s += ValueNoise(x * f, y * f, seed + i * 17) * amp; amp *= 0.5f; f *= 2.03f; }
            return s;
        }

        public static Texture2D SoftDot()
        {
            if (cache.TryGetValue("dot", out var c)) return c;
            const int S = 64;
            var t = New(S, S, true, TextureWrapMode.Clamp);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S * 2 - 1, dy = (y + 0.5f) / S * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1 - d);
                    a = a * a * (3 - 2 * a);
                    px[y * S + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px); t.Apply();
            cache["dot"] = t;
            return t;
        }

        public static Texture2D Spark()
        {
            if (cache.TryGetValue("spark", out var c)) return c;
            const int S = 64;
            var t = New(S, S, true, TextureWrapMode.Clamp);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / S * 2 - 1), dy = Mathf.Abs((y + 0.5f) / S * 2 - 1);
                    float star = Mathf.Clamp01(1 - (dx * 6 * dy + Mathf.Min(dx, dy) * 4 + Mathf.Sqrt(dx * dx + dy * dy) * 0.8f));
                    px[y * S + x] = new Color(1, 1, 1, star);
                }
            t.SetPixels(px); t.Apply();
            cache["spark"] = t;
            return t;
        }

        /// <summary>Zincir zırh (örgü halkalar) dokusu.</summary>
        public static Texture2D ChainMail()
        {
            if (cache.TryGetValue("chain", out var c)) return c;
            const int S = 128;
            var t = New(S, S);
            var px = new Color[S * S];
            const float cell = 16f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float best = 0;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int cy = Mathf.FloorToInt(y / cell) + oy;
                            int cx = Mathf.FloorToInt(x / cell) + ox;
                            float ccx = cx * cell + cell / 2 + (cy % 2 == 0 ? 0 : cell / 2);
                            float ccy = cy * cell + cell / 2;
                            float d = Mathf.Sqrt((x - ccx) * (x - ccx) + (y - ccy) * (y - ccy) * 1.4f);
                            float ring = 1 - Mathf.Abs(d - cell * 0.5f) / 2.6f;
                            best = Mathf.Max(best, ring);
                        }
                    float v = Mathf.Lerp(0.18f, 1f, Mathf.Clamp01(best));
                    px[y * S + x] = new Color(v, v, v * 1.03f, 1);
                }
            t.SetPixels(px); t.Apply();
            cache["chain"] = t;
            return t;
        }

        /// <summary>
        /// Dikişsiz mermer döşeme: 2x2 levha, ince derz, kıvrımlı damarlar (periyodik sinüs türbülansı → kenarlar birleşir).
        /// Arena dışındaki zemin (Ay Tapınağı) için.
        /// </summary>
        public static Texture2D Marble(int seed, Color baseCol, Color vein, Color grout)
        {
            string key = $"marble{seed}{baseCol}{vein}{grout}";
            if (cache.TryGetValue(key, out var c)) return c;
            const int S = 512;
            var t = New(S, S);
            var px = new Color[S * S];
            var r = new System.Random(seed);
            // Periyodik türbülans: tam sayı frekanslı sinüsler (doku kenarında kesintisiz)
            const int N = 6;
            var fx = new int[N]; var fy = new int[N]; var ph = new float[N]; var amp = new float[N];
            for (int i = 0; i < N; i++) { fx[i] = r.Next(1, 4 + i); fy[i] = r.Next(1, 4 + i); ph[i] = (float)r.NextDouble() * 6.283f; amp[i] = 1f / (1 + i); }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S, turb = 0;
                    for (int i = 0; i < N; i++) turb += amp[i] * Mathf.Sin(6.283f * (fx[i] * u + fy[i] * v) + ph[i]);
                    // Damar: ince keskin çizgiler (|sin| küçükken koyu)
                    float s = Mathf.Abs(Mathf.Sin(6.283f * (2f * u + 1f * v) + turb * 2.2f));
                    float veinK = Mathf.Pow(1f - s, 12f) * 0.85f + Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(6.283f * (3f * v - u) + turb * 3f)), 18f) * 0.4f;
                    var col = Color.Lerp(baseCol, baseCol * 0.92f, 0.5f + 0.5f * Mathf.Sin(turb * 1.3f));
                    col = Color.Lerp(col, vein, Mathf.Clamp01(veinK));
                    // Levha derzleri (2x2)
                    float gu = Mathf.Abs((u * 2f) - Mathf.Round(u * 2f)), gv = Mathf.Abs((v * 2f) - Mathf.Round(v * 2f));
                    float g = Mathf.Min(gu, gv);
                    if (g < 0.006f) col = grout; else if (g < 0.012f) col = Color.Lerp(grout, col, (g - 0.006f) / 0.006f);
                    col.a = 1;
                    px[y * S + x] = col;
                }
            t.SetPixels(px); t.Apply();
            t.anisoLevel = 4;
            cache[key] = t;
            return t;
        }

        public static Texture2D Stone(int seed, Color a, Color b, float bricks = 0)
        {
            string key = $"stone{seed}{a}{b}{bricks}";
            if (cache.TryGetValue(key, out var c)) return c;
            const int S = 256;
            var t = New(S, S);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Fbm(x / 22f, y / 22f, seed, 5);
                    var col = Color.Lerp(a, b, n);
                    if (bricks > 0)
                    {
                        float by = y / (S / bricks);
                        int row = Mathf.FloorToInt(by);
                        float bx = x / (S / (bricks * 0.5f)) + (row % 2) * 0.5f;
                        float ex = Mathf.Abs(bx - Mathf.Round(bx)), ey = Mathf.Abs(by - Mathf.Round(by));
                        float mortar = Mathf.Min(ex * 9f, ey * 4.5f);
                        col *= Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(mortar * 3f));
                    }
                    col.a = 1;
                    px[y * S + x] = col;
                }
            t.SetPixels(px); t.Apply();
            cache[key] = t;
            return t;
        }

        public static Texture2D Wood()
        {
            if (cache.TryGetValue("wood", out var c)) return c;
            const int S = 128;
            var t = New(S, S);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float plank = (x % 32) < 2 ? 0.55f : 1f;
                    float grain = Fbm(x / 40f, y / 4f, 7, 3);
                    var col = Color.Lerp(KS.Hex("5a3a22"), KS.Hex("8a5a34"), grain) * plank;
                    col.a = 1;
                    px[y * S + x] = col;
                }
            t.SetPixels(px); t.Apply();
            cache["wood"] = t;
            return t;
        }

        /// <summary>Bölüm zemini: çim/toprak gürültüsü + boyanmış yollar.</summary>
        public static Texture2D Ground(int seed, Color grassA, Color grassB, Color dirt, List<Vector2[]> paths, float worldSize, float pathWidth)
        {
            const int S = 1024;
            var t = New(S, S, true, TextureWrapMode.Clamp);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float wx = ((x + 0.5f) / S - 0.5f) * worldSize;
                    float wz = ((y + 0.5f) / S - 0.5f) * worldSize;
                    float n = Fbm(wx * 0.12f, wz * 0.12f, seed, 4);
                    float n2 = Fbm(wx * 0.9f, wz * 0.9f, seed + 99, 2);
                    var col = Color.Lerp(grassA, grassB, n * 0.8f + n2 * 0.4f);
                    float pd = 999f;
                    if (paths != null)
                        foreach (var p in paths)
                            for (int i = 0; i < p.Length - 1; i++)
                                pd = Mathf.Min(pd, SegDist(new Vector2(wx, wz), p[i], p[i + 1]));
                    float edge = pathWidth + (n - 0.5f) * 1.6f;
                    float pathMix = 1 - Mathf.Clamp01((pd - edge) / 0.9f);
                    var dcol = dirt * Mathf.Lerp(0.82f, 1.1f, n2);
                    col = Color.Lerp(col, dcol, pathMix);
                    col.a = 1;
                    px[y * S + x] = col;
                }
            }
            t.SetPixels(px); t.Apply();
            return t;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float tt = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * tt);
        }
    }
}
