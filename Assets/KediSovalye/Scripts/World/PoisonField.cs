using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Zehirli bataklık şeridi: geçilmez engel çizgisi + yeşil su birikintileri, kabarcık ve duman.
    /// Yanına çok yaklaşan kahraman zehir hasarı alır. Yol başka bir yerden dolaşılmalı.
    /// </summary>
    public class PoisonField : MonoBehaviour
    {
        Vector3 a, b;
        float tick;

        public static PoisonField Create(Transform parent, Vector3 a, Vector3 b)
        {
            var go = new GameObject("ZehirBatakligi");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<PoisonField>();
            f.a = a; f.b = b;
            World.AddLine(a, b, 1.7f, f);
            var col = new Color(0.4f, 0.9f, 0.25f);
            var pool = Mat.Lit(KS.Hex("3f7a26"), 0.1f, 0.9f, KS.Hex("2a6a10") * 1.2f);
            int n = Mathf.CeilToInt(Vector3.Distance(a, b) / 1.6f);
            for (int i = 0; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, (float)i / n) + new Vector3(Random.Range(-0.4f, 0.4f), 0.03f, Random.Range(-0.8f, 0.8f));
                KS.Part(go.transform, KS.Cylinder, pool, p - parent.position, new Vector3(Random.Range(2.2f, 3.2f), 0.02f, Random.Range(2.4f, 3.4f)), shadows: false);
                if (i % 2 == 0)
                {
                    Fx.Loop(go.transform, p - parent.position + Vector3.up * 0.2f, new Color(col.r, col.g, col.b, 0.55f), 6, 0.5f, 0.9f, 2.5f, -0.15f, 1f, false);
                    Fx.Loop(go.transform, p - parent.position + Vector3.up * 0.1f, new Color(0.7f, 1f, 0.4f), 5, 0.6f, 0.12f, 1.2f, -0.6f, 0.9f, true);
                }
            }
            var l = new GameObject("zehirIsigi").AddComponent<Light>();
            l.transform.SetParent(go.transform, false); l.transform.position = Vector3.Lerp(a, b, 0.5f) + Vector3.up * 2f;
            l.type = LightType.Point; l.color = col; l.range = 14; l.intensity = 1.6f; l.shadows = LightShadows.None;
            return f;
        }

        void Update()
        {
            var h = Hero.I;
            if (h == null || h.unit.Dead) return;
            var p = h.unit.Pos;
            var ab = (b - a).Flat(); float t = Mathf.Clamp01(Vector3.Dot((p - a).Flat(), ab) / ab.sqrMagnitude);
            float d = KS.FlatDist(p, a + ab * t);
            tick -= Time.deltaTime;
            if (d < 2.6f && tick <= 0)
            {
                tick = 0.6f;
                h.unit.TakeDamage(6f, null);
                FloatingText.Show(p + Vector3.up * 2.2f, "Poison!", new Color(0.5f, 1f, 0.3f), 0.8f);
            }
        }
    }
}
