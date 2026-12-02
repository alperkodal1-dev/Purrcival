using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Boss ortak altyapısı: uyarı daireleri, evreler, öfke modu.
    /// Kural: her güçlü saldırı önce yerde uyarı gösterir; dikkatli oyuncu kaçabilir, dikkatsiz olan ağır bedel öder.
    /// </summary>
    public abstract partial class BossAI : EnemyAI
    {
        protected float skillT = 3f;
        protected int phase;
        protected bool enraged;
        public System.Action<int> onPhase;

        protected float HpPct => unit.hp / unit.maxHp;

        // ---------------------------------------------------------------- Zorluk basamağı
        // Boss'lar hikâye sırasıyla zorlaşır: 0 Gnasher, 1 Muhafız, 2 Shadewing, 3 Gnawrath, 4 Nyxmaw.
        // Basamak arttıkça can/hasar artar, yetenekler daha sık gelir, öfke daha erken başlar.
        protected virtual int Tier => 0;
        float Pace => skipTier ? 1f : 1f - 0.07f * Tier;                 // yetenek aralığı çarpanı (4 → %72)
        float EnrageAt => skipTier ? 0.25f : 0.25f + 0.03f * Tier;          // öfke eşiği (%25 → %37)
        bool tierApplied;
        /// <summary>Basamak ölçeği uygulanmasın (ör. ara bölümde genç Aldric'in Nyxmaw'ı sadece zayıflattığı dövüş).</summary>
        public bool skipTier;
        void ApplyTier()
        {
            tierApplied = true;
            if (skipTier) return;
            float hpMul = 1f + 0.12f * Tier, dmgMul = 1f + 0.10f * Tier;
            unit.maxHp *= hpMul; unit.hp *= hpMul; unit.damage *= dmgMul;
            DamageScaleApplied = true;
        }
        protected Unit Target => Unit.Nearest(unit.Pos, Team.Player, 60f);
        /// <summary>Denge: boss'un verdiği bütün hasar bu çarpanla (ölümlü bot: Muhafız/Kral ~30 sn'de öldürüyordu).</summary>
        public const float BossDamageScale = 0.75f;
        /// <summary>Ara Bölüm (güçlü Aldric oynanır) ve Bölüm IV (kalıcı Aldric yanında) çok kolaydı (ölümlü bot: en düşük can %81-98) → orada x1.1.</summary>
        public static float DamageScaleNow => (Hero.I != null && Hero.I.isAldric) || (GameManager.I != null && GameManager.I.Chapter >= 4) ? 1.1f : BossDamageScale;
        bool DamageScaleApplied;

        protected override void Update()
        {
            if (unit.Dead) return;
            base.Update();
            if (!tierApplied) ApplyTier();
            if (!alerted || busy || !GameManager.CanControl || unit.stunTime > 0) return;
            if (!enraged && HpPct < EnrageAt) { enraged = true; StartCoroutine(Enrage()); return; }
            CheckPhases();
            if (busy) return;
            RollNext();   // DBM: sıradaki yetenek önceden belli (zamanlayıcı çubuğu)
            skillT -= Time.deltaTime * (enraged ? 1.3f : 1f);
            if (skillT <= 0) { ResetSkillTimer(); var sk = TakeNext(); Announce(SkillName(sk), 1.6f); StartCoroutine(sk); RollNext(); }
        }

        protected virtual float SkillInterval() => 4f;

        // ---------------------------------------------------------------- Yetenek duyurusu (WoW büyü çubuğu)
        public string castName; public float castStart;
        public int Phase => phase;
        public bool Enraged => enraged;
        static readonly System.Collections.Generic.Dictionary<string, string> SkillNames = new System.Collections.Generic.Dictionary<string, string>
        {
            { "Charge", "Charge" }, { "Slam", "Ground Slam" }, { "TripleSlam", "Triple Strike" }, { "PoisonBarrage", "Poison Flask Rain" },
            { "Earthquake", "Earthquake" }, { "RockThrow", "Boulder Throw" }, { "SpikeField", "Stone Spikes" }, { "Stomp", "Stomp" },
            { "DiveClaw", "Dive Claw" }, { "WingGust", "Wing Gust" }, { "Fireballs", "Fireballs" }, { "SkyFire", "Sky Fire" },
            { "Breath", "Flame Breath" }, { "AirGale", "Sky Gale" }, { "InfernoSpin", "Inferno Vortex" }, { "TailSweep", "Tail Sweep" }, { "Meteors", "Meteor Rain" },
            { "Bolts", "Shadow Bolts" }, { "WingGale", "Wing Storm" }, { "Eclipse", "Eclipse" }, { "MoonRain", "Moon Rain" },
            { "CleavingSwipe", "Cleaving Swipe" }, { "LunarEclipse", "Lunar Eclipse" }, { "FlameCone", "Flame Breath" }, { "SearingBrand", "Searing Brand" },
            { "DarkMending", "Dark Mending" }, { "ShadowflameOrbs", "Shadowflame Orbs" }, { "PoisonBolt", "Poison Bolt" }, { "PlagueMark", "Plague Mark" }, { "UmbralCollapse", "Umbral Collapse" },
        };
        /// <summary>Yetenek coroutine'inin adı (derleyicinin ürettiği "&lt;Breath&gt;d__12" sınıf adından).</summary>
        protected static string SkillName(IEnumerator e)
        {
            if (e == null) return null;
            var n = e.GetType().Name; int a = n.IndexOf('<'), b = n.IndexOf('>');
            if (a < 0 || b <= a) return null;
            var key = n.Substring(a + 1, b - a - 1);
            return SkillNames.TryGetValue(key, out var v) ? v : key;
        }
        public void Announce(string name) => Announce(name, 1.6f);

        // ---------------------------------------------------------------- Dövüş içi diyaloglar
        // Evre geçişinde, öfkede ve yenilince kısa konuşma (dövüş o sırada durur). null = konuşma yok.
        protected virtual Line[] PhaseLines(int ph) => null;
        protected virtual Line[] EnrageLines() => null;
        public virtual Line[] DefeatLines() => null;

        /// <summary>Kısa diyalog oynat (dövüşü bekletir). Ara bölümdeki (skipTier) dövüşte konuşma yok.</summary>
        protected IEnumerator Talk(Line[] lines)
        {
            if (lines == null || lines.Length == 0 || skipTier || UI.I == null) yield break;
            bool done = false;
            UI.I.Dialogue(lines, () => done = true);
            while (!done) yield return null;
        }

        /// <summary>Evre değişimi: önce konuşma, sonra evre olayı.</summary>
        protected IEnumerator PhaseTalk(int ph, IEnumerator then)
        {
            // Kullanıcı: evre geçişinde dövüş durmasın. Konuşma WoW boss bağırışı gibi akar (diyalog ekranı yok),
            // evre olayı (kalkan / platform / minyonlar) hemen başlar; olay yoksa boss kısa süre kalkanla korunur.
            StartCoroutine(Yell(PhaseLines(ph)));
            if (then != null) { yield return StartCoroutine(then); yield break; }
            busy = true;
            unit.invulnerable = Mathf.Max(unit.invulnerable, 3f);
            var bubble = MakeBubble(new Color(0.65f, 0.35f, 1f));
            unit.rig.Play("cast", 1.2f);
            yield return new WaitForSeconds(3f);
            if (bubble) Destroy(bubble);
            busy = false;
        }

        /// <summary>Dövüşü durdurmayan boss bağırışı: satırlar sırayla ekranın ortasında "Ad: söz" olarak akar.</summary>
        protected IEnumerator Yell(Line[] lines)
        {
            if (lines == null || skipTier || UI.I == null) yield break;
            foreach (var l in lines)
            {
                if (unit.Dead) yield break;
                var who = Loc.T(Speakers.Name(l.who));
                UI.I.Toast(string.IsNullOrEmpty(who) ? Loc.T(l.text) : who + ": " + Loc.T(l.text));
                yield return new WaitForSeconds(Mathf.Clamp(1.2f + l.text.Length * 0.045f, 2.2f, 4f));
            }
        }
        protected virtual void CheckPhases() { }
        protected abstract IEnumerator UseSkill();

        protected virtual IEnumerator Enrage()
        {
            busy = true;
            StartCoroutine(Yell(EnrageLines()));   // dövüş durmaz
            unit.moveSpeed *= 1.3f;
            unit.attackCooldown *= 0.7f;
            unit.damage *= 1.25f;
            FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.5f), "ENRAGED!", new Color(1f, 0.2f, 0.15f), 1.8f);
            UI.I.RaidWarning(string.Format(Loc.T("{0} is enraged! Its attacks are faster."), Loc.T(unit.displayName)), new Color(1f, 0.2f, 0.15f));
            AudioFX.Play("roar", 1f, 0);
            CameraRig.I.Shake(0.3f, 0.8f);
            Fx.Loop(transform, new Vector3(0, 1f, 0), new Color(1f, 0.15f, 0.1f), 25, 1f, 0.5f, 1f, -0.4f, unit.radius);
            unit.rig.Play("cast", 1.2f);
            yield return new WaitForSeconds(1.2f);
            busy = false;
        }

        /// <summary>Yerde uyarı dairesi, gecikme sonrası hasar.</summary>
        /// <param name="burn">0'dan büyükse vuruş yerinde bu kadar saniye yanan alev alanı kalır (GroundFire).</param>
        protected IEnumerator CircleStrike(Vector3 pos, float r, float delay, float dmg, Color c, bool waitHere = true, float burn = 0f)
        {
            delay *= TelegraphMul;   // acelesiz: uyarılar daha uzun
            Fx.Telegraph(pos, r, delay, new Color(c.r, c.g, c.b, 0.75f));
            if (waitHere) yield return new WaitForSeconds(delay);
            else { StartCoroutine(DelayedStrike(pos, r, delay, dmg, c, burn)); yield break; }
            Strike(pos, r, dmg, c, burn);
        }

        IEnumerator DelayedStrike(Vector3 pos, float r, float delay, float dmg, Color c, float burn)
        {
            yield return new WaitForSeconds(delay);
            if (!unit.Dead) Strike(pos, r, dmg, c, burn);
        }

        protected void Strike(Vector3 pos, float r, float dmg, Color c, float burn = 0f)
        {
            if (burn > 0f) GroundFire.Spawn(pos, r * 0.85f, burn, dmg * 0.25f, unit, c);
            Fx.Shockwave(pos, c, r, 0.4f);
            Fx.Burst(pos + Vector3.up * 0.3f, c, 25, 4.5f, 0.35f, 0.6f, 1f, true, r * 0.4f);
            AudioFX.Play("slam", 0.7f);
            CameraRig.I.Shake(0.15f, 0.2f);
            foreach (var u in Unit.InRadius(pos, r, Team.Player)) u.TakeDamage(dmg, unit);
        }

        protected IEnumerator SummonAdds(params Models.RatKind[] kinds)
        {
            busy = true;
            unit.rig.Play("cast", 1.2f);
            AudioFX.Play("roar", 0.9f, 0);
            yield return new WaitForSeconds(0.7f);
            for (int i = 0; i < kinds.Length; i++)
            {
                float a = i * Mathf.PI * 2 / kinds.Length + Random.value;
                var p = World.Resolve(unit.Pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4.5f, 0.4f);
                var e = Spawn(kinds[i], p, 180, transform.parent);
                e.alerted = true;
                Fx.Burst(p + Vector3.up * 0.5f, new Color(0.6f, 0.2f, 1f), 20, 3f, 0.3f, 0.6f, 0, true);
            }
            yield return new WaitForSeconds(0.5f);
            busy = false;
        }
    }

    // =====================================================================================
    /// <summary>Bölüm I boss'u: Captain Gnasher. Hücum, yer sarsma, asker çağırma.</summary>
    public class CaptainAI : BossAI
    {
        // ---- Denge (2.12 gece, ölümlü bot: en düşük can %77 → çok kolay): "Festering Wound"
        // Gnasher'ın her isabeti kahramana birikmeli kanama yükler (en çok 6 kat, kat başına 3 hasar/sn, 10 sn).
        // 10 sn isabet almazsa kanama söner: tanklamak yerine vur-kaç (WoW tank değişimi yerine tek oyuncu çözümü).
        Unit woundHooked; int woundStacks; float lastWound;
        void HookWound()
        {
            var t = Target;
            if (t == null || t == woundHooked) return;
            if (woundHooked != null) woundHooked.Damaged -= OnHeroDamaged;
            woundHooked = t; t.Damaged += OnHeroDamaged;
        }
        void OnHeroDamaged(float amt, Unit src)
        {
            if (src != unit || woundHooked == null || woundHooked.Dead) return;
            if (Time.time - lastWound > 10f) woundStacks = 0;
            lastWound = Time.time;
            woundStacks = Mathf.Min(6, woundStacks + 1);
            woundHooked.SetBurn(3f * woundStacks, 10f, unit);
            if (woundStacks >= 3) FloatingText.Show(woundHooked.Pos + Vector3.up * 2.4f, string.Format(Loc.T("Festering Wound x{0}"), woundStacks), new Color(0.75f, 1f, 0.3f), 0.9f);
            if (woundStacks == 5) UI.I?.RaidWarning(Loc.T("Festering Wound is stacking — get away from Gnasher!"), new Color(0.75f, 1f, 0.3f), 2.4f);
        }
        void OnDestroy() { if (woundHooked != null) woundHooked.Damaged -= OnHeroDamaged; }

        protected override void CheckPhases()
        {
            HookWound();
            if (phase == 0 && HpPct < 0.5f)
            {
                phase = 1; step = 0;
                onPhase?.Invoke(1); PhaseBanner(1);
                StartCoroutine(PhaseTalk(1, PlatformBarrage(Models.RatKind.Asker, Models.RatKind.Asker, Models.RatKind.Sapanci)));   // kullanıcı: kalkan yerine platform + mancınık yağmuru
            }
        }

        // Sabit sıra (oyuncu öğrenip karşılık verebilsin): Hücum → Yer Sarsma → Hücum → Üçlü Darbe ...
        // İkinci evrede (asker çağırdıktan sonra) sıra sıklaşır: Hücum → Üçlü Darbe → Yer Sarsma.
        protected override Line[] PhaseLines(int ph) => new[] {
            new Line("gnasher", "Lads! To me! Stick that kitty full of holes!"),
            new Line("hero", "More rats? I'll sweep you all out of Pawhaven!") };
        protected override Line[] EnrageLines() => new[] { new Line("gnasher", "MY TAIL! Nobody bites Gnasher's tail! Now you're finished!") };
        public override Line[] DefeatLines() => new[] {
            new Line("gnasher", "Ugh... the king... will make you pay for this... kitty..."),
            new Line("hero", "Tell him I'm coming for the Moonstone.") };

        // 0 Hücum, 1 Yer Sarsma, 2 Üçlü Darbe, 3 Zehir Şişesi Yağmuru (Gnasher'a özel)
        // 4 Yaran Savuruş (önden koni, heroic): arkasına/yanına geç
        static readonly int[] Rotation1 = { 0, 4, 1, 3, 0, 2 };
        static readonly int[] Rotation2 = { 0, 3, 4, 2, 1, 3 };
        int step;

        protected override IEnumerator UseSkill()
        {
            var rot = phase >= 1 ? Rotation2 : Rotation1;
            int s = rot[step++ % rot.Length];
            return s == 0 ? Charge() : s == 1 ? Slam() : s == 2 ? TripleSlam() : s == 4 ? CleavingSwipe() : PoisonBarrage();
        }

        IEnumerator CleavingSwipe()
        {
            yield return FrontalCone("Cleaving Swipe", 100f, 6.5f, 1.6f, 42f, new Color(1f, 0.35f, 0.15f));
        }

        /// <summary>
        /// Zehir Şişesi Yağmuru: kemerindeki iksirleri kahramanın olduğu yere ve önüne fırlatır (evre 2'de 5 şişe).
        /// Düştükleri yerde 6 saniye kalan zehir gölcükleri oluşur; içinde duran zehirlenir. Alan daralır, hareket şart.
        /// </summary>
        IEnumerator PoisonBarrage()
        {
            busy = true;
            var t = Target; if (t == null) { busy = false; yield break; }
            unit.FaceInstant(t.Pos - unit.Pos);
            AudioFX.Play("roar", 0.7f, 0);
            FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.6f), "Drink up, kitty!", KS.Hex("8dff5a"), 1.1f);
            int n = phase >= 1 ? 3 : 2;   // Kralın zehrinden zayıf: sersemletmez, az şişe, kısa gölcük
            for (int i = 0; i < n; i++)
            {
                t = Target; if (t == null) break;
                unit.rig.Play("attack", 0.6f);
                AudioFX.Play("swing", 0.6f);
                // İlk şişe tam üstüne, diğerleri gittiği yöne ve yanlara
                var lead = t.transform.forward.Flat() * (i == 0 ? 0f : 2.2f) + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f)) * (i == 0 ? 0f : 1f);
                var land = World.Resolve(t.Pos + lead, 0.3f);
                StartCoroutine(ThrowPoison(land));
                yield return new WaitForSeconds(0.35f);
            }
            yield return new WaitForSeconds(0.9f);
            busy = false;
        }

        IEnumerator ThrowPoison(Vector3 land)
        {
            var green = KS.Hex("7dff3a");
            Fx.Telegraph(land, 2.2f, 0.85f, new Color(green.r, green.g, green.b, 0.6f));
            var flask = KS.Node("ZehirIksiri", transform.parent, unit.Pos + Vector3.up * 2.4f);
            KS.Part(flask, KS.Sphere, Mat.Lit(green, 0.2f, 0.9f, green * 1.4f), Vector3.zero, Vector3.one * 0.32f);
            KS.Part(flask, KS.Cylinder, Mat.Lit(KS.Hex("c9d6c0"), 0.1f, 0.8f), new Vector3(0, 0.2f, 0), new Vector3(0.1f, 0.1f, 0.1f));
            var from = flask.position; float k = 0;
            while (k < 1f)
            {
                k += Time.deltaTime / 0.85f;
                flask.position = Vector3.Lerp(from, land, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 3.5f;
                flask.Rotate(500 * Time.deltaTime, 250 * Time.deltaTime, 0);
                yield return null;
            }
            Destroy(flask.gameObject);
            Fx.Burst(land + Vector3.up * 0.3f, green, 30, 4.5f, 0.3f, 0.8f, 1.5f, true, 0.3f);
            AudioFX.Play("slam", 0.45f);
            foreach (var u in Unit.InRadius(land, 1.6f, Team.Player)) u.TakeDamage(12, unit);
            PoisonPuddle.Spawn(land, 1.8f, 4f, 6f, unit);
        }

        IEnumerator Charge()
        {
            busy = true;
            var t = Target; if (t == null) { busy = false; yield break; }
            var start = unit.Pos;
            var dir = (t.Pos - start).Flat().normalized;
            float len = 11f;
            // Hücum hattını yerde göster
            for (float d = 1.5f; d <= len; d += 1.5f) Fx.Telegraph(start + dir * d, 1.1f, 1f, new Color(1f, 0.25f, 0.1f, 0.7f));
            unit.FaceInstant(dir);
            AudioFX.Play("roar", 0.8f, 0);
            yield return new WaitForSeconds(1f);
            var hit = new HashSet<Unit>();
            float tt = 0, dur = 0.45f;
            while (tt < dur)
            {
                tt += Time.deltaTime;
                transform.position = World.Resolve(unit.Pos + dir * len / dur * Time.deltaTime, unit.radius);
                unit.rig.speed01 = 1;
                foreach (var u in Unit.InRadius(unit.Pos, 1.4f, Team.Player))
                    if (hit.Add(u))
                    {
                        u.TakeDamage(38, unit);
                        u.transform.position = World.Resolve(u.Pos + Vector3.Cross(Vector3.up, dir) * 2f, u.radius);
                    }
                yield return null;
            }
            CameraRig.I.Shake(0.2f, 0.2f);
            yield return new WaitForSeconds(0.6f); // Hücumdan sonra yorulur: saldırma fırsatı
            busy = false;
        }

        IEnumerator Slam()
        {
            busy = true;
            unit.rig.Play("slam", 1.3f);
            yield return CircleStrike(unit.Pos, 4f, 1.1f, 42, new Color(1f, 0.55f, 0.2f));
            yield return new WaitForSeconds(0.3f);
            busy = false;
        }

        IEnumerator TripleSlam()
        {
            busy = true;
            for (int i = 0; i < 3; i++)
            {
                var t = Target; if (t == null) break;
                unit.FaceInstant(t.Pos - unit.Pos);
                unit.rig.Play("slam", 0.9f);
                yield return CircleStrike(t.Pos, 2.6f, 0.8f, 30, new Color(1f, 0.4f, 0.2f));
            }
            busy = false;
        }
    }

    /// <summary>Yerde kalan zehir gölcüğü: içinde duran oyuncu her yarım saniyede hasar alır, süre bitince kurur.</summary>
    public class PoisonPuddle : MonoBehaviour
    {
        float r, life, dps, tick, t;
        Unit src;
        Transform disc;

        public static void Spawn(Vector3 p, float r, float life, float dps, Unit src)
        {
            var go = new GameObject("ZehirGolcugu");
            go.transform.position = p;
            var pp = go.AddComponent<PoisonPuddle>();
            pp.r = r; pp.life = life; pp.dps = dps; pp.src = src;
            var green = KS.Hex("5bd11a");
            // Not: KS.Part / Fx.Loop yerel konum alır (eskiden dünya konumu veriliyordu → gölcük görüntüsü 2p'de çiziliyordu)
            // Yumuşak kenarlı, yarı saydam, parlayan zehir sıvısı (eskiden opak koyu silindir: "kara delik" gibi duruyordu)
            pp.disc = KS.Part(go.transform, MeshGen.Ground(r * 2.3f, r * 2.3f, 1), Mat.FxAlpha(new Color(0.12f, 0.3f, 0.04f, 0.75f), Tex.SoftDot()), Vector3.up * 0.04f, Vector3.one, shadows: false, name: "zehirSivi").transform;
            KS.Part(go.transform, MeshGen.Ground(r * 1.8f, r * 1.8f, 1), Mat.FxAdd(new Color(0.35f, 0.9f, 0.1f) * 0.55f, Tex.SoftDot()), Vector3.up * 0.05f, Vector3.one, shadows: false, name: "zehirParilti");
            Fx.Loop(go.transform, Vector3.up * 0.05f, new Color(0.6f, 0.95f, 0.35f, 0.8f), 6, 0.3f, 0.09f, 0.8f, -0.4f, r * 0.7f, true);   // kabarcıklar
            if (PackFx.SpawnTinted("poison_cloud", p + Vector3.up * 0.2f, 0.3f * r / 1.8f, life, KS.Hex("7dff3a"), go.transform, 0.35f, 0.16f) == null)
                Fx.Loop(go.transform, Vector3.up * 0.3f, new Color(0.35f, 0.6f, 0.2f, 0.3f), 4, 0.35f, 1.2f, 2.5f, -0.1f, r * 0.6f, false);   // zehir sisi
            // Yeşil zehir alevleri (yerde yanma)
            for (int i = 0; i < 2; i++)
            {
                var fp = p + new Vector3(Random.Range(-0.6f, 0.6f), 0, Random.Range(-0.6f, 0.6f)) * r;
                if (PackFx.SpawnTinted("ground_fire", fp, 0.38f, life, KS.Hex("6dff2a"), go.transform) == null)
                    Fx.Loop(go.transform, fp - p + Vector3.up * 0.1f, green, 16, 1.1f, 0.4f, 0.6f, -0.5f, 0.25f, true);
            }
        }

        void OnDestroy()
        {
            foreach (var mr in GetComponentsInChildren<MeshRenderer>()) if (mr.name.StartsWith("zehir")) Destroy(mr.sharedMaterial);
        }

        void Update()
        {
            t += Time.deltaTime; tick -= Time.deltaTime;
            float k = Mathf.Clamp01((life - t) / 0.8f);   // son 0.8 sn'de kurur
            if (disc) disc.localScale = Vector3.one * Mathf.Max(0.05f, k);
            if (t >= life) { Destroy(gameObject); return; }
            if (tick > 0) return;
            tick = 0.5f;
            foreach (var u in Unit.InRadius(transform.position, r * k, Team.Player))
            {
                u.TakeDamage(dps * 0.5f, src, false, false, true);
                FloatingText.Show(u.Pos + Vector3.up * 2.2f, "Poison!", new Color(0.5f, 1f, 0.3f), 0.7f);
            }
        }
    }

    /// <summary>
    /// Yerde yanan alev alanı: düşmanların yağdırdığı meteor/ateş/büyünün düştüğü yerde birkaç saniye yanar.
    /// Görsel: Cartoon FX alevleri boss'un rengine boyanır (Nyxmaw mor, Shadewing turuncu); paket yoksa kendi parçacıklarımız.
    /// İçinde duran oyuncu yarım saniyede bir yanık hasarı alır.
    /// </summary>
    public class GroundFire : MonoBehaviour
    {
        float r, life, dps, tick, t;
        Unit src; Light glow; float glowI; Transform scorch;
        public static int Alive;   // aynı anda çok fazla alan olmasın (performans)

        public static void Spawn(Vector3 p, float r, float life, float dps, Unit src, Color c)
        {
            if (Alive >= 24) life = Mathf.Min(life, 1.2f);
            var go = new GameObject("YananZemin");
            go.transform.position = p;
            var gf = go.AddComponent<GroundFire>();
            gf.r = r; gf.life = life; gf.dps = dps; gf.src = src;
            Alive++;
            // Kavrulmuş zemin: kenarı yumuşak, yarı saydam is lekesi + rengin hafif közü (eskiden opak siyah daire leke gibiydi)
            var soot = KS.Part(go.transform, MeshGen.Ground(r * 2.4f, r * 2.4f, 1), Mat.FxAlpha(new Color(0.03f, 0.02f, 0.03f, 0.55f), Tex.SoftDot()), Vector3.up * 0.04f, Vector3.one, shadows: false, name: "is");
            KS.Part(go.transform, MeshGen.Ground(r * 2f, r * 2f, 1), Mat.FxAdd(c * 0.35f, Tex.SoftDot()), Vector3.up * 0.05f, Vector3.one, shadows: false, name: "kor");
            gf.scorch = soot.transform;
            // Alevler: alan büyüklüğüne göre 3-6 ocak, daha iri; araya rengin kıvılcımları
            int n = Mathf.Clamp(Mathf.RoundToInt(r * 2.2f), 3, 6);
            Fx.Loop(go.transform, Vector3.up * 0.2f, Color.Lerp(c, Color.white, 0.35f), 14 * r, 2.6f, 0.09f, 1.1f, -0.9f, r * 0.7f, true);   // yükselen kıvılcımlar
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + Random.value;
                var fp = p + (i == 0 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * Random.Range(0.35f, 0.7f));
                float s = Random.Range(0.7f, 1.0f) * Mathf.Clamp(r / 2f, 0.6f, 1.3f);
                if (PackFx.SpawnTinted("ground_fire", fp, s, life, c, go.transform, 0.35f, 0.22f) == null)   // duman: kara dev sütun olmasın
                {
                    // Yedek: yükselen alev parçacıkları + kıvılcım
                    Fx.Loop(go.transform, fp - p + Vector3.up * 0.1f, c, 26, 1.4f, 0.55f, 0.7f, -0.6f, 0.35f, true);
                    Fx.Loop(go.transform, fp - p + Vector3.up * 0.4f, Color.Lerp(c, Color.white, 0.5f), 8, 2.2f, 0.12f, 0.9f, -0.8f, 0.3f, true);
                }
            }
            gf.glow = new GameObject("alevIsik").AddComponent<Light>();
            gf.glow.transform.SetParent(go.transform, false);
            gf.glow.transform.localPosition = Vector3.up * 1.2f;
            gf.glow.type = LightType.Point; gf.glow.color = c; gf.glow.range = r * 3f; gf.glowI = 2.2f; gf.glow.shadows = LightShadows.None;
        }

        void OnDestroy()
        {
            Alive--;
            foreach (var mr in GetComponentsInChildren<MeshRenderer>()) if (mr.name == "is" || mr.name == "kor") Destroy(mr.sharedMaterial);   // alan başına üretilen materyaller sızmasın
        }

        void Update()
        {
            t += Time.deltaTime; tick -= Time.deltaTime;
            float fade = Mathf.Clamp01((life - t) / 0.8f) * Mathf.Clamp01(t / 0.25f);
            if (glow) glow.intensity = glowI * fade * (0.85f + 0.15f * Mathf.Sin(t * 17f) * Mathf.Sin(t * 7.3f));
            if (t >= life + 1.5f) { Destroy(gameObject); return; }
            if (t >= life || tick > 0) return;
            tick = 0.5f;
            foreach (var u in Unit.InRadius(transform.position, r * 0.9f, Team.Player))
                u.TakeDamage(dps * 0.5f, src, false, false, true);
        }
    }

    // =====================================================================================
    /// <summary>Bölüm II boss'u: Bozulmuş Muhafız. Gnawrath'ın büyüsüyle canlanan dev taş kedi heykeli.</summary>
    public class GuardianAI : BossAI
    {
        protected override int Tier => 1;
        public static GuardianAI SpawnGuardian(Vector3 pos, Transform parent)
        {
            var go = new GameObject("Bozulmus_Muhafiz");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 180, 0);
            var u = go.AddComponent<Unit>();
            u.team = Team.Enemy;
            u.displayName = "Corrupted Guardian";
            u.maxHp = 1700; u.damage = 28; u.armor = 12; u.moveSpeed = 2.4f; u.attackRange = 2.6f; u.attackCooldown = 2f;
            u.radius = 1.15f * Models.BossGrow; u.isBoss = true; u.showHpBar = false; u.hpBarHeight = 4.3f * Models.BossGrow; u.attackRange = 2.6f * Models.BossGrow; u.aggroRange = 14f; u.xpReward = 400; u.goldReward = 90;
            var ai = go.AddComponent<GuardianAI>();
            ai.unit = u; ai.home = pos; ai.kind = Models.RatKind.Iri;
            // Özel model (Tripo → Tools/blender/auto_rig.py → Resources/Models/Guardian.fbx) varsa onu kullan
            var customRig = Models.Guardian(go.transform);
            if (customRig != null)
            {
                Fx.Loop(go.transform, new Vector3(0, 2.5f, 0), new Color(0.6f, 0.2f, 1f), 14, 0.7f, 0.45f, 1.3f, -0.3f, 1.4f);
                // Kullanıcı (2.12 gece): koddan pozlar tuhaftı → Mixamo klipleri (Mutant seti): ağır yürüyüş, pençe savuruşu,
                // sıçrayıp yere vuruş (Slam), kükreme (Cast), ölüm. Taş dev yavaş yürür, itilemez.
                u.moveSpeed = 1.6f; u.immovable = true; u.attackRange = 4.5f;
                u.Init(customRig, new Color(1f, 0.25f, 0.25f), 2.2f);
                u.Died += ai.OnDied;
                return ai;
            }
            var holder = KS.Node("dev", go.transform, Vector3.zero);
            holder.localScale = Vector3.one * 2.6f;
            var stone = Mat.Lit(Color.white, 0.05f, 0.25f, default, Tex.Stone(12, KS.Hex("6f6a7a"), KS.Hex("a49eb0")));
            var rig = Models.CatKnight(go.transform, new Models.CatOpts { overrideMat = stone, bow = false });
            var model = go.transform.Find("Model");
            if (model) { model.SetParent(holder, false); }
            rig.model = holder;
            // Mor parlayan gözler ve çatlaklar
            if (rig.head)
                foreach (var sx in new[] { -1f, 1f })
                    KS.Part(rig.head, KS.Sphere, Mat.Lit(KS.Hex("d38bff"), 0, 1, KS.Hex("9b30ff") * 4f), new Vector3(0.13f * sx, 0.285f, 0.27f), new Vector3(0.1f, 0.06f, 0.04f), shadows: false);
            Fx.Loop(go.transform, new Vector3(0, 2f, 0), new Color(0.6f, 0.2f, 1f), 12, 0.6f, 0.4f, 1.2f, -0.3f, 1.2f);
            u.Init(rig, new Color(1f, 0.25f, 0.25f), 2.2f);
            u.Died += ai.OnDied;
            return ai;
        }

        protected override float SkillInterval() => phase >= 1 ? 3.2f : 4.2f;

        protected override void CheckPhases()
        {
            if (phase == 0 && HpPct < 0.55f)
            {
                phase = 1;
                onPhase?.Invoke(1); PhaseBanner(1);
                pulseDamage = 6f; pulseGrow = 1.6f;   // kalkan açıkken saniyede bir tüm arenaya, gittikçe artan hasar: minyonları hızlı öldür
                StartCoroutine(PhaseTalk(1, Intermission(Models.RatKind.Sapanci, Models.RatKind.Buyucu, Models.RatKind.Asker)));
            }
        }

        protected override Line[] PhaseLines(int ph) => new[] {
            new Line("guardian", "INTRUDER... THE OATH... IS... BROKEN..."),
            new Line("aldric", "That is Gnawrath's magic speaking, not the guardian! Break the spell, Purrcival!") };
        protected override Line[] EnrageLines() => new[] { new Line("guardian", "PURGE... THE... UNWORTHY!") };
        public override Line[] DefeatLines() => new[] {
            new Line("guardian", "The light... returns... Guard it well... knight..."),
            new Line("aldric", "Rest now, old friend. Your watch is over.") };

        int skillCount;

        protected override IEnumerator UseSkill()
        {
            // Her dördüncü yetenek: ölümcül Yer Sarsıntısı (ikinci evrede her üçüncü)
            skillCount++;
            if (skillCount % (phase >= 1 ? 3 : 4) == 0) return Earthquake();
            if (skillCount % 5 == 3) return LunarEclipse();   // heroic: ay ışığı halkalarında dur
            // Sabit sıra (2.12 gece, "düzenli"): Kaya Fırlatma → Taş Dikenler → Tepinme
            int s = skillCount % 3;
            return s == 0 ? RockThrow() : s == 1 ? SpikeField() : Stomp();
        }

        /// <summary>
        /// Yer Sarsıntısı: Muhafız yumruklarını yere gömer, çevresinde büyük bir alan 5 saniye boyunca çatırdar.
        /// Süre bitince alanın içinde kalan herkes ölür (Ay Adımı'nın dokunulmazlığıyla son anda kurtulmak mümkün).
        /// </summary>
        IEnumerator Earthquake()
        {
            busy = true;
            const float R = 7.5f, Dur = 5f;
            var center = unit.Pos;
            var col = new Color(0.85f, 0.2f, 0.35f);
            unit.rig.Play("attack", 1.6f);   // iki yumruğunu yere gömer
            AudioFX.Play("roar", 1f, 0);
            UI.I?.Toast(Loc.T("EARTHQUAKE! Get away from the Guardian before the ground shatters!"));
            Fx.Telegraph(center, R, Dur, new Color(col.r, col.g, col.b, 0.8f));
            Fx.Shockwave(center, col, R, 0.6f);
            for (int s = 5; s >= 1; s--)
            {
                FloatingText.Show(center + Vector3.up * (unit.hpBarHeight + 0.8f), s.ToString(), col, 1.6f);
                CameraRig.I.Shake(0.08f + (5 - s) * 0.04f, 0.9f);
                Fx.Burst(center + Random.insideUnitSphere.Flat() * R * 0.8f, new Color(0.55f, 0.45f, 0.4f), 18, 3f, 0.4f, 0.7f, 1.5f, false, 0.6f);   // kırılan taş tozu
                AudioFX.Play("slam", 0.35f + (5 - s) * 0.1f);
                yield return new WaitForSeconds(Dur / 5f);
            }
            // Zemin parçalanır: alanın içinde kalan ölür
            unit.rig.Play("slam", 1.4f);
            Fx.Shockwave(center, col, R * 1.15f, 0.8f);
            Fx.Burst(center + Vector3.up * 0.5f, col, 80, 9f, 0.5f, 1.1f, 2f, true, R * 0.5f);
            Fx.Pillar(center, col, 10f, 1.5f, 1.5f);
            CameraRig.I.Shake(0.6f, 0.8f);
            AudioFX.Play("slam", 1f, 0);
            foreach (var u in Unit.InRadius(center, R, Team.Player))
                u.TakeDamage(u.maxHp * 10f, unit);
            yield return new WaitForSeconds(1.6f);   // ağır hareketin ardından yorulur: saldırı fırsatı
            busy = false;
        }

        /// <summary>Ay Tutulması: avlu kararır, üç ay ışığı halkası belirir; halka dışında kalan ağır hasar alır.</summary>
        IEnumerator LunarEclipse()
        {
            yield return SafeZones("Lunar Eclipse", phase >= 1 ? 2 : 3, 2.4f, 4f, 0.45f, new Color(0.45f, 0.15f, 0.75f), new Color(0.75f, 0.9f, 1f));
        }

        IEnumerator RockThrow()
        {
            busy = true;
            unit.rig.Play("cast", 1.2f);
            for (int i = 0; i < (phase >= 1 ? 5 : 3); i++)
            {
                yield return new WaitForSeconds(0.28f);
                var t = Target; if (t == null) break;
                unit.FaceInstant(t.Pos - unit.Pos);
                Projectile.Fire(unit, unit.Pos + Vector3.up * 3.5f, t, 10f, 24, new Color(0.55f, 0.5f, 0.6f), false);
                AudioFX.Play("swing", 0.6f);
            }
            yield return new WaitForSeconds(0.4f);
            busy = false;
        }

        IEnumerator SpikeField()
        {
            busy = true;
            unit.rig.Play("slam", 1.4f);
            var t = Target; if (t == null) { busy = false; yield break; }
            int n = phase >= 1 ? 8 : 5;
            for (int i = 0; i < n; i++)
            {
                var p = t.Pos + (i == 0 ? Vector3.zero : new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)));
                yield return CircleStrike(p, 1.7f, 1.2f, 34, new Color(0.7f, 0.3f, 1f), false);
                yield return new WaitForSeconds(0.08f);
            }
            yield return new WaitForSeconds(1.3f);
            busy = false;
        }

        IEnumerator Stomp()
        {
            busy = true;
            unit.rig.Play("slam", 1.2f * TelegraphMul / 0.6f);   // ayak, hasar anında yere iner (poz: %60'ta)
            yield return CircleStrike(unit.Pos, 5f, 1.2f, 50, new Color(0.7f, 0.3f, 1f));
            busy = false;
        }
    }

    // =====================================================================================
    /// <summary>Shadewing: Nyxmaw'ın muhafızı. Pençe dalışı, kanat fırtınası, ateş topları; yarı canda havalanıp ateş yağdırır.</summary>
    public class ShadewingAI : BossAI
    {
        protected override int Tier => 2;
        protected override Line[] PhaseLines(int ph) => new[] { new Line("shadewing", "You cannot reach the sky, oathbound knight! BURN!") };
        protected override Line[] EnrageLines() => new[] { new Line("shadewing", "My master will feast on your soul, Aldric!") };
        public override Line[] DefeatLines() => skipTier ? null : new[] { new Line("shadewing", "Nyxmaw... avenge... me...") };
        bool flew;

        public static ShadewingAI SpawnShadewing(Vector3 pos, Transform parent, Team hostileTo = Team.Player)
        {
            var go = new GameObject("Shadewing");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 180, 0);
            var u = go.AddComponent<Unit>();
            u.team = Team.Enemy;
            u.displayName = "Shadewing, Guardian of Nyxmaw";
            u.maxHp = 2600; u.damage = 30; u.armor = 10; u.moveSpeed = 3.6f; u.attackRange = 2.4f; u.attackCooldown = 1.5f;
            u.radius = 2.8f * Models.DragonGrow; u.isBoss = true; u.showHpBar = false; u.hpBarHeight = 10f * Models.DragonGrow; u.attackRange = 5.6f * Models.DragonGrow; u.aggroRange = 18f; u.xpReward = 600; u.goldReward = 120;
            var ai = go.AddComponent<ShadewingAI>();
            ai.unit = u; ai.home = pos; ai.kind = Models.RatKind.Iri; ai.leash = 60f;
            var rig = Models.Shadewing(go.transform);
            u.Init(rig, new Color(1f, 0.25f, 0.25f), 2.2f);
            u.Died += ai.OnDied;
            go.AddComponent<WingSpread>();   // uçarken kanat çırpar / süzülür
            u.turnMul = 1.8f;                 // keskin dönüş (ağır ve kayarak dönmesin)
            return ai;
        }

        protected override float SkillInterval() => phase >= 1 ? 3.2f : 4f;

        protected override void CheckPhases()
        {
            if (!flew && HpPct < 0.5f) { flew = true; phase = 1; onPhase?.Invoke(1); PhaseBanner(1); StartCoroutine(PhaseTalk(1, SkyFire())); }
        }

        // ---- Denge (2.12 gece, ölümlü bot: en düşük can %97): Yanan Aura + Gölge Alevi Küreleri
        float auraT;
        protected override void Update()
        {
            base.Update();
            if (unit.Dead || !alerted || !GameManager.CanControl) return;
            auraT -= Time.deltaTime;
            if (auraT > 0) return;
            auraT = 1f;
            foreach (var u in Unit.InRadius(unit.Pos, unit.radius + 4.5f, Team.Player))
                u.TakeDamage(3f, unit, false, true, true);   // dibinde durmak can yakar (yanık: tepki animasyonu yok)
        }

        protected override IEnumerator UseSkill()
        {
            // Kullanıcı (2.12 gece): dövüşler düzenli → sabit sıra (oyuncu öğrenip karşılık verir)
            // Alev Nefesi → Gölge Küreleri → Pençe Dalışı → Kavurucu Damga → Kanat Rüzgârı → Ateş Topları
            int s = swSkill++ % 6;
            return s == 0 ? FlameCone() : s == 1 ? ShadowflameOrbs() : s == 2 ? DiveClaw() : s == 3 ? SearingBrand() : s == 4 ? WingGust() : Fireballs();
        }
        int swSkill;

        IEnumerator FlameCone()
        {
            yield return FrontalCone("Flame Breath", 70f, 9f * Mathf.Max(0.8f, unit.radius / 1.15f), 1.8f, 48f, new Color(1f, 0.45f, 0.1f), "cast");
        }

        /// <summary>Gölge Alevi Küreleri: arenanın kenarından 3 küre çıkar, kahramanı yavaşça kovalar (9 sn); değerse patlar.</summary>
        IEnumerator ShadowflameOrbs()
        {
            busy = true;
            unit.rig.Play("cast", 1.2f); AudioFX.Play("roar", 0.8f, 0);
            UI.I?.RaidWarning(Loc.T("Shadowflame Orbs — keep moving!"), new Color(0.75f, 0.35f, 1f), 2.4f);
            var c = World.ArenaCenter ?? unit.Pos; float rr = World.ArenaCenter.HasValue ? World.ArenaRadius * 0.9f : 10f;
            for (int i = 0; i < (phase >= 1 ? 4 : 3); i++)
            {
                var p = c + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * rr;
                ChaserOrb.Spawn(p, unit, 2.4f, 9f, 45f, new Color(0.7f, 0.3f, 1f));
            }
            yield return new WaitForSeconds(1.2f);
            busy = false;
        }

        IEnumerator SearingBrand()
        {
            yield return MarkTarget("Searing Brand", 5f, 3f, 40f, new Color(1f, 0.4f, 0.1f), 12f, false);
        }

        IEnumerator DiveClaw()
        {
            busy = true;
            var t = Target; if (t == null) { busy = false; yield break; }
            var start = unit.Pos; var dir = (t.Pos - start).Flat().normalized; float len = 10f;
            for (float d = 1.5f; d <= len; d += 1.5f) Fx.Telegraph(start + dir * d, 1.3f, 0.9f, new Color(0.7f, 0.2f, 1f, 0.7f));
            unit.FaceInstant(dir); unit.rig.Play("attack", 1.2f); AudioFX.Play("roar", 0.8f, 0);
            yield return new WaitForSeconds(0.9f);
            var hit = new HashSet<Unit>(); float tt = 0, dur = 0.4f;
            while (tt < dur)
            {
                tt += Time.deltaTime;
                transform.position = World.Resolve(unit.Pos + dir * len / dur * Time.deltaTime, unit.radius);
                foreach (var u in Unit.InRadius(unit.Pos, 1.6f, Team.Player)) if (hit.Add(u)) u.TakeDamage(42, unit);
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
            busy = false;
        }

        IEnumerator WingGust()
        {
            busy = true;
            unit.rig.Play("cast", 1.2f);
            yield return CircleStrike(unit.Pos, 5f, 1f, 30, new Color(0.6f, 0.4f, 1f));
            foreach (var u in Unit.InRadius(unit.Pos, 6f, Team.Player))
                u.transform.position = World.Resolve(u.Pos + (u.Pos - unit.Pos).Flat().normalized * 3f, u.radius);
            busy = false;
        }

        IEnumerator Fireballs()
        {
            busy = true;
            unit.rig.Play("cast", 1.2f);
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.3f);
                var t = Target; if (t == null) break;
                unit.FaceInstant(t.Pos - unit.Pos);
                Projectile.Fire(unit, unit.Pos + Vector3.up * 3f, t, 10f, 26, new Color(1f, 0.45f, 0.15f), true);
                AudioFX.Play("magic", 0.6f);
            }
            yield return new WaitForSeconds(0.3f);
            busy = false;
        }

        /// <summary>Yarı canda gökyüzüne yükselir, arenaya ateş yağdırır, sonra yere çakılır.</summary>
        public IEnumerator SkyFire()
        {
            busy = true;
            unit.invulnerable = 5f;
            UI.I.Toast("Shadewing takes flight! Dodge the circles on the ground!");
            AudioFX.Play("roar", 1f, 0);
            var model = unit.rig.model; float t = 0;
            var wings = GetComponent<WingSpread>() ?? gameObject.AddComponent<WingSpread>();
            unit.rig.Play("cast", 3.2f);
            // Kanat çırparak yavaş yavaş havalanır (eskiden 0.8 sn'de fırlıyordu)
            if (model) yield return wings.Fly(model, Vector3.zero, Vector3.up * 8.5f, 3f, 5, true, true);
            for (int w = 0; w < 4; w++)
            {
                foreach (var p in Unit.All)
                    if (!p.Dead && p.team == Team.Player) StartCoroutine(CircleStrike(p.Pos, 2.2f, 1.1f, 34, new Color(1f, 0.4f, 0.1f), false, 3f));
                for (int k = 0; k < 4; k++)
                    StartCoroutine(CircleStrike(unit.Pos + new Vector3(Random.Range(-9f, 9f), 0, Random.Range(-9f, 9f)), 2f, 1.1f, 30, new Color(1f, 0.4f, 0.1f), false, 3f));
                yield return new WaitForSeconds(1.2f);
            }
            // İniş: çırparak alçalır, son metrede yere çakılır
            if (model) yield return wings.Fly(model, Vector3.up * 8.5f, Vector3.up * 1.2f, 1.6f, 2, true, false);
            t = 0;
            while (t < 0.15f) { t += Time.deltaTime; unit.rig.airY = 1.2f * (1 - t / 0.15f); yield return null; }
            unit.rig.airY = 0f;
            wings.forceFly = false;
            Strike(unit.Pos, 4f, 45, new Color(0.7f, 0.3f, 1f));
            unit.invulnerable = 0;
            unit.stunTime = 2.5f;   // Yere çakılınca sersemler: saldırı fırsatı
            busy = false;
        }
    }

    // =====================================================================================
    /// <summary>Final boss: Nyxmaw, the Eclipse Wyrm. Ay Taşı'nın karartılmış gücünden doğan gölge yılan-ejder.</summary>
    public class WyrmAI : BossAI
    {
        protected override int Tier => 4;
        protected override Line[] PhaseLines(int ph) => ph == 1
            ? new[] { new Line("nyxmaw", "Little cat... you carry his stench. Aldric's oath dies with you!"), new Line("aldric", "Not while I stand beside him, wyrm!") }
            : new[] { new Line("nyxmaw", "THE MOON IS MINE! KNEEL BEFORE THE ECLIPSE!") };
        protected override Line[] EnrageLines() => new[] { new Line("nyxmaw", "I WILL SWALLOW THE LIGHT ITSELF!") };
        /// <summary>size: 1 = Ara Bölüm'ün genç Nyxmaw'ı; final (Tutulma Ejderi) WoW baskın boss'u gibi dev (varsayılan 1.8).</summary>
        public float size = 1f;
        public static WyrmAI SpawnWyrm(Vector3 pos, Transform parent, float size = 2.2f)
        {
            var go = new GameObject("Nyxmaw_Eclipse_Wyrm");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 180, 0);
            var u = go.AddComponent<Unit>();
            u.team = Team.Enemy;
            u.displayName = "Nyxmaw, the Eclipse Wyrm";
            u.maxHp = 7000; u.damage = 40; u.armor = 14; u.moveSpeed = 2.2f * Mathf.Sqrt(size); u.attackRange = 3.6f * size * Models.DragonGrow; u.attackCooldown = 2.2f;
            u.radius = 1.8f * size * Models.DragonGrow; u.isBoss = true; u.showHpBar = false; u.hpBarHeight = 6f * size * Models.DragonGrow; u.aggroRange = 30f; u.xpReward = 1500; u.goldReward = 500;
            var ai = go.AddComponent<WyrmAI>();
            ai.unit = u; ai.home = pos; ai.kind = Models.RatKind.Kral; ai.leash = 999f; ai.size = size;
            var rig = Models.Wyrm(go.transform, size);
            u.Init(rig, new Color(1f, 0.25f, 0.25f), 3f * size);
            u.Died += ai.OnDied;
            go.AddComponent<WingSpread>();   // uçarken kanat çırpar / süzülür
            u.turnMul = 1.6f;                 // keskin dönüş
            return ai;
        }

        protected override float SkillInterval() => phase >= 2 ? 2.6f : phase == 1 ? 3.3f : 4f;

        protected override void CheckPhases()
        {
            if (phase == 0 && HpPct < 0.7f)
            {
                phase = 1;
                onPhase?.Invoke(1); PhaseBanner(1);
                StartCoroutine(PhaseTalk(1, Intermission(Models.RatKind.Iri, Models.RatKind.Asker, Models.RatKind.Buyucu, Models.RatKind.Sapanci)));
            }
            else if (phase == 1 && HpPct < 0.4f)
            {
                phase = 2;
                onPhase?.Invoke(2); PhaseBanner(2);
                StartCoroutine(PhaseTalk(2, Eclipse()));
            }
        }

        bool didInferno, didAirGale;

        /// <summary>
        /// Göksel Kanat Fırtınası: Nyxmaw kanat çırparak havalanır, havada asılı kalıp hedefin altına 3 kez
        /// kanat darbesi indirir (uyarı dairesi → şok dalgası, hasar ve geri savrulma), sonra sertçe yere iner.
        /// </summary>
        IEnumerator AirGale()
        {
            busy = true;
            var wings = GetComponent<WingSpread>() ?? gameObject.AddComponent<WingSpread>();
            var model = unit.rig != null ? unit.rig.model : null;
            float alt = 6.5f * Mathf.Sqrt(size);
            UI.I.Toast("Nyxmaw takes to the air! Dodge the wing blasts!");
            AudioFX.Play("roar", 1f, 0);
            if (model) yield return wings.Fly(model, Vector3.zero, Vector3.up * alt, 2.4f, 4, true, true);
            var c = new Color(0.75f, 0.6f, 1f, 0.6f);
            int blasts = phase >= 2 ? 4 : 3;
            for (int b = 0; b < blasts && !unit.Dead; b++)
            {
                var t = Target;
                var at = t != null ? t.Pos : unit.Pos + transform.forward * 6f;
                if (t != null) unit.FaceInstant(t.Pos - unit.Pos);
                float rad = 4.2f;
                Fx.Telegraph(at, rad, 1.1f, c);
                // Güçlü çırpış: kanatlar geniş açılır (havadaki çırpış evresi dışarıdan sürülür)
                for (float k = 0; k < 1f; k += Time.deltaTime / 1.1f) { wings.phase = 0.75f + k * 2f; yield return null; }
                wings.phase = -1f;
                CameraRig.I.Shake(0.4f, 0.45f);
                AudioFX.Play("spin", 1f, 0.1f); AudioFX.Play("slam", 0.7f, 0.1f);
                Fx.Shockwave(at, new Color(0.8f, 0.7f, 1f), rad * 2.2f, 0.5f);
                Fx.Burst(at + Vector3.up * 0.4f, new Color(0.85f, 0.8f, 0.95f, 0.65f), 26, 8f, 0.5f, 0.9f, 0.4f, false, 1.5f);
                foreach (var u in Unit.InRadius(at, rad, Team.Player))
                {
                    u.TakeDamage(phase >= 2 ? 20 : 15, unit);
                    var away = (u.Pos - at).Flat(); if (away.sqrMagnitude < 0.01f) away = (u.Pos - unit.Pos).Flat();
                    StartCoroutine(PushBack(u, away.normalized, 4f, 0.4f));
                }
                yield return new WaitForSeconds(0.45f);
            }
            if (model) yield return wings.Fly(model, Vector3.up * alt, Vector3.zero, 1.6f, 2, true, false);
            wings.forceFly = false;
            CameraRig.I.Shake(0.55f, 0.6f);
            Fx.Shockwave(unit.Pos, new Color(0.6f, 0.3f, 1f), 8f, 0.5f);
            AudioFX.Play("slam", 1f, 0);
            foreach (var u in Unit.InRadius(unit.Pos, 3.5f * Mathf.Sqrt(size), Team.Player)) u.TakeDamage(22, unit);
            yield return new WaitForSeconds(1.0f);   // iniş sonrası nefeslenir: saldırı fırsatı
            busy = false;
        }

        protected override IEnumerator UseSkill()
        {
            float r = Random.value;
            // Kullanıcı (2.12 akşam): savaş açılışı havadan — kalkar, kanat çırpar, havadan kanatla vurur, iner
            if (!didAirGale || (r > 0.9f && phase >= 1)) { didAirGale = true; return AirGale(); }
            // Faz 1'den itibaren: ortadaki mührün üstüne uçup dönerek alev püskürtür
            if (phase >= 1 && (!didInferno || r < 0.22f)) { didInferno = true; return InfernoSpin(); }
            nyxSkill++;
            if (phase >= 1 && nyxSkill % 6 == 3) return UmbralCollapse();   // heroic: gölge çöküşü, ışık halkalarına koş
            // Sabit sıra (2.12 gece, "düzenli"): Nefes → Kuyruk → Meteor → Kanat Fırtınası → Gölge Okları
            int s = nyxSkill % 5;
            return s == 0 ? Breath() : s == 1 ? TailSweep() : s == 2 ? Meteors() : s == 3 ? WingGale() : Bolts();
        }

        /// <summary>
        /// Kanat Fırtınası: Nyxmaw şahlanır, kanatlarını ardına kadar açar ve öne doğru 3 kez sert çırpar.
        /// Önündeki geniş alandaki herkes (kahraman ve Aldric) geriye savrulur, dizilişleri bozulur.
        /// </summary>
        IEnumerator WingGale()
        {
            busy = true;
            var t = Target;
            if (t != null) unit.FaceInstant(t.Pos - unit.Pos);
            var fwd = transform.forward.Flat().normalized;
            var wings = GetComponent<WingSpread>() ?? gameObject.AddComponent<WingSpread>();
            UI.I.Toast("Nyxmaw spreads its wings! Brace yourself!");
            AudioFX.Play("roar", 1f, 0);
            // Uyarı: önündeki geniş yay
            var c = new Color(0.75f, 0.6f, 1f, 0.55f);
            for (int i = -2; i <= 2; i++)
            {
                var d = Quaternion.Euler(0, i * 22f, 0) * fwd;
                Fx.Telegraph(unit.Pos + d * 7f, 3.2f, 1.3f, c);
                Fx.Telegraph(unit.Pos + d * 12f, 3.6f, 1.3f, c);
            }
            unit.rig.Play("cast", 2.4f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 1.1f) { wings.open = k; yield return null; }   // kanatlar açılır
            wings.open = 1f;
            int flaps = phase >= 2 ? 4 : 3;
            for (int f = 0; f < flaps; f++)
            {
                // Çırpış: kanatlar öne savrulur
                for (float k = 0; k < 1f; k += Time.deltaTime / 0.22f) { wings.flap = Mathf.Sin(k * Mathf.PI); yield return null; }
                wings.flap = 0;
                CameraRig.I.Shake(0.35f, 0.4f);
                AudioFX.Play("spin", 0.9f, 0.1f);
                Fx.Shockwave(unit.Pos + fwd * 3f, new Color(0.8f, 0.7f, 1f), 10f, 0.5f);
                for (int i = 0; i < 6; i++)
                    Fx.Burst(unit.Pos + fwd * Random.Range(3f, 13f) + new Vector3(Random.Range(-5f, 5f), 0.4f, Random.Range(-5f, 5f)), new Color(0.85f, 0.8f, 0.95f, 0.6f), 8, 7f, 0.4f, 0.7f, 0.5f, false);
                foreach (var u in Unit.InRadius(unit.Pos, 16f, Team.Player))
                {
                    var to = (u.Pos - unit.Pos).Flat();
                    if (Vector3.Dot(to.normalized, fwd) < 0.15f) continue;   // sadece önündekiler
                    u.TakeDamage(14, unit);
                    u.Stun(0.35f);
                    StartCoroutine(PushBack(u, (to.normalized * 0.6f + fwd * 0.4f).normalized, 4.5f, 0.45f));
                }
                yield return new WaitForSeconds(0.35f);
            }
            for (float k = 1; k > 0f; k -= Time.deltaTime / 0.6f) { wings.open = k; yield return null; }
            wings.open = 0;
            yield return new WaitForSeconds(0.6f);
            busy = false;
        }

        static IEnumerator PushBack(Unit u, Vector3 dir, float dist, float dur)
        {
            for (float k = 0; k < 1f && u != null && !u.Dead; k += Time.deltaTime / dur)
            {
                float step = dist * (1f - k) * 2f * Time.deltaTime / dur;   // başta hızlı, sonra yavaşlar
                u.transform.position = World.Resolve(u.Pos + dir * step, u.radius);
                yield return null;
            }
        }

        public IEnumerator Breath()
        {
            busy = true;
            var mouth = Models.FindDeep(transform, "Agiz") ?? Models.FindDeep(transform, "Head");
            yield return Skills.FlameBreath(unit, mouth, Team.Player, 4f, 12f * Mathf.Sqrt(size), 55f, phase >= 2 ? 11f : 8f, new Color(0.65f, 0.2f, 1f), phase >= 2 ? 32f : 22f);
            yield return new WaitForSeconds(0.6f); // Nefesten sonra yorulur: saldırı fırsatı
            busy = false;
        }

        /// <summary>
        /// Cehennem Girdabı: Nyxmaw kanat çırpıp arenanın ortasındaki mühre konar, şahlanır ve
        /// kendi etrafında dönerek alev püskürtür. Alevden kaçmak için onunla birlikte dönmek (alevin önünden kaçmak) gerekir.
        /// </summary>
        public IEnumerator InfernoSpin()
        {
            busy = true;
            UI.I.Toast("Nyxmaw takes the center of the seal! Run ahead of the flames!");
            AudioFX.Play("roar", 1f, 0);
            unit.rig.Play("cast", 1f);
            // Ortaya uçuş (kısa sıçrama)
            var from = unit.Pos; var to = home;
            Fx.Shockwave(from, new Color(0.6f, 0.2f, 1f), 5f, 0.4f);
            var wings = GetComponent<WingSpread>() ?? gameObject.AddComponent<WingSpread>();
            wings.forceFly = true;   // sıçrama boyunca kanat çırpar
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.6f)
            {
                wings.phase = t * 3f + 0.75f;
                var p = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t));
                p.y = Mathf.Sin(t * Mathf.PI) * 4f;
                transform.position = p;
                yield return null;
            }
            wings.phase = -1f; wings.forceFly = false;
            transform.position = new Vector3(to.x, 0, to.z);
            CameraRig.I.Shake(0.5f, 0.6f);
            Fx.Shockwave(to, new Color(1f, 0.4f, 0.1f), 9f, 0.6f);
            AudioFX.Play("slam", 1f, 0);
            foreach (var u in Unit.InRadius(to, 3.5f * Mathf.Sqrt(size), Team.Player)) u.TakeDamage(30, unit);
            yield return new WaitForSeconds(0.5f);
            // Dönerek alev: ~1.3 tur, faz 2'de daha hızlı ve uzun
            var mouth = Models.FindDeep(transform, "Agiz") ?? Models.FindDeep(transform, "Head");
            float spin = (Random.value < 0.5f ? 1 : -1) * (phase >= 2 ? 95f : 75f);
            yield return Skills.FlameBreath(unit, mouth, Team.Player, phase >= 2 ? 6.5f : 5.5f, 13f * Mathf.Sqrt(size), 38f, phase >= 2 ? 12f : 9f,
                new Color(1f, 0.45f, 0.12f), 0f, spin);
            yield return new WaitForSeconds(1.2f); // Yorulur: saldırı fırsatı
            busy = false;
        }

        int nyxSkill;
        IEnumerator UmbralCollapse()
        {
            yield return SafeZones("Umbral Collapse", 2, 2.8f * Mathf.Sqrt(size), 4.5f, 0.5f, new Color(0.35f, 0.05f, 0.6f), new Color(0.85f, 0.95f, 1f));
        }

        IEnumerator TailSweep()
        {
            busy = true;
            unit.rig.Play("spin", 1.6f);
            yield return CircleStrike(unit.Pos, 6.5f * Mathf.Sqrt(size), 1.3f, 55, new Color(0.5f, 0.1f, 0.9f));
            yield return new WaitForSeconds(0.4f);
            busy = false;
        }

        IEnumerator Meteors()
        {
            busy = true;
            unit.rig.Play("cast", 1.5f);
            AudioFX.Play("magic", 1f, 0);
            int n = phase >= 2 ? 14 : 9;
            foreach (var p in Unit.All)
                if (!p.Dead && p.team == Team.Player) StartCoroutine(CircleStrike(p.Pos, 2.2f, 1.4f, 40, new Color(0.42f, 0.12f, 1f), false, 4f));
            for (int i = 0; i < n; i++)
            {
                var c = unit.Pos + new Vector3(Random.Range(-14f, 14f), 0, Random.Range(-14f, 14f));
                StartCoroutine(CircleStrike(c, 2.2f, 1.4f + i * 0.08f, 40, new Color(0.42f, 0.12f, 1f), false, 4f));
            }
            yield return new WaitForSeconds(2.2f);
            busy = false;
        }

        IEnumerator Bolts()
        {
            busy = true;
            unit.rig.Play("cast", 1.4f);
            for (int i = 0; i < 6; i++)
            {
                yield return new WaitForSeconds(0.22f);
                var t = Target; if (t == null) break;
                Projectile.Fire(unit, unit.Pos + Vector3.up * 4f, t, 9f, 22, new Color(0.65f, 0.25f, 1f), true);
            }
            yield return new WaitForSeconds(0.4f);
            busy = false;
        }

        IEnumerator Eclipse()
        {
            busy = true;
            UI.I.Toast("ECLIPSE! The sky has gone dark. Unleash Aldric's Fury (R)!");
            AudioFX.Play("roar", 1f, 0);
            if (LevelBuilder.Sun) LevelBuilder.Sun.intensity *= 0.7f;
            RenderSettings.ambientSkyColor *= 0.8f;
            CameraRig.I.Shake(0.35f, 1.4f);
            unit.rig.Play("cast", 2f);
            yield return new WaitForSeconds(1f);
            yield return SummonAdds(Models.RatKind.Iri, Models.RatKind.Iri, Models.RatKind.Sapanci, Models.RatKind.Sapanci);
            busy = false;
        }
    }
}


namespace KediSovalye
{
    /// <summary>Ejderha kanat kemiklerini (WingLeft/WingRight) animasyonun üstüne açar ve öne çırpar.</summary>
    public class WingSpread : UnityEngine.MonoBehaviour
    {
        public float open, flap;
        /// <summary>true: yerdeyken de uçuş çırpışı (kalkış/iniş). phase >= 0: çırpış evresi dışarıdan sürülür (yükseliş çırpışa bağlı).</summary>
        public bool forceFly; public float phase = -1f;
        public float Bob => lastBob;
        UnityEngine.Transform l1, l2, r1, r2, model; Rig rig; UnityEngine.Light fill;
        float flyT, flyK, lastBob, prevStroke, sideL = 1f, sideR = -1f;
        static UnityEngine.Transform Bone(UnityEngine.Transform root, string a, string b) =>
            Models.FindDeep(root, a) ?? Models.FindDeep(root, "mixamorig:" + a) ?? Models.FindDeep(root, b) ?? Models.FindDeep(root, "mixamorig:" + b);
        void Start()
        {
            // İskelet kemikleri: WingLeft1 (omuz) / WingLeft2 (uç) — eski kod "WingLeft" arıyordu, hiç bulunamıyordu
            l1 = Bone(transform, "WingLeft1", "WingLeft"); l2 = Bone(transform, "WingLeft2", "WingLeft2");
            r1 = Bone(transform, "WingRight1", "WingRight"); r2 = Bone(transform, "WingRight2", "WingRight2");
            // Mixamo iskeletli ejder (Nyxmaw, Shadewing): ayrı kanat kemiği yok, zar el/kol kemiklerine bağlı → kollar çırpılır
            if (l1 == null && r1 == null)
            {
                l1 = Models.FindDeep(transform, "mixamorig:LeftArm"); l2 = Models.FindDeep(transform, "mixamorig:LeftForeArm");
                r1 = Models.FindDeep(transform, "mixamorig:RightArm"); r2 = Models.FindDeep(transform, "mixamorig:RightForeArm");
            }
            var u = GetComponent<Unit>(); if (u != null && u.rig != null) { model = u.rig.model; rig = u.rig; }
            // Yön: ön eksen etrafında + dönüş sağdaki (+X) kanadı kaldırır; kemiğin gerçek tarafına göre işaret seçilir
            if (l1) sideL = UnityEngine.Vector3.Dot(l1.position - transform.position, transform.right) >= 0f ? 1f : -1f;
            if (r1) sideR = UnityEngine.Vector3.Dot(r1.position - transform.position, transform.right) >= 0f ? 1f : -1f;
        }

        /// <summary>Kanadı dünya uzayında döndür: kaldırma = ejderin ön ekseni etrafında (sol/sağ ters), süpürme = yukarı ekseni etrafında.
        /// Kemiklerin yerel eksenlerinden bağımsız (Blender → Unity eksen farkı kanadı bükmesin).</summary>
        void Rot(UnityEngine.Transform b, float lift, float sweep, float side)
        {
            if (b == null) return;
            var fwd = transform.forward; var up = transform.up;
            b.rotation = UnityEngine.Quaternion.AngleAxis(lift * side, fwd) * UnityEngine.Quaternion.AngleAxis(sweep * side, up) * b.rotation;
        }

        /// <summary>
        /// Kanat çırparak kalkış / iniş: yükseklik her aşağı vuruşta artar, yukarı kaldırışta neredeyse durur
        /// (f(k) = k - sin(2πNk)/(2πN), hiç geri düşmez). Kalkıştan önce kısa çömelme + yerde toz.
        /// local: true ise mover modelin yerel konumu (birim yerde kalır, sadece görüntü yükselir).
        /// </summary>
        public System.Collections.IEnumerator Fly(UnityEngine.Transform mover, UnityEngine.Vector3 from, UnityEngine.Vector3 to, float dur, int beats, bool local, bool takeoff)
        {
            forceFly = true;
            var ground = transform.position;
            if (takeoff)
            {
                // Çömelme + kanatlar açılır (0.35 sn), ilk çırpış yerden toz kaldırır
                for (float k = 0; k < 1f; k += UnityEngine.Time.deltaTime / 0.35f)
                {
                    phase = 0.75f * k;   // kanatlar yukarı kalkar
                    Set(mover, from + UnityEngine.Vector3.down * 0.35f * UnityEngine.Mathf.Sin(k * UnityEngine.Mathf.PI), local);
                    yield return null;
                }
            }
            float twoPiN = 2f * UnityEngine.Mathf.PI * beats; int lastBeat = -1;
            for (float k = 0; k < 1f; k += UnityEngine.Time.deltaTime / dur)
            {
                float p = beats * k + 0.75f; phase = p;
                float f = k - UnityEngine.Mathf.Sin(twoPiN * k) / twoPiN;                // basamaklı, hep artan
                if (!takeoff) f = UnityEngine.Mathf.Lerp(f, k * k, 0.5f);                // iniş: sona doğru hızlanarak yere oturur
                var pos = UnityEngine.Vector3.Lerp(from, to, f);
                Set(mover, pos, local);
                int b = (int)(p + 0.25f);
                if (b != lastBeat)
                {
                    lastBeat = b;
                    // Aşağı vuruş: yerden toz halkası (alçaktayken) + hafif sarsıntı
                    float alt = (local ? pos.y : pos.y - ground.y);
                    if (alt < 4.5f) { Fx.Shockwave(ground, new UnityEngine.Color(0.7f, 0.65f, 0.6f, 0.6f), 4.5f - alt * 0.6f, 0.45f); Fx.Burst(ground + UnityEngine.Vector3.up * 0.2f, new UnityEngine.Color(0.6f, 0.55f, 0.5f, 0.55f), 14, 5f, 0.5f, 0.8f, -0.2f, false, 1.2f); }
                    AudioFX.Play("spin", 0.45f, 0.15f);
                    if (CameraRig.I) CameraRig.I.Shake(0.12f, 0.15f);
                }
                yield return null;
            }
            Set(mover, to, local);
            phase = -1f;
            if (!takeoff) forceFly = false;
        }

        void Set(UnityEngine.Transform mover, UnityEngine.Vector3 p, bool local)
        {
            if (mover == null) return;
            if (local && rig != null && mover == rig.model) rig.airY = p.y;   // Rig model konumunu her kare yazar: yükseklik ona verilir
            else if (local) mover.localPosition = p + UnityEngine.Vector3.up * lastBob;
            else mover.position = p;
        }

        void LateUpdate()
        {
            float dt = UnityEngine.Time.deltaTime;
            // Uçuş: yerden 1 m'den yüksekte kanatlar yukarı-aşağı çırpar; her 4 çırpışta bir kanatlar açık süzülür,
            // gövde aşağı vuruşta hafifçe yükselir (Shadewing gökyüzü ateşi, Nyxmaw uçuş evresi ve mühre sıçrama).
            float h = transform.position.y + (rig != null ? rig.airY : model ? model.localPosition.y - lastBob : 0f);
            bool air = forceFly || h > 1.0f;
            flyK = UnityEngine.Mathf.MoveTowards(flyK, air ? 1f : 0f, dt * (forceFly ? 5f : 2.5f));
            float bob = 0f;
            if (flyK > 0.001f)
            {
                flyT += dt;
                const float beat = 0.55f;                       // bir çırpış
                float cyc = flyT % (beat * 5f);                 // 4 çırpış + 1 süzülme
                if (phase >= 0f) cyc = (phase % 1f) * beat;     // kalkış/iniş: çırpış yükselişle eş zamanlı
                float stroke; bool glide = phase < 0f && cyc >= beat * 4f;
                stroke = glide ? 0.2f : UnityEngine.Mathf.Sin(cyc / beat * UnityEngine.Mathf.PI * 2f);   // +1 yukarı, -1 aşağı
                float lag = glide ? 0.2f : UnityEngine.Mathf.Sin(cyc / beat * UnityEngine.Mathf.PI * 2f - 0.9f);   // uç kemiği geriden gelir
                float amp = phase >= 0f ? 55f : 45f;              // kalkışta daha geniş, güçlü çırpış
                // Uçarken kanatlar önce yana-yukarı AÇILIR (taban poz), çırpış bunun etrafında salınır; kapalı kanatla süzülmesin
                float lift = (40f + amp * stroke) * flyK, tip = (18f + 26f * lag) * flyK;
                float sweep = (glide ? -30f : -24f + 14f * UnityEngine.Mathf.Cos(cyc / beat * UnityEngine.Mathf.PI * 2f)) * flyK;
                Rot(l1, lift, sweep, sideL); Rot(r1, lift, sweep, sideR);
                Rot(l2, tip, 0f, sideL); Rot(r2, tip, 0f, sideR);
                bob = (glide ? 0.08f : -0.25f * stroke) * flyK;
                prevStroke = stroke;
            }
            else flyT = 0f;
            if (rig != null)
            {
                rig.airBob = bob; lastBob = bob;
                // Mixamo iskeletli ejder (Shadewing): kanat kemiği yok, uçuşu "Fly" klibi oynar (gövde klipte zaten yatay)
                bool clipFly = rig.SetFlying(flyK > 0.5f);
                // Gövde: kalkışta hafif öne, süzülürken yatay uçuş duruşu (dikine "asansör" gibi yükselmesin)
                float wantPitch = clipFly ? 0f : flyK * (phase >= 0f ? 14f : 30f);
                rig.airPitch = UnityEngine.Mathf.Lerp(rig.airPitch, wantPitch, 1f - UnityEngine.Mathf.Exp(-dt * 3f));
                // Dolgu ışığı: karanlık ejder lav/gece arka planında kara siluet olmasın
                if (fill == null)
                {
                    fill = new UnityEngine.GameObject("ejderDolgu").AddComponent<UnityEngine.Light>();
                    fill.transform.SetParent(model != null ? model : transform, false);
                    fill.type = UnityEngine.LightType.Point; fill.shadows = UnityEngine.LightShadows.None;
                    fill.color = new UnityEngine.Color(1f, 0.82f, 0.7f);
                }
                var u0 = GetComponent<Unit>(); float hb = u0 != null ? u0.hpBarHeight : 4f;
                fill.transform.position = transform.position + UnityEngine.Vector3.up * (hb * 0.6f + rig.airY) + transform.forward * hb * 0.7f;
                fill.range = hb * 2.2f; fill.intensity = 1.1f + 1.4f * flyK;
            }
            else if (model) { model.localPosition += UnityEngine.Vector3.up * (bob - lastBob); lastBob = bob; }
            if (flyK > 0.5f || open <= 0.001f) return;
            // Yerde yetenek (Kanat Fırtınası): kanatlar yukarı-yana açılır, çırpışta öne savrulur
            Rot(l1, 45f * open, -35f * flap, sideL); Rot(r1, 45f * open, -35f * flap, sideR);
            Rot(l2, 15f * open, 0f, sideL); Rot(r2, 15f * open, 0f, sideR);
        }
    }

    /// <summary>Kahramanı kovalayan küre (Shadewing): yerde mor uyarı halkası taşır, değince patlar, süre bitince söner.</summary>
    public class ChaserOrb : MonoBehaviour
    {
        Unit src; float speed, life, dmg; Color col; Transform ring;
        public static ChaserOrb Spawn(Vector3 pos, Unit src, float speed, float life, float dmg, Color c)
        {
            var go = new GameObject("GolgeKuresi"); go.transform.position = pos + Vector3.up * 1.1f;
            var o = go.AddComponent<ChaserOrb>(); o.src = src; o.speed = speed; o.life = life; o.dmg = dmg; o.col = c;
            KS.Part(go.transform, KS.Sphere, Mat.Lit(c, 0, 1, c * 3f), Vector3.zero, Vector3.one * 0.8f, shadows: false);
            Fx.Loop(go.transform, Vector3.zero, c, 30, 0.5f, 0.4f, 0.6f, 0, 0.3f);
            var r = Fx.Telegraph(pos, 1.6f, life, new Color(c.r, c.g, c.b, 0.6f));
            if (r != null) o.ring = r.transform;
            Fx.Burst(pos + Vector3.up, c, 20, 3f, 0.3f, 0.6f, 0, true);
            return o;
        }
        void Update()
        {
            life -= Time.deltaTime;
            var t = Unit.Nearest(transform.position, Team.Player, 40f);
            if (life <= 0 || src == null || src.Dead || t == null) { Pop(false); return; }
            var to = (t.Pos - transform.position).Flat();
            transform.position += to.normalized * speed * Time.deltaTime;
            transform.position = new Vector3(transform.position.x, 1.1f + Mathf.Sin(Time.time * 4f) * 0.15f, transform.position.z);
            if (ring) ring.position = new Vector3(transform.position.x, ring.position.y, transform.position.z);
            if (to.magnitude < 1.4f) Pop(true);
        }
        void Pop(bool hit)
        {
            Fx.Burst(transform.position, col, hit ? 40 : 12, hit ? 5f : 2f, 0.3f, 0.6f, 0, true);
            if (hit)
            {
                AudioFX.Play("slam", 0.6f);
                foreach (var u in Unit.InRadius(transform.position.Flat(), 2.5f, Team.Player)) u.TakeDamage(dmg, src);
            }
            if (ring) Destroy(ring.gameObject);
            Destroy(gameObject);
        }
    }
}
