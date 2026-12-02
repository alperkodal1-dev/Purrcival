using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Heroic raid mekanikleri (WoW): her boss'ta kullanılabilen, okunaklı ve acelesiz mekanikler.
    ///  - Güvenli bölgeler (SafeZones): arena genelinde ölümcül patlama, sadece ışık halkalarında durulursa kurtulunur.
    ///  - Önden koni (FrontalCone): boss'un önündeki geniş yelpaze; yana/arkaya geçilerek kaçılır.
    ///  - İşaret (MarkTarget): kahramanın altında onu izleyen daire; süre bitince patlar ve yerde alan bırakır → kenara taşı.
    ///  - Kesilebilir büyü (InterruptibleCast): uzun, mor büyü çubuğu; kahramanın yeteneğiyle kesilmezse boss güçlenir/iyileşir.
    /// Kural (kullanıcı): hiçbir şey aceleye gelmez — uyarılar uzun, aralarında nefes payı var.
    /// Oynanış mantığı görselden ayrı tutulur (ileride çok oyunculu: konum/süre/hasar kararları tek yerde).
    /// </summary>
    public abstract partial class BossAI
    {
        /// <summary>Uyarı süreleri çarpanı (acelesiz oynanış).</summary>
        public const float TelegraphMul = 1.25f;
        /// <summary>Yetenekler arası süre çarpanı (acelesiz oynanış).</summary>
        public const float PaceMul = 1.3f;

        // ---------------------------------------------------------------- DBM tarzı zamanlayıcı
        IEnumerator nextSkill; int rolledPhase = -1;
        /// <summary>Sıradaki yeteneğin adı ve kalan süresi (arayüzdeki zamanlayıcı çubukları).</summary>
        public string NextSkillName { get; private set; }
        public float NextSkillIn => Mathf.Max(0f, skillT);
        public float NextSkillTotal { get; private set; } = 1f;
        public float castDur = 1.6f;
        public bool castInterruptible;

        /// <summary>Sıradaki yeteneği önceden seç (evre değişince yeniden).</summary>
        protected void RollNext()
        {
            if (nextSkill != null && rolledPhase == phase) return;
            nextSkill = UseSkill(); rolledPhase = phase;
            NextSkillName = SkillName(nextSkill);
        }

        /// <summary>Sıradaki yeteneği al ve hemen yenisini seç.</summary>
        protected IEnumerator TakeNext()
        {
            RollNext();
            var s = nextSkill; nextSkill = null;
            return s;
        }

        protected void ResetSkillTimer() { skillT = SkillInterval() * PaceMul * (skipTier ? 1f : 1f - 0.07f * Tier); NextSkillTotal = Mathf.Max(0.1f, skillT); }

        public void Announce(string name, float dur, bool interruptible = false)
        {
            if (string.IsNullOrEmpty(name)) return;
            castName = name; castStart = Time.time; castDur = Mathf.Max(0.4f, dur); castInterruptible = interruptible;
        }

        // ---------------------------------------------------------------- Güvenli bölgeler
        public static readonly List<Vector3> SafeSpots = new List<Vector3>();
        /// <summary>Kahramanda patlayacak işaret var (bot kenara taşır).</summary>
        public static bool MarkOn;
        public static float SafeRadius;

        protected Vector3 ArenaMid => World.ArenaCenter ?? home;
        protected float ArenaR => World.ArenaCenter.HasValue ? World.ArenaRadius : 10f;

        /// <summary>
        /// Arena genelinde ölümcül patlama; sadece parlayan ışık halkalarının içi güvenli.
        /// Boss ortaya çekilir, uzun bir büyü yapar (uyarı + raid yazısı), halkalar belirgin ışık sütunlarıyla işaretli.
        /// </summary>
        protected IEnumerator SafeZones(string name, int count, float safeR, float castTime, float dmgPctOfMax, Color danger, Color safe)
        {
            busy = true;
            castTime *= TelegraphMul;
            var mid = ArenaMid; float R = ArenaR;
            unit.FaceInstant(mid - unit.Pos);
            Announce(name, castTime);
            UI.I?.RaidWarning(Loc.T(name) + " — " + Loc.T("Stand in the light!"), safe, 3.2f);
            AudioFX.Play("roar", 0.8f, 0);
            unit.rig.Play("cast", castTime);
            // Halkalar: boss'tan ve birbirinden uzak, arenanın içinde
            SafeSpots.Clear(); SafeRadius = safeR;
            var rng = new System.Random(Time.frameCount);
            for (int i = 0, tries = 0; i < count && tries < 200; tries++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = Mathf.Lerp(0.3f, 0.7f, (float)rng.NextDouble()) * R;
                var p = World.Resolve(mid + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d, safeR * 0.5f);
                if (KS.FlatDist(p, unit.Pos) < safeR + unit.radius + 1f) continue;
                bool ok = true; foreach (var q in SafeSpots) if (KS.FlatDist(p, q) < safeR * 2.6f) { ok = false; break; }
                if (!ok) continue;
                SafeSpots.Add(p); i++;
            }
            // Görsel: arena koyu tehlike dairesi + altın güvenli halkalar ve ışık sütunları
            Fx.Telegraph(mid, R + 1f, castTime, new Color(danger.r, danger.g, danger.b, 0.55f));
            var marks = new List<GameObject>();
            foreach (var p in SafeSpots) marks.Add(SafeMark(p, safeR, castTime, safe));
            float t = 0;
            while (t < castTime && !unit.Dead) { t += Time.deltaTime; yield return null; }
            foreach (var m in marks) if (m) Destroy(m);
            if (!unit.Dead)
            {
                Fx.Shockwave(mid, danger, R + 2f, 0.7f);
                Fx.FlashLight(mid + Vector3.up * 3f, danger, 6f, 30f, 0.5f);
                CameraRig.I.Shake(0.35f, 0.6f);
                AudioFX.Play("slam", 1f);
                foreach (var u in Unit.All.ToArray())
                {
                    if (u.Dead || u.team != Team.Player) continue;
                    bool inSafe = false; foreach (var p in SafeSpots) if (KS.FlatDist(u.Pos, p) <= safeR) { inSafe = true; break; }
                    if (inSafe) { Fx.Burst(u.Pos + Vector3.up, safe, 14, 2f, 0.2f, 0.5f, -0.5f, true); continue; }
                    u.TakeDamage(u.maxHp * dmgPctOfMax, unit);
                }
            }
            SafeSpots.Clear();
            yield return new WaitForSeconds(0.8f);
            busy = false;
        }

        static GameObject SafeMark(Vector3 p, float r, float dur, Color c)
        {
            var go = new GameObject("guvenliHalka");
            go.transform.position = p + Vector3.up * 0.08f;
            go.transform.localScale = Vector3.one * r;
            var ring = KS.Part(go.transform, MeshGen.Ring(0.82f, 1f, 64, false), Mat.FxAdd(c), Vector3.zero, Vector3.one, shadows: false);
            var fill = KS.Part(go.transform, MeshGen.Ring(0f, 1f, 48, true), Mat.FxAlpha(new Color(c.r, c.g, c.b, 0.22f)), new Vector3(0, -0.01f, 0), Vector3.one, shadows: false);
            go.AddComponent<SafeMarkFx>();
            Fx.Pillar(p, c, 9f, dur, r * 1.3f);
            var l = new GameObject("isik").AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.localPosition = Vector3.up * 2f / Mathf.Max(0.1f, r);
            l.type = LightType.Point; l.color = c; l.range = r * 3f; l.intensity = 2.5f; l.shadows = LightShadows.None;
            return go;
        }

        // ---------------------------------------------------------------- Önden koni
        /// <summary>Boss hedefe döner, önündeki yelpaze yavaşça dolar; dolunca içindekiler ağır hasar alır (yana geçerek kaçılır).</summary>
        protected IEnumerator FrontalCone(string name, float angle, float range, float windup, float dmg, Color c, string anim = "slam")
        {
            busy = true;
            windup *= TelegraphMul;
            var t = Target; if (t == null) { busy = false; yield break; }
            var dir = (t.Pos - unit.Pos).Flat().normalized; if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            unit.FaceInstant(dir);
            Announce(name, windup);
            unit.rig.Play(anim, windup + 0.4f);
            ConeTelegraph(unit.Pos, dir, range, angle, windup, c);
            yield return new WaitForSeconds(windup);
            if (!unit.Dead && unit.stunTime <= 0)
            {
                Fx.Slash(unit.Pos, Quaternion.LookRotation(dir).eulerAngles.y, c, range, angle, 0.35f);
                CameraRig.I.Shake(0.2f, 0.25f);
                AudioFX.Play("slam", 0.9f);
                foreach (var u in Unit.InCone(unit.Pos, dir, range, angle, Team.Player)) u.TakeDamage(dmg, unit);
            }
            yield return new WaitForSeconds(0.7f);   // vuruştan sonra toparlanma: arkasına geçme fırsatı
            busy = false;
        }

        public static GameObject ConeTelegraph(Vector3 pos, Vector3 dir, float range, float angle, float dur, Color c)
        {
            var go = new GameObject("koniUyari");
            go.transform.position = pos + Vector3.up * 0.07f;
            go.transform.rotation = Quaternion.LookRotation(dir.Flat().normalized);
            var bg = KS.Part(go.transform, Fan(range, angle), Mat.FxAlpha(new Color(c.r, c.g, c.b, 0.22f)), Vector3.zero, Vector3.one, shadows: false);
            var edge = KS.Part(go.transform, FanEdge(range, angle), Mat.FxAlpha(new Color(c.r, c.g, c.b, 0.9f)), new Vector3(0, 0.004f, 0), Vector3.one, shadows: false);
            var fill = KS.Part(go.transform, Fan(range, angle), Mat.FxAlpha(new Color(c.r, c.g, c.b, 0.42f)), new Vector3(0, 0.002f, 0), Vector3.zero, shadows: false);
            var cf = go.AddComponent<ConeFx>(); cf.range = range; cf.angle = angle; cf.Init(fill.transform, dur);
            return go;
        }

        static readonly Dictionary<string, Mesh> fanCache = new Dictionary<string, Mesh>();
        static Mesh Fan(float r, float ang)
        {
            string k = "f" + r + "_" + ang; if (fanCache.TryGetValue(k, out var m) && m) return m;
            int seg = 32; var v = new List<Vector3> { Vector3.zero }; var tri = new List<int>();
            for (int i = 0; i <= seg; i++) { float a = Mathf.Lerp(-ang * 0.5f, ang * 0.5f, i / (float)seg) * Mathf.Deg2Rad; v.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r); }
            for (int i = 1; i <= seg; i++) { tri.Add(0); tri.Add(i); tri.Add(i + 1); }
            DoubleSide(tri); m = new Mesh(); m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            fanCache[k] = m; return m;
        }
        static void DoubleSide(List<int> tri) { int n = tri.Count; for (int i = 0; i < n; i += 3) { tri.Add(tri[i]); tri.Add(tri[i + 2]); tri.Add(tri[i + 1]); } }
        static Mesh FanEdge(float r, float ang)
        {
            string k = "e" + r + "_" + ang; if (fanCache.TryGetValue(k, out var m) && m) return m;
            int seg = 32; float w = Mathf.Max(0.12f, r * 0.04f); var v = new List<Vector3>(); var tri = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(-ang * 0.5f, ang * 0.5f, i / (float)seg) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                v.Add(d * (r - w)); v.Add(d * r);
                if (i > 0) { int b = i * 2; tri.AddRange(new[] { b - 2, b - 1, b + 1, b - 2, b + 1, b }); }
            }
            // İki yan kenar
            foreach (float s in new[] { -1f, 1f })
            {
                float a = s * ang * 0.5f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var side = Vector3.Cross(Vector3.up, d) * w * 0.5f;
                int b = v.Count; v.Add(-side); v.Add(side); v.Add(d * r + side); v.Add(d * r - side);
                tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            DoubleSide(tri); m = new Mesh(); m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            fanCache[k] = m; return m;
        }

        // ---------------------------------------------------------------- İşaret
        /// <summary>
        /// Kahraman işaretlenir: altında onu izleyen daire, süre sonunda patlar (yakındaki dostlar da hasar alır)
        /// ve yerde uzun süre kalan alan bırakır → oyuncu işareti arenanın kenarına taşır.
        /// </summary>
        protected IEnumerator MarkTarget(string name, float dur, float r, float dmg, Color c, float puddleTime, bool poison)
        {
            busy = true;
            dur *= TelegraphMul;
            var t = Hero.I != null ? Hero.I.unit : Target; if (t == null) { busy = false; yield break; }
            Announce(name, 1.2f);
            unit.rig.Play("cast", 1.2f);
            AudioFX.Play("magic", 0.8f, 0);
            UI.I?.RaidWarning(Loc.T(name) + " — " + Loc.T("Carry it to the edge!"), c, 3f);
            FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.6f), Loc.T("MARKED!"), c, 1.3f);
            yield return new WaitForSeconds(0.6f);
            busy = false;   // boss bu sırada dövüşmeye devam eder (ikinci şeyle birlikte yönetmek = heroic)
            var tele = Fx.Telegraph(t.Pos, r, dur, new Color(c.r, c.g, c.b, 0.75f));
            var beam = Fx.Loop(t.transform, Vector3.up * 0.2f, c, 16, 0.6f, 0.2f, 1f, -1f, 0.4f, true);
            float k = 0; MarkOn = true;
            while (k < dur && !unit.Dead && !t.Dead)
            {
                k += Time.deltaTime;
                if (tele) tele.transform.position = t.Pos + Vector3.up * 0.06f;
                yield return null;
            }
            MarkOn = false;
            if (tele) Destroy(tele);
            if (beam) beam.Stop();
            if (unit.Dead || t.Dead) yield break;
            var at = t.Pos;
            Fx.Shockwave(at, c, r, 0.45f);
            Fx.Burst(at + Vector3.up * 0.4f, c, 40, 5f, 0.35f, 0.8f, 1f, true, r * 0.4f);
            AudioFX.Play("slam", 0.9f);
            CameraRig.I.Shake(0.2f, 0.3f);
            foreach (var u in Unit.InRadius(at, r, Team.Player)) u.TakeDamage(dmg, unit);
            if (poison) PoisonPuddle.Spawn(at, r * 0.9f, dmg * 0.12f, puddleTime, unit);
            else GroundFire.Spawn(at, r * 0.9f, puddleTime, dmg * 0.12f, unit, c);
        }

        // ---------------------------------------------------------------- Kesilebilir büyü
        /// <summary>
        /// Uzun, kesilebilir büyü (mor çubuk). Kahraman bir yetenekle vurursa kesilir: boss 2.5 sn sersemler.
        /// Kesilmezse onComplete çalışır (iyileşme, güçlenme...).
        /// </summary>
        protected IEnumerator InterruptibleCast(string name, float castTime, System.Action onComplete, Color c)
        {
            busy = true;
            castTime *= TelegraphMul;
            Announce(name, castTime, true);
            unit.BeginCast(name, castTime, true);
            UI.I?.RaidWarning(string.Format(Loc.T("Interrupt {0}!"), Loc.T(name)), c, 2.6f);
            unit.rig.Play("cast", castTime);
            var glow = Fx.Loop(transform, Vector3.up * 1.2f, c, 30, 0.8f, 0.3f, 1.2f, -0.6f, unit.radius, true);
            while (unit.Casting && !unit.Dead) yield return null;
            if (glow) glow.Stop();
            bool interrupted = unit.castInterrupted;
            castName = null;
            if (!unit.Dead && !interrupted) onComplete?.Invoke();
            else if (interrupted) { unit.Stun(2.5f / 0.4f); }   // Stun boss'ta %40 uygular → 2.5 sn
            yield return new WaitForSeconds(0.6f);
            busy = false;
        }
    }

    /// <summary>Güvenli halka: yavaşça nabız atar, döner.</summary>
    public class SafeMarkFx : MonoBehaviour
    {
        Vector3 s0; void Start() { s0 = transform.localScale; }
        void Update() { transform.Rotate(0, 40f * Time.deltaTime, 0); transform.localScale = s0 * (1f + 0.04f * Mathf.Sin(Time.time * 5f)); }
    }

    /// <summary>Koni uyarısı: iç dolgu merkezden dışa doğru dolar; dolunca vurur.</summary>
    public class ConeFx : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<ConeFx> Active = new System.Collections.Generic.List<ConeFx>();
        public float range, angle;
        Transform fill; float dur, t;
        public void Init(Transform f, float d) { fill = f; dur = d; Active.Add(this); }
        void OnDestroy() { Active.Remove(this); }
        void Update()
        {
            t += Time.deltaTime; float k = Mathf.Clamp01(t / dur);
            if (fill) fill.localScale = new Vector3(1f, 1f, 1f) * k;
            if (t >= dur + 0.15f) Destroy(gameObject);
        }
    }
}
