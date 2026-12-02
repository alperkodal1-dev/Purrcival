using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Eşya simgeleri: paket simgesi varsa o (PackLinks.Icon), yoksa koddan çizilmiş WoW tarzı simge:
    /// koyu degrade zemin, nadirlik renginde çerçeve, yuvaya göre beyaz-gümüş siluet (miğfer, zırh, kolye, yüzük, çizme, kılıç).
    /// </summary>
    public static class ItemIcons
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Texture2D> slotCache = new Dictionary<string, Texture2D>();
        const int N = 96;
        static readonly Dictionary<string, Texture2D> custom = new Dictionary<string, Texture2D>();

        public static Texture2D Get(string id)
        {
            // Özel çizim (ChatGPT ile üretilen efsanevi simgeler): Resources/UI/Icons/item_{id}.png
            if (id != null)
            {
                if (!custom.TryGetValue(id, out var ct)) { ct = Resources.Load<Texture2D>("UI/Icons/item_" + id); custom[id] = ct; }
                if (ct != null) return ct;
            }
            var pack = PackLinks.Icon(id);
            if (pack != null) return pack;
            if (id == null) return null;
            if (cache.TryGetValue(id, out var t) && t) return t;
            var g = Gear.Get(id);
            string shape = g != null ? g.SlotName : "Sword";
            Color rc = Loot.ColorOf(id);
            t = Draw(shape, rc, true, id.GetHashCode());
            cache[id] = t;
            return t;
        }

        /// <summary>Kalıntı (bölüm ödülü) simgesi: Ay Pelerini → pelerin, Mühür → mühür yüzüğü, Yemin Bağı → hilal; kalıntının renginde, efsanevi parlaklıkta.</summary>
        /// <summary>Hançer simgesi (iki elde hançer): kuşanılan silahın nadirlik renginde; left: sol el için aynalı.</summary>
        public static Texture2D Dagger(string swordId, bool left)
        {
            string key = "dagger_" + (left ? "L_" : "R_") + swordId;
            if (cache.TryGetValue(key, out var t) && t) return t;
            t = Draw(left ? "DaggerL" : "Dagger", swordId != null ? Loot.ColorOf(swordId) : new Color(0.6f, 0.6f, 0.6f), swordId != null, key.GetHashCode());
            cache[key] = t;
            return t;
        }

        public static Texture2D Cloak(Color c)
        {
            const string key = "cloak_hero";
            var pk = PackLinks.Icon(key); if (pk != null) return pk;   // paket simgesi (My Assets)
            if (cache.TryGetValue(key, out var t) && t) return t;
            t = Draw("Cloak", c, true, 7); cache[key] = t; return t;
        }

        public static Texture2D Relic(RelicDef r)
        {
            string key = "relic_" + r.id;
            var pk = PackLinks.Icon(key); if (pk != null) return pk;
            if (cache.TryGetValue(key, out var t) && t) return t;
            string shape = r.id == Relics.MoonCloak ? "Cloak" : r.id == Relics.OathSigil ? "Amulet" : "Relic";
            t = Draw(shape, r.color, true, r.id.GetHashCode());
            cache[key] = t;
            return t;
        }

        /// <summary>Boş yuva için soluk siluet (WoW'daki gri yuva simgeleri gibi).</summary>
        public static Texture2D EmptySlot(string slotName)
        {
            if (slotCache.TryGetValue(slotName, out var t) && t) return t;
            t = Draw(slotName, new Color(0.45f, 0.42f, 0.38f), false, 1);
            slotCache[slotName] = t;
            return t;
        }

        static Texture2D Draw(string shape, Color rc, bool full, int seed)
        {
            var tex = Tex.New(N, N, false, TextureWrapMode.Clamp);
            var px = new Color[N * N];
            Color tint = Color.Lerp(rc, Color.white, 0.55f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N, v = (y + 0.5f) / N;   // v: aşağıdan yukarı
                    // Zemin: köşelere doğru kararan, nadirlik rengine çalan degrade
                    float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.55f));
                    Color bg = Color.Lerp(rc * 0.42f, new Color(0.04f, 0.035f, 0.05f), Mathf.Clamp01(r * 1.5f));
                    if (!full) bg = Color.Lerp(new Color(0.12f, 0.11f, 0.11f), new Color(0.05f, 0.05f, 0.06f), r * 1.4f);
                    bg.a = 1;
                    float m = Mask(shape, u, v);
                    Color c = bg;
                    if (m > 0)
                    {
                        // Metal parıltısı: üstten ışık, hafif gürültü
                        float shade = Mathf.Lerp(0.55f, 1.15f, v) * (0.9f + 0.2f * Tex.ValueNoise(u * 18, v * 18, seed));
                        Color metal = full ? tint * shade : new Color(0.32f, 0.3f, 0.28f) * shade;
                        metal.a = 1;
                        c = Color.Lerp(bg, metal, m);
                    }
                    // Çerçeve: dışta koyu, içte nadirlik rengi
                    float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)) * N;
                    if (edge < 2) c = new Color(0.02f, 0.02f, 0.02f, 1);
                    else if (edge < 5) c = full ? Color.Lerp(rc, Color.white, 0.15f) : new Color(0.3f, 0.28f, 0.25f, 1);
                    else if (edge < 7) c = Color.Lerp(c, Color.black, 0.5f);
                    px[y * N + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ---- Siluetler (0..1 kapsama, kenarları yumuşak)
        static float S(float d) => Mathf.Clamp01(0.5f - d * N * 0.5f);   // işaretli mesafe → kapsama
        static float Circle(float u, float v, float cx, float cy, float rad) => S(Vector2.Distance(new Vector2(u, v), new Vector2(cx, cy)) - rad);
        static float Box(float u, float v, float x0, float y0, float x1, float y1)
        {
            float dx = Mathf.Max(x0 - u, u - x1), dy = Mathf.Max(y0 - v, v - y1);
            return S(Mathf.Max(dx, dy));
        }
        static float Ring(float u, float v, float cx, float cy, float rad, float w) => S(Mathf.Abs(Vector2.Distance(new Vector2(u, v), new Vector2(cx, cy)) - rad) - w);

        static float Mask(string shape, float u, float v)
        {
            switch (shape)
            {
                case "Helm":
                {
                    float dome = Circle(u, v, 0.5f, 0.52f, 0.27f) * (v > 0.3f ? 1 : 0);
                    float cheek = Box(u, v, 0.25f, 0.24f, 0.37f, 0.52f) + Box(u, v, 0.63f, 0.24f, 0.75f, 0.52f);
                    float slit = Box(u, v, 0.3f, 0.47f, 0.7f, 0.53f);
                    float nose = Box(u, v, 0.47f, 0.28f, 0.53f, 0.53f);
                    return Mathf.Clamp01(Mathf.Max(dome, cheek) - slit + nose * 0.9f);
                }
                case "Armor":
                {
                    float body = Box(u, v, 0.3f, 0.18f, 0.7f, 0.68f);
                    float shL = Circle(u, v, 0.27f, 0.66f, 0.12f), shR = Circle(u, v, 0.73f, 0.66f, 0.12f);
                    float neck = Circle(u, v, 0.5f, 0.76f, 0.1f);
                    float line = Box(u, v, 0.485f, 0.2f, 0.515f, 0.62f) * 0.6f;
                    return Mathf.Clamp01(Mathf.Max(body, Mathf.Max(shL, shR)) - neck - line);
                }
                case "Amulet":
                {
                    float chain = Ring(u, v, 0.5f, 0.62f, 0.26f, 0.018f) * (v > 0.5f ? 1 : 0);
                    float gem = Circle(u, v, 0.5f, 0.33f, 0.14f);
                    float inner = Circle(u, v, 0.5f, 0.33f, 0.07f) * 0.35f;
                    return Mathf.Clamp01(Mathf.Max(chain, gem) - inner);
                }
                case "Ring":
                {
                    float band = Ring(u, v, 0.5f, 0.42f, 0.22f, 0.05f);
                    float gem = Circle(u, v, 0.5f, 0.68f, 0.11f);
                    return Mathf.Max(band, gem);
                }
                case "Boots":
                {
                    float shaft = Box(u, v, 0.34f, 0.32f, 0.56f, 0.8f);
                    float foot = Box(u, v, 0.34f, 0.18f, 0.76f, 0.36f);
                    float toe = Circle(u, v, 0.74f, 0.27f, 0.09f);
                    float cuff = Box(u, v, 0.31f, 0.72f, 0.59f, 0.8f);
                    return Mathf.Max(Mathf.Max(shaft, foot), Mathf.Max(toe, cuff));
                }
                case "Cloak":
                {
                    // Pelerin: omuzda yaka + aşağı doğru genişleyen dalgalı etek, ortada hilal toka
                    float y = v; float half = Mathf.Lerp(0.12f, 0.34f, Mathf.Clamp01((0.8f - y) / 0.62f));
                    float wave = Mathf.Sin(u * 28f) * 0.015f;
                    float body = (y > 0.16f + wave && y < 0.8f && Mathf.Abs(u - 0.5f) < half) ? 1f : 0f;
                    float collar = Box(u, v, 0.32f, 0.74f, 0.68f, 0.84f);
                    float clasp = Mathf.Clamp01(Circle(u, v, 0.5f, 0.72f, 0.06f) - Circle(u, v, 0.53f, 0.74f, 0.05f));
                    return Mathf.Clamp01(Mathf.Max(body * 0.85f, collar) + clasp * 0.6f);
                }
                case "Dagger": case "DaggerL":
                {
                    // Kavisli kısa hançer (kedinin yeşil bıçağı): çaprazlama, DaggerL aynalı (sol el)
                    float cu = (shape == "DaggerL" ? (0.5f - u) : (u - 0.5f)), cv = (v - 0.5f);
                    float a = (cu + cv) * 0.7071f, b = (cv - cu) * 0.7071f;
                    float bend = 0.09f * (b + 0.05f) * (b + 0.05f) * 6f;          // ucuna doğru kıvrılır
                    float w = Mathf.Lerp(0.065f, 0.012f, Mathf.Clamp01((b + 0.05f) / 0.42f));
                    float blade = (b > -0.06f && b < 0.38f) ? S(Mathf.Abs(a - bend) - w) : 0f;
                    float guard = Box(a, b, -0.13f, -0.11f, 0.13f, -0.06f);
                    float grip = Box(a, b, -0.028f, -0.27f, 0.028f, -0.11f);
                    float pommel = Circle(a, b, 0f, -0.3f, 0.045f);
                    return Mathf.Max(Mathf.Max(blade, guard), Mathf.Max(grip, pommel));
                }
                case "Relic":
                    return Mathf.Clamp01(Circle(u, v, 0.5f, 0.5f, 0.28f) - Circle(u, v, 0.6f, 0.58f, 0.24f));   // hilal
                default:   // Kılıç: çapraz
                {
                    // Koordinatı 45° döndür
                    float cu = (u - 0.5f), cv = (v - 0.5f);
                    float a = (cu + cv) * 0.7071f, b = (cv - cu) * 0.7071f;
                    float blade = Box(a, b, -0.05f, -0.1f, 0.05f, 0.36f);
                    float tip = Box(a, b, -0.03f, 0.3f, 0.03f, 0.42f);
                    float guard = Box(a, b, -0.17f, -0.15f, 0.17f, -0.1f);
                    float grip = Box(a, b, -0.03f, -0.3f, 0.03f, -0.15f);
                    float pommel = Circle(a, b, 0f, -0.33f, 0.05f);
                    return Mathf.Max(Mathf.Max(blade, tip), Mathf.Max(guard, Mathf.Max(grip, pommel)));
                }
            }
        }
    }
}
