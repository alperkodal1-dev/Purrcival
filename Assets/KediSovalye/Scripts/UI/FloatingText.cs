using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>Dünyada yükselip kaybolan yazılar: hasar sayıları, "+altın", "SEVİYE!" vb.</summary>
    public class FloatingText : MonoBehaviour
    {
        static readonly List<FloatingText> pool = new List<FloatingText>();
        static RectTransform layer;
        Text text;
        Vector3 world;
        float t, life = 1.1f, scale;
        Vector2 drift, stack; bool isNumber;
        // WoW tarzı birleşen hasar: aynı hedefe kısa aralıkla gelen vuruşlar tek sayıda toplanır
        object mergeKey; float mergeTotal, mergeLast; bool critPunch;
        static readonly Dictionary<object, FloatingText> merging = new Dictionary<object, FloatingText>();
        const float MergeWindow = 0.35f;
        const int MaxActive = 16;

        /// <summary>WoW savaş yazısı: hedef başına birleşir (dönüş/yanma vuruşları tek sayı), kritik iri ve sarsıntılı, "CRIT" yazısı yok.</summary>
        public static void Damage(object key, Vector3 worldPos, float amount, Color c, bool crit, float size = 1f)
        {
            if (!crit && key != null && merging.TryGetValue(key, out var m) && m != null && m.gameObject.activeSelf
                && Equals(m.mergeKey, key) && Time.time - m.mergeLast < MergeWindow && m.t < 0.6f)
            {
                m.mergeTotal += amount; m.mergeLast = Time.time;
                m.text.text = m.mergeTotal.ToString("0");
                m.t = Mathf.Min(m.t, 0.05f);   // tekrar pop + ömür uzar
                m.scale = Mathf.Min(1.3f, m.scale * 1.06f); m.text.fontSize = Mathf.RoundToInt(44 * m.scale);
                return;
            }
            Show(worldPos, amount.ToString("0"), c, (crit ? 1.55f : 1f) * size);
            var ft = last;
            if (ft == null) return;
            ft.mergeKey = crit ? null : key; ft.mergeTotal = amount; ft.mergeLast = Time.time; ft.critPunch = crit;
            if (crit) { ft.life = 1.4f; ft.drift = Vector2.zero; }
            if (!crit && key != null) merging[key] = ft;
        }
        static FloatingText last;

        static Font damageFont;

        static readonly System.Collections.Generic.Dictionary<string, float> recent = new System.Collections.Generic.Dictionary<string, float>();
        public static void Show(Vector3 worldPos, string msg, Color c, float size = 1f)
        {
            if (UI.I == null || CameraRig.I == null) return;
            // Aynı durum yazısı (ZEHİRLENDİN!, SERSEMLEDİ...) kısa sürede üst üste yığılmasın; sayılar (hasar) serbest
            if (msg.Length > 0 && !char.IsDigit(msg[0]) && msg[0] != '+' && msg[0] != '-' && !msg.StartsWith("CRIT"))
            {
                if (recent.TryGetValue(msg, out var tLast) && Time.time - tLast < 1.5f) return;
                recent[msg] = Time.time;
            }
            if (layer == null)
            {
                layer = UISkin.Stretch("YuzenYazilar", UI.I.transform);
                layer.SetSiblingIndex(0);
            }
            FloatingText ft = null;
            int active = 0; FloatingText oldest = null;
            foreach (var p in pool)
            {
                if (!p.gameObject.activeSelf) { if (ft == null) ft = p; continue; }
                active++; if (oldest == null || p.t > oldest.t) oldest = p;
            }
            if (active >= MaxActive && oldest != null) ft = oldest;   // ekran yazıya boğulmasın: en eskisini geri kullan
            if (ft == null)
            {
                var rt = UISkin.Rect("yazi", layer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 90));
                ft = rt.gameObject.AddComponent<FloatingText>();
                ft.text = UISkin.Label(rt, "", 40, Color.white, TextAnchor.MiddleCenter, true);
                var o = ft.text.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.85f); o.effectDistance = new Vector2(2, -2);
                pool.Add(ft);
            }
            ft.gameObject.SetActive(true);
            ft.world = worldPos;
            ft.text.text = Loc.T(msg);
            ft.text.color = c;
            // Hasar sayıları: tombul, WoW eklentisi tarzı yazı tipi (Luckiest Guy); diğer yazılar başlık yazı tipi
            bool number = msg.Length > 0 && (char.IsDigit(msg[0]) || ((msg[0] == '+' || msg[0] == '-') && msg.Length > 1 && char.IsDigit(msg[1])));
            if (damageFont == null) damageFont = Resources.Load<Font>("Fonts/Damage");
            ft.text.font = number && damageFont != null ? damageFont : UISkin.Title;
            ft.text.fontStyle = number ? FontStyle.Normal : FontStyle.Bold;
            ft.text.fontSize = Mathf.RoundToInt((number ? 44 : 38) * size);
            ft.t = 0; ft.scale = size; ft.life = 1.1f;
            ft.mergeKey = null; ft.critPunch = false;
            ft.drift = new Vector2(Random.Range(-30f, 30f), 0);
            // bot113: "BATTLE SHOUT!" ile "SLOWED!" aynı noktada üst üste biniyordu → yakındaki taze durum yazısının bir satır üstüne
            ft.isNumber = number; ft.stack = Vector2.zero;
            if (!number)
            {
                int n = 0;
                foreach (var p in pool)
                    if (p != ft && p.gameObject.activeSelf && !p.isNumber && p.t < 0.7f && Vector3.Distance(p.world, worldPos) < 2.5f) n++;
                if (n > 0) { ft.stack = new Vector2(0f, 44f * n * Mathf.Max(0.8f, size)); ft.drift = Vector2.zero; }
            }
            last = ft;
            ft.Update();
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (t >= life) { gameObject.SetActive(false); return; }
            var cam = CameraRig.I.cam;
            var sp = cam.WorldToScreenPoint(world);
            if (sp.z < 0) { gameObject.SetActive(false); return; }
            // bot137 (Gnawrath kapısı): ekran dışındaki rakibin "Keen Eye" yazısı üst kenara sabitlenip hedef yazısının üstüne biniyordu →
            // kaynağı ekran dışında olan durum yazısı gösterilmez (yalnız ekrandaki yığılma kenara kenetlenir)
            if (!isNumber && (sp.y > Screen.height || sp.x < 0f || sp.x > Screen.width)) { gameObject.SetActive(false); return; }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, sp, null, out var lp);
            var rt = (RectTransform)transform;
            rt.anchoredPosition = lp + stack + drift * t + Vector2.up * (60f * t + 40f * Mathf.Sin(Mathf.Min(1, t * 4) * Mathf.PI * 0.5f));
            if (!isNumber)
            {
                // Durum yazısı ekran kenarından taşmasın (yığılınca üst kenarda kesiliyordu)
                var r = layer.rect; var ap = rt.anchoredPosition;
                ap.y = Mathf.Min(ap.y, r.yMax - 46f); ap.x = Mathf.Clamp(ap.x, r.xMin + 160f, r.xMax - 160f);
                rt.anchoredPosition = ap;
            }
            float pop = t < 0.12f ? Mathf.Lerp(1.6f, 1f, t / 0.12f) : 1f;
            if (critPunch)
            {
                // Kritik: iri başlar, kısa sarsılır, sonra yavaş yükselir (WoW kritik "pow")
                pop = t < 0.16f ? Mathf.Lerp(2.3f, 1f, t / 0.16f) : 1f;
                if (t < 0.3f) rt.anchoredPosition += new Vector2(Mathf.Sin(t * 90f) * 6f * (1f - t / 0.3f), 0);
            }
            rt.localScale = Vector3.one * pop;
            var c = text.color; c.a = t > life - 0.35f ? (life - t) / 0.35f : 1f; text.color = c;
        }
    }
}
