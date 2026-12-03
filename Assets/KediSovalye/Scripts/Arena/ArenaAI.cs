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
        float retreatUntil, hiddenSince = -1f, stalkSince = -1f;
        bool holdKeep;
        /// <summary>Bot "e-sporcu" modu (-arenaPro, 3.12): zıplama sıklığı çarpanı ve hareket hâlinde strafe-zıplama.</summary>
        public float jumpMul = 1f; public bool pro;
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
            // E-sporcu: savaşta hareket ederken (yaklaşma, kaçış, etrafında dönme) bunny-hop / strafe-zıplama
            if (pro && m.FightOn && !me.castingSpell && !me.Airborne && (me.wantDir.sqrMagnitude > 0.25f || me.moveTarget.HasValue || me.chase) && Roll(0.16f)) me.Jump();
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
                if (me.sightT <= 0f && me.lockT <= 0f && ((!visible && f.unit.stealthed) || (od < 14f && d > 8f))) { state = "orb"; me.target = null; me.moveTarget = orb.transform.position; return; }
            }
            // Herkes: rakip büyü yapıyorsa (uzun döküm) kes ya da görüşü kır — profesyonel oyuncu refleksi
            // Kapılar açıldıysa odada oyalanma (kamp yok): önce dışarı
            var exitP = m.layout.RoomExit(me.unit.Pos);
            if (exitP.HasValue && m.FightOn) { state = "exitRoom"; me.target = null; me.moveTarget = exitP.Value; return; }
            // Menzilli (Hunter/Warlock): rakip gizli değil ama arada duvar/sütun/oda kapısı var → yerinde durup "Not in line of sight"
            // almak yerine rakibe doğru yürü (bot 64: Hunter–Warlock 240 sn kilitlendi, ikisi de kıpırdamadı)
            if (visible && (me.champ == Champion.Hunter || me.champ == Champion.Warlock) && m.layout != null && m.layout.LineBlocked(me.unit.Pos, f.unit.Pos))
            {
                state = "los d=" + d.ToString("0"); me.target = null; me.moveTarget = f.unit.Pos;
                return;
            }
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
                if (d > 4f && d < 12f && Roll(0.03f * jumpMul)) me.Jump();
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
            Patrol(m);
            // Sezgi: gizli rogue yakınsa ona doğru dön
            if (real < 7f && Roll(0.3f * skill)) me.moveTarget = f.unit.Pos;
        }

        /// <summary>Bu tur süresinden sonra rogue saklanma döngüsünü bırakır.</summary>
        public const float LateFight = 110f;

        // ------------------------------------------------------------------ Rogue
        void Rogue(ArenaMatch m, ArenaFighter f, bool visible, float d)
        {
            var u = me.unit;
            float hp = u.hp / u.maxHp;
            // Arena41-49 bot: Rogue turları 200-240 sn sürüyordu (saklan-toparlan döngüsü). Tur uzayınca (WoW'da sönümleme
            // başlar) rogue kaçıp saklanmayı bırakır, gizlenmeden doğrudan dövüşür → tur bir sonuca gider.
            bool late = m.FightTime > LateFight;
            if (late) { retreatUntil = 0f; }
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
                if (hp < 0.6f && !late) retreatUntil = Time.time + 9f;
                return;
            }
            // Kaçış: canı azsa Ay Adımı ile uzaklaş, sütunun arkasına saklan, gizlen, toparlan
            if (!late && !u.stealthed && hp < 0.28f && d < 7f && me.Ready("moonstep") && Time.time > retreatUntil)
            {
                me.moveStepDir = (u.Pos - f.unit.Pos).Flat().normalized;
                me.CastId("moonstep");
                retreatUntil = Time.time + 9f;
                return;
            }
            // Gizlenip toparlanma kısa sürer (WoW: rogue gizlenip açılışla geri döner; sonsuza dek saklanmaz)
            if (u.stealthed) { if (hiddenSince < 0f) hiddenSince = Time.time; } else hiddenSince = -1f;
            bool hideMore = !late && u.stealthed && hp < 0.5f && Time.time - hiddenSince < Mathf.Lerp(9f, 5f, skill);
            if (Time.time < retreatUntil || hideMore)
            {
                var hide = HideSpot(m, f.unit.Pos);
                me.target = null;
                if (!u.stealthed && !me.InCombat && !me.FoeSeesMe() && me.Ready("stealth")) { me.CastId("stealth"); return; }
                me.moveTarget = hide;
                if (!u.stealthed && d < 6f && Roll(Mathf.Min(0.6f, 0.12f * jumpMul))) me.Jump();   // WoW: kaçarken zıplar
                if (u.stealthed && (hp >= 0.7f || !hideMore)) retreatUntil = 0f;
                return;
            }
            // Kullanıcı (5.12): dövüş başlayınca rogue gizlilikte kalsın — minyonlarla uğraşıp gizliliği bozmaz.
            // Bariyer düşene kadar kendi yarısında, bariyerin yakınında siper arkasında bekler; bariyer kalkınca gizlilikten açılış.
            if (u.stealthed && !m.BarrierOpen)
            {
                me.target = null;
                var wait = World.Resolve(m.layout.center + new Vector3(Mathf.Sin(Time.time * 0.2f) * 6f, 0, me.homeHalf * 5f), u.radius + 0.3f);
                me.moveTarget = KS.FlatDist(u.Pos, wait) > 1.5f ? (Vector3?)wait : null;
                return;
            }
            if (!u.stealthed && TryBrute(m, true, d)) return;

            if (u.stealthed)
            {
                // Arkasından yaklaş: rakibin sırtının 1.4 m gerisi
                var behind = World.Resolve(f.unit.Pos - f.transform.forward.Flat().normalized * 1.4f, u.radius + 0.1f);
                bool isBehind = Vector3.Angle(f.transform.forward.Flat(), (u.Pos - f.unit.Pos).Flat()) > 110f;
                // Sinsice yaklaşma uzun sürmesin (5.12 bot: rogue 40 sn rakibin 5 m yanında gizli bekleyip canını doldurdu):
                // 4 sn içinde arkaya geçemezse doğrudan üstüne gider ve açılışı her açıdan yapar
                if (d < 12f) { if (stalkSince < 0f) stalkSince = Time.time; } else stalkSince = -1f;
                bool impatient = stalkSince > 0f && Time.time - stalkSince > 4f;
                me.moveTarget = impatient ? (d > 2.2f ? (Vector3?)f.unit.Pos : null) : d > 4f || !isBehind ? (Vector3?)behind : null;
                // WoW açılışı: Shadow Pounce (4 sn sersem) → arkaya geç → kombo; büyücüye/okçuya ya da can düşükken önce sersemlet.
                // Rakip zaten zayıfsa ya da Pounce hazır değilse Moonfang Ambush ile ağır açılış.
                if (d <= 3.0f && (isBehind || impatient || skill < 0.5f || Roll(0.15f)))
                {
                    me.target = f.unit;
                    int pi = me.AbilityIndex("pounce");
                    float pcd = pi >= 0 ? me.abilities[pi].cd : 99f;
                    if (pcd > 0f && pcd < 2.5f && f.unit.hp > f.unit.maxHp * 0.35f && !impatient) return;   // Pounce birazdan hazır: gölgede bekle
                    bool burst = f.unit.hp < f.unit.maxHp * 0.35f || !me.Ready("pounce");
                    if (!burst && me.Ready("pounce")) { me.CastId("pounce"); dustComboUntil = 0f; return; }
                    if (me.Ready("garrote")) { me.CastId("garrote"); return; }
                    if (me.Ready("ambush")) { me.CastId("ambush"); return; }
                }
                else if (impatient && d <= 2.6f && me.Ready("sinister")) { me.target = f.unit; me.CastId("sinister"); }
                return;
            }
            // Açıkta: dövüş
            if (!late && !me.InCombat && !me.FoeSeesMe() && me.Ready("stealth")) { me.CastId("stealth"); return; }
            bool behindNow = Vector3.Angle(f.transform.forward.Flat(), (u.Pos - f.unit.Pos).Flat()) > 110f;
            // WoW stun-lock döngüsü (kullanıcı, 5.12): Pounce → sersemlik boyunca vur → sersemlik bitmeden Vanish → yeniden Pounce.
            // Vanish beklemedeyse: sersemlik biterken Ay Tozu (3 sn kör) → sütun arkasına kaç → gizlen → yeniden açılış.
            if (f.unit.stunTime > 0f && f.unit.stunTime < 0.6f && d < 6f && me.Ready("vanish") && Roll(0.6f + 0.4f * skill))
            { me.CastId("vanish"); return; }
            if (Time.time - me.lastPounceT < 7f && f.unit.stunTime <= 0f && visible && d < 9f && me.Ready("dust") && f.tempestT <= 0f && Roll(0.5f + 0.5f * skill))
            { me.CastId("dust"); if (!late) retreatUntil = Time.time + 6f; me.lastPounceT = -99f; return; }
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
            // WoW rogue (kullanıcı 5.12): Blind (8 sn) → kaç, savaştan çık, yeniden gizlen → gölgeden açılış (Pounce)
            if (!u.stealthed && visible && d < 6f && me.Ready("dust") && f.unit.stunTime <= 0f && f.tempestT <= 0f
                && (me.Ready("pounce") || hp < 0.6f) && Roll(0.25f + 0.45f * skill))
            {
                me.CastId("dust");
                retreatUntil = Time.time + ArenaFighter.BlindDur - 0.5f;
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
            // Kesme: önce Kick/Pummel (yakındaysa, 4 sn kilit), sonra Rogue Ay Tozu, Warrior Charge
            if (d <= (me.IsRogue ? 3.0f : me.unit.attackRange + 0.4f) && (me.Ready("kick") || me.Ready("pummel")))
            { me.target = f.unit; me.CastId(me.IsRogue ? "kick" : "pummel"); return true; }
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
                if (KS.FlatDist(u.Pos, f.unit.Pos) < 7f && Roll(0.3f * skill)) me.moveTarget = f.unit.Pos;   // sezgi: yakındaki gizli rogue'a dön
                return;
            }
            me.target = f.unit; me.chase = true; me.moveTarget = null;
            bool foeMelee = f.IsRogue || f.IsWarrior;
            bool foeLocked = f.rootT > 0.5f || f.fearT > 0.5f || f.unit.stunTime > 0.4f;
            // Yakın: kaç (Rat Leap), donmuşsa uzaklaş
            if (foeMelee && d < 4.5f)
            {
                // WoW klasiği: ayağının dibine Freezing Trap → Rat Leap ile geri sıçra; rakip kovalarken tuzağa basar
                if (me.Ready("trap") && f.tempestT <= 0f && f.unit.stunTime <= 0f && me.Ready("disengage")) { me.CastId("trap"); return; }
                if (me.Ready("net") && f.tempestT <= 0f && f.rootT <= 0f) { me.CastId("net"); kiteUntil = Time.time + 1.2f; return; }
                if (me.Ready("disengage")) { me.CastId("disengage"); kiteUntil = Time.time + 0.8f; return; }
            }
            if (foeMelee && d < 10f && me.Ready("concussive") && f.slowT <= 0f && f.rootT <= 0f && f.tempestT <= 0f) { me.CastId("concussive"); kiteUntil = Time.time + 1f; return; }
            if (foeMelee && d < 7f && me.Ready("net") && f.rootT <= 0f && f.tempestT <= 0f && Roll(0.5f + 0.4f * skill)) { me.CastId("net"); kiteUntil = Time.time + 1.5f; return; }
            // Kite: yavaşlamış/donmuş rakipten uzaklaş, sonra dön ve ateş et
            // Dipteyse (ölü bölge) araç kalmasa da kaç: melee dibinde hunter +%30 hasar yer
            if (foeMelee && ((Time.time < kiteUntil && d < 12f && (f.slowT > 0f || f.rootT > 0f || f.fearT > 0f || d < 6f)) || d < ArenaFighter.HunterMinRange + 0.8f))
            {
                var away = (u.Pos - f.unit.Pos).Flat().normalized;
                var c = m.layout.center; if (KS.FlatDist(u.Pos, c) > m.layout.ringR - 5f) away = (away + (c - u.Pos).Flat().normalized * 0.9f).normalized;   // duvara sıkışma
                holdDir = away; me.wantDir = away;
                if (me.Ready("powder") && Roll(0.4f)) me.CastId("powder");   // kaçarken anlık atış
                if (Roll(Mathf.Min(0.6f, 0.05f * jumpMul))) me.Jump();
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
                if (KS.FlatDist(u.Pos, f.unit.Pos) < 7f && Roll(0.3f * skill)) me.moveTarget = f.unit.Pos;   // sezgi: yakındaki gizli rogue'a dön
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
                if (Roll(Mathf.Min(0.6f, 0.05f * jumpMul))) me.Jump();
                return;
            }
            if (me.Ready("bolt") && Roll(0.55f + 0.4f * skill)) { me.CastId("bolt"); return; }
        }

        /// <summary>
        /// Gizli rakibi arama (kullanıcı, 5.12: "rogue saklanırsa onu bulmaya çalışsın"): son görüldüğü sütundan başlayarak
        /// her sütunun BENDEN bakınca arka tarafını kontrol eder (rogue'un saklanacağı yer). Rakip görülünce sıra sıfırlanır.
        /// </summary>
        void Patrol(ArenaMatch m)
        {
            var pil = m.layout.pillars;
            if (pil.Count == 0) return;
            if (searchOrder == null || searchOrder.Length != pil.Count || searchFrom != lastSeenT)
            {
                // Son görülen yere en yakın sütundan başla
                searchFrom = lastSeenT;
                searchOrder = new int[pil.Count];
                for (int i = 0; i < pil.Count; i++) searchOrder[i] = i;
                var lk = lastKnown;
                System.Array.Sort(searchOrder, (a, b) => KS.FlatDist(pil[a], lk).CompareTo(KS.FlatDist(pil[b], lk)));
                patrolIdx = 0; patrolBest = float.MaxValue; patrolClock = 0f;
            }
            int pi = searchOrder[patrolIdx % pil.Count];
            float pr = pi < m.layout.pillarRadii.Count ? m.layout.pillarRadii[pi] : m.layout.pillarR;
            var away = (pil[pi] - me.unit.Pos).Flat(); if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            var goal = World.Resolve(pil[pi] + away.normalized * (pr + 1.6f), me.unit.radius + 0.3f);
            float gd = KS.FlatDist(me.unit.Pos, goal);
            // 3 sn yaklaşamadıysa (siper/kanat arkasında kalan nokta) sıradaki sütuna geç — yerinde sayıp kalmasın
            if (gd < patrolBest - 0.5f) { patrolBest = gd; patrolClock = 0f; }
            else patrolClock += Time.deltaTime;
            if (gd < 2f || patrolClock > 3f) { patrolIdx++; patrolBest = float.MaxValue; patrolClock = 0f; }
            me.moveTarget = goal;
        }
        float patrolBest = float.MaxValue, patrolClock, searchFrom = -1f; int[] searchOrder;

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
            u.displayName = brute ? "Moonstone Guardian" : "Rat Raider";
            var mi = go.AddComponent<ArenaMinion>();
            mi.unit = u; mi.brute = brute; mi.match = m; mi.home = home; mi.side = side;
            var pos = entry;
            Rig rig;
            if (brute)
            {
                // Hikâyedeki Guardian boss modeli (arenaya göre küçük); mekanikler eski Brute'unki. Kısa sürsün: ~15-20 sn'de düşer.
                u.maxHp = 560; u.armor = 4; u.damage = 32; u.attackRange = 2.6f; u.attackCooldown = 2f;
                u.moveSpeed = 3.4f; u.radius = 1.2f; u.hpBarHeight = 4.0f; u.isElite = true;
                rig = Models.TryCustomPublic(go.transform, "Guardian", 3.8f);
                if (rig == null) { rig = Models.Rat(go.transform, Models.RatKind.Iri); if (rig != null && rig.model != null) rig.model.localScale *= 1.8f; }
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

        float gruntT;
        void OnDamaged(float dmg, Unit src)
        {
            if (src != null && src.GetComponent<ArenaFighter>() != null && !src.stealthed) target = src;
            if (!unit.Dead && Time.time > gruntT && Random.value < 0.3f) { gruntT = Time.time + 2.5f; ArenaSfx.Play("guardian", unit.Pos, 0.45f, 1f, 0.08f); }   // taş dev homurtusu
        }

        void Update()
        {
            if (unit == null || unit.Dead) return;
            float dt = Time.deltaTime;
            if (brute) { GuardianUpdate(dt); return; }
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

        // ================================================================== Guardian (kullanıcı 5.12)
        // Yerinden kıpırdamaz; hedefe yavaşça döner. Klipler tam uzunlukta oynar, hasar vuruşun indiği karede
        // (Mixamo Guardian2: Attack 81 kare → 40. kare, Slam 112 → 51, Cast 163 → 49). Uzaktaki hedefe ay büyüsü.
        float boltCd = 2f; bool busy;
        const float GAtkImpact = 1.33f, GAtkCd = 3.0f, GSlamImpact = 1.7f, GSlamR = 5f, GBoltRelease = 1.6f;
        void GuardianUpdate(float dt)
        {
            unit.Move(Vector3.zero, dt);
            if (!Active || unit.stunTime > 0f || busy) return;
            if (atkT > 0) atkT -= dt;
            if (slamCd > 0) slamCd -= dt;
            if (boltCd > 0) boltCd -= dt;
            bool walled = match.layout != null && match.layout.barrier != null && !match.layout.barrier.IsOpen;
            if (target != null && (target.Dead || target.stealthed || KS.FlatDist(target.Pos, unit.Pos) > 26f || (walled && match.layout.HalfOf(target.Pos) != side))) target = null;
            if (target == null)
            {
                Unit best = null; float bd = 16f;
                foreach (var f in ArenaFighter.All)
                {
                    if (f == null || f.unit.Dead || f.unit.stealthed) continue;
                    if (walled && match.layout.HalfOf(f.unit.Pos) != side) continue;
                    float d = KS.FlatDist(unit.Pos, f.unit.Pos);
                    if (d < bd) { bd = d; best = f.unit; }
                }
                target = best;
            }
            if (target == null) { unit.hp = Mathf.Min(unit.maxHp, unit.hp + unit.maxHp * 0.03f * dt); return; }
            unit.Face(target.Pos - unit.Pos, dt, 3.5f);
            float dist = KS.FlatDist(unit.Pos, target.Pos);
            float reach = unit.attackRange + target.radius + 0.4f;
            if (slamCd <= 0f && dist < GSlamR - 0.5f) { StartCoroutine(GuardianSlam()); return; }
            if (dist <= reach && atkT <= 0f) { StartCoroutine(GuardianSwing(target)); return; }
            if (dist > reach + 1f && boltCd <= 0f) { StartCoroutine(GuardianBolt(target)); return; }
        }

        IEnumerator GuardianSwing(Unit t)
        {
            busy = true; atkT = GAtkCd;
            unit.rig?.Play("attack", 2.6f);
            for (float k = 0; k < GAtkImpact; k += Time.deltaTime) { if (unit.Dead) yield break; if (t != null) unit.Face(t.Pos - unit.Pos, Time.deltaTime, 2.5f); yield return null; }
            busy = false;
            if (t != null && !t.Dead && KS.FlatDist(unit.Pos, t.Pos) <= unit.attackRange + t.radius + 0.9f && Vector3.Angle(transform.forward, (t.Pos - unit.Pos).Flat()) < 70f)
            {
                t.TakeDamage(unit.damage * Random.Range(0.9f, 1.1f) * VsFighter(t), unit);
                Fx.Burst(t.Pos + Vector3.up * 1.2f, new Color(0.75f, 0.85f, 1f), 18, 3f, 0.2f, 0.4f, 0f, true, 0.2f);
                AudioFX.Play("hit", 0.6f);
            }
        }

        IEnumerator GuardianSlam()
        {
            busy = true; slamCd = 10f;
            var c = unit.Pos;
            unit.rig?.Play("slam", 3.6f);
            AudioFX.Play("roar", 0.3f, 0); ArenaSfx.Play("guardian", unit.Pos, 0.6f, 0.85f);
            Fx.Telegraph(c, GSlamR, GSlamImpact, new Color(1f, 0.35f, 0.2f));
            yield return new WaitForSeconds(GSlamImpact);
            if (unit.Dead) { busy = false; yield break; }
            Fx.Shockwave(c, new Color(1f, 0.6f, 0.3f), GSlamR, 0.45f);
            Fx.Burst(c + Vector3.up * 0.3f, new Color(0.7f, 0.6f, 0.5f), 40, 5f, 0.4f, 0.8f, 1f, false, 1.5f);
            CameraRig.I?.Shake(0.3f, 0.35f);
            AudioFX.Play("slam", 0.9f, 0);
            foreach (var f in ArenaFighter.All)
                if (f != null && !f.unit.Dead && KS.FlatDist(f.unit.Pos, c) <= GSlamR + f.unit.radius)
                { f.unit.TakeDamage(unit.damage * 1.3f * VsFighter(f.unit), unit); f.unit.Stun(0.6f); }
            yield return new WaitForSeconds(0.9f);   // toparlanma (klip bitimi)
            busy = false;
        }

        IEnumerator GuardianBolt(Unit t)
        {
            busy = true; boltCd = 4.5f;
            unit.rig?.Play("cast", 2.2f);
            var col = new Color(0.65f, 0.8f, 1f);
            var glow = Fx.Loop(transform, Vector3.up * unit.hpBarHeight * 0.65f + transform.forward * 0.8f, col, 20, 0.3f, 0.15f, 0.6f, -0.2f, 0.3f, true);
            for (float k = 0; k < GBoltRelease; k += Time.deltaTime) { if (unit.Dead) break; if (t != null) unit.Face(t.Pos - unit.Pos, Time.deltaTime, 3f); yield return null; }
            if (glow) { glow.Stop(); Destroy(glow.gameObject, 1f); }
            busy = false;
            if (unit.Dead || t == null || t.Dead || t.stealthed) yield break;
            if (match.layout != null && match.layout.LineBlocked(unit.Pos, t.Pos)) yield break;
            ArenaProjectile.Fire(unit.Pos + Vector3.up * unit.hpBarHeight * 0.65f + transform.forward * 1f, t, 22f, col, 0.4f, () =>
            {
                if (t == null || t.Dead) return;
                t.TakeDamage(unit.damage * 0.9f * VsFighter(t), unit);
                Fx.Burst(t.Pos + Vector3.up * 1.2f, col, 24, 3f, 0.25f, 0.5f, 0f, true, 0.3f);
            });
        }

        IEnumerator Slam()
        {
            slamming = true; slamCd = 12f;
            var c = unit.Pos;
            unit.rig?.Play("cast", 1.4f);
            AudioFX.Play("roar", 0.3f, 0); ArenaSfx.Play("guardian", unit.Pos, 0.6f, 0.85f);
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
