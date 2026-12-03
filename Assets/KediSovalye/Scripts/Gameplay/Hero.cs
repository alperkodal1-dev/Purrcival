using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    public class Ability
    {
        public string id, name, desc, key;
        public float cooldown, manaCost, cd;
        public Color color;
        public string requiresRelic;   // Bu eşya kazanılmadan kilitli
        public int reqLevel = 1;       // İlk derece için en düşük seviye
        public bool ult;               // Ulti: tek derece, Seviye 6
        public bool free;              // Hikâye eşyasıyla kendiliğinden açılır, puan istemez (Kombo)
        public int MaxRank => ult ? 1 : 3;
        // WC3 yetenek puanı: her seviyede 1 puan; oyuncu hangi yeteneği öğreneceğini/güçlendireceğini seçer
        public int Rank
        {
            get
            {
                if (free || (Hero.I != null && Hero.I.isAldric)) return MaxRank;
                foreach (var s in SaveSystem.Data.skillRanks) { int c = s.IndexOf(':'); if (c > 0 && s.Substring(0, c) == id) return int.Parse(s.Substring(c + 1)); }
                return 0;
            }
        }
        /// <summary>Sonraki derece için gereken seviye (WC3: normal 1-3-5, ulti 6).</summary>
        public int NextRankLevel => ult ? 8 : Mathf.Max(reqLevel, 1 + Rank * 3);   // dereceler Sv 1-4-7, ulti Sv 8 (yetenekler daha yavaş açılsın)
        public bool RelicOk => string.IsNullOrEmpty(requiresRelic) || Relics.Has(requiresRelic);
        public bool CanLearn => RelicOk && Rank < MaxRank && SaveSystem.Data.level >= NextRankLevel && Hero.SkillPoints > 0;
        /// <summary>Derece gücü: hasar/iyileştirme çarpanı (1 → 1.0, 2 → 1.35, 3 → 1.7).</summary>
        public float Power => 1f + 0.35f * Mathf.Max(0, Rank - 1);
        public bool Unlocked => RelicOk && Rank >= 1;
        public bool Ready(Hero h) => Unlocked && cd <= 0 && h.mana >= manaCost;
    }

    /// <summary>
    /// Kahraman: Sir Purrcival. Warcraft 3 tarzı: dokun/tıkla-yürü, dokun-saldır, 4 yetenek (R = ulti).
    /// </summary>
    public class Hero : MonoBehaviour
    {
        /// <summary>Ara sahnede kahramanı yürütmek için yön (sıfır: durur). Kontrol oyuncuya dönünce sıfırlanır.</summary>
        public Vector3 scriptedDir;

        public static Hero I;
        public Unit unit;
        public float mana, maxMana = 100, manaRegen = 3f;
        public Ability[] abilities;
        public SwordDef sword;

        Vector3? moveTarget;
        Unit attackTarget;
        float attackTimer;
        float pendingHitT = -1;
        Unit pendingHitTarget;
        bool altSwing;
        float lockT;
        public Interactable nearInteract;
        public Vector2 joystick;
        public ArslanAI summon;
        float lastCombat = -99f, lastHurt = -99f;

        /// <summary>Savaş başladı: büyük kılıç sırttan çekilir.</summary>
        void EnterCombat()
        {
            lastCombat = Time.time;
            if (unit.rig != null && unit.rig.sheathed)
            {
                unit.rig.SetSheathed(false);
                AudioFX.Play("swing", 0.35f, 0);
                Fx.Burst(unit.Pos + Vector3.up * 1.3f, sword.flame.a > 0 ? sword.flame : Color.white, 14, 2f, 0.25f, 0.4f, -0.3f, true);
            }
        }

        void UpdateSheath()
        {
            if (unit.rig == null || unit.rig.backSocket == null) return;
            // WoW tarzı (kullanıcı, 2.12 gece): savaş = saldırmak ya da vurulmak (yakındaki düşman tek başına saymaz; fare kamplarıyla
            // dolu Bölüm I'de kedi hiç savaş dışına çıkmıyor, hançerler hep elde kalıyordu). 4 sn dövüş yoksa silahlar kına/sırta takılır.
            if (attackTarget != null && !attackTarget.Dead && KS.FlatDist(unit.Pos, attackTarget.Pos) < 9f) lastCombat = Time.time;
            bool want = Time.time - lastCombat > 4f && !unit.rig.Busy;
            if (want && !unit.rig.sheathed) { unit.rig.SetSheathed(true); AudioFX.Play("equip", 0.3f, 0.1f); }
        }

        public int Level => SaveSystem.Data.level;
        /// <summary>Harcanmamış yetenek puanı: seviye − toplam derece.</summary>
        public static int SkillPoints
        {
            get
            {
                if (I == null || I.isAldric) return 0;
                int spent = 0; foreach (var s in SaveSystem.Data.skillRanks) { int c = s.IndexOf(':'); if (c > 0 && !s.StartsWith("combo:")) spent += int.Parse(s.Substring(c + 1)); }   // kombo bedava (eski kayıtlardaki puan iade)
                return Mathf.Max(0, SaveSystem.Data.level - spent);
            }
        }

        public bool LearnSkill(int i)
        {
            if (i < 0 || i >= abilities.Length) return false;
            var a = abilities[i];
            if (!a.CanLearn) { AudioFX.Play("wrong", 0.3f); return false; }
            var d = SaveSystem.Data; int r = a.Rank + 1;
            d.skillRanks.RemoveAll(x => x.StartsWith(a.id + ":"));
            d.skillRanks.Add(a.id + ":" + r);
            SaveSystem.Save();
            AudioFX.Play("levelup", 0.6f, 0);
            Fx.Burst(unit.Pos + Vector3.up, a.color, 30, 3f, 0.3f, 0.8f, -0.5f, true);
            if (r == 1) UI.I?.AbilityUnlocked(a);
            return true;
        }

        /// <summary>Puan kalmayana dek öğrenir: önce açılmamış yetenekler, sonra en düşük dereceli (bot ve "Otomatik" düğmesi).</summary>
        public void AutoLearn()
        {
            for (int guard = 0; guard < 20 && SkillPoints > 0; guard++)
            {
                int best = -1;
                for (int i = 0; i < abilities.Length; i++)
                    if (abilities[i].CanLearn && (best < 0 || abilities[i].ult || abilities[i].Rank < abilities[best].Rank)) best = i;
                if (best < 0 || !LearnSkill(best)) break;
            }
        }

        public int XpNext => 260 + (Level - 1) * 190;   // kullanıcı: seviye çok hızlı geliyordu (eski 150 + 110/seviye)   // her seviye belirgin şekilde daha fazla XP ister (hızlı seviye atlanmasın)

        /// <summary>Bölümlerin hedef seviyesi: I → 1, II → 5, Ara → (Aldric), III → 9, IV → 13. Altındaysa bölüm başında yükseltilir.</summary>
        public static readonly int[] ChapterMinLevel = { 1, 4, 4, 7, 10 };
        /// <summary>Bölüm seviye tavanı: yetenekler bölüm bölüm açılsın (Bölüm I'de en çok Q/E/C). Tavanda XP birikmez.</summary>
        public static readonly int[] ChapterMaxLevel = { 3, 6, 6, 9, 13 };
        /// <summary>Bölüm başında sahip olunabilecek kalıntılar (önceki bölümlerde kazanılanlar).</summary>
        static readonly string[][] ChapterRelics =
        {
            new string[0],
            new[] { Relics.MoonCloak },
            new[] { Relics.MoonCloak, Relics.OathSigil },
            new[] { Relics.MoonCloak, Relics.OathSigil },
            new[] { Relics.MoonCloak, Relics.OathSigil },
        };
        public static int MaxLevelFor(int chapter) => ChapterMaxLevel[Mathf.Clamp(chapter, 0, ChapterMaxLevel.Length - 1)];

        /// <summary>
        /// Bölüm başı: seviye bölümün aralığına çekilir (eski test kayıtlarında Bölüm I'de seviye 13 → bütün yetenekler açılıyordu).
        /// Tavan aşılmışsa dereceler sıfırlanır (puan geri verilir), henüz kazanılmamış kalıntılar geri alınır.
        /// </summary>
        public static void EnsureChapterLevel(int chapter)
        {
            var d = SaveSystem.Data;
            int c = Mathf.Clamp(chapter, 0, ChapterMinLevel.Length - 1);
            bool changed = false;
            if (d.level < ChapterMinLevel[c]) { d.level = ChapterMinLevel[c]; d.xp = 0; changed = true; }
            if (d.level > ChapterMaxLevel[c]) { d.level = ChapterMaxLevel[c]; d.xp = 0; changed = true; }
            if (d.potions < 3) { d.potions = 3; changed = true; }   // denge: her bölüme en az 3 can iksiriyle başla
            int removed = d.relics.RemoveAll(r => (r == Relics.MoonCloak || r == Relics.OathSigil || r == Relics.Bond) && System.Array.IndexOf(ChapterRelics[c], r) < 0);
            if (removed > 0) changed = true;
            // Dereceler seviyeye sığmıyorsa ya da kalıntısı/seviyesi olmayan yetenek öğrenilmişse: baştan (puanlar iade)
            int spent = 0; bool bad = false;
            foreach (var s in d.skillRanks)
            {
                int k = s.IndexOf(':'); if (k <= 0 || s.StartsWith("combo:")) continue;
                int r = int.Parse(s.Substring(k + 1)); spent += r;
                string id = s.Substring(0, k);
                if ((id == "dash" && !d.relics.Contains(Relics.MoonCloak)) || (id == "ulti" && !d.relics.Contains(Relics.OathSigil))) bad = true;
                int req = id == "spin" ? 2 : id == "dash" ? 3 : id == "ulti" ? 8 : id == "shadow" ? 10 : 1;
                if (d.level < req || (r > 1 && d.level < 1 + (r - 1) * 3)) bad = true;
            }
            if (spent > d.level || bad) { d.skillRanks.Clear(); d.skillRanks.Add("cleave:1"); changed = true; }
            if (changed) SaveSystem.Save();
        }

        public float BaseDamage => 16 + Level * 4 + sword.bonusDamage;   // her seviye belirgin güç

        public bool isAldric;   // Ara bölüm: oyuncu genç Aldric'i yönetir
        /// <summary>Yetenek kullanıldıktan sonraki kısa pencere: bu sürede kahramanın vuruşu kesilebilir büyüleri keser.</summary>
        public static float AbilityHitUntil;

        public static Hero Spawn(Vector3 pos, float yaw, bool asAldric = false)
        {
            if (asAldric) return SpawnAldric(pos, yaw);
            if (SaveSystem.Data.skillRanks.RemoveAll(x => x.StartsWith("light:")) > 0) SaveSystem.Save();   // Kutsal Işık kaldırıldı: puanlar iade
            if (SaveSystem.Data.skillRanks.Count == 0) { SaveSystem.Data.skillRanks.Add("cleave:1"); SaveSystem.Save(); }   // ilk yetenek hazır
            var go = new GameObject("Hero_Purrcival");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var u = go.AddComponent<Unit>();
            u.team = Team.Player;
            u.displayName = "Sir Purrcival";
            u.radius = 0.42f;
            u.moveSpeed = 5.2f;
            u.snappy = true;   // çevik rogue: anında hızlanır/döner (kontrol kolaylığı)
            u.Damaged += (dmg, src) => { var hh = u.GetComponent<Hero>(); if (hh != null) hh.lastCombat = Time.time; };
            u.attackRange = 1.7f;
            u.attackCooldown = 0.75f;
            u.hpBarHeight = 2.1f;
            u.showHpBar = false;
            var h = go.AddComponent<Hero>();
            h.unit = u;
            h.sword = Items.Get(SaveSystem.Data.equipped);
            var rig = Models.CatKnight(go.transform, new Models.CatOpts { swordId = h.sword.id });
            u.Init(rig, new Color(0.3f, 1f, 0.4f), 1.3f);
            go.AddComponent<XRayLayer>();   // engel arkasında altın siluet
            h.RecalcStats(true);
            u.Damaged += (dmg, src) => { h.lastCombat = Time.time; h.lastHurt = Time.time; };
            h.ApplyRelicVisuals();
            h.abilities = new[]
            {
                new Ability { id = "cleave", key = "Q", name = "Sword Sweep", desc = "Swings in a wide arc, dealing 2x damage to every enemy in front of you.", cooldown = 4f, manaCost = 15, color = KS.Hex("ffd27a") },
                new Ability { id = "spin", key = "E", reqLevel = 2, name = "Storm Spin", desc = "Spins with the sword, hitting all nearby enemies 3 times.", cooldown = 9f, manaCost = 30, color = KS.Hex("7ad7ff") },
                new Ability { id = "dash", key = "Shift", reqLevel = 3, name = "Moon Step", desc = "Power of the Moon Cloak: dash forward, take no damage while dashing, and slam into enemies in your path.", cooldown = 5f, manaCost = 10, color = KS.Hex("6f9bff"), requiresRelic = Relics.MoonCloak },
                new Ability { id = "shadow", key = "V", name = "Stealth", reqLevel = 10, desc = "Select a target first. Press once: vanish into stealth for 10 s (enemies lose you). Press again while hidden: appear behind your target and execute it with both daggers. Does not work on bosses.", cooldown = 18f, manaCost = 35, color = KS.Hex("6fb0ff") },
                new Ability { id = "ulti", ult = true, requiresRelic = Relics.OathSigil, key = "R", name = "Aldric's Call", desc = "ULTIMATE: Summons the legendary Aldric the Undying to your side for 25 seconds. His arrival sends out a shockwave.", cooldown = 60f, manaCost = 60, color = KS.Hex("ff9a2e") },
            };
            I = h;
            return h;
        }

        /// <summary>Ara bölüm: 300 yıl önceki genç Aldric. Kendi yetenekleriyle oynanır.</summary>
        static Hero SpawnAldric(Vector3 pos, float yaw)
        {
            var go = new GameObject("Hero_Aldric");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var u = go.AddComponent<Unit>();
            u.team = Team.Player;
            u.displayName = "Aldric";
            u.radius = 0.75f; u.moveSpeed = 4.8f; u.attackRange = 2.6f; u.attackCooldown = 1.55f;   // Mixamo vuruşları ~1.8 sn u.hpBarHeight = 3.6f; u.showHpBar = false;
            var h = go.AddComponent<Hero>();
            h.unit = u; h.isAldric = true;
            h.sword = new SwordDef { id = "aldric", name = "Lionheart", bonusDamage = 0, bonusCrit = 0.12f, manaRegen = 4f, bladeColor = KS.Hex("ffb070"), glow = KS.Hex("ff3a00") * 2.0f, guardColor = Pal.Gold, bladeLength = 1.35f, flame = KS.Hex("ff5a14"), backCarry = true };   // alevli iblis kılıcı (Models/Sword_aldric)   // dövüş dışında sırtta
            var rig = Models.Arslan(go.transform);
            u.Init(rig, new Color(0.3f, 1f, 0.4f), 1.6f);
            go.AddComponent<XRayLayer>();   // engel arkasında altın siluet
            go.AddComponent<HeavyKnight>();
            h.RecalcStats(true);
            u.Damaged += (dmg, src) => h.lastCombat = Time.time;
            h.abilities = new[]
            {
                new Ability { id = "lion_cleave", key = "Q", name = "Lion Strike", desc = "Sweeps the great sword in a wide arc, dealing 2.2x damage to everyone in front.", cooldown = 4f, manaCost = 15, color = KS.Hex("ffcf6b") },
                new Ability { id = "lion_onslaught", key = "E", name = "Lionheart Onslaught", desc = "Four heavy two-handed strikes, stepping forward with each. The last blow shakes the ground and stuns.", cooldown = 9f, manaCost = 25, color = KS.Hex("ffb347") },
                new Ability { id = "holy", key = "C", name = "Holy Grace", desc = "Light from the heavens restores 30% of your health and briefly shields you.", cooldown = 12f, manaCost = 25, color = KS.Hex("fff1a8") },
                new Ability { id = "fire_nova", key = "R", name = "Lion's Flame", desc = "ULTIMATE: Drives the sword into the ground, sending out three waves of fire. Massive damage and burning.", cooldown = 30f, manaCost = 50, color = KS.Hex("ff7a2e") },
            };
            I = h;
            return h;
        }

        public float lifesteal;   // Ekipmandan: verilen hasarın bu oranı kadar can

        public void RecalcStats(bool full = false)
        {
            float oldMax = unit.maxHp;
            if (isAldric)
            {
                unit.maxHp = 950; unit.armor = 16; unit.damage = 80;   // vuruşlar ağır ve seyrek (1.8 sn): eski 48 / 0.9 sn ile aynı tempo
                unit.critChance = 0.12f; unit.moveSpeed = 4.8f;
                maxMana = 160; manaRegen = 6f;
                if (full) { unit.hp = unit.maxHp; mana = maxMana; }
                return;
            }
            unit.maxHp = 300 + (Level - 1) * 55 + (Relics.Has(Relics.MoonCloak) ? 60 : 0);   // denge (ölümlü bot): can basma kalkınca 220+48 çok kırılgandı
            unit.moveSpeed = 5.2f * (Relics.Has(Relics.MoonCloak) ? 1.15f : 1f);
            unit.armor = 3 + Level;
            unit.damage = BaseDamage * (Relics.Has(Relics.OathSigil) ? 1.1f : 1f);
            unit.critChance = 0.08f + sword.bonusCrit;
            maxMana = 100 + (Level - 1) * 12;
            manaRegen = 3f + sword.manaRegen;
            // Ekipman (miğfer, zırh, kolye, yüzük)
            lifesteal = 0;
            float dmgPct = 0, spdPct = 0;
            foreach (var g in Gear.Equipped())
            {
                unit.maxHp += g.hp; unit.armor += g.armor; unit.critChance += g.crit; manaRegen += g.manaRegen;
                dmgPct += g.dmgPct; spdPct += g.speedPct; lifesteal += g.lifesteal;
            }
            unit.damage *= (1f + dmgPct) * powerMul;   // açık derece penceresi korunur (pencere bitince bölünür)
            unit.moveSpeed *= 1f + spdPct;
            unit.dodgeChance = Mathf.Min(0.2f, 0.06f + spdPct * 0.5f);   // gerçek kaçınma şansı (çeviklik eşyalarıyla artar)
            if (!isAldric) GearVisuals.Refresh(gameObject);   // Özel ekipman görünümü (miğfer, zırh, çizme); Ara Bölüm'deki genç Aldric'te yok
            if (full) { unit.hp = unit.maxHp; mana = maxMana; }
            else unit.hp = Mathf.Min(unit.maxHp, unit.hp + (unit.maxHp - oldMax));
        }

        public void Equip(string id)
        {
            sword = Items.Get(id);
            SaveSystem.Data.equipped = id;
            SaveSystem.Save();
            if (unit.rig && unit.rig.weapon)
            {
                unit.rig.SetSheathed(false);
                if (isAldric) Models.BuildSword(unit.rig.weapon, sword);
                else Models.CatDaggers(unit.rig, transform, sword);   // kedi: iki hançer
            }
            RecalcStats();
            Fx.Burst(unit.Pos + Vector3.up, sword.RarityColor, 30, 3f, 0.3f, 0.8f, -0.5f, true);
            AudioFX.Play("chest");
            PortraitStudio.I?.RefreshHeroSword();
        }

        public void AddXp(int xp)
        {
            var d = SaveSystem.Data;
            d.xp += xp;
            int cap = GameManager.I != null ? MaxLevelFor(GameManager.I.Chapter) : 99;
            if (d.level >= cap) { d.xp = Mathf.Min(d.xp, XpNext - 1); return; }   // bölüm tavanı: sonraki bölümde devam
            while (d.xp >= XpNext && d.level < cap)
            {
                d.xp -= XpNext;
                d.level++;
                RecalcStats(true);
                // WC3: kısa, dar altın ışık sütunu; savaşı kapatan dev parıltı yok
                Fx.Pillar(unit.Pos, new Color(1f, 0.85f, 0.4f), 4f, 0.45f, 0.9f);
                // (seviye yazısı üstteki bildirimde; kahramanın üstünde ikinci dev yazı yok)
                AudioFX.Play("levelup", 0.8f, 0);
                UI.I?.Toast(Loc.T("Level") + " " + d.level + "!  +48 " + Loc.T("health") + ", +4 " + Loc.T("damage"));
                // Yetenek puanı ipucu sadece ilk seferde (her seviyede uzun yazı amatör duruyordu; "+" düğmeleri zaten parlıyor)
                if (!isAldric && PlayerPrefs.GetInt("ks_hint_skillpoint", 0) == 0) { PlayerPrefs.SetInt("ks_hint_skillpoint", 1); UI.I?.Toast(Loc.T("Skill point gained! Tap + on an ability to learn or upgrade it.")); }
                PackFx.Spawn("levelup", unit.Pos, 0.6f, 2f, transform);
            }
        }

        void Update()
        {
            if (unit.Dead) return;
            float dt = Time.deltaTime;
            mana = Mathf.Min(maxMana, mana + manaRegen * dt);
            // WoW: 5 sn hasar almayınca hızlı can yenilenmesi (%5/sn), dövüşte yavaş (%0.6/sn) — can basma yeteneği yok
            if (!unit.Dead && unit.hp < unit.maxHp) unit.hp = Mathf.Min(unit.maxHp, unit.hp + unit.maxHp * (Time.time - lastHurt > 5f ? 0.05f : 0.006f) * dt);
            if (Stealthed && Time.time > stealthEnd) BreakStealth();   // 10 sn doldu: gizlilik biter, bekleme başlar
            if (Stealthed && stealthMat != null) Mat.SetFxColor(stealthMat, new Color(0.3f, 0.42f, 0.8f, 0.32f + 0.06f * Mathf.Sin(Time.time * 4.5f)));   // şeffaf ama şekli okunur (WoW gizliliği)   // gölge titreşimi
            foreach (var a in abilities) if (a.cd > 0 && !(Stealthed && a == shadowAbility)) a.cd -= dt;
            if (attackTimer > 0) attackTimer -= dt;
            if (lockT > 0) lockT -= dt;

            // Bekleyen kılıç darbesi (animasyon zamanlaması)
            if (pendingHitT >= 0)
            {
                pendingHitT -= dt;
                if (pendingHitT < 0) ResolveBasicHit();
            }

            FindInteractable();
            UpdateSheath();
            if (rollCd > 0) rollCd -= dt;
            if (GameManager.CanControl) scriptedDir = Vector3.zero;
            if (!GameManager.CanControl) { unit.Move(scriptedDir, dt, 0.5f); return; }   // ara sahnede yürütülebilir (arena girişi)
            if (unit.stunTime > 0) { moveTarget = null; unit.Move(Vector3.zero, dt); return; }   // sersem: hareket/saldırı yok
            // Boşta bekleme (kullanıcı, 2.12 gece): kedi 12 sn hiç oynanmazsa (savaş dışında) diz çöker; hareket/tuş gelince ayağa kalkar
            if (!isAldric && unit.rig != null)
            {
                bool anyInput = Input.anyKey || Input.touchCount > 0 || Joystick.Active || moveTarget != null || attackTarget != null;
                if (afkKneel)
                {
                    if (anyInput) { afkKneel = false; idleFor = 0f; unit.rig.Play("standup", 1.4f); lockT = Mathf.Max(lockT, 1.2f); }
                    else { unit.Move(Vector3.zero, dt); return; }
                }
                else
                {
                    bool calm = !anyInput && Time.time - lastCombat > 4f && unit.rig.speed01 < 0.05f && unit.rig.action == "";
                    idleFor = calm ? idleFor + dt : 0f;
                    if (idleFor > 12f && unit.rig.PlayState("Kneel", 0.4f)) afkKneel = true;
                }
            }

            ReadKeyboard();
            if (attackTarget != null && (attackTarget.Dead || !attackTarget.isActiveAndEnabled || KS.FlatDist(unit.Pos, attackTarget.Pos) > 30f)) attackTarget = null;
            if (unit.rig) unit.rig.lookTarget = attackTarget != null ? attackTarget.transform : null;   // gövde/kafa hedefe döner

            // WoW Classic klavye (arkadan kamera): A/D döndürür, W ileri, S geri geri yürür (yavaş), sağ tık basılıyken A/D yana kayar.
            // Hareket otomatik saldırıyı kesmez: hedef menzilde ve öndeyse yürürken de vurur (üst gövde katmanı).
            KeyboardDriving = false;
            if (CameraRig.Chase && !Joystick.Active && (kbFwd != 0 || kbSide != 0))
            {
                KeyboardDriving = true;
                bool strafe = Input.GetMouseButton(1);
                if (!strafe && kbSide != 0 && lockT <= 0) transform.Rotate(0, kbSide * TurnRate * unit.turnMul * dt, 0, Space.World);
                var dir = transform.forward * kbFwd + (strafe ? transform.right * kbSide : Vector3.zero);
                if (dir.sqrMagnitude > 0.01f && lockT <= 0)
                {
                    moveTarget = null; pendingUse = null; autoChase = false;
                    bool back = kbFwd < 0 && !(strafe && kbSide != 0);
                    if (unit.rig) unit.rig.moveDir = back ? -1f : 1f;
                    unit.Move(dir.normalized, dt, back ? 0.55f : 1f, true);
                }
                else { if (unit.rig) unit.rig.moveDir = 1f; unit.Move(Vector3.zero, dt); }
                SwingWhileMoving();
                return;
            }
            if (unit.rig) unit.rig.moveDir = 1f;

            Vector3 input = new Vector3(joystick.x, 0, joystick.y);
            if (input.sqrMagnitude > 0.02f)
            {
                moveTarget = null; pendingUse = null; autoChase = false;
                if (lockT <= 0) unit.Move(CameraRig.I.ToWorldDir(input), dt, Mathf.Clamp01(input.magnitude * 1.3f));
                SwingWhileMoving();
                return;
            }

            if (lockT > 0) { unit.Move(Vector3.zero, dt); return; }

            if (attackTarget != null && (attackTarget.Dead || !attackTarget.isActiveAndEnabled)) attackTarget = null;

            if (attackTarget != null && Stealthed) { unit.Move(Vector3.zero, dt); return; }   // gizliyken hedef seçili kalır, kendiliğinden saldırmaz
            if (attackTarget != null)
            {
                float reach = unit.attackRange + attackTarget.radius;
                if (KS.FlatDist(unit.Pos, attackTarget.Pos) > reach)
                {
                    // Elle uzaklaşıldıysa (WoW) hedefe kendiliğinden koşmaz; hedef seçili kalır, menzile girince vurur
                    if (autoChase) unit.MoveTo(attackTarget.Pos, Unit.MeleeStop(unit, attackTarget), dt); else unit.Move(Vector3.zero, dt);
                }
                else
                {
                    unit.Move(Vector3.zero, dt);
                    unit.Face(attackTarget.Pos - unit.Pos, dt, 20f);
                    bool facing = Vector3.Angle(transform.forward.Flat(), (attackTarget.Pos - unit.Pos).Flat()) < 35f;   // WC3: önce hedefe döner
                    if (attackTimer <= 0 && facing) BasicAttack(attackTarget);
                }
                return;
            }

            if (moveTarget.HasValue)
            {
                // Dokunulan objenin menziline girince dur ve kullan
                if (pendingUse != null && pendingUse.available && KS.FlatDist(unit.Pos, pendingUse.transform.position) <= pendingUse.range * 0.9f)
                { moveTarget = null; var u2 = pendingUse; pendingUse = null; unit.Move(Vector3.zero, dt); u2.Use(); return; }
                if (unit.MoveTo(moveTarget.Value, 0.15f, dt)) { moveTarget = null; if (pendingUse != null && pendingUse.available) pendingUse.Use(); pendingUse = null; }
                return;
            }

            unit.Move(Vector3.zero, dt);
            // Boşta: yakındaki düşmana otomatik saldır (WC3 "acquire")
            var near = Unit.Nearest(unit.Pos, Team.Enemy, 4.5f);
            if (near != null && near.isActiveAndEnabled) attackTarget = near;
        }

        /// <summary>Arkadan kamerada klavyeyle (WoW) sürülüyor mu? Kamera kahramanın arkasına bunu izleyerek geçer.</summary>
        public static bool KeyboardDriving;
        const float TurnRate = 190f;   // A/D dönüş hızı (derece/sn)
        float kbFwd, kbSide;
        bool autoChase = true;

        /// <summary>WoW: yürürken otomatik saldırı — hedef menzilde ve önündeyse (±60°) vuruş üst gövdede oynar, bacaklar yürür.</summary>
        void SwingWhileMoving()
        {
            var t = attackTarget;
            if (t == null || lockT > 0) return;
            float reach = unit.attackRange + t.radius;
            if (KS.FlatDist(unit.Pos, t.Pos) > reach) return;
            if (Vector3.Angle(transform.forward.Flat(), (t.Pos - unit.Pos).Flat()) > 60f) return;
            if (attackTimer <= 0 && pendingHitT < 0) BasicAttack(t);
        }

        void ReadKeyboard()
        {
            var k = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) k.y += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) k.y -= 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) k.x -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) k.x += 1;
            if (Input.GetMouseButton(0) && Input.GetMouseButton(1)) k.y = Mathf.Max(k.y, 1);   // WoW: iki fare tuşu = ileri koş
            kbFwd = k.y; kbSide = k.x;
            if (CameraRig.Chase) { if (!Joystick.Active) joystick = Vector2.zero; }   // arkadan kamerada klavye ayrı yoldan (dönüş/geri yürüme)
            else if (k != Vector2.zero) joystick = k.normalized;
            else if (!Joystick.Active) joystick = Vector2.zero;

            if (isAldric)
            {
                if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Alpha1)) Cast(0);
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Alpha2)) Cast(1);
                if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.Alpha3)) Cast(2);
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Alpha4)) Cast(3);
                if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Alpha5)) Cast(5);
                // Yuvarlanma (Shift): 4 sn bekleme
                if (Input.GetKeyDown(KeyCode.LeftShift) && rollCd <= 0 && lockT <= 0 && unit.rig != null && unit.rig.HasRoll) { rollCd = 4f; StartCoroutine(DoRoll()); }
            }
            else
            {
                // Kedi: sade 4 yetenek + ulti (Q, E, Shift, V + R)
                if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Alpha1)) CastId("cleave");
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Alpha2)) CastId("spin");
                if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.Alpha3)) CastId("dash");
                if (Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.Alpha4)) CastId("shadow");
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Alpha5)) CastId("ulti");
            }
            if (Input.GetKeyDown(KeyCode.Space)) AttackNearest();
            if (Input.GetKeyDown(KeyCode.Tab)) CycleTarget();
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return)) Interact();
            if (Input.GetKeyDown(KeyCode.H)) DrinkPotion();
            if (Input.GetKeyDown(KeyCode.J)) DrinkManaPotion();
            if (Input.GetKeyDown(KeyCode.L)) AutoLearn();
        }

        // ---------------------------------------------------------------- Komutlar (UI da çağırır)
        /// <summary>
        /// WC3 saldırı iptali: vuruş noktasından (darbe inmeden) önce hareket emri verilirse saldırı iptal olur, hasar yok,
        /// saldırı beklemesi sıfırlanır. Darbe indikten sonra hareket = geri savuruşu kesmek (animasyon yürüyüşe geçer).
        /// </summary>
        void CancelSwing()
        {
            if (pendingHitT < 0) return;
            pendingHitT = -1; pendingHitTarget = null; attackTimer = 0f;
        }

        Interactable pendingUse;   // dokunulan etkileşimli obje: yürü, varınca kullan

        /// <summary>Etkileşimli objeye dokunuldu: menzildeyse hemen kullan, değilse ona yürü ve varınca kullan.</summary>
        public void CommandInteract(Interactable it)
        {
            if (it == null || !it.available) return;
            if (KS.FlatDist(unit.Pos, it.transform.position) <= it.range) { it.Use(); return; }
            CommandMove(it.transform.position);
            pendingUse = it;
        }

        public void CommandMove(Vector3 p)
        {
            CancelSwing();
            pendingUse = null;
            moveTarget = p;
            attackTarget = null;
            ClickMarker.Show(p, new Color(0.4f, 1f, 0.5f));
        }

        public void CommandAttack(Unit u)
        {
            pendingUse = null;
            attackTarget = u; autoChase = true;
            moveTarget = null;
            ClickMarker.Show(u.Pos, new Color(1f, 0.3f, 0.3f));
        }

        /// <summary>WoW Tab: önde/yakında sıradaki düşmanı hedefler ve saldırır.</summary>
        public void CycleTarget()
        {
            var list = new List<Unit>();
            foreach (var u in Unit.All) if (u.team == Team.Enemy && !u.Dead && u.isActiveAndEnabled && KS.FlatDist(unit.Pos, u.Pos) < 22f) list.Add(u);
            if (list.Count == 0) return;
            list.Sort((a, b) => KS.FlatDist(unit.Pos, a.Pos).CompareTo(KS.FlatDist(unit.Pos, b.Pos)));
            int i = attackTarget != null ? list.IndexOf(attackTarget) : -1;
            CommandAttack(list[(i + 1) % list.Count]);
        }

        public void AttackNearest()
        {
            var t = Unit.Nearest(unit.Pos, Team.Enemy, 9f);
            if (t != null) CommandAttack(t);
            else if (attackTimer <= 0 && lockT <= 0)
            {
                // Boşa savuruş (eğlence için)
                unit.rig.Play(altSwing ? "attack2" : "attack", 0.5f);
                altSwing = !altSwing;
                attackTimer = unit.attackCooldown;
                AudioFX.Play("swing", 0.5f);
            }
        }

        void BasicAttack(Unit t)
        {
            if (Stealthed) return;   // gizliyken otomatik saldırı yok (hedef sadece seçilir)
            EnterCombat();
            attackTimer = unit.attackCooldown;
            // Aldric iki elli ağır savuruş (TwoHandedGrip): daha uzun, vuruş kılıcın indiği anda
            float swingDur = isAldric ? ArslanAI.SwingDur : 0.75f;   // kedi (5.12): Mixamo "Stabbing" saplama klipleri
            unit.rig.Play(altSwing ? "attack2" : "attack", swingDur);
            altSwing = !altSwing;
            pendingHitT = isAldric ? ArslanAI.SwingImpact : 0.27f;   // bıçak 0.27 sn'de saplanır
            pendingHitTarget = t;
            AudioFX.Play("swing", 0.45f);
        }

        void ResolveBasicHit()
        {
            var t = pendingHitTarget;
            if (t == null || t.Dead) return;
            if (KS.FlatDist(unit.Pos, t.Pos) > unit.attackRange + t.radius + 0.6f) return;
            bool crit = Random.value < unit.critChance;
            float dmg = unit.damage * Random.Range(0.9f, 1.1f) * (crit ? 2f : 1f);
            t.TakeDamage(dmg, unit, crit);
            var hp = t.Pos + Vector3.up * 0.9f + (unit.Pos - t.Pos).normalized * 0.3f;
            Fx.Burst(hp, crit ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.95f, 0.85f), crit ? 22 : 12, crit ? 5f : 3.5f, 0.1f, 0.3f, 1.5f, true, 0.15f);
            Fx.Burst(hp, new Color(0.85f, 0.15f, 0.15f), crit ? 10 : 5, 2.5f, 0.12f, 0.45f, 3f, false, 0.1f);
            if (lifesteal > 0) unit.hp = Mathf.Min(unit.maxHp, unit.hp + dmg * lifesteal);
            if (sword.burnDps > 0) t.SetBurn(sword.burnDps, 3f, unit);
            Fx.Slash(unit.Pos, transform.eulerAngles.y + (altSwing ? 20 : -20), sword.glow.maxColorComponent > 0.3f ? sword.glow : new Color(1f, 0.95f, 0.8f), 1.8f, 110f);
            AudioFX.Play(crit ? "crit" : "hit", 0.7f);
            if (crit) PackFx.Spawn("crit_hit", t.Pos + Vector3.up, 0.55f, 1.2f);
            else PackFx.Spawn("hit_small", t.Pos + Vector3.up, 0.6f, 1f);
            if (crit) CameraRig.I.Shake(0.12f, 0.15f);
        }

        public void Interact()
        {
            if (nearInteract != null && GameManager.CanControl) nearInteract.Use();
        }

        float powerMul = 1f;
        int powerGen;
        System.Collections.IEnumerator PowerWindow(float mul, float dur)
        {
            // Üst üste yeteneklerde son pencere geçerli; eski pencerenin bitişi yenisini erken kapatmaz
            int gen = ++powerGen;
            unit.damage /= powerMul; powerMul = mul; unit.damage *= powerMul;
            yield return new WaitForSeconds(dur);
            if (gen != powerGen) yield break;
            unit.damage /= powerMul; powerMul = 1f;
        }

        public void DrinkManaPotion()
        {
            var d = SaveSystem.Data;
            if (d.manaPotions <= 0 || mana >= maxMana) { AudioFX.Play("wrong", 0.3f); return; }
            d.manaPotions--; SaveSystem.Save();
            mana = Mathf.Min(maxMana, mana + maxMana * 0.6f);
            Fx.Burst(unit.Pos + Vector3.up, new Color(0.35f, 0.55f, 1f), 25, 2f, 0.25f, 0.8f, -0.6f);
            AudioFX.Play("magic", 0.6f, 0);
        }

        public void DrinkPotion()
        {
            var d = SaveSystem.Data;
            if (d.potions <= 0 || unit.hp >= unit.maxHp) { AudioFX.Play("wrong", 0.3f); return; }
            d.potions--;
            unit.Heal(unit.maxHp * 0.5f);
            mana = Mathf.Min(maxMana, mana + 30);
            Fx.Burst(unit.Pos + Vector3.up, new Color(1f, 0.3f, 0.4f), 25, 2f, 0.25f, 0.8f, -0.6f);
            AudioFX.Play("heal", 0.7f, 0);
        }

        void FindInteractable()
        {
            Interactable best = null;
            float bd = 999;
            foreach (var it in Interactable.All)
            {
                if (!it.available) continue;
                float d = KS.FlatDist(unit.Pos, it.transform.position);
                if (d <= it.range && d < bd) { bd = d; best = it; }
            }
            nearInteract = best;
        }

        // ---------------------------------------------------------------- Yetenekler
        public int AbilityIndex(string id) { for (int i = 0; i < abilities.Length; i++) if (abilities[i].id == id) return i; return -1; }
        public bool CastId(string id) { int i = AbilityIndex(id); return i >= 0 && Cast(i); }
        public bool Cast(int i)
        {
            if (!GameManager.CanControl || unit.Dead || i < 0 || i >= abilities.Length) return false;
            var a = abilities[i];
            if (!a.Unlocked)
            {
                // Kalıntı eksikse adını göster; sadece öğrenilmemişse yazı yok ("+" düğmesi zaten parlıyor)
                var rel = a.RelicOk ? null : Relics.Get(a.requiresRelic);
                if (rel != null) FloatingText.Show(unit.Pos + Vector3.up * 2.3f, Loc.T("Locked: ") + Loc.T(rel.name), new Color(0.7f, 0.7f, 0.8f), 0.9f);
                AudioFX.Play("wrong", 0.25f); return false;
            }
            if (a.id == "shadow") return CastShadow(a);   // iki aşamalı: gizlilik → (tekrar bas) infaz
            if (a.cd > 0) { AudioFX.Play("wrong", 0.25f); return false; }
            if (mana < a.manaCost) { FloatingText.Show(unit.Pos + Vector3.up * 2.3f, "Not enough mana", new Color(0.5f, 0.7f, 1f), 0.9f); AudioFX.Play("wrong", 0.25f); return false; }
            bool aldricHere = summon != null && !summon.unit.Dead;
            if (a.id == "ulti" && aldricHere && !summon.permanent) { FloatingText.Show(unit.Pos + Vector3.up * 2.3f, "Aldric is already with you!", Pal.UIGold, 0.9f); return false; }
            if (a.id == "shadow")
            {
                var st = ShadowTarget(out bool bossOnly);
                if (st == null) { FloatingText.Show(unit.Pos + Vector3.up * 2.3f, bossOnly ? "Bosses cannot be executed!" : "No target", new Color(0.8f, 0.6f, 1f), 0.9f); AudioFX.Play("wrong", 0.25f); return false; }
            }
            if (a.id == "combo" && !aldricHere) { FloatingText.Show(unit.Pos + Vector3.up * 2.3f, "Aldric must be at your side!", Pal.UIGold, 0.9f); AudioFX.Play("wrong", 0.25f); return false; }

            BreakStealth();   // başka yetenek kullanmak gizliliği bozar
            mana -= a.manaCost;
            a.cd = a.cooldown * (1f - 0.1f * Mathf.Max(0, a.Rank - 1));   // derece: bekleme süresi kısalır
            if (a.Power > 1.01f) StartCoroutine(PowerWindow(a.Power, 2.5f));   // derece: hasar/iyileştirme artar
            EnterCombat();
            moveTarget = null;

            // Hedefe dön
            var target = attackTarget ?? Unit.Nearest(unit.Pos, Team.Enemy, 6f);
            if (target != null) unit.FaceInstant(target.Pos - unit.Pos);

            Barks.Hero(unit, a.id);
            AbilityHitUntil = Time.time + (a.id == "spin" ? 1.8f : 1.1f);   // bu sürede yetenek vuruşu büyü keser (WoW kick)
            switch (a.id)
            {
                case "cleave": StartCoroutine(DoCleave()); break;
                case "spin": StartCoroutine(DoSpin()); break;
                case "light": DoLight(); break;
                case "ulti":
                    if (aldricHere && summon.permanent) summon.Fury(10f);
                    else StartCoroutine(DoUlti());
                    break;
                case "lion_cleave": StartCoroutine(DoCleave(3.3f, 2.2f)); break;
                case "shield_charge": StartCoroutine(DoDash(true)); break;
                case "lion_onslaught": lockT = 3.3f / 0.85f; StartCoroutine(ArslanAI.LionheartOnslaught(unit, Team.Enemy)); break;
                case "holy": StartCoroutine(Skills.HolyHeal(unit, unit, 0.3f, false)); lockT = 0.6f; break;
                case "fire_nova": lockT = 1.5f; StartCoroutine(Skills.FireNova(unit, unit.damage * 3.2f, Team.Enemy, 7.5f)); CameraRig.I.HitStop(0.08f); break;
                case "combo": StartCoroutine(DoCombo()); break;
                case "dash": StartCoroutine(DoDash()); break;
                case "shadow": StartCoroutine(DoShadowstep(ShadowTarget(out _))); break;
            }
            return true;
        }

        // ---------------------------------------------------------------- Gölge Adımı İnfazı (iki aşama)
        // 1. basış: seçili hedef şart (yoksa kullanılamaz). 10 sn gizlilik: yarı saydam gölge, düşmanlar göremez, yavaş yürüyüş.
        // 2. basış (gizliyken): seçili hedefin arkasında belirir, ağır çekimde iki hançerle saplar. Saldırmak gizliliği bozar.
        public bool Stealthed => stealthEnd > 0f;
        float stealthEnd; Ability shadowAbility;
        const float StealthSpeed = 0.55f;
        Renderer[] stealthR; Material[][] stealthOrig; static Material stealthMat;

        bool CastShadow(Ability a)
        {
            var t = attackTarget;
            bool valid = t != null && !t.Dead && t.isActiveAndEnabled && t.team == Team.Enemy;
            if (Stealthed)
            {
                if (!valid) { FloatingText.Show(unit.Pos + Vector3.up * 2.3f, "Select a target first!", new Color(0.8f, 0.6f, 1f), 0.9f); AudioFX.Play("wrong", 0.25f); return false; }
                if (t.isBoss) { FloatingText.Show(unit.Pos + Vector3.up * 2.3f, "Bosses cannot be executed!", new Color(0.8f, 0.6f, 1f), 0.9f); AudioFX.Play("wrong", 0.25f); return false; }
                if (KS.FlatDist(unit.Pos, t.Pos) > 16f) { FloatingText.Show(unit.Pos + Vector3.up * 2.3f, "Too far", new Color(0.8f, 0.6f, 1f), 0.9f); AudioFX.Play("wrong", 0.25f); return false; }
                StartCoroutine(DoShadowstep(t));
                return true;
            }
            if (a.cd > 0) { AudioFX.Play("wrong", 0.25f); return false; }
            if (!valid) { FloatingText.Show(unit.Pos + Vector3.up * 2.3f, "Select a target first!", new Color(0.8f, 0.6f, 1f), 0.9f); AudioFX.Play("wrong", 0.25f); return false; }
            if (t.isBoss) { FloatingText.Show(unit.Pos + Vector3.up * 2.3f, "Bosses cannot be executed!", new Color(0.8f, 0.6f, 1f), 0.9f); AudioFX.Play("wrong", 0.25f); return false; }
            if (mana < a.manaCost) { FloatingText.Show(unit.Pos + Vector3.up * 2.3f, "Not enough mana", new Color(0.5f, 0.7f, 1f), 0.9f); AudioFX.Play("wrong", 0.25f); return false; }
            mana -= a.manaCost;
            shadowAbility = a;
            EnterStealth(10f);
            return true;
        }

        /// <summary>Test botu: hedef aramadan gizliliğe gir.</summary>
        public void DebugStealth(float dur) => EnterStealth(dur);

        void EnterStealth(float dur)
        {
            stealthEnd = Time.time + dur;
            unit.stealthed = true; unit.moveSpeed *= StealthSpeed; if (unit.rig) unit.rig.sneak = true;   // gizlice, yavaş yürüyüş (WoW)
            CancelSwing(); attackTimer = 0.2f;
            var blue = KS.Hex("6fb0ff");
            Fx.Burst(unit.Pos + Vector3.up * 0.8f, new Color(0.08f, 0.14f, 0.32f, 0.85f), 30, 1.6f, 0.5f, 0.9f, -0.2f, false, 0.6f);
            Fx.Shockwave(unit.Pos, blue, 1.8f, 0.4f);
            AudioFX.Play("magic", 0.6f, 0);
            FloatingText.Show(unit.Pos + Vector3.up * 2.4f, "Stealth", blue, 1f);
            // Yarı saydam gölge görünüm (oyuncu kendini görsün, düşman göremesin)
            if (stealthMat == null) { stealthMat = new Material(Mat.FxAlpha(new Color(0.22f, 0.34f, 0.7f, 0.2f))); }   // daha şeffaf; Update'te hafif titreşir
            stealthR = unit.rig != null && unit.rig.model != null ? unit.rig.model.GetComponentsInChildren<Renderer>() : new Renderer[0];
            stealthOrig = new Material[stealthR.Length][];
            for (int i = 0; i < stealthR.Length; i++)
            {
                stealthOrig[i] = stealthR[i].sharedMaterials;
                var arr = new Material[stealthOrig[i].Length]; for (int k = 0; k < arr.Length; k++) arr[k] = stealthMat;
                stealthR[i].sharedMaterials = arr;
            }
            // Peşindeki düşmanlar izini kaybeder
            foreach (var e in Unit.All) { var ai = e.GetComponent<EnemyAI>(); if (ai != null && !e.isBoss) ai.LoseTarget(unit); }
        }

        void BreakStealth(bool startCooldown = true)
        {
            if (!Stealthed) return;
            stealthEnd = 0f; unit.stealthed = false; unit.moveSpeed /= StealthSpeed; if (unit.rig) unit.rig.sneak = false;
            if (stealthR != null)
                for (int i = 0; i < stealthR.Length; i++) if (stealthR[i] != null) stealthR[i].sharedMaterials = stealthOrig[i];
            stealthR = null;
            if (startCooldown && shadowAbility != null) shadowAbility.cd = shadowAbility.cooldown * (1f - 0.1f * Mathf.Max(0, shadowAbility.Rank - 1));
            Fx.Burst(unit.Pos + Vector3.up * 0.8f, new Color(0.08f, 0.14f, 0.32f, 0.7f), 16, 1.4f, 0.4f, 0.7f, -0.2f, false, 0.4f);
        }

        /// <summary>Gölge Adımı hedefi: seçili/yakın (14 m) boss olmayan düşman. bossOnly: yakında sadece boss var.</summary>
        Unit ShadowTarget(out bool bossOnly)
        {
            bossOnly = false;
            if (attackTarget != null && !attackTarget.Dead && KS.FlatDist(unit.Pos, attackTarget.Pos) < 14f)
            {
                if (!attackTarget.isBoss) return attackTarget;
                bossOnly = true;
            }
            Unit best = null; float bd = 14f;
            foreach (var u in Unit.All)
            {
                if (u == null || u.Dead || u.team != Team.Enemy || !u.isActiveAndEnabled) continue;
                float d = KS.FlatDist(unit.Pos, u.Pos);
                if (d >= bd) continue;
                if (u.isBoss) { bossOnly = true; continue; }
                best = u; bd = d;
            }
            if (best != null) bossOnly = false;
            return best;
        }

        /// <summary>
        /// Gölge Adımı (rogue): okunaklı, acelesiz üç adım — (1) mor dumanla görünmez olur, hedefin altında mor işaret belirir,
        /// (2) ~1 sn sonra hedefin ARKASINDA belirir (kısa hazırlık), (3) iki hançerle infaz eder. Bosslara işlemez.
        /// </summary>
        System.Collections.IEnumerator DoShadowstep(Unit t)
        {
            if (t == null) yield break;
            var purple = KS.Hex("6fb0ff");   // simgeyle aynı mavi
            lockT = 1.6f; unit.invulnerable = 1.4f; attackTarget = t;
            BreakStealth();   // gizlilikten çıkış: bekleme süresi şimdi başlar
            var model = unit.rig != null ? unit.rig.model : null;
            if (model) model.gameObject.SetActive(false);
            Fx.Burst(unit.Pos + Vector3.up * 0.8f, new Color(0.08f, 0.14f, 0.32f, 0.85f), 24, 1.6f, 0.5f, 0.9f, -0.2f, false, 0.6f);
            Fx.Telegraph(t.Pos, 1.3f, 0.35f, purple);
            yield return new WaitForSeconds(0.25f);
            if (t == null || t.Dead) { if (model) model.gameObject.SetActive(true); lockT = 0; yield break; }
            var behind = t.Pos - t.transform.forward.Flat().normalized * (t.radius + 0.9f);
            transform.position = World.Resolve(behind, unit.radius);
            unit.FaceInstant(t.Pos - unit.Pos);
            if (model) model.gameObject.SetActive(true);
            Fx.Burst(unit.Pos + Vector3.up * 0.8f, new Color(0.08f, 0.14f, 0.32f, 0.85f), 24, 1.4f, 0.45f, 0.8f, -0.2f, false, 0.5f);
            AudioFX.Play("dodge", 0.7f, 0);
            // Ağır çekim: arkada belirme ve saplama yavaşça görünsün
            Time.timeScale = GameManager.Speed * 0.3f;
            yield return new WaitForSecondsRealtime(0.35f);
            // İnfaz: iki hançeri sırttan saplar
            unit.rig.Play("attack2", 0.6f);
            yield return new WaitForSeconds(0.22f);
            if (t != null && !t.Dead)
            {
                Fx.Slash(unit.Pos, transform.eulerAngles.y, purple, 2.2f, 120f, 0.35f);
                Fx.Burst(t.Pos + Vector3.up * 0.9f, purple, 36, 3.5f, 0.2f, 0.7f, 0.5f, true, 0.3f);
                t.hp = Mathf.Min(t.hp, 1f);   // infaz: dev "CRIT 19883" sayısı yerine normal kritik vuruş görünsün
                t.TakeDamage(unit.damage * 2f, unit, true);
                FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.6f), "EXECUTED!", purple, 1.3f);
                AudioFX.Play("crit", 1f, 0);
                CameraRig.I.Shake(0.2f, 0.25f);
            }
            yield return new WaitForSecondsRealtime(0.45f);
            if (!GameManager.Paused) Time.timeScale = GameManager.Speed;
            lockT = 0.3f;
        }

        System.Collections.IEnumerator DoCleave(float range = 2.9f, float mult = 2f)
        {
            lockT = 0.45f;
            unit.rig.Play("cleave", 0.5f);
            AudioFX.Play("swing", 0.8f, 0.02f);
            yield return new WaitForSeconds(0.2f);
            var hits = Unit.InCone(unit.Pos, transform.forward, range, 150f, Team.Enemy);
            Fx.Slash(unit.Pos, transform.eulerAngles.y, KS.Hex("ffd27a"), range, 150f, 0.3f);
            foreach (var h in hits)
            {
                bool crit = Random.value < unit.critChance;
                h.TakeDamage(unit.damage * mult * (crit ? 2 : 1), unit, crit);
                if (sword.burnDps > 0) h.SetBurn(sword.burnDps, 3f, unit);
                // Geri itme
                var push = (h.Pos - unit.Pos).Flat().normalized * (h.isBoss ? 0.1f : 0.8f);
                h.transform.position = World.Resolve(h.Pos + push, h.radius);
            }
            if (hits.Count > 0) { AudioFX.Play("hit", 0.9f); CameraRig.I.Shake(0.15f, 0.2f); CameraRig.I.HitStop(0.05f); }
        }

        System.Collections.IEnumerator DoSpin()
        {
            lockT = 0.75f;
            unit.rig.Play("spin", 0.8f);
            AudioFX.Play("spin", 0.8f, 0);
            if (!PackFx.Spawn(sword.burnDps > 0 ? "fire_trail" : "spin_trail", unit.Pos + Vector3.up * 0.9f, 0.9f, 1.2f, transform))
                PackFx.Spawn("spin", unit.Pos + Vector3.up * 0.8f, 1f, 1.2f, transform);
            // Dönerken etrafında mavi kılıç kasırgası
            var whirl = Fx.Loop(transform, new Vector3(0, 0.8f, 0), KS.Hex("7ad7ff"), 90, 3.5f, 0.28f, 0.35f, 0f, 1.4f, true);
            var wsh = whirl.shape; wsh.shapeType = ParticleSystemShapeType.Circle; wsh.radius = 1.6f;
            Destroy(whirl.gameObject, 1.1f);
            whirl.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            whirl.Play();
            StartCoroutine(StopAfter(whirl, 0.75f));
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.22f);
                Fx.Shockwave(unit.Pos, KS.Hex("7ad7ff"), 3.2f, 0.35f);
                Fx.Slash(unit.Pos, transform.eulerAngles.y + i * 120f, KS.Hex("a8e6ff"), 3f, 200f, 0.25f);
                foreach (var h in Unit.InRadius(unit.Pos, 3.1f, Team.Enemy))
                {
                    bool crit = Random.value < unit.critChance;
                    h.TakeDamage(unit.damage * 1.2f * (crit ? 2 : 1), unit, crit);
                }
                CameraRig.I.Shake(0.08f, 0.1f);
            }
        }

        System.Collections.IEnumerator StopAfter(ParticleSystem ps, float t)
        {
            yield return new WaitForSeconds(t);
            if (ps) ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        void DoLight()
        {
            lockT = 0.4f;
            unit.rig.Play("cast", 0.6f);
            unit.Heal(unit.maxHp * 0.35f);   // derece: iyileştirme +%35
            unit.shieldTime = 6f;
            Fx.Pillar(unit.Pos, KS.Hex("fff1a8"), 7f, 0.8f, 1.6f);
            Fx.Burst(unit.Pos + Vector3.up, KS.Hex("fff1a8"), 40, 2.5f, 0.3f, 1.2f, -0.4f, true, 0.6f);
            ShieldBubble.Attach(unit, 6f, KS.Hex("ffe48a"));
            AudioFX.Play("heal", 0.8f, 0);
        }

        /// <summary>
        /// Yuvarlanma (kullanıcının Mixamo "Stand To Roll" klibi; kedi ve Aldric): yönüne döner, ileri yuvarlanır, kısa dokunulmazlık.
        /// </summary>
        public static System.Collections.IEnumerator RollCo(Unit u, Vector3 dir, float dist)
        {
            dir.y = 0; if (dir.sqrMagnitude < 0.01f) dir = u.transform.forward; dir.Normalize();
            u.FaceInstant(dir);
            u.invulnerable = Mathf.Max(u.invulnerable, 0.55f);
            u.rig?.Play("roll", 1.15f);
            AudioFX.Play("dodge", 0.7f, 0);
            Fx.Burst(u.Pos + Vector3.up * 0.2f, new Color(0.6f, 0.55f, 0.5f, 0.7f), 10, 2f, 0.3f, 0.5f, -0.1f, false, 0.6f);
            const float RollT = 0.6f;   // klibin yuvarlanma kısmı (2x hızda); sonrası kalkış
            for (float t = 0; t < RollT && !u.Dead; t += Time.deltaTime)
            {
                float k = 1f - t / RollT;   // başta hızlı, sona doğru yavaşlar
                u.transform.position = World.Resolve(u.Pos + dir * (dist / RollT) * 1.6f * k * Time.deltaTime, u.radius);
                yield return null;
            }
        }

        float rollCd;
        bool afkKneel; float idleFor;
        System.Collections.IEnumerator DoRoll()
        {
            Vector3 dir = joystick.sqrMagnitude > 0.05f ? CameraRig.I.ToWorldDir(new Vector3(joystick.x, 0, joystick.y)) : transform.forward;
            lockT = 0.75f;
            yield return RollCo(unit, dir, 5f);
        }

        System.Collections.IEnumerator DoDash(bool shieldCharge = false)
        {
            // Kedi Ay Adımı (kullanıcı, 2.12 gece): yuvarlanma klibi varsa ay ışığı izli ileri yuvarlanma
            if (!shieldCharge && unit.rig != null && unit.rig.HasRoll)
            {
                lockT = 0.75f;
                PackFx.Spawn("dash", unit.Pos, 1f, 2f);
                var trail = Fx.Loop(transform, Vector3.up * 0.5f, KS.Hex("6f9bff"), 40, 0.6f, 0.25f, 0.5f, 0, 0.3f, true);
                Vector3 rdir = joystick.sqrMagnitude > 0.05f ? CameraRig.I.ToWorldDir(new Vector3(joystick.x, 0, joystick.y)) : transform.forward;
                yield return RollCo(unit, rdir, 6f);
                if (trail) { trail.Stop(); Destroy(trail.gameObject, 1f); }
                Fx.Shockwave(unit.Pos, KS.Hex("6f9bff"), 1.8f, 0.3f);
                yield break;
            }
            Vector3 dir = joystick.sqrMagnitude > 0.05f ? CameraRig.I.ToWorldDir(new Vector3(joystick.x, 0, joystick.y)) : transform.forward;
            dir.y = 0; dir.Normalize();
            unit.FaceInstant(dir);
            lockT = 0.25f;
            unit.invulnerable = 0.35f;
            unit.rig.Play("dash", 0.4f);
            AudioFX.Play("dodge", 0.7f, 0);
            PackFx.Spawn("dash", unit.Pos, 1f, 2f);
            var hit = new System.Collections.Generic.HashSet<Unit>();
            float t = 0, dur = 0.2f, dist = 6.5f;
            while (t < dur)
            {
                float dt = Time.deltaTime;
                t += dt;
                transform.position = World.Resolve(unit.Pos + dir * dist / dur * dt, unit.radius);
                if (unit.rig) unit.rig.speed01 = 1f;
                Fx.Burst(unit.Pos + Vector3.up * 0.8f, KS.Hex("6f9bff"), 4, 0.6f, 0.4f, 0.4f, 0, false, 0.3f);
                foreach (var e in Unit.InRadius(unit.Pos, 1.3f, Team.Enemy))
                    if (hit.Add(e))
                    {
                        e.TakeDamage(unit.damage * (shieldCharge ? 1.6f : 1.2f), unit);
                        if (shieldCharge) { e.Stun(1.5f); if (!e.isBoss) e.transform.position = World.Resolve(e.Pos + dir * 2f, e.radius); }
                    }
                yield return null;
            }
            Fx.Shockwave(unit.Pos, KS.Hex("6f9bff"), 1.8f, 0.3f);
        }

        /// <summary>KOMBO: Ay ve Yemin Darbesi — Purrcival sıçrar, Aldric yere vurur, dev patlama + sersemletme.</summary>
        System.Collections.IEnumerator DoCombo()
        {
            lockT = 1.7f;
            unit.invulnerable = 1.6f;
            var target = Unit.Nearest(unit.Pos, Team.Enemy, 14f);
            var center = target != null ? target.Pos : unit.Pos + transform.forward * 3f;
            unit.FaceInstant(center - unit.Pos);
            summon.JoinCombo(center);
            unit.rig.Play("cast", 1.2f);
            AudioFX.Play("summon", 0.9f, 0);
            Fx.Pillar(unit.Pos, KS.Hex("bfe8ff"), 10f, 0.8f, 1.2f);
            // Sıçrama yayı
            var start = unit.Pos; var end = World.Resolve(center - (center - start).Flat().normalized * 1.2f, unit.radius);
            float t = 0, dur = 0.85f;
            var model = unit.rig.model;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = t / dur;
                transform.position = Vector3.Lerp(start, end, KS.EaseInOut(k));
                if (model) model.localPosition = Vector3.up * Mathf.Sin(k * Mathf.PI) * 3.2f;
                if (Random.value < 0.5f) Fx.Burst(unit.Pos + Vector3.up * (1 + Mathf.Sin(k * Mathf.PI) * 3.2f), KS.Hex("bfe8ff"), 3, 1f, 0.3f, 0.5f, 0, true);
                yield return null;
            }
            if (model) model.localPosition = Vector3.zero;
            unit.rig.Play("attack", 0.5f);
            // Çarpma
            float dmg = unit.damage * 6f + (summon != null ? summon.unit.damage * 3f : 0f);
            CameraRig.I.HitStop(0.12f);
            CameraRig.I.Shake(0.6f, 0.8f);
            PostFX.I?.Flash(1.2f);
            AudioFX.Play("slam", 1f, 0);
            Fx.Pillar(center, KS.Hex("8fe9ff"), 18f, 1.4f, 3f);
            Fx.Pillar(center, KS.Hex("ffd56b"), 14f, 1.2f, 2f);
            Fx.Shockwave(center, KS.Hex("bfe8ff"), 8f, 0.7f);
            Fx.Shockwave(center, KS.Hex("ffd56b"), 6f, 0.6f);
            Fx.Burst(center + Vector3.up, KS.Hex("e8f6ff"), 90, 8f, 0.4f, 1.2f, 0.8f, true, 1.5f);
            foreach (var e in Unit.InRadius(center, 7f, Team.Enemy))
            {
                e.TakeDamage(dmg, unit, true);
                e.Stun(2.5f);
                if (!e.isBoss) e.transform.position = World.Resolve(e.Pos + (e.Pos - center).Flat().normalized * 3f, e.radius);
            }
        }

        /// <summary>Kazanılan eşyaları karakterin üstünde göster: lacivert ay pelerini, parlayan mühür.</summary>
        public void ApplyRelicVisuals()
        {
            var rig = unit.rig;
            if (isAldric || rig == null || rig.animator != null) return;
            if (Relics.Has(Relics.MoonCloak) && rig.cape != null && transform.Find("ayAuraFx") == null)
            {
                var mr = rig.cape.GetComponent<MeshRenderer>();
                if (mr) mr.sharedMaterial = Mat.Lit(KS.Hex("1f3a9e"), 0.1f, 0.35f, KS.Hex("0a1a55"));
                var emblem = KS.Node("ayArmasi", rig.torso, new Vector3(0, 0.36f, -0.27f), new Vector3(90, 0, 0));
                KS.Part(emblem, MeshGen.Torus(0.09f, 0.022f), Mat.Lit(KS.Hex("dfe8ff"), 0.9f, 0.8f, KS.Hex("5a7dff")), Vector3.zero, Vector3.one, shadows: false);
                var aura = Fx.Loop(transform, new Vector3(0, 0.2f, 0), KS.Hex("6f9bff"), 6, 0.3f, 0.15f, 1.6f, -0.3f, 0.4f, true);
                aura.gameObject.name = "ayAuraFx";
            }
            if (Relics.Has(Relics.OathSigil) && transform.Find("muhurFx") == null)
            {
                if (rig.crownGem) Mat.SetEmission(rig.crownGem.sharedMaterial, KS.Hex("7fc8ff") * 3f);
                KS.Part(rig.torso, KS.Sphere, Mat.Lit(KS.Hex("ffd77a"), 0.9f, 0.85f, KS.Hex("ffb020") * 2f), new Vector3(0, 0.33f, 0.23f), new Vector3(0.12f, 0.12f, 0.04f), shadows: false, name: "muhur");
                var fx = Fx.Loop(transform, new Vector3(0, 1.1f, 0.2f), KS.Hex("ffcf6b"), 4, 0.2f, 0.12f, 1.2f, -0.2f, 0.15f, true);
                fx.gameObject.name = "muhurFx";
            }
        }

        /// <summary>Yeni bir bölüm eşyası kazan: sinematik efekt + kalıcı güç.</summary>
        public void GainRelic(string id)
        {
            if (Relics.Has(id)) return;
            SaveSystem.Data.relics.Add(id);
            SaveSystem.Save();
            var r = Relics.Get(id);
            RecalcStats(true);
            ApplyRelicVisuals();
            Fx.Pillar(unit.Pos, r.color, 14f, 1.6f, 2f);
            Fx.Burst(unit.Pos + Vector3.up, r.color, 70, 5f, 0.35f, 1.4f, -0.6f, true, 0.6f);
            Fx.Shockwave(unit.Pos, r.color, 6f, 0.6f);
            CameraRig.I.Shake(0.2f, 0.5f);
            AudioFX.Play("levelup", 1f, 0);
            AudioFX.Play("summon", 0.6f, 0);
            UI.I.ShowRelic(r);
        }

        System.Collections.IEnumerator DoUlti()
        {
            lockT = 1.1f;
            unit.rig.Play("cast", 1.2f);
            AudioFX.Play("summon", 1f, 0);
            var spawnPos = World.Resolve(unit.Pos + transform.forward * 2.2f + transform.right * 1.2f, 0.8f);
            PackFx.Spawn("summon", spawnPos + Vector3.up * 1.2f, 0.85f, 1.8f);   // WC3: kısa ve derli toplu (eskiden Aldric 3 sn ışığın içinde görünmüyordu)
            PackFx.Spawn("summon_circle", spawnPos + Vector3.up * 0.05f, 1.0f, 2f);
            Fx.Pillar(spawnPos, KS.Hex("8fe9ff"), 8f, 0.7f, 1.1f);
            Fx.Burst(unit.Pos + Vector3.up * 1.6f, KS.Hex("ffcf6b"), 40, 3f, 0.3f, 1f, -0.3f, true);
            CameraRig.I.Shake(0.1f, 0.8f);
            yield return new WaitForSeconds(0.7f);
            summon = ArslanAI.Spawn(spawnPos, transform.eulerAngles.y, this);
            Fx.Shockwave(spawnPos, KS.Hex("8fe9ff"), 6f, 0.6f);
            Fx.Shockwave(spawnPos, KS.Hex("ffcf6b"), 4f, 0.5f);
            foreach (var h in Unit.InRadius(spawnPos, 5.5f, Team.Enemy))
            {
                h.TakeDamage(60 + Level * 12, unit, false);
                var push = (h.Pos - spawnPos).Flat().normalized * (h.isBoss ? 0.3f : 2f);
                h.transform.position = World.Resolve(h.Pos + push, h.radius);
            }
            CameraRig.I.Shake(0.45f, 0.5f);
            AudioFX.Play("slam", 1f, 0);
            GameManager.I.OnUltiUsed();
        }
    }

    /// <summary>Kutsal Işık kalkan balonu.</summary>
    public class ShieldBubble : MonoBehaviour
    {
        Material m; float t, dur; Color c;
        public static void Attach(Unit u, float dur, Color c)
        {
            var go = new GameObject("kalkan");
            go.transform.SetParent(u.transform, false);
            go.transform.localPosition = Vector3.up * 0.95f;
            go.transform.localScale = new Vector3(1.7f, 2.1f, 1.7f);
            go.AddComponent<MeshFilter>().sharedMesh = KS.Sphere;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAdd(c, Tex.SoftDot());
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var s = go.AddComponent<ShieldBubble>();
            s.m = mr.sharedMaterial; s.dur = dur; s.c = c;
        }
        void Update()
        {
            t += Time.deltaTime;
            float a = 0.35f + 0.1f * Mathf.Sin(t * 6f);
            if (t > dur - 0.5f) a *= Mathf.Clamp01((dur - t) / 0.5f);
            Mat.SetFxColor(m, c * a);
            transform.Rotate(0, 40 * Time.deltaTime, 0);
            if (t >= dur) Destroy(gameObject);
        }
        void OnDestroy() { if (m) Destroy(m); }
    }

    /// <summary>Tıklanan yerde kısa halka.</summary>
    public static class ClickMarker
    {
        public static void Show(Vector3 p, Color c)
        {
            var go = new GameObject("click");
            go.transform.position = p.Flat() + Vector3.up * 0.05f;
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Ring(0.75f, 1f, 32);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAdd(c);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<FxFade>().Init(mr.sharedMaterial, c, 0.35f, 0.7f, 0.2f, 0f);
        }
    }
}
