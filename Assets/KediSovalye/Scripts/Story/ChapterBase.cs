using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    public struct Line
    {
        public string who, text;
        public Line(string who, string text) { this.who = who; this.text = text; }
    }

    public static class Speakers
    {
        public static string Name(string id) => id switch
        {
            "hero" => "Sir Purrcival",
            "elder" => "Elder Moonwhisker",
            "king" => "King Gnawrath",
            "aldric" => "Aldric the Undying",
            "rat" => "Gnawling",
            _ => ""
        };

        public static Color Color(string id) => id switch
        {
            "hero" => KS.Hex("ffe2b8"),
            "elder" => KS.Hex("b8e6a0"),
            "king" => KS.Hex("d59cff"),
            "aldric" => KS.Hex("8fe9ff"),
            "rat" => KS.Hex("ff9a8a"),
            _ => KS.Hex("e2bd6a")
        };
    }

    /// <summary>Her bölüm bunu genişletir: Build() dünyayı kurar, Run() hikâyeyi oynatır.</summary>
    public abstract class ChapterBase : MonoBehaviour
    {
        public abstract string Title { get; }
        public abstract string Subtitle { get; }
        public abstract string Music { get; }
        public Vector3 heroSpawn;
        public float heroYaw;
        public string objective = "";
        public float size = 70;
        protected KS.Rng rng;
        protected Hero hero => Hero.I;

        public abstract void Build();
        public abstract IEnumerator Run();

        public void Init(int seed) { rng = new KS.Rng(seed); }

        // ---------------------------------------------------------------- Yardımcılar
        protected IEnumerator Say(params Line[] lines)
        {
            bool done = false;
            UI.I.Dialogue(lines, () => done = true);
            while (!done) yield return null;
        }

        protected void Objective(string text)
        {
            objective = text;
            UI.I.SetObjective(text);
        }

        protected List<EnemyAI> Group(params (Models.RatKind kind, Vector3 pos)[] list)
        {
            var g = new List<EnemyAI>();
            foreach (var e in list) g.Add(EnemyAI.Spawn(e.kind, e.pos, 180 + rng.Range(-40, 40), transform));
            return g;
        }

        protected static bool AllDead(List<EnemyAI> g)
        {
            foreach (var e in g) if (e != null && !e.unit.Dead) return false;
            return true;
        }

        protected static int AliveCount(List<EnemyAI> g)
        {
            int n = 0;
            foreach (var e in g) if (e != null && !e.unit.Dead) n++;
            return n;
        }

        protected IEnumerator WaitReach(Vector3 p, float r, bool beacon = true)
        {
            GameObject b = beacon ? Beacon(p) : null;
            while (hero == null || KS.FlatDist(hero.unit.Pos, p) > r) yield return null;
            if (b) Destroy(b);
        }

        /// <summary>Hedef noktasını gösteren altın ışık sütunu.</summary>
        protected GameObject Beacon(Vector3 p)
        {
            var go = new GameObject("hedef");
            go.transform.SetParent(transform, false);
            go.transform.position = p;
            KS.Part(go.transform, MeshGen.Ring(0.85f, 1f), Mat.FxAdd(Pal.UIGold * 0.8f), new Vector3(0, 0.05f, 0), Vector3.one * 1.6f, shadows: false);
            var col = KS.Part(go.transform, KS.Cylinder, Mat.FxAdd(Pal.UIGold * 0.35f, Tex.SoftDot()), new Vector3(0, 4f, 0), new Vector3(1.2f, 4f, 1.2f), shadows: false);
            Fx.Loop(go.transform, new Vector3(0, 0.3f, 0), Pal.UIGold, 10, 1.2f, 0.25f, 1.5f, -0.6f, 0.8f, true);
            go.AddComponent<MinimapBeacon>();
            return go;
        }

        protected IEnumerator Fight(List<EnemyAI> g, string label)
        {
            int total = g.Count;
            while (!AllDead(g))
            {
                UI.I.SetObjective($"{label} ({total - AliveCount(g)}/{total})");
                yield return new WaitForSeconds(0.2f);
            }
            UI.I.SetObjective($"{label} ({total}/{total}) - Tamam");
        }

        protected void Complete() => GameManager.I.CompleteChapter();
    }

    /// <summary>Minimap'te hedef noktası gösterir.</summary>
    public class MinimapBeacon : MonoBehaviour
    {
        void Start()
        {
            var m = new GameObject("mm");
            m.transform.SetParent(transform, false);
            m.transform.localPosition = new Vector3(0, 20f, 0);
            m.transform.localScale = Vector3.one * 2.4f;
            m.AddComponent<MeshFilter>().sharedMesh = MeshGen.Ring(0.5f, 1f, 16);
            var mr = m.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAlpha(Pal.UIGold);
            m.layer = KS.LayerMinimap;
        }
    }
}
