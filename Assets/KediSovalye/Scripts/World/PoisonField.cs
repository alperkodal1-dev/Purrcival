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
            var col = new Color(0.45f, 0.8f, 0.3f);
            var pool = Mat.Lit(KS.Hex("2f4a14"), 0.2f, 0.95f, KS.Hex("5bd11a") * 0.55f);       // ıslak, içten parlayan zehirli bataklık (çimden ayrışsın)
            var scum = Mat.Lit(KS.Hex("9be03c"), 0f, 0.6f, KS.Hex("9be03c") * 0.45f);         // üstte parlak zehir köpüğü
            int n = Mathf.CeilToInt(Vector3.Distance(a, b) / 1.6f);
            for (int i = 0; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, (float)i / n) + new Vector3(Random.Range(-0.4f, 0.4f), 0.03f, Random.Range(-0.8f, 0.8f));
                KS.Part(go.transform, KS.Cylinder, pool, p - parent.position, new Vector3(Random.Range(2.0f, 3.0f), 0.02f, Random.Range(2.2f, 3.2f)), new Vector3(0, Random.Range(0, 360), 0), shadows: false);
                if (Random.value < 0.85f) KS.Part(go.transform, KS.Cylinder, scum, p - parent.position + new Vector3(Random.Range(-0.6f, 0.6f), 0.025f, Random.Range(-0.6f, 0.6f)), new Vector3(Random.Range(0.5f, 1.1f), 0.01f, Random.Range(0.4f, 0.9f)), shadows: false);
                if (i % 2 == 0)
                {
                    Fx.Loop(go.transform, p - parent.position + Vector3.up * 0.3f, new Color(0.35f, 0.55f, 0.25f, 0.28f), 4, 0.35f, 1.4f, 3f, -0.1f, 1.2f, false);   // ağır, soluk zehir sisi
                    Fx.Loop(go.transform, p - parent.position + Vector3.up * 0.05f, new Color(0.6f, 0.85f, 0.35f, 0.8f), 3, 0.3f, 0.09f, 0.8f, -0.4f, 0.8f, true); // patlayan kabarcıklar
                }
            }
            var l = new GameObject("zehirIsigi").AddComponent<Light>();
            l.transform.SetParent(go.transform, false); l.transform.position = Vector3.Lerp(a, b, 0.5f) + Vector3.up * 2f;
            l.type = LightType.Point; l.color = col; l.range = 12; l.intensity = 0.7f; l.shadows = LightShadows.None;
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
