using System.Collections;
using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Rakip yapay zekâsı (şimdilik eşleşilen "oyuncu" budur; çok oyunculu gelince yerini ağdaki oyuncu alır).
    /// Oyuncuyla aynı yetenek ve kuralları kullanır; skill (0..1) puana göre: tepki hızı, yetenek isabeti.
    /// </summary>
    public class ArenaBrain
    {
        readonly ArenaFighter me;
        readonly float skill;
        float think;
        Vector3 holdDir;
        Vector3 lastKnown; float lastSeenT = -99f;
        float retreatUntil;
        int patrolIdx;
        float buffAt, prepStealthAt;

        public ArenaBrain(ArenaFighter f, float skill)
        {
            me = f; this.skill = Mathf.Clamp01(skill);
            buffAt = Random.Range(4f, 12f);
            prepStealthAt = Random.Range(6f, 14f);
        }

        float React => Mathf.Lerp(0.55f, 0.22f, skill);
        bool Roll(float p) => Random.value < p;

        public void OnHurt(Unit src)
        {
            if (me.foe != null && src == me.foe.unit) { lastKnown = src.Pos; lastSeenT = Time.time; }
            else if (src != null && src.team == Team.Neutral && me.target == null) { me.target = src; me.chase = true; }
        }

        public void Tick(float dt)
        {
            var m = me.match;
            if (m == null) return;
            me.wantDir = holdDir;
            think -= dt;
            if (think > 0f) return;
            think = React * Random.Range(0.8f, 1.2f);
            holdDir = Vector3.zero;

            if (!m.FightOn) { Prep(m); return; }
            var f = me.foe;
            if (f == null || f.unit.Dead) return;
            bool visible = !f.unit.stealthed;
            float d = KS.FlatDist(me.unit.Pos, f.unit.Pos);
            if (visible) { lastKnown = f.unit.Pos; lastSeenT = Time.time; }
            if (me.IsRogue) Rogue(m, f, visible, d); else Warrior(m, f, visible, d);
        }

        void Prep(ArenaMatch m)
        {
            float t = m.PrepElapsed;
            if (!me.classBuff && t > buffAt) me.ApplyClassBuff();
            if (me.IsRogue && !me.unit.stealthed && t > prepStealthAt) me.CastId("stealth");
            // Kapının önünde bekler
            var gate = me.homeHalf > 0 ? m.layout.gateNorth : m.layout.gateSouth;
            var spot = gate.transform.position + new Vector3(0, 0, me.homeHalf * 2.2f);
            if (KS.FlatDist(me.unit.Pos, spot) > 0.8f) me.moveTarget = spot;
        }

        // ------------------------------------------------------------------ Warrior
        void Warrior(ArenaMatch m, ArenaFighter f, bool visible, float d)
        {
            // Brute: rakip görünmüyorsa ya da uzaksa önce Brute'u kesmeye çalışır
            if (TryBrute(m, visible, d)) return;
            if (visible)
            {
                me.target = f.unit; me.chase = true; me.moveTarget = null;
                if (d >= 6f && d <= 25f && me.Ready("charge") && Roll(0.55f + 0.4f * skill)) { me.CastId("charge"); return; }
                if (d <= 3.8f)
                {
                    if (me.Ready("flame") && (f.unit.hp < f.unit.maxHp * 0.55f || me.unit.hp < me.unit.maxHp * 0.45f) && Roll(0.5f + 0.4f * skill)) { me.CastId("flame"); return; }
                    if (me.Ready("tempest") && d <= 3f && Roll(0.25f + 0.35f * skill)) { me.CastId("tempest"); return; }
                    if (me.Ready("onslaught") && (f.unit.stunTime > 0.3f || Roll(0.15f + 0.25f * skill))) { me.CastId("onslaught"); return; }
                    if (me.Ready("lionstrike") && Roll(0.6f + 0.3f * skill)) { me.CastId("lionstrike"); return; }
                }
                if (d <= ArenaFighter.ShoutRadius && me.Ready("shout") && me.shoutT <= 0f && Roll(0.12f)) me.CastId("shout");
                return;
            }
            // Rakip gizli: Nara ile ara. Gerçek konumu "sezgi" olarak kullanır (zorluk arttıkça daha isabetli)
            me.target = null;
            float real = KS.FlatDist(me.unit.Pos, f.unit.Pos);
            if (me.Ready("shout") && real <= ArenaFighter.ShoutRadius - 1f && Roll(0.25f + 0.5f * skill)) { me.CastId("shout"); return; }
            if (me.Ready("tempest") && real <= ArenaFighter.TempestRadius && Roll(0.3f * skill)) { me.CastId("tempest"); return; }
            // Son görülen yere git, sonra sütunlar arasında devriye
            if (Time.time - lastSeenT < 7f && KS.FlatDist(me.unit.Pos, lastKnown) > 2f) { me.moveTarget = lastKnown; return; }
            var pil = m.layout.pillars;
            if (pil.Count == 0) return;
            var goal = pil[patrolIdx % pil.Count] + (m.layout.center - pil[patrolIdx % pil.Count]).normalized * 3.5f;
            if (KS.FlatDist(me.unit.Pos, goal) < 2f) patrolIdx++;
            me.moveTarget = goal;
            // Sezgi: gizli rogue yakınsa ona doğru dön
            if (real < 7f && Roll(0.3f * skill)) me.moveTarget = f.unit.Pos;
        }

        // ------------------------------------------------------------------ Rogue
        void Rogue(ArenaMatch m, ArenaFighter f, bool visible, float d)
        {
            var u = me.unit;
            float hp = u.hp / u.maxHp;
            // Kaçış: canı azsa Ay Adımı ile uzaklaş, sütunun arkasına saklan, gizlen, toparlan
            if (!u.stealthed && hp < 0.35f && d < 7f && me.Ready("moonstep") && Time.time > retreatUntil)
            {
                me.moveStepDir = (u.Pos - f.unit.Pos).Flat().normalized;
                me.CastId("moonstep");
                retreatUntil = Time.time + 9f;
                return;
            }
            if (Time.time < retreatUntil || (u.stealthed && hp < 0.7f))
            {
                var hide = HideSpot(m, f.unit.Pos);
                me.target = null;
                if (!u.stealthed && !me.InCombat && !me.FoeSeesMe() && me.Ready("stealth")) { me.CastId("stealth"); return; }
                me.moveTarget = hide;
                if (!u.stealthed && d < 6f && Roll(0.12f)) me.Jump();   // WoW: kaçarken zıplar
                if (u.stealthed && hp >= 0.7f) retreatUntil = 0f;
                return;
            }
            if (TryBrute(m, true, d)) return;

            if (u.stealthed)
            {
                // Arkasından yaklaş: rakibin sırtının 1.4 m gerisi
                var behind = f.unit.Pos - f.transform.forward.Flat().normalized * 1.4f;
                bool isBehind = Vector3.Angle(f.transform.forward.Flat(), (u.Pos - f.unit.Pos).Flat()) > 110f;
                me.moveTarget = d > 4f || !isBehind ? (Vector3?)behind : null;
                if (d <= 2.6f && me.Ready("ambush") && (isBehind || skill < 0.5f || Roll(0.15f))) { me.CastId("ambush"); }
                return;
            }
            // Açıkta: dövüş
            if (!me.InCombat && !me.FoeSeesMe() && me.Ready("stealth")) { me.CastId("stealth"); return; }
            me.target = f.unit; me.chase = true; me.moveTarget = null;
            if (d <= 2.8f)
            {
                if (me.Ready("ambush") && Roll(0.5f + 0.4f * skill)) { me.CastId("ambush"); return; }
                if (me.Ready("fan") && me.resource >= 70f && Roll(0.25f + 0.3f * skill)) { me.CastId("fan"); return; }
                if (me.Ready("sinister") && Roll(0.7f + 0.3f * skill)) { me.CastId("sinister"); return; }
            }
            // Warrior Aslan Alevi/Saldırı hazırlarken (kilitliyken) yana çekil
            if (f.lockT > 1f && d < 4f && Roll(0.3f + 0.5f * skill))
            {
                me.target = null;
                holdDir = Vector3.Cross(Vector3.up, (f.unit.Pos - u.Pos).Flat().normalized) * (Roll(0.5f) ? 1f : -1f);
                me.wantDir = holdDir;
            }
        }

        /// <summary>Rakibe göre en uzak sütunun arka tarafı.</summary>
        Vector3 HideSpot(ArenaMatch m, Vector3 threat)
        {
            Vector3 best = m.layout.center; float bd = -1f;
            foreach (var p in m.layout.pillars)
            {
                float d = KS.FlatDist(p, threat);
                if (d > bd) { bd = d; best = p; }
            }
            var away = (best - threat).Flat().normalized;
            return World.Resolve(best + away * (m.layout.pillarR + 1.3f), me.unit.radius);
        }

        /// <summary>Bariyer kapalıyken: kendi yarısındaki minyon grubunu temizler (önce Brute: Brute'un Gücü için yarış).</summary>
        bool TryBrute(ArenaMatch m, bool foeVisible, float foeDist)
        {
            if (m.layout == null || m.layout.barrier == null || m.layout.barrier.IsOpen) return false;
            ArenaMinion best = null; float bd = 999f;
            foreach (var mi in m.Minions)
            {
                if (mi == null || mi.unit.Dead || mi.side != me.homeHalf) continue;
                float d = KS.FlatDist(me.unit.Pos, mi.unit.Pos) - (mi.brute && skill > 0.5f ? 4f : 0f);   // usta rakip önce Brute'a gider
                if (d < bd) { bd = d; best = mi; }
            }
            if (best == null) return false;
            if (me.unit.stealthed) me.BreakStealth(true);
            me.target = best.unit; me.chase = true; me.moveTarget = null;
            float dist = KS.FlatDist(me.unit.Pos, best.unit.Pos);
            int near = 0; foreach (var mi in m.Minions) if (mi != null && !mi.unit.Dead && KS.FlatDist(me.unit.Pos, mi.unit.Pos) < 3.5f) near++;
            if (me.IsRogue)
            {
                if (near >= 2 && me.Ready("fan")) me.CastId("fan");
                else if (dist < 2.8f && me.Ready("sinister")) me.CastId("sinister");
            }
            else
            {
                if (dist > 6f && me.Ready("charge") && Roll(0.5f)) me.CastId("charge");
                else if (near >= 3 && me.Ready("tempest")) me.CastId("tempest");
                else if (dist < 3.4f && me.Ready("lionstrike")) me.CastId("lionstrike");
            }
            return true;
        }
    }

    /// <summary>
    /// Arena minyonları (tarafsız): Brute (güçlü, yer sarsıntısı) ve küçük fare askerleri. Yakındaki görünür dövüşçüye saldırır,
    /// vurana döner, evinden fazla uzaklaşırsa geri dönüp iyileşir. Brute'u son vuran "Brute'un Gücü"nü kazanır.
    /// </summary>
    public class ArenaMinion : MonoBehaviour
    {
        public Unit unit;
        public bool brute;
        public ArenaMatch match;
        Vector3 home;
        Unit target;
        float atkT, slamCd = 6f, hitAt = -1f;
        bool slamming;
        public bool Active => match != null && match.FightOn && !unit.Dead;

        public int side;   // hangi yarının grubu (-1 güney, +1 kuzey)

        /// <summary>Minyon yan kapıdan (entry) girer, grubun toplandığı yere (home) yürür; o yarıdaki dövüşçüye saldırır.</summary>
        public static ArenaMinion Spawn(bool brute, Vector3 entry, Vector3 home, int side, Transform parent, ArenaMatch m)
        {
            var go = new GameObject(brute ? "Arena_Brute" : "Arena_Minyon");
            go.transform.SetParent(parent, true);
            go.transform.position = entry;
            go.transform.rotation = Quaternion.LookRotation((home - entry).Flat().normalized + Vector3.forward * 0.001f);
            var u = go.AddComponent<Unit>();
            u.team = Team.Neutral;
            u.displayName = brute ? "Moon-Mad Brute" : "Rat Raider";
            var mi = go.AddComponent<ArenaMinion>();
            mi.unit = u; mi.brute = brute; mi.match = m; mi.home = home; mi.side = side;
            var pos = entry;
            Rig rig;
            if (brute)
            {
                u.maxHp = 1100; u.armor = 8; u.damage = 45; u.attackRange = 2.2f; u.attackCooldown = 2f;
                u.moveSpeed = 3.4f; u.radius = 1.1f; u.hpBarHeight = 3.4f; u.isElite = true;
                rig = Models.Rat(go.transform, Models.RatKind.Iri);
                if (rig != null && rig.model != null) rig.model.localScale *= 1.8f;
            }
            else
            {
                u.maxHp = 300; u.armor = 3; u.damage = 16; u.attackRange = 1.5f; u.attackCooldown = 1.4f;
                u.moveSpeed = 3.8f; u.radius = 0.5f; u.hpBarHeight = 1.8f;
                rig = Models.Rat(go.transform, Models.RatKind.Asker);
            }
            u.critChance = 0f;
            u.Init(rig, new Color(1f, 0.85f, 0.3f), brute ? 1.6f : 0.9f);
            u.showHpBar = false;
            u.Damaged += mi.OnDamaged;
            u.Died += (dead, killer) => m.OnMinionKilled(mi, killer);
            Fx.Pillar(pos, brute ? new Color(0.75f, 0.45f, 1f) : new Color(0.6f, 1f, 0.5f), brute ? 9f : 5f, 1f, brute ? 2.6f : 1.3f);
            Fx.Shockwave(pos, new Color(0.75f, 0.6f, 1f), brute ? 4f : 2f, 0.5f);
            AudioFX.Play(brute ? "roar" : "summon", 0.7f, 0);
            return mi;
        }

        void OnDamaged(float dmg, Unit src)
        {
            if (src != null && src.GetComponent<ArenaFighter>() != null && !src.stealthed) target = src;
        }

        void Update()
        {
            if (unit == null || unit.Dead) return;
            float dt = Time.deltaTime;
            if (!Active || unit.stunTime > 0f || slamming) { unit.Move(Vector3.zero, dt); return; }
            if (atkT > 0) atkT -= dt;
            if (slamCd > 0) slamCd -= dt;
            if (hitAt >= 0f)
            {
                hitAt -= dt;
                if (hitAt < 0f && target != null && !target.Dead && KS.FlatDist(unit.Pos, target.Pos) <= unit.attackRange + target.radius + 0.6f)
                {
                    target.TakeDamage(unit.damage * Random.Range(0.9f, 1.1f), unit);
                    AudioFX.Play("hit", 0.5f);
                }
            }
            if (target != null && (target.Dead || target.stealthed || KS.FlatDist(target.Pos, home) > (brute ? 15f : 18f))) target = null;
            if (target == null)
            {
                float aggro = brute ? 8f : 11f;
                Unit best = null; float bd = aggro;
                bool walled = match.layout != null && match.layout.barrier != null && !match.layout.barrier.IsOpen;
                foreach (var f in ArenaFighter.All)
                {
                    if (f == null || f.unit.Dead || f.unit.stealthed) continue;
                    if (walled && match.layout.HalfOf(f.unit.Pos) != side) continue;   // bariyer kapalı: sadece kendi yarısındaki dövüşçü
                    float d = KS.FlatDist(unit.Pos, f.unit.Pos);
                    if (d < bd) { bd = d; best = f.unit; }
                }
                target = best;
            }
            if (target == null)
            {
                // Eve dön ve iyileş (WC3 kampı)
                if (KS.FlatDist(unit.Pos, home) > 0.8f) unit.MoveTo(home, 0.5f, dt, 1.3f);
                else unit.Move(Vector3.zero, dt);
                unit.hp = Mathf.Min(unit.maxHp, unit.hp + unit.maxHp * 0.1f * dt);
                return;
            }
            float dist = KS.FlatDist(unit.Pos, target.Pos);
            if (brute && slamCd <= 0f && dist < 4f) { StartCoroutine(Slam()); return; }
            float reach = unit.attackRange + target.radius;
            if (dist > reach) { unit.MoveTo(target.Pos, Unit.MeleeStop(unit, target), dt); return; }
            unit.Move(Vector3.zero, dt);
            unit.Face(target.Pos - unit.Pos, dt, 10f);
            if (atkT <= 0f)
            {
                atkT = unit.attackCooldown;
                unit.rig?.Play("attack", 0.7f);
                hitAt = 0.35f;
            }
        }

        /// <summary>Brute yer sarsıntısı: 1.3 sn uyarı dairesi, içindeki herkes hasar + kısa sersemleme.</summary>
        IEnumerator Slam()
        {
            slamming = true; slamCd = 9f;
            var c = unit.Pos;
            unit.rig?.Play("cast", 1.4f);
            AudioFX.Play("roar", 0.6f, 0);
            Fx.Telegraph(c, 4f, 1.3f, new Color(1f, 0.35f, 0.2f));
            yield return new WaitForSeconds(1.3f);
            slamming = false;
            if (unit.Dead) yield break;
            unit.rig?.Play("slam", 0.8f);
            Fx.Shockwave(c, new Color(1f, 0.6f, 0.3f), 4f, 0.45f);
            Fx.Burst(c + Vector3.up * 0.3f, new Color(0.7f, 0.6f, 0.5f), 40, 5f, 0.4f, 0.8f, 1f, false, 1.5f);
            CameraRig.I?.Shake(0.3f, 0.35f);
            AudioFX.Play("slam", 0.9f, 0);
            foreach (var f in ArenaFighter.All)
                if (f != null && !f.unit.Dead && KS.FlatDist(f.unit.Pos, c) <= 4f + f.unit.radius)
                { f.unit.TakeDamage(unit.damage * 1.6f, unit); f.unit.Stun(0.8f); }
        }
    }
}
