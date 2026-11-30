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
        public virtual string Ambience => "village";
        public virtual string Sky => "day";              // day / dusk / night / dark (paket gökyüzü)     // Resources/Audio/amb_{ad}
        public virtual string Footsteps => "step_grass"; // step_grass / step_rock / step_wood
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
            UI.I.SetObjective($"{label} ({total}/{total}) - Done");
        }


        // ------------------------------------------------------------------ Boss arenası
        /// <summary>Arena yüklendiyse merkezi (dünya); yoksa null ve bölüm eski düzenle devam eder.</summary>
        protected Vector3? arena;

        /// <summary>
        /// Tripo arena modelini ana haritadan uzakta kurar, zemin yüksekliğini ışın atarak bulur,
        /// ekranı karartıp kahramanı (ve yakındaki dostları) arenaya taşır.
        /// </summary>
        protected IEnumerator EnterArena(string prop, string backdrop, Color lightColor, float scale = 60f, float ringR = 21f)
        {
            var origin = new Vector3(600f, 0, 0);
            var go = Props.Decor(prop, transform, origin, 0, scale);
            if (go == null) { arena = null; yield break; }
            yield return UI.I.FadeTo(1f, 0.45f, Color.black);
            // Zemin yüksekliği: merkezin etrafına yukarıdan ışın at, ortanca değeri al
            var cols = new List<MeshCollider>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols.Add(mc); }
            Physics.SyncTransforms();
            var hs = new List<float>();
            for (int i = 0; i < 9; i++)
            {
                var o = origin + (i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 45f, 0) * Vector3.forward * scale * 0.12f);
                if (Physics.Raycast(o + Vector3.up * scale, Vector3.down, out var hit, scale * 2f)) hs.Add(hit.point.y);
            }
            foreach (var c in cols) Destroy(c);
            if (hs.Count > 0) { hs.Sort(); go.transform.position += Vector3.down * hs[hs.Count / 2]; }
            // Sınır halkası, ışıklar, arka plan
            for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2; World.Add(origin + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * ringR, 1.2f); }
            foreach (var p in new[] { new Vector3(-12, 0, 0), new Vector3(12, 0, 0), new Vector3(0, 0, 14), new Vector3(0, 0, -12) })
            {
                var l = new GameObject("arenaIsigi").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.position = origin + p + Vector3.up * 3;
                l.type = LightType.Point; l.color = lightColor; l.range = 18; l.intensity = 1.8f; l.shadows = LightShadows.None;
            }
            var bd = KS.Node("ArenaArkaPlan", transform, origin);
            LevelBuilder.Backdrop(bd, backdrop, 70f, 45f);
            // Kahraman ve yakındaki dostlar arenanın güneyine
            var start = origin + new Vector3(0, 0, -ringR * 0.6f);
            var from = hero.unit.Pos;
            foreach (var u in Unit.InRadius(from, 25f, Team.Player))
                u.transform.position = start + (u.Pos - from).normalized * (u == hero.unit ? 0 : 2f);
            hero.transform.rotation = Quaternion.identity;
            CameraRig.I.SnapTo(hero.transform.position);
            arena = origin;
            yield return new WaitForSeconds(0.2f);
            yield return UI.I.FadeTo(0f, 0.6f, Color.black);
        }

        /// <summary>Arena içindeki konum (arena yoksa verilen yedek konum).</summary>
        protected Vector3 AP(Vector3 arenaLocal, Vector3 fallback) => arena.HasValue ? arena.Value + arenaLocal : fallback;

        protected IEnumerator LeaveArena(Vector3 back)
        {
            if (!arena.HasValue) yield break;
            yield return UI.I.FadeTo(1f, 0.45f, Color.black);
            foreach (var u in Unit.InRadius(hero.unit.Pos, 30f, Team.Player))
                u.transform.position = back + (u == hero.unit ? Vector3.zero : new Vector3(1.5f, 0, -1.5f));
            CameraRig.I.SnapTo(hero.transform.position);
            arena = null;
            yield return new WaitForSeconds(0.2f);
            yield return UI.I.FadeTo(0f, 0.6f, Color.black);
        }

        /// <summary>
        /// Bölüm geçişi: bir sonraki bölümün boss'u kahramanın karşısında belirir, gövde gösterisi yapar, konuşur ve kaybolur.
        /// spawn: boss'u kuran fonksiyon (AI kapatılır, hasar almaz). action: rig hareketi (roar/slam/cast...).
        /// </summary>
        protected IEnumerator BossTeaser(System.Func<Vector3, Component> spawn, float dist, Color color, string action, params Line[] lines)
        {
            if (hero == null) yield break;
            GameManager.I.Cutscene(true);
            var fwd = hero.transform.forward.Flat().normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            var pos = World.Resolve(hero.unit.Pos + fwd * dist, 1.5f);
            yield return UI.I.FadeTo(0.6f, 0.3f, Color.black);
            var c = spawn(pos);
            var go = c.gameObject;
            foreach (var mb in go.GetComponents<MonoBehaviour>()) if (mb is EnemyAI) mb.enabled = false;
            var u = go.GetComponent<Unit>();
            if (u != null) { u.invulnerable = 999f; u.showHpBar = false; }
            go.transform.rotation = Quaternion.LookRotation((hero.unit.Pos - pos).Flat().normalized);
            var cam = new GameObject("teaserCam").transform; cam.position = Vector3.Lerp(hero.unit.Pos, pos, 0.65f);
            CameraRig.I.target = cam;
            yield return UI.I.FadeTo(0f, 0.5f, Color.black);
            if (u != null) Story.Entrance(u, color);
            var rig = go.GetComponentInChildren<Rig>();
            if (rig != null) rig.Play(action, 1.4f);
            CameraRig.I.Shake(0.4f, 0.8f);
            yield return new WaitForSeconds(1.2f);
            yield return Say(lines);
            // Kayboluş: duman ve ışık
            FleeingKing.SmokeBomb(go.transform.position);
            Fx.Pillar(go.transform.position, color, 14f, 1f, 1.5f);
            Destroy(go);
            Destroy(cam.gameObject, 0.1f);
            yield return new WaitForSeconds(0.8f);
            CameraRig.I.target = hero.transform;
            GameManager.I.Cutscene(false);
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
