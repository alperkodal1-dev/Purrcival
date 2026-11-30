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
        public static Font Title, Body;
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
                case "spin": // spiral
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
            t.font = title ? Title : Body;
            // Daha büyük ve dikkat çekici yazılar; kutuya sığmazsa kendiliğinden küçülür (taşmaz)
            int big = Mathf.RoundToInt(size * (title ? 1.22f : 1.15f));
            t.fontSize = big;
            t.resizeTextMaxSize = big;
            t.resizeTextMinSize = Mathf.Max(10, Mathf.RoundToInt(size * 0.55f));
            t.color = c;
            t.alignment = align;
            t.text = Loc.T(text);
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (title) t.fontStyle = FontStyle.Bold;
            // Kalın koyu kontur + yumuşak gölge: her zeminde okunur, "oyun yazısı" görünümü
            var ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = title ? new Color(0.18f, 0.09f, 0.02f, 0.95f) : new Color(0, 0, 0, 0.8f);
            ol.effectDistance = title ? new Vector2(2.2f, -2.2f) : new Vector2(1.4f, -1.4f);
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.6f);
            sh.effectDistance = new Vector2(3, -4);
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
            var bt = Label(Stretch("yazi", rt, 8), label, fontSize, new Color(1f, 0.88f, 0.55f), TextAnchor.MiddleCenter, true);
            bt.resizeTextForBestFit = true; bt.verticalOverflow = VerticalWrapMode.Truncate;
            rt.gameObject.AddComponent<ButtonPop>();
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
