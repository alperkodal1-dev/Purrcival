using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>
    /// Arayüz görünümü: koddan üretilen altın çerçeveli koyu paneller, yuvarlak düğmeler, yetenek ikonları ve fontlar.
    /// </summary>
    public static class UISkin
    {
        public static Font Title, Body, Story, StoryItalic;
        public static Font BodyOverride;   // Arena: gövde yazısı klasik serif (Alegreya) — WoW'un Friz Quadrata havası; hikâyede null   // Story: diyalog metni (Alegreya)
        public static Sprite Panel, PanelLight, Round, Ring, Bar, Soft, Square;
        public static Sprite Slot;   // Çanta yuvası (paket varsa), yoksa Panel
        public static readonly Color Gold = KS.Hex("e2bd6a");
        public static readonly Color GoldDark = KS.Hex("8a6a2e");
        public static readonly Color Ink = KS.Hex("120f16");
        public static readonly Color Parchment = KS.Hex("f2e6cc");
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

        public static void Init()
        {
            if (Panel != null) return;
            Title = Resources.Load<Font>("Fonts/Cinzel");
            Body = Resources.Load<Font>("Fonts/Nunito");
            Story = Resources.Load<Font>("Fonts/Alegreya");
            StoryItalic = Resources.Load<Font>("Fonts/AlegreyaItalic");
            var fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (Title == null) Title = fallback;
            if (Body == null) Body = fallback;
            Panel = MakePanel(64, 14, new Color(0.07f, 0.06f, 0.09f, 0.93f), Gold, 3);
            PanelLight = MakePanel(64, 14, new Color(0.16f, 0.13f, 0.17f, 0.95f), Gold, 2);
            Square = MakePanel(32, 4, Color.white, Color.white, 0);
            Bar = MakePanel(32, 8, Color.white, Color.white, 0);
            Round = MakeCircle(128, false);
            Ring = MakeCircle(128, true);
            Slot = null;
            Soft = Sprite.Create(Tex.SoftDot(), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
            // Arayüz paketi varsa: pencere ve düğmeler onun görselleriyle (kenarları esneyen 9 dilim)
            var pl = PackLinks.I;
            if (pl != null)
            {
                if (pl.uiPanel != null) Panel = Sliced(pl.uiPanel, 0.3f);
                if (pl.uiButton != null) PanelLight = Sliced(pl.uiButton, 0.35f);
                if (pl.uiSlot != null) Slot = Sliced(pl.uiSlot, 0.25f);
            }
        }

        static Sprite Sliced(Texture2D t, float edge)
        {
            float b = Mathf.Min(t.width, t.height) * edge;
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        // ------------------------------------------------------------------ Sprite üretimi
        static Sprite MakePanel(int size, int radius, Color fill, Color border, int bw)
        {
            var t = Tex.New(size, size, false, TextureWrapMode.Clamp);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x, x - (size - 1 - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y, y - (size - 1 - radius)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = radius - d;
                    float a = Mathf.Clamp01(edge + 0.5f);
                    var c = fill;
                    // Hafif dikey parlaklık geçişi
                    c = Color.Lerp(c, c * 1.25f, (float)y / size * 0.5f);
                    if (bw > 0)
                    {
                        float distToEdge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                        if (d > 0) distToEdge = edge;
                        if (distToEdge < bw) c = Color.Lerp(border * 0.8f, border, distToEdge / bw);
                        else if (distToEdge < bw + 1.5f) c = Color.Lerp(Color.black, c, (distToEdge - bw) / 1.5f);
                    }
                    c.a *= a;
                    px[y * size + x] = c;
                }
            t.SetPixels(px); t.Apply();
            int b = radius + 2;
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite MakeCircle(int size, bool ring)
        {
            var t = Tex.New(size, size, true, TextureWrapMode.Clamp);
            var px = new Color[size * size];
            float r = size / 2f - 1;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    if (ring) a *= Mathf.Clamp01(d - (r - 7f) + 0.5f);
                    px[y * size + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Yetenek ikonu: renkli küre zemin + basit sembol.</summary>
        public static Sprite AbilityIcon(string id, Color c)
        {
            if (icons.TryGetValue(id, out var s)) return s;
            // İksirler: paket simgesi (RPG inventory icons: kırmızı can, mavi mana şişesi)
            var pk = PackLinks.I;
            var pt = pk == null ? null : id == "potion" ? pk.iconHpPotion : id == "mana_potion" ? pk.iconMpPotion : null;
            if (pt != null) { s = Sprite.Create(pt, new Rect(0, 0, pt.width, pt.height), new Vector2(0.5f, 0.5f)); icons[id] = s; return s; }
            // Önce el çizimi ikon (Resources/UI/Icons/{id}.png), yoksa koddan üretilen ikon
            var art = Resources.Load<Texture2D>("UI/Icons/" + id);
            if (art != null)
            {
                s = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(0.5f, 0.5f));
                icons[id] = s;
                return s;
            }
            const int S = 128;
            var t = Tex.New(S, S, true, TextureWrapMode.Clamp);
            var px = new Color[S * S];
            var dark = c * 0.25f; dark.a = 1;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1;
                    float d = Mathf.Sqrt(u * u + v * v);
                    if (d > 0.98f) { px[y * S + x] = Color.clear; continue; }
                    var col = Color.Lerp(c * 0.9f, dark, Mathf.Clamp01(d * 0.9f + v * 0.25f));
                    col.a = 1;
                    float glyph = Glyph(id, u, v);
                    col = Color.Lerp(col, Color.white, glyph);
                    float rim = Mathf.Clamp01((d - 0.86f) / 0.12f);
                    col = Color.Lerp(col, Gold, rim);
                    px[y * S + x] = col;
                }
            t.SetPixels(px); t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
            icons[id] = s;
            return s;
        }

        static float Line(float u, float v, Vector2 a, Vector2 b, float w)
        {
            var p = new Vector2(u, v); var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Mathf.Clamp01((w - Vector2.Distance(p, a + ab * t)) * 40f);
        }

        static float Glyph(string id, float u, float v)
        {
            float d = Mathf.Sqrt(u * u + v * v);
            float ang = Mathf.Atan2(v, u);
            switch (id)
            {
                case "attack": // çapraz kılıç
                    return Mathf.Max(Line(u, v, new Vector2(-0.5f, -0.5f), new Vector2(0.55f, 0.55f), 0.07f), Line(u, v, new Vector2(-0.35f, -0.05f), new Vector2(-0.05f, -0.35f), 0.07f));
                case "cleave": case "lion_cleave": // yay
                    return (d > 0.42f && d < 0.56f && v > -0.1f) ? 1f : 0f;
                case "spin": case "lion_onslaught": // spiral
                {
                    float sp = Mathf.Repeat(ang / (Mathf.PI * 2) * 0.35f + 0.6f - d * 0.9f, 0.35f);
                    return d < 0.62f && sp < 0.09f ? 1f : 0f;
                }
                case "light": case "holy": // haç
                    return Mathf.Max(Line(u, v, new Vector2(0, -0.55f), new Vector2(0, 0.55f), 0.09f), Line(u, v, new Vector2(-0.35f, 0.15f), new Vector2(0.35f, 0.15f), 0.09f));
                case "dash": case "shield_charge": // çift ok
                    return Mathf.Max(Mathf.Max(Line(u, v, new Vector2(-0.45f, 0.35f), new Vector2(-0.05f, 0f), 0.07f), Line(u, v, new Vector2(-0.45f, -0.35f), new Vector2(-0.05f, 0f), 0.07f)),
                        Mathf.Max(Line(u, v, new Vector2(0.05f, 0.35f), new Vector2(0.45f, 0f), 0.07f), Line(u, v, new Vector2(0.05f, -0.35f), new Vector2(0.45f, 0f), 0.07f)));
                case "ulti": case "fury": case "elite": // miğfer/taç
                    return (Mathf.Abs(u) < 0.42f && v > -0.4f && v < 0.1f) || (v >= 0.1f && v < 0.45f && Mathf.Repeat(u + 0.42f, 0.28f) < 0.12f && Mathf.Abs(u) < 0.42f) ? 1f : 0f;
                case "fire_nova": // halka + alev
                    return (d > 0.45f && d < 0.58f) || (d < 0.28f && v > -0.25f) ? 1f : 0f;
                case "combo": // yıldız
                {
                    float star = Mathf.Cos(ang * 5f) * 0.18f + 0.38f;
                    return d < star ? 1f : 0f;
                }
                case "potion":
                case "mana_potion":
                    return (d < 0.38f && v < 0.15f) || (Mathf.Abs(u) < 0.1f && v >= 0.15f && v < 0.5f) ? 1f : 0f;
                default:
                    return 0f;
            }
        }

        // ------------------------------------------------------------------ Fabrika
        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent, float pad = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
            return rt;
        }

        public static Image Img(Transform parent, Sprite s, Color c, string name = "img")
        {
            var rt = Stretch(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s; img.color = c;
            img.type = s != null && s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool title = false, string name = "txt")
        {
            var rt = Stretch(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = title ? Title : (BodyOverride != null ? BodyOverride : Body);
            // Daha büyük ve dikkat çekici yazılar; kutuya sığmazsa kendiliğinden küçülür (taşmaz)
            int big = Mathf.RoundToInt(size * (title ? 1.08f : 1.05f));
            t.fontSize = big;
            t.resizeTextMaxSize = big;
            t.resizeTextMinSize = Mathf.Max(10, Mathf.RoundToInt(size * 0.55f));
            t.color = c;
            t.alignment = align;
            t.text = Loc.T(text);
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            // Sade okunurluk: başlıklarda ince koyu kontur, hepsinde hafif yumuşak gölge (göz yormaz)
            if (title)
            {
                // Arena176 (kullanıcı: "kalan yazıların da fontunu bizimkine çevir"): ChatGPT altın yazılarına yakın —
                // kalın Cinzel, koyu kontur, üstten alta açık→koyu altın degrade
                t.fontStyle = FontStyle.Bold;
                var ol = rt.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.85f);
                ol.effectDistance = new Vector2(1.3f, -1.3f);
                rt.gameObject.AddComponent<PvP.UIGoldGradient>();
            }
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.45f);
            sh.effectDistance = new Vector2(1.5f, -2f);
            if (Application.isPlaying && (title || size >= 15)) GoldText.Attach(t);   // Arena176: altın harf atlasıyla çiz (kısa yazılar)
            return t;
        }

        public static Button Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, System.Action onClick, int fontSize = 34)
        {
            var rt = Rect("btn_" + label, parent, anchor, new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = PanelLight; img.type = Image.Type.Sliced;
            var b = rt.gameObject.AddComponent<Button>();
            var cols = b.colors;
            cols.highlightedColor = new Color(1.15f, 1.1f, 0.95f);
            cols.pressedColor = new Color(0.8f, 0.75f, 0.65f);
            cols.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            b.colors = cols;
            b.onClick.AddListener(() => { AudioFX.Play("click", 0.5f, 0); onClick?.Invoke(); });
            // Arena174 (kullanıcı: gri kalanlar): gri taş düğme yerine ChatGPT lacivert-altın ikincil düğme (Resources/UI/Wow/btn_navy)
            var navy = WowPart("btn_navy", new Vector4(80, 24, 80, 24));
            if (navy != null) { img.sprite = navy; img.pixelsPerUnitMultiplier = navy.rect.height / Mathf.Max(30f, size.y); }
            var bt = Label(Stretch("yazi", rt, 8), label, fontSize, new Color(0.97f, 0.9f, 0.74f), TextAnchor.MiddleCenter, true);
            bt.resizeTextForBestFit = true; bt.verticalOverflow = VerticalWrapMode.Truncate;
            // Arena174: yazı düğmeden taşıyordu ("Music volume 100%", "Change Champion"): en fazla verilen boyut, kenar süslerinden içeride
            bt.resizeTextMaxSize = fontSize; bt.resizeTextMinSize = Mathf.Min(12, fontSize); bt.horizontalOverflow = HorizontalWrapMode.Wrap;
            float side = Mathf.Max(8f, size.y * (navy != null ? 0.46f : 0.28f));
            var btr = bt.rectTransform; btr.offsetMin = new Vector2(side, btr.offsetMin.y); btr.offsetMax = new Vector2(-side, btr.offsetMax.y);
            AutoArt(bt, label, size.y - 16f, size.y * 0.46f);
            rt.gameObject.AddComponent<ButtonPop>();
            return b;
        }

        static Sprite coin, potion;
        /// <summary>Arena176 (kullanıcı: "coin için de bişey üret"): ChatGPT Moon Coin simgesi (hilal ay, pati yok) — Resources/UI/Wow/moon_coin.</summary>
        public static Sprite MoonCoin => WowPart("moon_coin", Vector4.zero);
        /// <summary>Altın para simgesi (koddan): parlak altın disk, koyu kenar, iç halka ve parıltı.</summary>
        public static Sprite Coin
        {
            get
            {
                if (coin) return coin;
                const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(N / 2f - 0.5f, N / 2f - 0.5f)) / (N / 2f);
                    Color c = Color.clear;
                    if (d < 1f)
                    {
                        float l = Mathf.Clamp01(0.55f + (y - x) / (float)N * 0.6f);
                        c = Color.Lerp(new Color(0.72f, 0.45f, 0.08f), new Color(1f, 0.9f, 0.45f), l);
                        if (d > 0.86f) c = new Color(0.45f, 0.27f, 0.03f);
                        else if (d > 0.62f && d < 0.7f) c *= 0.78f;
                        if (Vector2.Distance(new Vector2(x, y), new Vector2(N * 0.36f, N * 0.66f)) < N * 0.08f) c = Color.Lerp(c, Color.white, 0.7f);
                        c.a = Mathf.Clamp01((1f - d) * N * 0.5f);
                    }
                    t.SetPixel(x, y, c);
                }
                t.Apply(); return coin = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
            }
        }

        static Sprite goldSlot, radial;
        /// <summary>WoW çanta yuvası: koyu iç, içe gömük gölge, ince parlak altın kenar + koyu dış hat. 9-dilimli.</summary>
        public static Sprite GoldSlot
        {
            get
            {
                if (goldSlot) return goldSlot;
                const int N = 64;
                var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        int e = Mathf.Min(Mathf.Min(x, N - 1 - x), Mathf.Min(y, N - 1 - y));
                        float v = y / (float)N;
                        Color c;
                        if (e < 1) c = new Color(0.05f, 0.03f, 0.01f, 1);
                        else if (e < 4) c = Color.Lerp(new Color(0.5f, 0.33f, 0.1f), new Color(1f, 0.85f, 0.45f), v * 0.7f + (e == 2 ? 0.3f : 0f));
                        else if (e < 5) c = new Color(0.08f, 0.05f, 0.03f, 1);
                        else { float g = Mathf.Clamp01((e - 5) / 9f); c = Color.Lerp(new Color(0.02f, 0.02f, 0.03f), new Color(0.1f, 0.09f, 0.12f), g); c.a = 1; }
                        px[y * N + x] = c;
                    }
                t.SetPixels(px); t.Apply();
                goldSlot = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
                return goldSlot;
            }
        }

        /// <summary>Ortası parlak, kenara doğru sönen yuvarlak ışık (karakter sahnesi arka planı, ayak altı hale).</summary>
        public static Sprite Radial
        {
            get
            {
                if (radial) return radial;
                const int N = 128;
                var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                        float a = Mathf.Clamp01(1f - d); a = a * a;
                        px[y * N + x] = new Color(1, 1, 1, a);
                    }
                t.SetPixels(px); t.Apply();
                radial = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
                return radial;
            }
        }

        static Sprite wowRed;
        /// <summary>
        /// WoW giriş ekranı tarzı kırmızı düğme dokusu (koddan): koyu kızıldan parlak kırmızıya dikey degrade,
        /// üstte parlak cam yansıması, içte koyu gölge, iki katlı altın çerçeve (koyu dış + parlak iç kenar). 9-dilimli.
        /// </summary>
        public static Sprite WowRed
        {
            get
            {
                if (wowRed) return wowRed;
                const int W = 128, H = 64, B = 10;
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color[W * H];
                Color goldHi = new Color(1f, 0.86f, 0.45f), goldLo = new Color(0.55f, 0.36f, 0.1f);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float v = y / (float)(H - 1);
                        int e = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y));
                        // Köşe yuvarlatma
                        float cx = Mathf.Max(0, Mathf.Max(6 - x, x - (W - 7))), cy = Mathf.Max(0, Mathf.Max(6 - y, y - (H - 7)));
                        float corner = Mathf.Sqrt(cx * cx + cy * cy);
                        Color c;
                        if (corner > 6.5f) c = Color.clear;
                        else if (e < 2) c = new Color(0.12f, 0.05f, 0.02f, 1);                      // koyu dış hat
                        else if (e < 5) c = Color.Lerp(goldLo, goldHi, v * 0.8f + (e == 3 ? 0.2f : 0));   // altın çerçeve
                        else if (e < 6) c = new Color(0.25f, 0.03f, 0.02f, 1);                      // çerçeve içi koyu çizgi
                        else
                        {
                            // Kırmızı gövde: alttan koyu, üstte parlak; ortada hafif yatay parlama
                            Color red = Color.Lerp(new Color(0.36f, 0.03f, 0.02f), new Color(0.85f, 0.12f, 0.06f), Mathf.SmoothStep(0, 1, v));
                            float mid = 1f - Mathf.Abs(x / (float)W - 0.5f) * 1.2f;
                            red *= 0.85f + 0.25f * mid;
                            if (v > 0.55f) red = Color.Lerp(red, new Color(1f, 0.55f, 0.45f), (v - 0.55f) * 0.55f);   // cam yansıması
                            float inner = Mathf.Clamp01((e - 6) / (float)B);
                            red = Color.Lerp(red * 0.55f, red, inner);                                // içe doğru gölge
                            red.a = 1; c = red;
                        }
                        px[y * W + x] = c;
                    }
                t.SetPixels(px); t.Apply();
                wowRed = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
                return wowRed;
            }
        }

        // ---- WoW tarzı el çizimi arayüz parçaları (ChatGPT ile üretildi, 3.12): Resources/UI/Wow/*.png
        static readonly System.Collections.Generic.Dictionary<string, Sprite> wowParts = new System.Collections.Generic.Dictionary<string, Sprite>();
        /// <summary>9-dilim sprite: kenarlar (sol, alt, sağ, üst) uzamaz, orta uzar. Dosya yoksa null (eski çizim kullanılır).</summary>
        public static Sprite WowPart(string name, Vector4 border)
        {
            // 3.12: aynı görsel farklı dilim kenarlarıyla da kullanılabilsin (ör. skor levhası = yetenek çubuğu plakası)
            string key = border == Vector4.zero ? name : name + "#" + border;
            if (wowParts.TryGetValue(key, out var sp)) return sp;
            var t = Resources.Load<Texture2D>("UI/Wow/" + name);
            if (t != null) { t.wrapMode = TextureWrapMode.Clamp; sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border); }
            return wowParts[key] = sp;
        }
        static readonly Vector4 BigB = new Vector4(128, 46, 128, 46), SmallB = new Vector4(64, 30, 64, 30);
        public static Sprite WowPanel => WowPart("panel", new Vector4(60, 58, 60, 58));
        public static Sprite WowBanner => WowPart("banner", new Vector4(140, 52, 140, 52));
        public static Sprite WowDivider => WowPart("divider", new Vector4(70, 0, 70, 0));
        public static Sprite WowClose => WowPart("close", Vector4.zero);

        /// <summary>Arena172: düz yazıyı ChatGPT altın yazı görseliyle değiştirir (Resources/UI/Lobby/txt_KEY). Görsel yoksa yazı kalır.</summary>
        public static bool ArtText(Text t, string key, Vector2 pad = default)
        {
            if (t == null || string.IsNullOrEmpty(key)) return false;
            var ex = t.transform.Find("yaziGorsel") as RectTransform;
            if (ex != null) { ex.offsetMin = -pad; ex.offsetMax = pad; return true; }   // aynı yazıya ikinci kez: sadece boşluğu güncelle
            var tex = Resources.Load<Texture2D>("UI/Lobby/txt_" + key);
            if (tex == null) return false;
            var go = new GameObject("yaziGorsel", typeof(RectTransform));
            var r = (RectTransform)go.transform; r.SetParent(t.transform, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = -pad; r.offsetMax = pad;
            var img = go.AddComponent<Image>();
            img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            img.preserveAspect = true; img.raycastTarget = false;
            // Arena176: sola hizalı yazılarda görsel de sola yaslanır (lobi satırları, ana menü kahraman adı)
            var al = t.alignment;
            if (al == TextAnchor.MiddleLeft || al == TextAnchor.UpperLeft || al == TextAnchor.LowerLeft)
            {
                var tr = t.rectTransform.rect;
                float h = Mathf.Max(4f, tr.height + 2f * pad.y), w = Mathf.Min(tr.width + 2f * pad.x, h * tex.width / (float)tex.height);
                if (w < h * tex.width / (float)tex.height) h = w * tex.height / (float)tex.width;
                r.anchorMin = new Vector2(0, 0.5f); r.anchorMax = new Vector2(0, 0.5f); r.pivot = new Vector2(0, 0.5f);
                r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(-pad.x, 0);
            }
            t.enabled = false;
            return true;
        }
        /// <summary>Arena176: yazıdan görsel anahtarı: "Sir Purrcival" → sir_purrcival, "Player vs. Player" → player_vs_player.</summary>
        public static string ArtKey(string s) => string.IsNullOrEmpty(s) ? "" : s.Trim().ToLowerInvariant().Replace(".", "").Replace(" ", "_");
        /// <summary>Görseli varsa yazıyı altın yazı görseline çevirir (yalnız İngilizce). pad negatif = içeri.</summary>
        public static bool ArtAuto(Text t, Vector2 pad = default) => t != null && Loc.Code == "en" && ArtText(t, ArtKey(t.text), pad);
        /// <summary>Arena176 (kullanıcı: "eksik her şeyi üret, tarzı bozmadan"): düğme/başlık yazısı için ChatGPT altın yazı görseli varsa
        /// (txt_ + küçük harf, boşluk → _) onu koyar; yükseklik düğmenin ~%46'sı. Yalnız İngilizce'de (görseller İngilizce).</summary>
        public static bool AutoArt(Text t, string label, float areaH, float textH)
        {
            if (t == null || string.IsNullOrEmpty(label) || Loc.Code != "en") return false;
            string key = label.Trim().ToLowerInvariant().Replace(' ', '_');
            float py = Mathf.Min(0f, -(areaH - textH) * 0.5f);
            return ArtText(t, key, new Vector2(-4f, py));
        }
        /// <summary>Arena176 (kullanıcı: "rank puanı ürettiğimiz fontlarla yazsın"): txt_ görsellerini yan yana dizer
        /// (kelimeler veya rakamlar: "d0".."d9"). Yükseklik h, en fazla maxW genişlik (sığmazsa küçülür). Biri eksikse null.</summary>
        public static RectTransform ArtLine(Transform parent, string name, string[] keys, Vector2 pos, float h, float maxW, float gap)
        {
            var texs = new Texture2D[keys.Length];
            float w = 0;
            for (int i = 0; i < keys.Length; i++)
            {
                texs[i] = Resources.Load<Texture2D>("UI/Lobby/txt_" + keys[i]);
                if (texs[i] == null) return null;
                w += h * texs[i].width / (float)texs[i].height + (i > 0 ? gap : 0);
            }
            float k = w > maxW ? maxW / w : 1f;
            var r = Rect(name, parent, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), pos, new Vector2(w * k, h * k));
            float x = -w * k * 0.5f;
            for (int i = 0; i < keys.Length; i++)
            {
                float iw = h * k * texs[i].width / (float)texs[i].height;
                var c = Rect("p" + i, r, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0), new Vector2(iw, h * k));
                var img = c.gameObject.AddComponent<Image>(); img.raycastTarget = false;
                img.sprite = Sprite.Create(texs[i], new Rect(0, 0, texs[i].width, texs[i].height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                x += iw + gap * k;
            }
            return r;
        }
        /// <summary>Sayıyı altın rakam görselleriyle yazar (txt_d0..d9). Rakamlar sıkı dizilir.</summary>
        public static RectTransform ArtNumber(Transform parent, string name, int value, Vector2 pos, float h, float maxW)
        {
            var s = Mathf.Max(0, value).ToString();
            var keys = new string[s.Length];
            for (int i = 0; i < s.Length; i++) keys[i] = "d" + s[i];
            return ArtLine(parent, name, keys, pos, h, maxW, -h * 0.06f);
        }

        public static void ArtLabel(Button b, string key, Vector2 pad)
        {
            if (b == null) return;
            ArtText(b.GetComponentInChildren<Text>(true), key, pad);
        }

        /// <summary>Paneli el çizimi altın çerçeveli koyu taş yapar (varsa). borderPx: ekranda kenar kalınlığı.</summary>
        public static bool ApplyWowPanel(Image img, float borderPx = 56f)
        {
            var sp = WowPanel; if (sp == null || img == null) return false;
            img.sprite = sp; img.type = Image.Type.Sliced; img.color = Color.white;
            img.pixelsPerUnitMultiplier = 58f / borderPx;
            return true;
        }

        /// <summary>WoW giriş ekranı düğmesi: kırmızı-altın, altın yazı, gölgeli, üstüne gelince parlar.</summary>
        public static Button WowButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, System.Action onClick, int fontSize = 34)
        {
            var b = Button(parent, label, anchor, pos, size, onClick, fontSize);
            var img = b.GetComponent<Image>(); img.sprite = WowRed; img.type = Image.Type.Sliced;
            var cols = b.colors; cols.highlightedColor = new Color(1.25f, 1.15f, 1.05f); cols.pressedColor = new Color(0.75f, 0.6f, 0.6f); b.colors = cols;
            // El çizimi düğme (varsa): büyük/küçük set, üzerine gelince ve basınca ayrı resim (SpriteSwap)
            bool big = size.y >= 90f;
            string n = big ? "btn_big" : "btn_small"; var bd = big ? BigB : SmallB;
            var normal = WowPart(n, bd);
            if (normal != null)
            {
                img.sprite = normal; img.color = Color.white;
                img.pixelsPerUnitMultiplier = normal.rect.height / size.y;   // kenar süsleri düğme yüksekliğiyle orantılı
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { highlightedSprite = WowPart(n + "_hover", bd), pressedSprite = WowPart(n + "_pressed", bd), selectedSprite = normal };
            }
            var txt = b.GetComponentInChildren<Text>();
            txt.color = new Color(1f, 0.84f, 0.32f);
            { float side = size.y * 0.42f; var tr = txt.rectTransform; tr.offsetMin = new Vector2(side, tr.offsetMin.y); tr.offsetMax = new Vector2(-side, tr.offsetMax.y); }
            AutoArt(txt, label, size.y - 16f, size.y * 0.46f);   // Arena174: yan süslerin üstüne taşmasın
            var o = txt.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.15f, 0.02f, 0, 0.95f); o.effectDistance = new Vector2(2, -2);
            txt.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f);
            // Dış parıltı: düğmenin arkasında yumuşak kırmızı hale
            var glow = Stretch("hale", b.transform, -18); glow.SetAsFirstSibling();
            var gi = glow.gameObject.AddComponent<Image>(); gi.sprite = Soft ?? Round; gi.color = new Color(1f, 0.2f, 0.1f, normal != null ? 0.12f : 0.22f); gi.raycastTarget = false;
            return b;
        }
    }

    /// <summary>Düğmeye basınca hafif "zıplama" hissi.</summary>
    public class ButtonPop : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        float target = 1f;
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => target = 0.92f;
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) => target = 1f;
        void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x, target, Time.unscaledDeltaTime * 18f);
            transform.localScale = new Vector3(s, s, 1);
        }
    }
}
