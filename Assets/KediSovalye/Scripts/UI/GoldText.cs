using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>
    /// Arena176 (kullanıcı: "her şeyi bizim fontla yaz, karakter stats vs dahil"): ChatGPT'de üretilen altın harf atlası
    /// (Resources/UI/Font/gold_atlas.png + .txt). Büyük harf, rakam ve noktalama; küçük harfler büyüğe çevrilir.
    /// </summary>
    public static class GoldFont
    {
        public struct Glyph { public Rect uv; public float w, h, yOff; }   // w/h/yOff: büyük harf yüksekliği = 1 birim
        static Dictionary<char, Glyph> map;
        static Texture2D tex;
        static bool tried;
        public static Texture2D Tex { get { Load(); return tex; } }
        public static bool Ready { get { Load(); return map != null; } }

        static void Load()
        {
            if (tried) return; tried = true;
            tex = Resources.Load<Texture2D>("UI/Font/gold_atlas");
            var txt = Resources.Load<TextAsset>("UI/Font/gold_atlas");
            if (tex == null || txt == null) return;
            tex.wrapMode = TextureWrapMode.Clamp;
            var m = new Dictionary<char, Glyph>();
            float cap = 84f;
            foreach (var raw in txt.text.Split('\n'))
            {
                var p = raw.Trim().Split(' ');
                if (p.Length == 2 && p[0] == "CAP") { float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out cap); continue; }
                if (p.Length < 6) continue;
                int code = int.Parse(p[0]); float x = float.Parse(p[1]), y = float.Parse(p[2]), w = float.Parse(p[3]), h = float.Parse(p[4]), yo = float.Parse(p[5]);
                m[(char)code] = new Glyph
                {
                    uv = new Rect(x / tex.width, (tex.height - y - h) / tex.height, w / tex.width, h / tex.height),
                    w = w / cap, h = h / cap, yOff = yo / cap
                };
            }
            map = m;
        }

        public static bool Has(char c) { Load(); return map != null && map.ContainsKey(c); }
        public static bool TryGet(char c, out Glyph g) { Load(); g = default; return map != null && map.TryGetValue(c, out g); }

        /// <summary>Yazının tüm karakterleri atlasta var mı (boşluk, satır sonu, '·' ve etiketler hariç)?</summary>
        public static bool Supports(string plain)
        {
            if (!Ready || string.IsNullOrEmpty(plain)) return false;
            foreach (var ch in plain)
            {
                if (ch == ' ' || ch == '\n' || ch == '·' || ch == ' ') continue;
                if (!Has(Up(ch))) return false;
            }
            return true;
        }
        public static char Up(char c) => char.ToUpperInvariant(c);
    }

    /// <summary>
    /// Bir Text'in yazısını altın harf atlasıyla çizer (Text gizlenir ama yazısı/hizası/boyutu kaynak olarak kalır;
    /// kod Text.text'i değiştirirse burası da yenilenir). Desteklenmeyen karakter veya uzun paragrafta Text'e geri döner.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class GoldText : MaskableGraphic
    {
        public Text src;
        public int maxChars = 40;          // daha uzun yazılar (açıklamalar) normal yazı tipinde kalır
        string lastText; Vector2 lastSize; Color lastColor; bool active, lastArt, lastFontOk;

        public override Texture mainTexture => GoldFont.Tex != null ? GoldFont.Tex : s_WhiteTexture;

        public static GoldText Attach(Text t, int maxChars = 40)
        {
            if (t == null || !GoldFont.Ready || Loc.Code != "en") return null;
            var ex = t.GetComponentInChildren<GoldText>(true);
            if (ex != null && ex.src == t) return ex;
            var go = new GameObject("altinYazi", typeof(RectTransform));
            var r = (RectTransform)go.transform; r.SetParent(t.transform, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
            go.AddComponent<CanvasRenderer>();
            var g = go.AddComponent<GoldText>(); g.src = t; g.maxChars = maxChars; g.raycastTarget = false;
            g.Refresh(true);
            return g;
        }

        void LateUpdate() => Refresh(false);

        void Refresh(bool force)
        {
            if (src == null) return;
            var size = rectTransform.rect.size;
            bool art = src.transform.Find("yaziGorsel") != null;   // yazı görseli (txt_*) varsa o kazanır
            // Yalnız oyunun normal yazı tipleri (hasar sayıları / hikâye diyaloğu gibi özel yazı tipleri dokunulmaz)
            bool fontOk = src.font != null && (src.font == UISkin.Title || src.font == UISkin.Body || src.font == UISkin.BodyOverride);
            if (!force && src.text == lastText && size == lastSize && src.color == lastColor && art == lastArt && fontOk == lastFontOk) return;
            lastText = src.text; lastSize = size; lastColor = src.color; lastArt = art; lastFontOk = fontOk;
            string plain = Strip(lastText);
            bool ok = !art && fontOk && plain.Length > 0 && plain.Length <= maxChars && GoldFont.Supports(plain);
            active = ok;
            if (!art) src.enabled = !ok;
            else if (!ok) { }   // görsel varken Text zaten kapalı
            SetVerticesDirty();
        }

        static string Strip(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '<') { int j = s.IndexOf('>', i); if (j > i) { i = j; continue; } }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        struct Ch { public char c; public Color col; public float scale; }

        List<Ch> Parse(string s, Color baseCol)
        {
            var list = new List<Ch>(s.Length);
            var cols = new Stack<Color>(); var sizes = new Stack<float>();
            Color cur = baseCol; float sc = 1f;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '<')
                {
                    int j = s.IndexOf('>', i);
                    if (j > i)
                    {
                        string tag = s.Substring(i + 1, j - i - 1).Trim().ToLowerInvariant();
                        if (tag.StartsWith("color="))
                        {
                            cols.Push(cur);
                            if (ColorUtility.TryParseHtmlString(tag.Substring(6).Trim('"', '\''), out var c)) { c.a *= baseCol.a; cur = c; }
                        }
                        else if (tag == "/color") cur = cols.Count > 0 ? cols.Pop() : baseCol;
                        else if (tag.StartsWith("size="))
                        {
                            sizes.Push(sc);
                            if (float.TryParse(tag.Substring(5), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sz) && src.fontSize > 0) sc = sz / src.fontSize;
                        }
                        else if (tag == "/size") sc = sizes.Count > 0 ? sizes.Pop() : 1f;
                        i = j; continue;
                    }
                }
                list.Add(new Ch { c = GoldFont.Up(s[i]), col = cur, scale = sc });
            }
            return list;
        }

        /// <summary>Harf aralığı (büyük harf yüksekliği biriminde). Arena176: pazarda "sıkışmış" görünüyordu → orada açılır.</summary>
        public float track = -0.04f;
        const float Space = 0.36f, LineH = 1.5f, CapPerFont = 0.62f;

        float Adv(Ch ch)
        {
            if (ch.c == ' ' || ch.c == ' ') return Space * ch.scale;
            if (ch.c == '·') return 0.42f * ch.scale;
            return GoldFont.TryGet(ch.c, out var g) ? (g.w + track) * ch.scale : Space * ch.scale;
        }

        // Satırlara böl (kelime kaydırma), birim = büyük harf yüksekliği
        List<List<Ch>> Lines(List<Ch> all, float maxW, bool wrap)
        {
            var lines = new List<List<Ch>>(); var line = new List<Ch>(); float w = 0;
            int i = 0;
            while (i < all.Count)
            {
                if (all[i].c == '\n') { lines.Add(line); line = new List<Ch>(); w = 0; i++; continue; }
                // kelime
                int j = i; float ww = 0;
                while (j < all.Count && all[j].c != ' ' && all[j].c != '\n') { ww += Adv(all[j]); j++; }
                if (wrap && line.Count > 0 && w + ww > maxW) { while (line.Count > 0 && line[line.Count - 1].c == ' ') { w -= Adv(line[line.Count - 1]); line.RemoveAt(line.Count - 1); } lines.Add(line); line = new List<Ch>(); w = 0; }
                for (int k = i; k < j; k++) { line.Add(all[k]); }
                w += ww; i = j;
                if (i < all.Count && all[i].c == ' ') { if (line.Count > 0) { line.Add(all[i]); w += Adv(all[i]); } i++; }
            }
            lines.Add(line);
            return lines;
        }

        float Width(List<Ch> l) { float w = 0; foreach (var c in l) w += Adv(c); return Mathf.Max(0, w - (l.Count > 0 ? track : 0)); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!active || src == null || !GoldFont.Ready) return;
            var rect = rectTransform.rect;
            var chars = Parse(lastText ?? "", src.color);
            bool wrap = src.horizontalOverflow == HorizontalWrapMode.Wrap;
            // Boy: yazı boyutundan büyük harf yüksekliği; kutuya sığmazsa küçülür (best fit ya da taşma yerine)
            int maxSize = src.resizeTextForBestFit ? src.resizeTextMaxSize : src.fontSize;
            int minSize = src.resizeTextForBestFit ? src.resizeTextMinSize : Mathf.Max(8, Mathf.RoundToInt(src.fontSize * 0.5f));
            float cap = maxSize * CapPerFont; List<List<Ch>> lines = null;
            for (int guard = 0; guard < 40; guard++)
            {
                lines = Lines(chars, rect.width / cap, wrap);
                float mw = 0; foreach (var l in lines) mw = Mathf.Max(mw, Width(l));
                float th = (lines.Count - 1) * LineH + 1.25f;
                if ((mw * cap <= rect.width + 0.5f && th * cap <= rect.height + cap * 0.6f) || cap <= minSize * CapPerFont) break;
                cap = Mathf.Max(minSize * CapPerFont, cap * 0.93f);
            }
            // Dikey hizalama
            var al = src.alignment;
            int hx = (int)al % 3, vy = (int)al / 3;   // 0 sol/üst, 1 orta, 2 sağ/alt
            float blockH = ((lines.Count - 1) * LineH + 1f) * cap;
            float top = vy == 0 ? rect.yMax - cap * 0.15f : vy == 1 ? rect.center.y + blockH * 0.5f : rect.yMin + blockH + cap * 0.2f;
            int vi = 0;
            for (int li = 0; li < lines.Count; li++)
            {
                var l = lines[li];
                float lw = Width(l) * cap;
                float x = hx == 0 ? rect.xMin : hx == 1 ? rect.center.x - lw * 0.5f : rect.xMax - lw;
                float baseY = top - cap - li * LineH * cap;
                foreach (var ch in l)
                {
                    if (ch.c == '·')
                    {
                        // orta nokta: nokta glifi, satır ortasına
                        if (GoldFont.TryGet('.', out var dg)) { Quad(vh, ref vi, dg, x + (0.42f * ch.scale * cap - dg.w * cap * ch.scale) * 0.5f, baseY + cap * 0.36f * ch.scale, cap * ch.scale, Tint(ch.col)); }
                        x += Adv(ch) * cap; continue;
                    }
                    if (GoldFont.TryGet(ch.c, out var g)) Quad(vh, ref vi, g, x, baseY, cap * ch.scale, Tint(ch.col));
                    x += Adv(ch) * cap;
                }
            }
        }

        static void Quad(VertexHelper vh, ref int vi, GoldFont.Glyph g, float x, float baseY, float cap, Color32 c)
        {
            float w = g.w * cap, h = g.h * cap, y0 = baseY - g.yOff * cap;
            var u = g.uv;
            vh.AddVert(new Vector3(x, y0), c, new Vector2(u.xMin, u.yMin));
            vh.AddVert(new Vector3(x, y0 + h), c, new Vector2(u.xMin, u.yMax));
            vh.AddVert(new Vector3(x + w, y0 + h), c, new Vector2(u.xMax, u.yMax));
            vh.AddVert(new Vector3(x + w, y0), c, new Vector2(u.xMax, u.yMin));
            vh.AddTriangle(vi, vi + 1, vi + 2); vh.AddTriangle(vi + 2, vi + 3, vi);
            vi += 4;
        }

        // Harfler zaten altın: altın/parşömen/beyaz yazı rengi → olduğu gibi; diğer renkler (yeşil, kırmızı, sınıf rengi) → o renge çekilir
        static Color32 Tint(Color c)
        {
            float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            bool goldish = c.r >= 0.75f && c.g >= 0.55f && c.b <= c.g + 0.05f && c.r >= c.b;
            bool whiteish = c.r > 0.8f && c.g > 0.8f && c.b > 0.7f;
            if (goldish || whiteish || mx < 0.01f) return new Color(1f, 1f, 1f, c.a);
            var n = new Color(c.r / mx, c.g / mx, c.b / mx, c.a);
            return Color.Lerp(Color.white, n, 0.85f);
        }
    }
}
