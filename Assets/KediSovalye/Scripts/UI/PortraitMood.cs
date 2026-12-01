using UnityEngine;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>
    /// HUD portresinin ruh hâli. Savaş dışında: hafif gülümseme, altın çerçeve. Savaşta: portre kırmızı yanıp söner,
    /// Purrcival'ın kaşları çatılır (portrenin üstüne çizilen iki eğik kaş). Model yüz ifadesi taşımadığı için 2D katman.
    /// Konumlar portre karesine oranla (portre kafa kemiğine hizalı olduğundan gözler hep aynı yerde).
    /// </summary>
    public class PortraitMood : MonoBehaviour
    {
        // Göz/ağız konumları (portre içi 0..1) — ekrana göre ince ayar
        static readonly Vector2 BrowL = new Vector2(0.40f, 0.64f), BrowR = new Vector2(0.67f, 0.64f), Mouth = new Vector2(0.54f, 0.33f);

        RectTransform browL, browR, smile;
        Image redTint, redRing;
        float t, checkT, combat;   // combat: 0..1 yumuşak geçiş
        bool fight;

        void Start()
        {
            var host = (RectTransform)transform.parent;   // maskeli yuvarlak alan
            redTint = UISkin.Img(UISkin.Stretch("kirmiziTon", host), UISkin.Radial, new Color(1f, 0.1f, 0.05f, 0f)); redTint.raycastTarget = false;
            var ringHost = (RectTransform)host.parent;
            redRing = UISkin.Img(UISkin.Stretch("kirmiziHalka", host, -10), UISkin.Ring, new Color(1f, 0.15f, 0.1f, 0f));
            redRing.raycastTarget = false;
            redRing.transform.SetParent(ringHost, true);
            var browCol = new Color(0.16f, 0.08f, 0.04f, 1f);
            browL = Mark(host, "kasSol", BrowL, new Vector2(0.17f, 0.045f), browCol);
            browR = Mark(host, "kasSag", BrowR, new Vector2(0.17f, 0.045f), browCol);
            browL.localRotation = Quaternion.Euler(0, 0, -24);   // iç uçlar aşağı: çatık
            browR.localRotation = Quaternion.Euler(0, 0, 24);
            smile = Mark(host, "gulumseme", Mouth, new Vector2(0.16f, 0.08f), new Color(0.25f, 0.1f, 0.06f, 0.85f));
            var st = smile.gameObject.GetComponent<Image>(); st.sprite = SmileSprite();
        }

        static RectTransform Mark(RectTransform host, string n, Vector2 at, Vector2 size, Color c)
        {
            var r = UISkin.Rect(n, host, at, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            r.anchorMin = r.anchorMax = at;
            r.sizeDelta = new Vector2(host.rect.width * size.x, host.rect.height * size.y);
            var im = r.gameObject.AddComponent<Image>(); im.sprite = UISkin.Round; im.color = c; im.raycastTarget = false;
            return r;
        }

        static Sprite smileSpr;
        static Sprite SmileSprite()
        {
            if (smileSpr) return smileSpr;
            const int W = 64, H = 32;
            var tx = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x - W / 2f) / (W / 2f), v = y / (float)H;
                    float curve = 0.75f - 0.6f * (1 - u * u);   // aşağı kıvrık yay (gülümseme)
                    float d = Mathf.Abs(v - curve);
                    tx.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - d * 9f) * (Mathf.Abs(u) < 0.95f ? 1 : 0)));
                }
            tx.Apply();
            return smileSpr = Sprite.Create(tx, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f));
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            checkT -= Time.unscaledDeltaTime;
            if (checkT <= 0)
            {
                checkT = 0.4f; fight = false;
                var h = Hero.I;
                if (h != null && !h.unit.Dead)
                    foreach (var u in Unit.All)
                    {
                        if (u == null || u.Dead || u.team != Team.Enemy || KS.FlatDist(u.Pos, h.unit.Pos) > 14f) continue;
                        var ai = u.GetComponent<EnemyAI>();
                        if (ai == null || ai.alerted) { fight = true; break; }
                    }
            }
            combat = Mathf.MoveTowards(combat, fight ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 7f);
            if (redTint) redTint.color = new Color(1f, 0.1f, 0.05f, combat * (0.12f + 0.25f * pulse));
            if (redRing) redRing.color = new Color(1f, 0.15f, 0.1f, combat * (0.45f + 0.55f * pulse));
            if (browL) { browL.localScale = Vector3.one * combat; browR.localScale = Vector3.one * combat; }
            if (smile) smile.localScale = Vector3.one * (1f - combat);
        }
    }
}
