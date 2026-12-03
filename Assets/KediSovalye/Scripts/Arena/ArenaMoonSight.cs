using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Moon Sight küresi (WoW arenalarındaki Shadow Sight'tan esinlenme): bariyer düştükten bir süre sonra arenanın iki
    /// yanında belirir. Üstünden geçen dövüşçü 15 sn boyunca gizli rakibi görür/hedefler; sahibinin üstünde mor-mavi göz
    /// halesi yanar (rakip de bilir). Saklambacı bitirir, iki tarafa da fırsat verir.
    /// </summary>
    public class ArenaMoonSight : MonoBehaviour
    {
        public const float Duration = 15f;
        public static readonly System.Collections.Generic.List<ArenaMoonSight> All = new System.Collections.Generic.List<ArenaMoonSight>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        ArenaMatch m; Transform orb; float t;
        static readonly Color Col = new Color(0.65f, 0.75f, 1f);

        public static ArenaMoonSight Spawn(Vector3 p, Transform parent, ArenaMatch m)
        {
            var go = new GameObject("MoonSight");
            go.transform.SetParent(parent, true);
            go.transform.position = p;
            var s = go.AddComponent<ArenaMoonSight>();
            s.m = m;
            var holder = KS.Node("kure", go.transform, Vector3.up * 1.3f);
            s.orb = holder;
            if (!Props.Moonstone(holder, 1.1f, 2.2f))
                KS.Part(holder, KS.Sphere, Mat.Lit(Col, 0.2f, 0.95f, Col * 2.5f), Vector3.zero, Vector3.one * 0.7f, shadows: false);
            KS.Part(go.transform, MeshGen.Ring(1.0f, 1.25f, 48), Mat.FxAdd(new Color(Col.r, Col.g, Col.b, 0.8f)), Vector3.up * 0.06f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            Fx.Loop(go.transform, Vector3.up * 1.3f, Col, 24, 0.5f, 0.2f, 1.2f, -0.3f, 0.6f, true, true);
            var l = new GameObject("isik").AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.localPosition = Vector3.up * 1.5f;
            l.type = LightType.Point; l.color = Col; l.range = 7f; l.intensity = 2.2f; l.shadows = LightShadows.None;
            Fx.Pillar(p, Col, 8f, 1f, 1.4f);
            AudioFX.Play("magic", 0.8f, 0);
            return s;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (orb) { orb.localPosition = Vector3.up * (1.3f + 0.15f * Mathf.Sin(t * 2f)); orb.Rotate(0, 60f * Time.deltaTime, 0, Space.World); }
            if (m == null || !m.FightOn) return;
            foreach (var f in ArenaFighter.All)
            {
                if (f == null || f.unit.Dead || KS.FlatDist(f.unit.Pos, transform.position) > 1.6f) continue;
                f.sightT = Duration;
                Fx.Burst(f.unit.Pos + Vector3.up * 1.5f, Col, 40, 3f, 0.3f, 0.8f, -0.3f, true, 0.6f);
                FloatingText.Show(f.unit.Pos + Vector3.up * (f.unit.hpBarHeight + 0.5f), "MOON SIGHT", Col, 1.2f);
                AudioFX.Play("levelup", 0.6f, 0);
                // Sahibinin üstünde göz halesi (rakip görür)
                var halo = Fx.Loop(f.transform, new Vector3(0, f.unit.hpBarHeight + 0.2f, 0), Col, 14, 0.2f, 0.18f, 0.8f, 0f, 0.25f, true, true);
                Object.Destroy(halo.gameObject, Duration);
                m.ui?.Toast(f.isPlayer ? "Moon Sight: you can see hidden enemies for 15 s!" : f.displayName + " took the Moon Sight: they can see you in stealth!", Col);
                Destroy(gameObject);
                return;
            }
        }
    }
}
