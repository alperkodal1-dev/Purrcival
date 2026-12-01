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
        Vector2 drift;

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
            foreach (var p in pool) if (!p.gameObject.activeSelf) { ft = p; break; }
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
            ft.t = 0; ft.scale = size;
            ft.drift = new Vector2(Random.Range(-30f, 30f), 0);
            ft.Update();
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (t >= life) { gameObject.SetActive(false); return; }
            var cam = CameraRig.I.cam;
            var sp = cam.WorldToScreenPoint(world);
            if (sp.z < 0) { gameObject.SetActive(false); return; }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, sp, null, out var lp);
            var rt = (RectTransform)transform;
            rt.anchoredPosition = lp + drift * t + Vector2.up * (60f * t + 40f * Mathf.Sin(Mathf.Min(1, t * 4) * Mathf.PI * 0.5f));
            float pop = t < 0.12f ? Mathf.Lerp(1.6f, 1f, t / 0.12f) : 1f;
            rt.localScale = Vector3.one * pop;
            var c = text.color; c.a = t > life - 0.35f ? (life - t) / 0.35f : 1f; text.color = c;
        }
    }
}
