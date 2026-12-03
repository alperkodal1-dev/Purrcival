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
        float retreatUntil, hiddenSince = -1f;
        bool holdKeep;
        public string state = "";   // bot teşhisi: son karar            // holdDir yönünde yürürken yüz rakipte kalsın (WoW strafe: rakibin etrafında dönme)
        float dustComboUntil;     // Ay Tozu → arkaya geç → Moon Execution açılışı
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
            if (holdDir.sqrMagnitude > 0.01f && holdKeep) { me.wantKeepFacing = true; me.wantMul = 0.85f; }
            think -= dt;
            if (think > 0f) return;
            think = React * Random.Range(0.8f, 1.2f);
            holdDir = Vector3.zero; holdKeep = false;

            if (!m.FightOn) { state = "prep"; Prep(m); return; }
            if (me.castingSpell) { state = "casting"; holdDir = Vector3.zero; me.wantDir = Vector3.zero; return; }   // büyü/nişan sürerken kıpırdama (yoksa bozulur)
            var f = me.foe;
            if (f == null || f.unit.Dead) { state = "nofoe"; return; }
            bool visible = me.CanSee(f.unit);
            float d = KS.FlatDist(me.unit.Pos, f.unit.Pos);
            if (visible) { lastKnown = f.unit.Pos; lastSeenT = Time.time; }
            // Moon Sight küresi yakındaysa (rakip gizliyse ya da çok yakında değilse) önce onu al
            foreach (var orb in ArenaMoonSight.All)
            {
                if (orb == null) continue;
                float od = KS.FlatDist(me.unit.Pos, orb.transform.position);
                if (od < 14f && me.sightT <= 0f && (!visible || d > 8f) && me.lockT <= 0f) { state = "orb"; me.target = null; me.moveTarget = orb.transform.position; return; }
            }
            // Herkes: rakip büyü yapıyorsa (uzun döküm) kes ya da görüşü kır — profesyonel oyuncu refleksi
            // Kapılar açıldıysa odada oyalanma (kamp yok): önce dışarı
            var exitP = m.layout.RoomExit(me.unit.Pos);
            if (exitP.HasValue && m.FightOn) { state = "exitRoom"; me.target = null; me.moveTarget = exitP.Value; return; }
            if (CounterCast(m, f, visible, d)) { state = "counter"; return; }
            state = me.champ + (visible ? " vis" : " hid") + " d=" + d.ToString("0");
            switch (me.champ)
            {
                case Champion.Rogue: Rogue(m, f, visible, d); break;
                case Champion.Warrior: Warrior(m, f, visible, d); break;
                case Champion.Hunter: Hunter(m, f, visible, d); break;
                default: Warlock(m, f, visible, d); break;
            }
        }

        void Prep(ArenaMatch m)
        {
            float t = m.PrepElapsed;
            if (!me.classBuff && t > buffAt) me.ApplyClassBuff();
            if (me.IsRogue && !me.unit.stealthed && t > prepStealthAt) me.CastId("stealth");
            // Warlock: kapılar açılmadan hemen önce Bone Ward (WoW'da kapı önü kalkan)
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
            // Donmuş / yavaşlamış ve rakip uzakta (menzilli kite): Tempest kök ve korkuyu kırar, bağışıklık verir
            if ((me.rootT > 0.6f || (me.slowT > 1f && me.slowPct >= 0.5f)) && d > 6f && me.Ready("tempest") && Roll(0.4f + 0.5f * skill)) { me.CastId("tempest"); return; }
            if (visible)
            {
                me.target = f.unit; me.chase = true; me.moveTarget = null;
                // WoW warrior: Charge yalnız rakip uzaklaşınca (yakındayken boşa harcanmaz) — kaçan rogue'u yakalar
                if (d >= 8f && d <= 19f && me.Ready("charge") && Roll(0.6f + 0.35f * skill)) { me.CastId("charge"); return; }
                // Kovalarken ara sıra zıplar (WoW oyuncu alışkanlığı)
                if (d > 4f && d < 12f && Roll(0.03f)) me.Jump();
                if (d <= 3.8f)
                {
                    bool stunned = f.unit.stunTime > 0.2f;
                    // Sersemlemiş rakip: önce Lion Strike (büyük vuruş), sonra Onslaught serisi — hücum kombosu
                    if (stunned && me.Ready("lionstrike")) { me.CastId("lionstrike"); return; }
                    if (stunned && me.Ready("onslaught")) { me.CastId("onslaught"); return; }
                    // İnfaz: rakip %35 altında → Lion's Flame
                    if (me.Ready("flame") && (f.unit.hp < f.unit.maxHp * 0.4f || me.unit.hp < me.unit.maxHp * 0.4f) && Roll(0.55f + 0.4f * skill)) { me.CastId("flame"); return; }
                    // Savunma: rogue yapışık ve can yarının altında → Tempest (Ay Tozu'na bağışık, rogue'u uzaklaştırır)
                    if (me.Ready("tempest") && d <= 3f && (me.unit.hp < me.unit.maxHp * 0.6f || f.dustT > 0f) && Roll(0.3f + 0.4f * skill)) { me.CastId("tempest"); return; }
                    if (me.Ready("lionstrike") && Roll(0.6f + 0.3f * skill)) { me.CastId("lionstrike"); return; }
                    if (me.Ready("onslaught") && Roll(0.12f + 0.2f * skill)) { me.CastId("onslaught"); return; }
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
            // Donmuşsa Ay Adımı kökü kırar (menzilli rakibe yetiş)
            if (me.rootT > 0.5f && d > 4f && me.Ready("moonstep") && Roll(0.5f + 0.4f * skill)) { me.moveStepDir = (f.unit.Pos - u.Pos).Flat().normalized; me.CastId("moonstep"); return; }
            // Kaçınma (WoW): warrior ağır seri (Onslaught) / Tempest / Alev başlattıysa Ay Adımı ile yana-geriye yuvarlan
            if (!u.stealthed && visible && d < 5f && me.Ready("moonstep") && (f.curTag == "onslaught" || f.curTag == "flame" || f.tempestT > 0f) && Roll(0.35f + 0.55f * skill))
            {
                var away = (u.Pos - f.unit.Pos).Flat().normalized;
                me.moveStepDir = (away + Vector3.Cross(Vector3.up, away) * (Roll(0.5f) ? 0.7f : -0.7f)).normalized;
                me.CastId("moonstep");
                return;
            }
            // Ay Tozu: warrior saldırı/hücum hazırlarken ya da can azken (Ay Adımı bekliyorsa) kör et → kaç, gizlen
            if (!u.stealthed && visible && d < 9f && me.Ready("dust") && f.tempestT <= 0f &&
                ((hp < 0.4f && !me.Ready("moonstep")) || (f.lockT > 1f && d < 5f && Roll(0.3f + 0.5f * skill))))
            {
                me.CastId("dust");
                if (hp < 0.6f) retreatUntil = Time.time + 9f;
                return;
            }
            // Kaçış: canı azsa Ay Adımı ile uzaklaş, sütunun arkasına saklan, gizlen, toparlan
            if (!u.stealthed && hp < 0.28f && d < 7f && me.Ready("moonstep") && Time.time > retreatUntil)
            {
                me.moveStepDir = (u.Pos - f.unit.Pos).Flat().normalized;
                me.CastId("moonstep");
                retreatUntil = Time.time + 9f;
                return;
            }
            // Gizlenip toparlanma kısa sürer (WoW: rogue gizlenip açılışla geri döner; sonsuza dek saklanmaz)
            if (u.stealthed) { if (hiddenSince < 0f) hiddenSince = Time.time; } else hiddenSince = -1f;
            bool hideMore = u.stealthed && hp < 0.5f && Time.time - hiddenSince < Mathf.Lerp(9f, 5f, skill);
            if (Time.time < retreatUntil || hideMore)
            {
                var hide = HideSpot(m, f.unit.Pos);
                me.target = null;
                if (!u.stealthed && !me.InCombat && !me.FoeSeesMe() && me.Ready("stealth")) { me.CastId("stealth"); return; }
                me.moveTarget = hide;
                if (!u.stealthed && d < 6f && Roll(0.12f)) me.Jump();   // WoW: kaçarken zıplar
                if (u.stealthed && (hp >= 0.7f || !hideMore)) retreatUntil = 0f;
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
            bool behindNow = Vector3.Angle(f.transform.forward.Flat(), (u.Pos - f.unit.Pos).Flat()) > 110f;
            // Ay Tozu kombosu (WoW Gouge → arkaya geç → açılış): rakip kör, rogue vurmadan arkasına geçer, toz bitmeden infaz
            if (Time.time < dustComboUntil && f.dustT > 0f)
            {
                me.target = null;
                var back = f.unit.Pos - f.transform.forward.Flat().normalized * 1.5f;
                if (!behindNow || KS.FlatDist(u.Pos, back) > 0.8f) { me.moveTarget = back; return; }
                me.moveTarget = null; me.target = f.unit;
                if (me.Ready("ambush")) { me.CastId("ambush"); dustComboUntil = 0f; return; }
                if (me.Ready("sinister")) { me.CastId("sinister"); dustComboUntil = 0f; return; }
                return;
            }
            if (!u.stealthed && visible && d < 3.5f && me.Ready("dust") && me.Ready("ambush") && me.resource >= 88f && f.unit.stunTime <= 0f
                && f.tempestT <= 0f && f.unit.hp > f.unit.maxHp * 0.3f && Roll(0.2f + 0.4f * skill))
            {
                me.CastId("dust");
                dustComboUntil = Time.time + 2.6f;
                return;
            }
            me.target = f.unit; me.chase = true; me.moveTarget = null;
            // WoW rogue: yakın dövüşte rakibin etrafında dön, sırtına geç (yüz hep rakipte, yana koşu) — warrior yavaş döner
            if (d <= 3.4f && !behindNow && Roll(0.5f + 0.4f * skill))
            {
                var rel = (u.Pos - f.unit.Pos).Flat().normalized;
                var tan = Vector3.Cross(Vector3.up, rel);
                var backDir = -f.transform.forward.Flat().normalized;
                float s1 = Vector3.Angle(rel + tan * 0.4f, backDir), s2 = Vector3.Angle(rel - tan * 0.4f, backDir);
                holdDir = ((s1 < s2 ? tan : -tan) - rel * (d > 2.4f ? 0.35f : 0f)).normalized;
                holdKeep = true;
                me.wantDir = holdDir; me.wantKeepFacing = true; me.wantMul = 0.85f;
            }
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

        // ------------------------------------------------------------------ Büyüye karşılık (kesme / görüş kırma)
        bool CounterCast(ArenaMatch m, ArenaFighter f, bool visible, float d)
        {
            if (!f.castingSpell || me.unit.stealthed && !me.IsRogue) return false;
            float react = Mathf.Lerp(0.25f, 0.85f, skill);
            if (!Roll(react)) return false;
            // Kesme: Rogue Ay Tozu (sersemletme büyüyü bozar), Warrior Charge (sersemletir)
            if (me.IsRogue && d < 10f && me.Ready("dust") && f.tempestT <= 0f) { me.CastId("dust"); return true; }
            if (me.IsWarrior && d >= 6f && d <= 19f && me.Ready("charge")) { me.CastId("charge"); return true; }
            // Görüş kırma: yakında siper varsa arkasına geç (Shadow Bolt / Aimed Shot / Fear boşa gider)
            var pil = m.layout.pillars; Vector3 best = Vector3.zero; float bd = 9f;
            for (int i = 0; i < pil.Count; i++)
            {
                float pd = KS.FlatDist(me.unit.Pos, pil[i]);
                if (pd < bd) { bd = pd; best = pil[i]; }
            }
            if (bd < 8.5f)
            {
                var away = (best - f.unit.Pos).Flat().normalized;
                float r = m.layout.pillarRadii.Count > 0 ? 2f : m.layout.pillarR;
                me.target = null; me.moveTarget = World.Resolve(best + away * (r + 1.6f), me.unit.radius);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ Hunter (Captain Gnasher)
        float kiteUntil;
        void Hunter(ArenaMatch m, ArenaFighter f, bool visible, float d)
        {
            var u = me.unit; float hp = u.hp / u.maxHp;
            if (TryBrute(m, visible, d)) return;
            if (!visible)
            {
                // Gizli rogue: son görüldüğü yere Flare
                float real = KS.FlatDist(u.Pos, f.unit.Pos);
                if (f.unit.stealthed && real < 16f && me.Ready("flare") && Roll(0.35f + 0.5f * skill)) { me.target = null; me.CastId("flare"); return; }
                me.target = null;
                if (Time.time - lastSeenT < 6f) me.moveTarget = lastKnown; else Patrol(m);
                return;
            }
            me.target = f.unit; me.chase = true; me.moveTarget = null;
            bool foeMelee = f.IsRogue || f.IsWarrior;
            bool foeLocked = f.rootT > 0.5f || f.fearT > 0.5f || f.unit.stunTime > 0.4f;
            // Yakın: kaç (Rat Leap), donmuşsa uzaklaş
            if (foeMelee && d < 4.5f)
            {
                if (me.Ready("net") && f.tempestT <= 0f && f.rootT <= 0f) { me.CastId("net"); kiteUntil = Time.time + 1.2f; return; }
                if (me.Ready("disengage")) { me.CastId("disengage"); kiteUntil = Time.time + 0.8f; return; }
            }
            if (foeMelee && d < 10f && me.Ready("concussive") && f.slowT <= 0f && f.rootT <= 0f && f.tempestT <= 0f) { me.CastId("concussive"); kiteUntil = Time.time + 1f; return; }
            if (foeMelee && d < 7f && me.Ready("net") && f.rootT <= 0f && f.tempestT <= 0f && Roll(0.5f + 0.4f * skill)) { me.CastId("net"); kiteUntil = Time.time + 1.5f; return; }
            // Kite: yavaşlamış/donmuş rakipten uzaklaş, sonra dön ve ateş et
            if (foeMelee && Time.time < kiteUntil && d < 12f && (f.slowT > 0f || f.rootT > 0f || f.fearT > 0f || d < 6f))
            {
                var away = (u.Pos - f.unit.Pos).Flat().normalized;
                var c = m.layout.center; if (KS.FlatDist(u.Pos, c) > m.layout.ringR - 5f) away = (away + (c - u.Pos).Flat().normalized * 0.9f).normalized;   // duvara sıkışma
                holdDir = away; me.wantDir = away;
                if (me.Ready("powder") && Roll(0.4f)) me.CastId("powder");   // kaçarken anlık atış
                if (Roll(0.05f)) me.Jump();
                return;
            }
            // (Eskiden yavaşlatılmamış rakipten de kaçıyordu: atış yapamıyordu. Kite yalnız CC sonrası.)
            // Hasar: rakip kilitliyken ya da uzakken Aimed Shot, Powder Shot hazırsa
            if (d >= ArenaFighter.HunterMinRange)
            {
                if (me.Ready("aimed") && (foeLocked || d > 14f || !foeMelee) && Roll(0.6f + 0.35f * skill)) { me.CastId("aimed"); return; }
                if (me.Ready("powder") && Roll(0.5f + 0.4f * skill)) { me.CastId("powder"); return; }
                if (!foeMelee && me.Ready("concussive") && Roll(0.3f)) { me.CastId("concussive"); return; }
            }
            if (f.unit.stealthed && me.Ready("flare")) me.CastId("flare");
        }

        // ------------------------------------------------------------------ Warlock (King Gnawrath)
        void Warlock(ArenaMatch m, ArenaFighter f, bool visible, float d)
        {
            var u = me.unit; float hp = u.hp / u.maxHp;
            if (TryBrute(m, visible, d)) return;
            // Kalkan: rakip yaklaşırken ya da can düşerken; rogue görünmüyorsa önceden
            if (me.Ready("ward") && u.absorb <= 0f && (hp < 0.75f || (visible && d < 9f) || (!visible && f.IsRogue && Roll(0.2f)))) { me.CastId("ward"); return; }
            if (!visible)
            {
                me.target = null;
                if (Time.time - lastSeenT < 6f) me.moveTarget = lastKnown; else Patrol(m);
                return;
            }
            me.target = f.unit; me.chase = true; me.moveTarget = null;
            bool foeMelee = f.IsRogue || f.IsWarrior;
            bool foeLocked = f.rootT > 0.5f || f.fearT > 1.2f || f.unit.stunTime > 0.8f;
            // Yakın melee: korku → uzaklaş; korku yoksa yeraltına kaç
            if (foeMelee && d < 5.5f)
            {
                if (me.Ready("fear") && f.tempestT <= 0f && Roll(0.55f + 0.4f * skill)) { me.CastId("fear"); return; }
                if (me.Ready("burrow")) { me.CastId("burrow"); kiteUntil = Time.time + 1f; return; }
                if (me.Ready("siphon") && hp < 0.6f) { me.CastId("siphon"); return; }
            }
            // Korkmuş/donmuş rakip: güvenle Shadow Bolt
            if (foeLocked && me.Ready("bolt") && d > 3f) { me.CastId("bolt"); return; }
            // Çürüme hep açık (anlık, koşarken)
            if (me.Ready("rot") && f.RotLeft < 1.5f && Roll(0.7f + 0.3f * skill)) { me.CastId("rot"); return; }
            if (me.Ready("siphon") && (hp < 0.55f || f.unit.hp < f.unit.maxHp * 0.3f) && d < 18f && Roll(0.5f + 0.4f * skill)) { me.CastId("siphon"); return; }
            // Mesafe: melee yakınsa uzaklaş (anlık büyüyle kite)
            if (foeMelee && d < 10f && !foeLocked)
            {
                var away = (u.Pos - f.unit.Pos).Flat().normalized;
                var c = m.layout.center; if (KS.FlatDist(u.Pos, c) > m.layout.ringR - 5f) away = (away + (c - u.Pos).Flat().normalized * 0.9f).normalized;
                holdDir = away; me.wantDir = away;
                if (Roll(0.05f)) me.Jump();
                return;
            }
            if (me.Ready("bolt") && Roll(0.55f + 0.4f * skill)) { me.CastId("bolt"); return; }
        }

        void Patrol(ArenaMatch m)
        {
            var pil = m.layout.pillars;
            if (pil.Count == 0) return;
            var goal = pil[patrolIdx % pil.Count] + (m.layout.center - pil[patrolIdx % pil.Count]).normalized * 3.5f;
            if (KS.FlatDist(me.unit.Pos, goal) < 2f) patrolIdx++;
            me.moveTarget = goal;
        }

        /// <summary>Rakibe göre en uzak sütunun arka tarafı.</summary>
        Vector3 HideSpot(ArenaMatch m, Vector3 threat)
        {
            Vector3 best = m.layout.center; float bd = -1f, br = m.layout.pillarR;
            for (int i = 0; i < m.layout.pillars.Count; i++)
            {
                var p = m.layout.pillars[i];
                float d = KS.FlatDist(p, threat);
                if (d > bd) { bd = d; best = p; br = i < m.layout.pillarRadii.Count ? m.layout.pillarRadii[i] : m.layout.pillarR; }
            }
            var away = (best - threat).Flat().normalized;
            return World.Resolve(best + away * (br + 1.3f), me.unit.radius);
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
                u.maxHp = 720; u.armor = 4; u.damage = 32; u.attackRange = 2.2f; u.attackCooldown = 2f;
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

        /// <summary>Rakip Brute'unu önce kesti: bu Brute mor duman içinde kaybolur (ölüm sayılmaz, buff vermez).</summary>
        public void Vanish()
        {
            if (unit == null || unit.Dead) return;
            var p = unit.Pos;
            Fx.Burst(p + Vector3.up * 1.5f, new Color(0.45f, 0.25f, 0.7f, 0.85f), 50, 3f, 0.7f, 1.2f, -0.3f, false, 1.5f);
            Fx.Shockwave(p, new Color(0.75f, 0.5f, 1f), 4f, 0.5f);
            AudioFX.Play("magic", 0.7f, 0);
            FloatingText.Show(p + Vector3.up * (unit.hpBarHeight + 0.4f), "Banished!", new Color(0.8f, 0.6f, 1f), 1f);
            match?.Minions.Remove(this);
            Destroy(gameObject);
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
                    target.TakeDamage(unit.damage * Random.Range(0.9f, 1.1f) * VsFighter(target), unit);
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
        /// <summary>Minyonların şampiyonlara hasarı: menzilli (düşük zırhlı) sınıfları ezmesin, dövüşü PvP belirlesin.</summary>
        static float VsFighter(Unit t)
        {
            var f = t != null ? t.GetComponent<ArenaFighter>() : null;
            if (f == null) return 1f;
            return f.IsRanged ? 0.45f : 0.75f;
        }

        IEnumerator Slam()
        {
            slamming = true; slamCd = 12f;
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
                { f.unit.TakeDamage(unit.damage * 1.3f * VsFighter(f.unit), unit); f.unit.Stun(0.6f); }
        }
    }
}
