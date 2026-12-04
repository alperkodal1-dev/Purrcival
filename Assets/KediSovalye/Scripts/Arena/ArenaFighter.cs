using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KediSovalye.PvP
{
    public enum Champion { Rogue, Warrior, Hunter, Warlock }

    public class ArenaAbility
    {
        public string id, icon, key, name, desc;
        public float cooldown, cost, cd;
        public Color color;
        public KeyCode k1, k2;
        public bool prepOk;   // bekleme odasında da kullanılabilir (gizlilik)
        public bool stealthOnly;   // gizlilik çubuğu (WoW): yalnız gizliyken; gizlenince normal çubuğun yerine açılır
    }

    /// <summary>
    /// Arena dövüşçüsü (1v1). Oyuncu ya da yapay zekâ (ArenaBrain) yönetir; ikisi de aynı yetenekleri aynı kurallarla kullanır.
    /// Rogue (Purrcival): Enerji, kalıcı gizlilik, Ay Zehri. Warrior (Aldric): Öfke, Hücum, Savaş Narası, Aslan Hiddeti.
    /// </summary>
    public partial class ArenaFighter : MonoBehaviour
    {
        public static readonly List<ArenaFighter> All = new List<ArenaFighter>();

        public Unit unit;
        public Champion champ;
        public bool isPlayer;
        public string displayName;
        public ArenaFighter foe;
        public ArenaMatch match;
        public int homeHalf;               // -1 güney (oyuncu), +1 kuzey
        public ArenaAbility[] abilities;
        public ArenaWeapon weapon;
        public float resource, maxResource = 100f;
        public float baseDamage;
        public const float RogueBaseDamage = 47f, WarriorBaseDamage = 92f;   // denge (4.12): rogue 34→43→46→48→47 (bot128 Rogue–Warrior 6:1), warrior 111→98→92 (bot124b/125: Warrior–Rogue 6:0, Warrior–Warlock 4:0)
        public ArenaBrain brain;

        public bool IsRogue => champ == Champion.Rogue;
        public string ResourceName => ChampInfo.Resource(champ);
        public Team FoeTeam => unit.team == Team.Player ? Team.Enemy : Team.Player;

        // ---- Bufflar
        public bool classBuff;              // Ay Zehri (rogue) / Aslan Hiddeti (warrior)
        public int furyStacks; float furyT;
        public bool bruteMight;             // Brute'u son vuran: kendi yarısında +%20 hasar
        public float shoutT;                // Savaş Narası: +%10 hasar
        public float revealedT;             // Nara ile açığa çıktı: gizlenemez
        /// <summary>TBC Mortal Strike: Lion Strike isabeti alınan iyileştirmeyi 10 sn %50 keser (Siphon, Pact, yenilenme).</summary>
        public float woundT;
        public const float WoundDur = 10f;
        public float HealMul => woundT > 0f ? 0.5f : 1f;
        /// <summary>TBC arena temposu (kullanıcı 3.12: "kıyasıya ama hata yapan çabuk ölsün"): yetenekler patlar, otomatik
        /// saldırı yardımcı kalır; yakın dövüş kritiği x1.9, uzak x1.7 (eski x1.6). Botta Rogue–Warrior turları 115 sn sürüyordu.</summary>
        /// <summary>3.12 TBC temposu (bot104: Warrior–Rogue raundu 112 sn sürüyordu): tüm hasar ×1.3 → raunt ~60-80 sn, hata pahalı.</summary>
        public const float Tempo = 1.15f;   // bot104: menzilli eşleşmeler zaten 32-37 sn — ×1.3 onları 25 sn altına düşürürdü
        public const float BurstMelee = 1.3f, BurstRanged = 1.15f, AutoMul = 1.08f, CritMelee = 1.9f, CritRanged = 1.7f;
        public float slowT, slowPct;
        float poisonT, poisonDps, poisonTick; Unit poisonSrc;
        public float lastCombat = -99f;
        public bool InCombat => Time.time - lastCombat < 4f;
        public bool BruteActive => bruteMight;   // 5.12: yarı kuralı kaldırıldı — her yerde geçerli, 20 sn
        /// <summary>Bu tur süresinden sonra savaş dışı can yenilenmesi kapanır (sona doğru tur bir sonuca gitsin).</summary>
        public const float RegenCutoff = 150f;
        public bool SlowImmune => IsWarrior && classBuff && furyStacks >= 5;

        // ---- Kontrol
        public Unit target;
        public bool chase = true;
        public Vector3 wantDir;             // bu kare istenen yürüme yönü (oyuncu tuşları / yapay zekâ)
        public bool wantKeepFacing; public float wantMul = 1f;   // WoW: geri yürüme / yana kayma yüz çevirmez, daha yavaş
        public Vector3? moveTarget;
        public float lockT;
        public float attackTimer; float pendingHitT = -1f; Unit pendingTarget; bool altSwing;

        public static float PoisonDps = 18f, PoisonDur = 4f, VenomSlow = 0.3f, VenomSlowDur = 6f;
        // WoW rogue gibi iki zehir (kullanıcı 4.12): ana el hançeri = Moonshade Venom (zamanla hasar), yan el = Crippling Poison (%30 yavaşlatma, 6 sn)
        bool hitOffhand;   // son isabet yan el hançeriyle mi
        public const float StealthSpeed = 0.6f;
        public const float ShoutRadius = 10f;   // "10 yard"
        public const float RestealthDist = 14f;

        // ================================================================== Doğuş
        public static ArenaFighter Spawn(Champion c, bool player, Vector3 pos, float yaw, Transform parent, string name)
        {
            var go = new GameObject(player ? "Arena_Player" : "Arena_Rakip");
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var u = go.AddComponent<Unit>();
            u.team = player ? Team.Player : Team.Enemy;
            u.displayName = name;
            var f = go.AddComponent<ArenaFighter>();
            f.unit = u; f.champ = c; f.isPlayer = player; f.displayName = name;
            f.weapon = ArenaShop.Equipped(ChampInfo.Key(c));
            Rig rig;
            if (c == Champion.Rogue)
            {
                u.radius = 0.42f; u.moveSpeed = 5.2f; u.snappy = true;
                u.attackRange = 1.75f; u.attackCooldown = 0.7f; u.hpBarHeight = 2.1f;
                u.maxHp = ChampInfo.MaxHp(c); u.armor = 8; u.critChance = 0.15f; f.baseDamage = RogueBaseDamage;
                rig = Models.CatKnight(go.transform, new Models.CatOpts { swordId = "patikoy" });
                WeaponFingerGrip.EnableAlign(rig);
                f.resource = 100f;
                f.abilities = new[]
                {
                    // Kullanıcı (4.12): "skill sayıları mobilde zorlanacak kadar fazla olmasın, rekabetçi ideal sayı" → her sınıf 6 yetenek
                    // (+ otomatik saldırı + PvP madalyonu). Çıkanların kodu duruyor (Cast içinde), yalnız çubuktan kalktı.
                    new ArenaAbility { id = "sinister", icon = "attack", key = "1", k1 = KeyCode.Alpha1, k2 = KeyCode.Q, name = "Sinister Strike", cost = 40, cooldown = 2.5f, color = KS.Hex("ffd27a"),
                        desc = "A cross strike with both daggers: 2.0x damage." },
                    new ArenaAbility { id = "ambush", icon = "combo", key = "2", k1 = KeyCode.Alpha2, k2 = KeyCode.E, name = "Moon Execution", cost = 60, cooldown = 12f, color = KS.Hex("b77bff"),
                        desc = "Your signature strike: 3.2x damage. From stealth and from behind the target: +30%. Against an enemy below 35% health: +25%. Seal Fate: your critical hits restore 10 Energy." },
                    new ArenaAbility { id = "flurry", icon = "combo", key = "3", k1 = KeyCode.Alpha3, k2 = KeyCode.R, name = "Shadow Flurry", cost = 35, cooldown = 18f, color = KS.Hex("8f6bff"),
                        desc = "Step through the shadows behind a visible enemy within 15 m and unleash a flurry of five dagger strikes: 4x0.45x and a final 0.8x damage. Stun, fear or death ends it." },
                    new ArenaAbility { id = "dust", icon = "light", key = "4", k1 = KeyCode.Alpha4, k2 = KeyCode.F, name = "Moon Dust", cost = 30, cooldown = 24f, color = KS.Hex("cfe8ff"),
                        desc = "Throw blinding moon dust at a visible enemy within 10 m: disoriented for 8 s. Any damage breaks it — use it to escape and vanish. No effect on a warrior in Lion's Tempest." },
                    new ArenaAbility { id = "kick", icon = "attack", key = "5", k1 = KeyCode.Alpha5, k2 = KeyCode.G, name = "Kick", cost = 25, cooldown = 12f, color = KS.Hex("9fd0ff"),
                        desc = "Melee range. Interrupts the target's spell or aimed shot and locks those abilities for 4 s." },
                    new ArenaAbility { id = "stealth", icon = "shadow", key = "6", k1 = KeyCode.Alpha6, k2 = KeyCode.V, name = "Stealth / Vanish", cost = 0, cooldown = 3f, color = KS.Hex("6fb0ff"), prepOk = true,
                        desc = "Out of combat: slip into Stealth until you deal or take damage (moves slowly and quietly). In combat or in plain sight it becomes VANISH (30 s cooldown): disappear in a puff of smoke, shake off slows, roots and Plague Rot, and the enemy loses you. Opens the stealth bar." },
                    new ArenaAbility { id = "pounce", icon = "dash", key = "1", k1 = KeyCode.Alpha1, k2 = KeyCode.Q, name = "Shadow Pounce", cost = 40, cooldown = 6f, color = KS.Hex("9f8cff"), stealthOnly = true,
                        desc = "STEALTH. Leap on the target from the shadows: stunned for 4 s. Breaks stealth — follow up with your combo." },
                    new ArenaAbility { id = "garrote", icon = "combo", key = "2", k1 = KeyCode.Alpha2, k2 = KeyCode.E, name = "Moonfang Ambush", cost = 60, cooldown = 6f, color = KS.Hex("d07bff"), stealthOnly = true,
                        desc = "STEALTH. A brutal opener: 4.2x damage (+25% from behind) and Moonshade Venom. Breaks stealth." },
                };
            }
            else if (c == Champion.Warrior)
            {
                // HeavyKnight hızı/saldırı temposunu 0.85'e çeker (yürüyüş ~4.25 m/sn, vuruş ~1.8 sn) → hasar buna göre
                u.radius = 0.75f; u.moveSpeed = 5.6f;
                u.attackRange = 2.6f; u.attackCooldown = 1.9f; u.hpBarHeight = 3.6f;   // HeavyKnight ile ~2.24 sn (WoW yavaş iki elli)
                u.maxHp = ChampInfo.MaxHp(c); u.armor = 8; u.critChance = 0.12f; f.baseDamage = WarriorBaseDamage;   // aralık uzadı, saniyedeki hasar aynı
                rig = Models.Arslan(go.transform);
                if (rig != null && rig.weapon != null && Resources.Load<GameObject>("Models/Sword_aegis") != null) Models.BuildSword(rig.weapon, Models.ArenaAegis, Models.AldricSwordScale);
                WeaponFingerGrip.EnableAlign(rig);
                go.AddComponent<HeavyKnight>().turnMul = 0.85f;
                f.resource = 0f;
                f.abilities = new[]
                {
                    // Kullanıcı (4.12): "skill sayıları mobilde zorlanacak kadar fazla olmasın, rekabetçi ideal sayı" → her sınıf 6 yetenek
                    // (+ otomatik saldırı + PvP madalyonu). Çıkanların kodu duruyor (Cast içinde), yalnız çubuktan kalktı.
                    new ArenaAbility { id = "lionstrike", icon = "lion_cleave", key = "1", k1 = KeyCode.Alpha1, k2 = KeyCode.Q, name = "Lion Strike", cost = 15, cooldown = 5f, color = KS.Hex("ffcf6b"),
                        desc = "Wide two-handed sweep: 1.55x damage to everyone in front, slows them by 35% for 3 s, and Mortal Wound — healing received is reduced by 50% for 10 s." },
                    new ArenaAbility { id = "onslaught", icon = "lion_onslaught", key = "2", k1 = KeyCode.Alpha2, k2 = KeyCode.E, name = "Lionheart Onslaught", cost = 35, cooldown = 16f, color = KS.Hex("ffb347"),
                        desc = "Four heavy strikes stepping forward. The last one stuns." },
                    new ArenaAbility { id = "charge", icon = "shield_charge", key = "3", k1 = KeyCode.Alpha3, k2 = KeyCode.C, name = "Charge", cost = 0, cooldown = 18f, color = KS.Hex("ff8a4a"),
                        desc = "Rush to your target 6-20 m away (even behind a pillar), stunning it for 4 s. Generates 20 Rage. Enrage: your critical hits raise your damage by 15% for 6 s." },
                    new ArenaAbility { id = "shout", icon = "ulti", key = "4", k1 = KeyCode.Alpha4, k2 = KeyCode.F, name = "Battle Shout", cost = 0, cooldown = 10f, color = KS.Hex("ff5a3c"),
                        desc = "No target needed. A roar within 10 yards: enemies are slowed by 50% for 3 s, hidden rogues are revealed and can't vanish for 4 s. +10% damage for 8 s." },
                    new ArenaAbility { id = "tempest", icon = "lion_onslaught", key = "5", k1 = KeyCode.Alpha5, k2 = KeyCode.R, name = "Lion's Tempest", cost = 25, cooldown = 30f, color = KS.Hex("ffd56b"),
                        desc = "Become a whirlwind of steel for 4 s: you keep moving, hit everyone around you every 0.5 s for 0.45x damage (hidden rogues too) and can't be stunned or slowed. Your signature: run them down!" },
                    new ArenaAbility { id = "pummel", icon = "attack", key = "6", k1 = KeyCode.Alpha6, k2 = KeyCode.G, name = "Pummel", cost = 10, cooldown = 12f, color = KS.Hex("ffb27a"),
                        desc = "Melee range. Pommel strike: interrupts the target's spell or aimed shot and locks those abilities for 4 s." },
                };
            }
            else rig = f.SetupRanged(c, go);
            // Takımlar arası eşitlik: Unit, oyuncu tarafına gelen "düşman" vuruşlarına %10 ek kritik verir → rakipten düşülür
            if (!player) u.critChance = Mathf.Max(0f, u.critChance - 0.1f);
            // WoW kaçınması (iki tarafa simetrik): rogue çevik (%10 dodge), warrior kılıcıyla savuşturur (%4 parry)
            u.dodgeChance = c == Champion.Rogue ? 0.10f : c == Champion.Hunter ? 0.06f : c == Champion.Warlock ? 0.03f : 0.04f;   // bot143: Rogue–Warrior 9:1 (menzilli vuruş kaçınılmaz → kaçınma yalnız Warrior'ı vuruyordu) → Rogue %13→%10
            u.damage = f.baseDamage;
            u.Init(rig, player ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.3f, 0.3f), 1.4f);
            u.showHpBar = false;
            // (Kullanıcı 5.12: karakterler saydam görünmesin — arenada engel arkası X-ray silueti kapalı)
            u.Damaged += f.OnDamaged;
            u.Damaged += (dmg, src) => f.OnHurtSound(dmg);
            u.Dodged += f.OnDodgeSound;
            u.Died += (dead, killer) => f.Voice("death", 0.6f);
            u.Dodged += () => f.dodges++;
            if (rig != null) rig.SetSheathed(true, true);   // bekleme odasında silahlar kında (WoW: savaş dışı)
            // Adım eşitleme: Mixamo kliplerinin Blender'da ölçülen doğal yer hızları (m/sn) → ayak kayması yok
            ApplyStride(rig, c);
            f.ApplyWeaponLook();
            All.Add(f);
            return f;
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (stealthMat) Destroy(stealthMat);
            foreach (var sm in stealthCache.Values) if (sm) Destroy(sm);
        }

        void ApplyWeaponLook()
        {
            ApplyWeaponVisual(unit.rig, IsRogue, weapon);
            // 4.12 gece: Aldric'in kılıç savuruşu görünsün (uçta hıza bağlı ışık izi; efsanevide silah rengi)
            if (IsWarrior) SwingTrail.AddBladeTrail(unit.rig, weapon != null && weapon.Legendary ? Color.Lerp(weapon.color, Color.white, 0.3f) : new Color(1f, 0.9f, 0.65f));
        }   // 3.12: Hunter tüfeği / Warlock asası da efsanevi görünüm alır

        /// <summary>Efsanevi silah görünümü (dövüşçü ve karakter penceresi modeli): parıltı silahın renginde; Aldric'te model değişir.</summary>
        static Texture2D daggerGray;
        static Texture2D DaggerGray => daggerGray != null ? daggerGray : (daggerGray = Resources.Load<Texture2D>("Arena/dagger_gray"));

        /// <summary>Tüfek/asa (uzak menzil): ışıma daha hafif (silahın tamamı neon gibi parlamasın, rengi okunsun).</summary>
        static bool IsRangedRig(Rig rig) => rig.GetComponent<RifleGrip>() != null || (rig.GetComponent<WeaponFingerGrip>() is WeaponFingerGrip fg && fg.scepter);

        /// <summary>Hunter efsanevisi: tüfek kökündeki arbaleti Aethercoil ile değiştirir, namlu ağzını taşır (Blender'da yönlendirildi:
        /// orijin kabzada, +Z namlu, kabzadan namlu ağzına 1.085 birim — arbaletle aynı tutuş).</summary>
        static bool BuildAethercoil(Transform socket)
        {
            var prefab = Resources.Load<GameObject>("Props/AethercoilGun");
            var root = socket.Find("tufek");
            if (prefab == null || root == null) return false;
            var old = root.Find("arbalet"); if (old != null) { old.SetParent(null); Object.Destroy(old.gameObject); }
            if (root.Find("aethercoil") != null) return true;
            var go = Object.Instantiate(prefab, root);
            go.name = "aethercoil";
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one * 0.8f;
            Models.ApplyTextures(go, "AethercoilGun");
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var mz = root.Find("namluAgzi"); if (mz != null) mz.localPosition = new Vector3(0f, 0.135f, 0.87f);
            return true;
        }

        public static void ApplyWeaponVisual(Rig rig, bool rogue, ArenaWeapon weapon)
        {
            if (weapon == null || rig == null) return;
            // Aldric'in efsanevi kılıçları kendi modelleriyle (ikonlardaki gibi): Lunar → oathblade, Eclipse → volkan, Gladiator → kendi kılıcı (altın)
            if (!rogue && rig.weapon != null && weapon.id == "gladiator_moonbrand" && Resources.Load<GameObject>("Models/Sword_dawnbound") != null)
            {
                Models.BuildSword(rig.weapon, Models.ArenaDawnbound, Models.AldricSwordScale);
                return;   // kendi dokusu (altın kök sarmalı) kalsın
            }
            // Kullanıcı (6.12): Gnasher'ın efsanevisi Meshy "Aethercoil Scattergun" (arbaletin yerine), Warlock'unki Meshy "lightning spear"
            // (Serpentwood asanın yerine, aynı asayla yürüyüş). Kendi dokuları/ışımalarıyla kalır: renk boyaması yapılmaz.
            if (weapon.id == "gladiator_thunderbore" && rig.weapon != null && BuildAethercoil(rig.weapon)) { Fx.Loop(rig.weapon, Vector3.up * 0.2f, weapon.color, 8, 0.18f, 0.1f, 0.5f, -0.2f, 0.2f, true, true); return; }
            if (weapon.id == "gladiator_grimscepter" && rig.GetComponent<StaffWalk>() != null && StaffWalk.Build(rig, -1f, "StormSpear"))
            {
                var sp = rig.weapon.Find("asa");
                if (sp != null) { Fx.Loop(sp, Vector3.up * 1.1f, weapon.color, 10, 0.22f, 0.12f, 0.6f, -0.2f, 0.25f, true, true); }
                return;
            }
            // Kullanıcı (4.12): "silahları taktıkları zaman görünüşleri de görünsün" — Moonfangs takılınca kızıl Wraithblade'ler kalıyordu
            // (keepLook). Efsanevi set: iki elde altın kavisli hançer (Sword_dagger modeli, gri doku + altın renk/ışıma, altın alev).
            if (rogue && weapon.id == "gladiator_moonfangs" && Resources.Load<GameObject>("Models/Sword_dagger") != null)
            {
                var gold = new SwordDef { id = "dagger", name = weapon.name, rarity = Rarity.Efsanevi, bladeColor = KS.Hex("ffe2a0"), glow = weapon.color * 1.3f,
                    guardColor = KS.Hex("3a2a10"), bladeLength = 1.05f, bladeWidth = 0.09f, flame = new Color(1f, 0.75f, 0.3f, 0.2f) };
                foreach (var p in new[] { rig.weapon, rig.offhand })
                {
                    if (p == null) continue;
                    var old = p.Find("Kilic_wraith") ?? p.Find("Kilic_dagger");
                    if (old != null) { old.SetParent(null); Object.Destroy(old.gameObject); }   // kuyruk izi (uc) yerinde kalsın: yalnız bıçak değişir
                    var holder = KS.Node("efsaneviHancer", p, Vector3.zero);
                    Models.BuildSword(holder, gold, Models.DaggerScale);
                    foreach (var lg in holder.GetComponentsInChildren<Light>(true))
                        if (p == rig.offhand) Object.Destroy(lg.gameObject); else { lg.intensity = 0.55f; lg.range = 1.8f; }
                }
            }
            if (!rogue && rig.weapon != null)
            {
                string model = weapon.id == "lunar_greatblade" ? "oathblade" : weapon.id == "eclipse_reaver" ? "volkan" : null;
                if (model != null && Items.Swords.ContainsKey(model))
                {
                    var src = Items.Get(model);
                    var d = new SwordDef { id = src.id, name = weapon.name, rarity = Rarity.Efsanevi, bladeColor = src.bladeColor, guardColor = src.guardColor, glow = weapon.color * 1.4f,
                        bladeLength = 1.35f, bladeWidth = src.bladeWidth, modelTipDown = src.modelTipDown, modelGripFrac = src.modelGripFrac, modelHiltLength = src.modelHiltLength, flame = new Color(weapon.color.r, weapon.color.g, weapon.color.b, 0.25f) };
                    Models.BuildSword(rig.weapon, d, Models.AldricSwordScale);
                    if (model == "oathblade") return;   // ay kılıcının kendi mavi parıltısı yeterli
                }
            }
            bool ranged = IsRangedRig(rig);
            foreach (var p in new[] { rig.weapon, rig.offhand })
            {
                if (p == null) continue;
                // 6.12: kedinin Wraithblade'i kendi kızıl dokusuyla kalır (gri doku + düz renk boyaması onu bozuyordu)
                bool keepLook = rogue && p.Find("Kilic_wraith") != null;
                if (!keepLook)
                foreach (var r in p.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
                    var mats = r.materials;
                    foreach (var m in mats)
                    {
                        // Kedi hançerleri: mor doku yerine gri doku + silahın rengi (her efsanevi hançer gerçekten farklı renkte)
                        if (rogue && DaggerGray != null && m.HasProperty("_BaseMap"))
                        {
                            m.SetTexture("_BaseMap", DaggerGray);
                            m.SetColor("_BaseColor", Color.Lerp(weapon.color, Color.white, 0.12f));
                            m.SetTexture("_EmissionMap", DaggerGray);   // parıltı dokunun açık yerlerinde (rünler/kenar), düz renk leke olmasın
                        }
                        Mat.SetEmission(m, weapon.color * (rogue ? 0.9f : ranged ? 0.55f : 1.6f));
                    }
                }
                foreach (var l in p.GetComponentsInChildren<Light>(true)) l.color = weapon.color;
                Fx.Loop(p, Vector3.up * 0.4f, weapon.color, 10, 0.2f, 0.12f, 0.6f, -0.2f, 0.25f, true, true);
            }
        }

        // ================================================================== Döngü
        bool Controllable => match != null && match.ControlEnabled && !unit.Dead;
        bool CanFight => match != null && match.FightOn;

        void Update()
        {
            if (unit == null || unit.Dead) return;
            float dt = Time.deltaTime;
            // Kaynak: enerji yenilenir; öfke savaş dışında söner
            if (IsRogue) resource = Mathf.Min(maxResource, resource + 11f * dt);
            else if (IsHunter) resource = Mathf.Min(maxResource, resource + 9f * dt);
            else if (IsWarlock) resource = Mathf.Min(maxResource, resource + 6.5f * dt);
            else if (!InCombat) resource = Mathf.Max(0f, resource - 3f * dt);
            UpdateClassEffects(dt);
            UpdateSelectionRing();
            foreach (var a in abilities) if (a.cd > 0) a.cd -= dt;
            if (attackTimer > 0) attackTimer -= dt;
            if (lockT > 0) lockT -= dt;
            if (shoutT > 0) shoutT -= dt;
            if (revealedT > 0) revealedT -= dt;
            if (dustT > 0) dustT -= dt;
            if (sightT > 0) sightT -= dt;
            if (slowT > 0) slowT -= dt;
            if (woundT > 0) woundT -= dt;
            if (furyT > 0) { furyT -= dt; if (furyT <= 0) furyStacks = 0; }
            if (poisonT > 0)
            {
                poisonT -= dt; poisonTick -= dt;
                if (poisonTick <= 0f)
                {
                    poisonTick = 1f;
                    VenomTick = true;
                    unit.TakeDamage(poisonDps, poisonSrc, false, true, true);
                    VenomTick = false;
                    Fx.Burst(unit.Pos + Vector3.up * 1f, new Color(0.45f, 1f, 0.35f), 6, 1.2f, 0.2f, 0.5f, -0.3f);
                }
            }
            // Savaş dışı can yenilenmesi (savaş sırasında): saklanıp toparlanma
            // Arena41/45/48 bot: Rogue–Warlock turları 240 sn'ye uzuyordu (ikisi de %75 canla bitiyordu): rogue her kaçışta gizlenip
            // doluyor, o sırada rakip de "savaş dışı" sayılıp doluyordu. WoW gibi: gizliyken yenilenme yok, 150 sn'den sonra hiç yok.
            if (CanFight && !InCombat && !unit.stealthed && match.FightTime < RegenCutoff && unit.hp < unit.maxHp) unit.hp = Mathf.Min(unit.maxHp, unit.hp + unit.maxHp * 0.008f * dt * HealMul);
            // Brute'un Gücü: karşı yarıya geçince kaybolur
            unit.damage = baseDamage * DamageMul();
            UpdateMightAura();
            UpdateFeetIcon();
            UpdateStealthLook();
            UpdateJump(dt);
            UpdateSheath();
            UpdateFidget(dt);
            if (tempestT > 0f) { tempestT -= dt; unit.stunTime = 0f; slowT = 0f; rootT = 0f; fearT = 0f; }
            UpdateProcs(dt);   // 4.12: Enrage / Seal Fate süreleri
            // Kullanıcı (4.12): "kedi yavaşladığı zaman stealth moddaki gibi yürüsün, diğer türlü komik duruyor" —
            // yavaşlatılmışken ya da ağır ilerlerken koşu klibi yerine sinsi yürüyüş (Sneak) klibi (yalnız ileri giderken)
            if (IsRogue && unit.rig != null)
            {
                float ms = unit.rig.MeasuredSpeed;
                bool slowWalk = unit.rig.moveDir > 0f && ms > 0.3f && ((slowT > 0f && !SlowImmune) || ms < 3.6f);
                unit.rig.sneak = unit.stealthed || slowWalk;
            }
            UpdateTrinket(dt);   // Arena163: PvP madalyonu (sersemken de basılabilir)

            if (pendingHitT >= 0f) { pendingHitT -= dt; if (pendingHitT < 0f) ResolveAuto(); }

            if (target != null && (target.Dead || !target.isActiveAndEnabled || (target.stealthed && target != unit && sightT <= 0f))) target = null;
            if (unit.rig) unit.rig.lookTarget = target != null ? target.transform : null;

            if (!Controllable || inspecting) { wantDir = Vector3.zero; unit.Move(Vector3.zero, dt); return; }
            if (unit.stunTime > 0f) { pendingHitT = -1f; moveTarget = null; unit.Move(Vector3.zero, dt); return; }
            if (DriveFear(dt)) { pendingHitT = -1f; return; }

            wantDir = Vector3.zero; wantKeepFacing = false; wantMul = 1f;
            if (forcedDir.HasValue) { wantDir = forcedDir.Value; wantKeepFacing = forcedKeepFacing; wantMul = forcedKeepFacing ? 0.85f : 1f; }   // bot testi: zorla yön
            else if (isPlayer && !autopilot) ReadPlayer();
            else brain?.Tick(dt);
            if (castingSpell && !isPlayer && !autopilot) { wantDir = Vector3.zero; moveTarget = null; }   // yapay zekâ büyü sürerken kıpırdamaz
            if (castingSpell && autopilot) { wantDir = Vector3.zero; moveTarget = null; }
            Drive(dt);
        }

        public float DamageMul()
        {
            float m = 1f + (weapon != null ? weapon.dmgPct : 0f);
            if (BruteActive) m *= 1f + MightBonus;
            if (classBuff && IsWarrior) m *= 1f + 0.03f * furyStacks;
            if (enrageT > 0f) m *= 1f + EnrageBonus;   // 4.12: Enrage (kritik vuruştan)
            if (classBuff && IsHunter) m *= 1.08f;   // Keen Eye
            m *= ChampInfo.Power[champ];
            if (curTag == "onslaught") m *= 0.55f;   // denge (bot): dört vuruşluk seri tek başına rogue canının yarısını alıyordu
            if (shoutT > 0) m *= 1.1f;
            m *= Tempo;
            return m;
        }

        public float SpeedMul
        {
            get
            {
                float m = 1f;
                if (unit.stealthed) m *= StealthSpeed;
                if (slowT > 0 && !SlowImmune) m *= 1f - slowPct;
                if (rootT > 0f) m = 0f;
                return m;
            }
        }

        // ------------------------------------------------------------------ Engel çevresinden dolaşma (arena siperleri çoğalınca takılma olmasın)
        World.Obstacle steerObs; float steerSide, steerUntil;
        /// <summary>
        /// Hedefe giden düz yolda bir daire engel varsa onun yanındaki teğet noktaya yönlendirir (taraf 1 sn sabit kalır, titreşmez).
        /// Yalnız arena dövüşçüleri kullanır; hikâyedeki Unit.MoveTo değişmedi.
        /// </summary>
        public Vector3 lastSteer;   // bot STALL teşhisi
        Vector3 Steer(Vector3 target) { lastSteer = SteerInner(target); return lastSteer; }
        Vector3 SteerInner(Vector3 target)
        {
            // Oda kapısı: odadan çıkarken/girerken önce kapıdan geç (duvar boyunca sıkışma olmasın)
            if (match != null && match.layout != null)
            {
                var wpDoor = match.layout.Waypoint(unit.Pos, target);
                if ((wpDoor - target).sqrMagnitude > 0.01f) return wpDoor;
            }
            // Köprüdeki hedefe aşağıdan: önce rampanın ayağına (yukarıdan aşağıya: güverteden kenara yürüyüp atlar)
            var lw = World.LevelWaypoint(unit.Pos, target);
            if (lw.HasValue && KS.FlatDist(unit.Pos, lw.Value) > 0.8f) return lw.Value;
            var from = unit.Pos; var to = (target - from).Flat(); float dist = to.magnitude;
            if (dist < 0.3f) return target;
            var dir = to / dist; float look = Mathf.Min(dist, 7f);
            World.Obstacle hit = null; float best = 999f, hitLat = 0f;
            foreach (var o in World.Obstacles)
            {
                if (!o.active || o.r > 6f || unit.Pos.y < o.yMin || unit.Pos.y > o.yMax) continue;
                var rel = (o.p - from).Flat();
                float along = Vector3.Dot(rel, dir);
                if (along < 0.25f || along > look + o.r) continue;   // bot127 (Gnawrath): yandaki engel "öndeki" sayılıp yanlış dolanılıyordu (iki engel arasında STALL)
                if (KS.FlatDist(target, o.p) < o.r + unit.radius) continue;   // hedef engelin dibinde: düz git
                float lat = Vector3.Cross(dir, rel).y;
                float need = o.r + unit.radius + 0.2f;
                if (Mathf.Abs(lat) < need && along < best) { best = along; hit = o; hitLat = lat; }
            }
            if (hit == null) return target;
            if (hit != steerObs || Time.time > steerUntil) { steerObs = hit; steerSide = hitLat > 0f ? -1f : 1f; steerUntil = Time.time + 1f; }
            var perp = Vector3.Cross(Vector3.up, dir);
            Vector3 Side(float s, float extra) => hit.p + perp * s * (hit.r + unit.radius + 0.7f + extra) + dir * 0.6f;
            // bot121 (Pawhaven kuyu + araba): iç içe iki engel — seçilen yan öbür engelin içinde kalıyordu → öbür yandan dolan.
            // bot129: yan yana dizili küçük direkler (alçak duvar) — iki yan da komşu direkle kapalı → kümenin ucuna kadar dışarı kay.
            for (int n = 0; n < 6; n++)
            {
                float ex = n * 0.9f;
                if (!World.Blocked(Side(steerSide, ex), unit.radius)) return Side(steerSide, ex);
                if (!World.Blocked(Side(-steerSide, ex), unit.radius)) { steerSide = -steerSide; steerUntil = Time.time + 1f; return Side(steerSide, ex); }
            }
            return Side(steerSide, 0f);
        }

        // ---- Takılma algılayıcı: yürümeye çalışıp 0.8 sn yerinde saydıysa yana kaçış adımı (yapay zekâ ve tıkla-yürü)
        Vector3 stuckRef; float stuckClock, unstickT; Vector3 unstickDir; int stuckStreak;
        bool Unstick(float dt)
        {
            if (unstickT > 0f)
            {
                unstickT -= dt;
                unit.Move(unstickDir, dt, SpeedMul);
                return true;
            }
            // Not: eskiden rig.speed01 > 0.3 da şarttı; engele dayanınca hız 0'a düşüyor, algılayıcı hiç çalışmıyordu (5.12 bot: Warlock 40 sn yerinde)
            bool farGoal = moveTarget.HasValue ? KS.FlatDist(unit.Pos, moveTarget.Value) > 0.6f
                         : target != null && chase && KS.FlatDist(unit.Pos, target.Pos) > Unit.MeleeStop(unit, target) + 0.4f && !(IsRanged && CanFight);
            bool tryingToMove = farGoal && CanFight && wantDir.sqrMagnitude < 0.01f && SpeedMul > 0.05f;
            if (!tryingToMove || (isPlayer && !autopilot && !moveTarget.HasValue)) { stuckClock = 0f; stuckRef = unit.Pos; return false; }
            stuckClock += dt;
            if (stuckClock < 0.8f) return false;
            bool stuck = KS.FlatDist(unit.Pos, stuckRef) < 0.35f;
            stuckClock = 0f; stuckRef = unit.Pos;
            if (!stuck) { stuckStreak = 0; return false; }
            var goal = moveTarget ?? (target != null ? target.Pos : unit.Pos + transform.forward);
            var to = (goal - unit.Pos).Flat().normalized;
            unstickDir = (Vector3.Cross(Vector3.up, to) * (Random.value < 0.5f ? 1f : -1f) - to * 0.6f).normalized;
            unstickT = 0.7f;
            // Cep (bot 65, frostpeak: köprü ucunun altında ayak engelleri + korkuluk arası): yan/geri adım hep aynı duvara çarpıyordu.
            // Art arda 3. takılmada 16 yönü tara, 1.6 m ilerisi boş olan ve hedeften en az sapan yöne 1.4 sn yürü.
            if (++stuckStreak >= 3)
            {
                float bestScore = -9f; var best = unstickDir;
                for (int i = 0; i < 16; i++)
                {
                    var d = Quaternion.Euler(0f, i * 22.5f + Random.Range(-6f, 6f), 0f) * Vector3.forward;
                    if (World.Blocked(unit.Pos + d * 0.8f, unit.radius) || World.Blocked(unit.Pos + d * 1.6f, unit.radius)) continue;
                    float sc = Vector3.Dot(d, to) * 0.3f + Random.value;   // çeşitlilik: hep aynı yöne değil
                    if (sc > bestScore) { bestScore = sc; best = d; }
                }
                unstickDir = best; unstickT = 1.4f;
                if (stuckStreak >= 6) { moveTarget = null; stuckStreak = 0; }   // hedef ulaşılmaz: beyin yenisini seçsin
            }
            steerUntil = 0f; steerSide = -steerSide;   // dolaşma tarafını da değiştir
            return true;
        }

        void Drive(float dt)
        {
            if (lockT <= 0f && !castingSpell && rootT <= 0f && tempestT <= 0f && Unstick(dt)) return;
            if (tempestT > 0f)
            {
                // Kasırga: yürür ama saldırmaz; hedef seçiliyse ona doğru döner-ilerler
                if (wantDir.sqrMagnitude > 0.01f) unit.Move(wantDir, dt, 0.85f);
                else if (moveTarget.HasValue) { if (unit.MoveTo(moveTarget.Value, 0.25f, dt, 0.85f)) moveTarget = null; }
                else if (target != null && chase) unit.MoveTo(target.Pos, unit.radius + target.radius, dt, 0.85f);
                else unit.Move(Vector3.zero, dt);
                return;
            }
            if (lockT > 0f) { unit.Move(Vector3.zero, dt); return; }
            if (castingSpell) { unit.Move(Vector3.zero, dt); return; }
            if (rootT > 0f)
            {
                // Donmuş: yerinde döner ve saldırır, yürüyemez
                unit.Move(Vector3.zero, dt);
                if (target != null) { unit.Face(target.Pos - unit.Pos, dt, 14f); if (IsRanged && CanFight) RangedDrive(dt); else SwingIfInReach(40f); }
                return;
            }
            if (wantDir.sqrMagnitude > 0.01f)
            {
                moveTarget = null;
                unit.Move(wantDir, dt, SpeedMul * wantMul, wantKeepFacing);
                // Yapay zekâ rakibin etrafında dönerken yüzünü rakipte tutar (oyuncunun kendi strafe'ine dokunulmaz)
                if (wantKeepFacing && target != null && (!isPlayer || autopilot)) unit.Face(target.Pos - unit.Pos, dt, 16f);
                SwingIfInReach(60f);
                return;
            }
            if (moveTarget.HasValue)
            {
                if (KS.FlatDist(unit.Pos, moveTarget.Value) <= 0.25f) { unit.Move(Vector3.zero, dt); moveTarget = null; }
                else unit.MoveTo(Steer(moveTarget.Value), 0.01f, dt, SpeedMul);
                SwingIfInReach(60f);
                return;
            }
            if (target != null && CanFight && IsRanged) { RangedDrive(dt); return; }
            if (target != null && CanFight)
            {
                float reach = unit.attackRange + target.radius;
                if (KS.FlatDist(unit.Pos, target.Pos) > reach)
                {
                    if (chase)
                    {
                        float stop = Unit.MeleeStop(unit, target);
                        if (KS.FlatDist(unit.Pos, target.Pos) <= stop + 0.05f) unit.Move(Vector3.zero, dt);
                        else { var wp = Steer(target.Pos); unit.MoveTo(wp, wp == target.Pos ? stop : 0.01f, dt, SpeedMul); }
                    }
                    else unit.Move(Vector3.zero, dt);
                }
                else
                {
                    unit.Move(Vector3.zero, dt);
                    unit.Face(target.Pos - unit.Pos, dt, 18f);
                    SwingIfInReach(35f);
                }
                return;
            }
            unit.Move(Vector3.zero, dt);
        }

        /// <summary>Kullanıcı (6.12): "her karaktere auto attack butonu ekle, ona tıklamadan saldırmasınlar". Oyuncunun kendi
        /// karakteri silahla otomatik vuruşu (yakın dövüş / otomatik atış) ancak düğme (Z) açıkken yapar; yetenekler etkilenmez.
        /// Yapay zekâ ve otopilot (bot) için her zaman açık. Her raunt kapalı başlar (WoW: saldırıyı sen başlatırsın).</summary>
        public bool autoAttack;
        public float lastSwingT = -9f;   // simge parlaması (UI)
        public bool AutoAttackOn => !ManualTargeting || autoAttack;
        public void ToggleAutoAttack()
        {
            autoAttack = !autoAttack;
            AudioFX.Play("click", 0.5f, 0f);
            if (autoAttack) MarkCombat();
        }

        /// <summary>Bot film denemesi (-weaponProbe): gerçek otomatik saldırı yolunu (kritik, sıra, darbe) hedef önündeyken çalıştırır.</summary>
        public void ProbeSwing() => SwingIfInReach(180f);

        void SwingIfInReach(float maxAngle)
        {
            if (!AutoAttackOn) return;
            var t = target;
            if (t == null || !CanFight || attackTimer > 0f || pendingHitT >= 0f) return;
            // Kullanıcı (Arena178): "rogue stealth'te olduğu için Brute'a saldırmıyor" — WoW: oyuncu saldırıyı kendisi başlattıysa
            // (sağ tık / Auto Attack) gizlilikteyken de hedefe yürür, ilk vuruşta gizlilik bozulur. Yapay zekâ gizlilikte vurmaz (açılışı bekler).
            if (unit.stealthed && !(ManualTargeting && autoAttack)) return;
            if (KS.FlatDist(unit.Pos, t.Pos) > unit.attackRange + t.radius) return;
            // WoW: önündeki yarım dairedeki hedefe vurulur; vuruş başlarken karakter hedefe döner
            // (eskiden ±35°: etrafında dolaşan rogue/hunter'a karşı Aldric hep dönüyor, hiç sallamıyordu)
            if (!IsRanged) maxAngle = Mathf.Max(maxAngle, 80f);
            if (Vector3.Angle(transform.forward.Flat(), (t.Pos - unit.Pos).Flat()) > maxAngle) return;
            if (!IsRanged) unit.FaceInstant(t.Pos - unit.Pos);
            if (unit.stealthed) BreakStealth(false);
            attackTimer = unit.attackCooldown; Draw(); lastSwingT = Time.time;
            if (IsRanged)
            {
                // Yakın dövüş yedek vuruşu: Hunter dipçik (Attack2), Warlock asa (Attack2): zayıf ama boş durmaz
                unit.rig.Play("attack2", 0.8f);
                pendingHitT = 0.35f; pendingTarget = t; ArenaSfx.Play("swing_light", unit.Pos, 0.35f, 0.9f);
                return;
            }
            // Kullanıcı (Arena177): "crit damage'ler için ayrı hareket" — kritik vuruş salınım başlarken belirlenir; kritikse
            // karakterin kendi Mixamo kritik klibi (Aldric: Great Sword Jump Attack, kedi: Thrust Slash) oynar, darbe o klibe göre iner
            critRoll = Random.value < unit.critChance ? 1 : 0;
            if (critRoll == 1 && unit.rig.HasSkill("Crit"))
            {
                unit.rig.Play("crit", IsRogue ? CritDurRogue : CritDurWarrior);
                pendingHitT = IsRogue ? CritImpactRogue : CritImpactWarrior;
                attackTimer = Mathf.Max(attackTimer, IsRogue ? CritDurRogue : CritDurWarrior);
                pendingTarget = t;
                ArenaSfx.Play(IsRogue ? "swing_light" : "swing_heavy", unit.Pos, IsRogue ? 0.5f : 0.65f, IsWarrior ? 0.75f : 1.0f, 0.04f);
                Voice("effort", 0.45f, 1.5f);
                return;
            }
            unit.rig.Play(altSwing ? "attack2" : "attack", IsRogue ? 0.75f : altSwing ? ArslanAI.Swing2Dur : ArslanAI.SwingDur);
            // Kedi: sağ el (Attack, vuruş ~0.2 sn) ve sol el (Attack2, vuruş ~0.33 sn) sırayla — Mixamo Dual Weapon Combo kesitleri
            // Aldric: Great Sword Power Slash (kılıç 0.72 sn'de iner) / Downward Slash (0.57 sn)
            // Kedi (5.12): Mixamo "Stabbing" (ön el saplama) sol + aynası sağ; kesit 12-36, bıçak 8. karede (0.27 sn) saplanır
            pendingHitT = IsRogue ? 0.27f : altSwing ? ArslanAI.Swing2Impact : ArslanAI.SwingImpact;
            altSwing = !altSwing;
            pendingTarget = t;
            // Savurma: kedi hafif hançer, Aldric ağır kılıç; arada bir efor sesi (WoW: her vuruşta değil)
            ArenaSfx.Play(IsRogue ? "swing_light" : "swing_heavy", unit.Pos, IsRogue ? 0.42f : 0.55f, IsWarrior ? 0.82f : 1.08f, 0.06f);
            if (Random.value < (IsWarrior ? 0.2f : 0.12f)) Voice("effort", 0.35f, 2.6f);
        }

        /// <summary>Kritik klip zamanlaması (Blender ölçümü, kesit sonrası): Aldric Jump Attack 1.4 sn / darbe 0.65; kedi Thrust Slash 1.07 / 0.5.</summary>
        const float CritDurWarrior = 1.4f / ArslanAI.CritAnimSpeed, CritImpactWarrior = 0.65f / ArslanAI.CritAnimSpeed, CritDurRogue = 1.0f, CritImpactRogue = 0.48f;
        /// <summary>Önceden atılmış kritik zarı (salınım başında): -1 = yok (Strike kendisi atar), 0 = kritik değil, 1 = kritik.</summary>
        public int critRoll = -1;

        void ResolveAuto()
        {
            hitOffhand = IsRogue && !altSwing;   // altSwing vuruştan sonra çevrildi: false ise az önce sol el (Attack2) vurdu
            var t = pendingTarget; pendingTarget = null;
            int cr = critRoll; critRoll = -1;   // kaçan vuruşun zarı başka bir yeteneğe kalmasın
            if (t == null || t.Dead || unit.Dead) return;
            // WoW "melee leeway": vuruş başladığında menzildeydiyse inişte +2 m pay (Aldric'in kılıcı 0.72 sn'de iniyor; kaçan Hunter
            // bu sürede 3 m uzaklaşıyordu → bot109/110'da Warrior bütün turu 0 hasarla bitirdi)
            if (KS.FlatDist(unit.Pos, t.Pos) > unit.attackRange + t.radius + (IsRanged ? 0.6f : 2f) || !SameLevel(t))
            {
                if (ArenaBot.Enabled && missLogT < Time.time) { missLogT = Time.time + 2f; ArenaBot.Ext($"NOHIT {champ} auto-miss d={KS.FlatDist(unit.Pos, t.Pos):0.0} reach={unit.attackRange + t.radius + 0.6f:0.0} dy={t.transform.position.y - transform.position.y:0.00}"); }
                return;
            }
            critRoll = cr;
            Strike(t, IsRanged ? 0.55f : 1f, true, false, IsRanged ? "melee" : "auto");
            if (IsWarrior) Gain(12f);
            Fx.Slash(unit.Pos, transform.eulerAngles.y + (altSwing ? 20 : -20), weapon != null ? weapon.color : new Color(1f, 0.95f, 0.8f), IsRogue ? 1.8f : 3f, 110f);
        }

        /// <summary>Tek hedefe vuruş: kritik, buff tetikleri (zehir / hiddet), savaş durumu.</summary>
        float missLogT;
        public void Strike(Unit t, float mult, bool applyProcs, bool forceCrit = false, string tag = null)
        {
            if (t == null || t.Dead) return;
            bool crit = forceCrit || (critRoll >= 0 ? critRoll == 1 : Random.value < unit.critChance);
            critRoll = -1;
            string tg = tag ?? curTag;
            bool autoHit = tg == null || tg == "auto" || tg == "melee";
            float dmg = unit.damage * mult * Random.Range(0.93f, 1.07f) * (crit ? (IsRanged ? CritRanged : CritMelee) : 1f)
                * (autoHit ? AutoMul : IsRanged ? BurstRanged : BurstMelee);
            // Hunter yakın dövüşte savunmasız (kullanıcı, 5.12): melee dibinde savaşan hunter +%30 hasar yer — mesafe koruması şart
            var tfv = t.GetComponent<ArenaFighter>();
            if (tfv != null && tfv.IsHunter && !IsRanged && KS.FlatDist(unit.Pos, t.Pos) < 5f) dmg *= 1.3f;
            // Kullanıcı (5.12): Warrior farelere (Hunter/Warlock) karşı yavaşlatmalar yüzünden etkisiz kalıyordu —
            // yakına girmeyi başardığında ağır vursun (WoW: "warrior yapışınca caster ölür")
            if (tfv != null && tfv.IsRanged && IsWarrior && KS.FlatDist(unit.Pos, t.Pos) < 5f) dmg *= 1.35f;
            // bot132/137: Brute yarışını kazanan rauntların ~%80'ini aldı, Rogue yarışı hiç kazanamadı (Warlock–Rogue 4:0) →
            // Rogue Guardian'a (Brute) ağır vurur; PvP hasarı değişmez
            // bot139: Warlock da Warrior/Hunter'a karşı yarışı hep kaybetti (Warrior–Warlock 4:1, Hunter–Warlock 2:0) → 1.3x
            if (tfv == null && (IsRogue || IsWarlock)) { var tmv = t.GetComponent<ArenaMinion>(); if (tmv != null && tmv.brute) dmg *= IsRogue ? 1.5f : 1.2f; }   // bot141: Warlock tam turda 4:0 (Rogue'a karşı yarışı da aldı) → Rogue 1.5x, Warlock 1.2x
            MarkCombat();
            Draw();
            var old = curTag; if (tag != null) curTag = tag;
            float hpBefore = t.hp;
            Unit.NoDodge = IsRanged && tg != "melee";
            t.TakeDamage(dmg, unit, crit);
            Unit.NoDodge = false;
            if (ArenaBot.Enabled && t.hp >= hpBefore && missLogT < Time.time)
            {
                missLogT = Time.time + 2f;
                ArenaBot.Ext($"NOHIT {champ}->{t.name} tag={tag ?? curTag} dmg={dmg:0.0} udmg={unit.damage:0.0} base={baseDamage:0.0} mul={DamageMul():0.00} inv={t.invulnerable:0.0} absorb={t.absorb:0} dodge={t.dodgeChance:0.00} hp={t.hp:0}");
            }
            curTag = old;
            if (crit) OnCrit(t);   // 4.12: Enrage (Warrior) / Seal Fate (Rogue)
            if (IsWarlock && classBuff && !t.Dead) unit.hp = Mathf.Min(unit.maxHp, unit.hp + Mathf.Max(0f, hpBefore - t.hp) * 0.12f * HealMul);   // Pact of Gnawrath
            AudioFX.Play(crit ? "crit" : "hit", 0.45f);
            // Yakın dövüş isabeti: bıçak sesi (ağır kılıç pes, hançer tiz); kritikte metal çınlaması
            if (!IsRanged || tag == "melee")
            {
                ArenaSfx.Play("blade_hit", t.Pos, crit ? 0.5f : 0.38f, IsWarrior ? 0.8f : 1.12f, 0.06f);
                if (crit) ArenaSfx.Play("clash", t.Pos, 0.25f, IsWarrior ? 0.85f : 1.1f, 0.05f);
            }
            if (crit) CameraRig.I?.Shake(0.1f, 0.12f);
            // WoW isabet efekti: göğüs hizasında kıvılcım (paket efekti), kritikte büyük patlama
            if (!t.Dead || crit)
            {
                var hp0 = t.Pos + Vector3.up * t.hpBarHeight * 0.55f + (unit.Pos - t.Pos).Flat().normalized * t.radius * 0.6f;
                if (!PackFx.Spawn(crit ? "crit_hit" : "hit_small", hp0, crit ? 0.8f : 0.55f, 1.2f))
                    Fx.Burst(hp0, crit ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.95f, 0.85f), crit ? 22 : 10, crit ? 4f : 2.5f, 0.12f, 0.25f, 0f, true, 0.1f);
            }
            if (applyProcs) OnLanded(t);
        }

        void OnLanded(Unit t)
        {
            if (!classBuff || t == null || t.Dead) return;
            var tf = t.GetComponent<ArenaFighter>();
            if (IsRogue)
            {
                // Ay Zehri: zaman içinde hasar + yavaşlatma
                if (tf != null)
                {
                    // Yan el (Attack2, Fan of Knives, Sinister'in ikinci hançeri): yavaşlatıcı; ana el: zehir hasarı
                    if (hitOffhand || curTag == "fan" || curTag == "sinister") tf.ApplyCrippling();
                    if (!hitOffhand || curTag == "sinister") tf.ApplyVenom(unit);
                }
                else t.SetBurn(PoisonDps * 0.6f, 3f, unit);
                hitOffhand = false;
            }
            else if (IsWarrior)
            {
                furyStacks = Mathf.Min(5, furyStacks + 1); furyT = 6f;
                if (furyStacks == 5) Fx.Burst(unit.Pos + Vector3.up * 1.5f, new Color(1f, 0.4f, 0.2f), 12, 2f, 0.3f, 0.5f, -0.3f, true);
            }
        }

        public void ApplyVenom(Unit src)
        {
            poisonSrc = src; poisonDps = PoisonDps; poisonT = PoisonDur; if (poisonTick <= 0f) poisonTick = 1f;
        }

        /// <summary>Crippling Poison: %30 yavaşlatma (6 sn, yenilenir). Fury 5 yığında bağışık.</summary>
        public void ApplyCrippling()
        {
            if (SlowImmune) return;
            if (slowT <= 0f) FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.2f), "Crippled", new Color(0.6f, 0.85f, 1f), 0.8f);
            slowT = VenomSlowDur; slowPct = VenomSlow;
        }

        public void Gain(float r) { if (IsWarrior) resource = Mathf.Min(maxResource, resource + r); }
        public void MarkCombat()
        {
            lastCombat = Time.time;
            if (unit.stealthed) BreakStealth(false);
        }

        // ---- İstatistik (bot dengesi): verilen hasar kaynağa göre
        public static bool VenomTick;
        public string curTag = "auto";
        public readonly Dictionary<string, float> dealt = new Dictionary<string, float>();
        public float taken; public int dodges;
        public void AddDealt(string tag, float v) { dealt.TryGetValue(tag, out var o); dealt[tag] = o + v; }
        public float DealtTotal { get { float s = 0; foreach (var kv in dealt) s += kv.Value; return s; } }

        // ---- Moon Sight (WoW Shadow Sight benzeri): küreyi alan 15 sn gizli rakibi görür ve hedefleyebilir
        public float sightT;
        public bool CanSee(Unit u) => u != null && (!u.stealthed || u == unit || sightT > 0f);

        // ---- Bot testi
        public bool autopilot;          // oyuncu tarafını da yapay zekâ oynar
        public Vector3? forcedDir; public bool forcedKeepFacing;      // kaçış testi: zorla yürüme yönü

        // ---- WoW savaş dışı / savaş modu: savaş dışında silahlar kında (rahat duruş), savaşta elde
        float lastFightT = -99f;
        public void Draw()
        {
            lastFightT = Time.time;
            if (unit.rig != null && unit.rig.sheathed) unit.rig.SetSheathed(false);
        }
        void UpdateSheath()
        {
            var rig = unit.rig;
            if (rig == null || rig.backSocket == null || unit.Dead) return;
            if (fidgeting) return;   // sakin mod oyalanması silahı kendisi çekip takar
            bool fight = InCombat || Time.time - lastFightT < 5f || tempestT > 0f || inspecting
                || (match != null && match.FightOn && target != null && !target.Dead && KS.FlatDist(unit.Pos, target.Pos) < 9f);
            if (fight) lastFightT = Mathf.Max(lastFightT, Time.time - 4.5f);
            bool want = !fight;
            if (want != rig.sheathed && !rig.Busy)
            {
                rig.SetSheathed(want);
                if (want) AudioFX.Play("equip", 0.3f, 0.1f);
                else ArenaSfx.Play("unsheathe", unit.Pos, 0.32f, IsWarrior ? 0.88f : 1.2f, 0.04f);   // kından çekme
            }
        }

        void OnDamaged(float dmg, Unit src)
        {
            taken += dmg;
            if (fearT > 0f && fearSafeT <= 0f && !VenomTick && !DotTick && dmg > 0f) { fearT = 0f; FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "Fear broken", new Color(0.85f, 0.7f, 1f), 0.8f); }
            if (dustT > 0f) { dustT = 0f; unit.stunTime = 0f; FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "Dust broken", new Color(0.8f, 0.9f, 1f), 0.8f); }
            if (src != null)
            {
                var sfx = src.GetComponent<ArenaFighter>();
                if (sfx != null) sfx.AddDealt(VenomTick ? "venom" : DotTick ? "rot" : sfx.curTag ?? "auto", dmg);
            }
            lastCombat = Time.time;
            if (!IsRogue) Gain(4f);
            if (unit.stealthed) BreakStealth(false);
            if (src != null)
            {
                var sf = src.GetComponent<ArenaFighter>();
                if (sf != null) sf.lastCombat = Time.time;
                // Yapay zekâ: kimin vurduğunu bilir
                if (!isPlayer && brain != null) brain.OnHurt(src);
            }
        }

        // ================================================================== Oyuncu girişi
        void ReadPlayer()
        {
            // WoW hareketi: W/S ileri-geri (karakterin yönüne göre), A/D dönüş; sağ tık basılıyken A/D yana kayma;
            // iki fare tuşu birlikte = ileri koş. Geri yürüme yavaş ve yüz dönmez.
            var acam = ArenaCamera.I;
            bool steer = acam != null && acam.RightSteer;
            float fwd = 0f, side = 0f, turn = 0f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) fwd += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) fwd -= 1;
            if (Input.GetMouseButton(0) && Input.GetMouseButton(1)) fwd = Mathf.Max(fwd, 1f);
            float ad = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            if (steer) side = ad; else turn = ad;
            if (Mathf.Abs(turn) > 0.01f && lockT <= 0f && tempestT <= 0f)
            {
                transform.Rotate(0, turn * 200f * unit.turnMul * Time.deltaTime, 0, Space.World);
                moveTarget = null;
            }
            var mv = transform.forward.Flat().normalized * fwd + transform.right.Flat().normalized * side;
            if (mv.sqrMagnitude > 0.01f)
            {
                wantDir = mv.normalized;
                bool back = fwd < 0f && Mathf.Abs(side) < 0.01f;
                wantKeepFacing = true;
                wantMul = back ? 0.6f : side != 0f && fwd == 0f ? 0.85f : 1f;
                if (unit.rig) unit.rig.moveDir = back ? -1f : 1f;
                chase = false;
            }
            else if (unit.rig) unit.rig.moveDir = 1f;
            // Mobil joystick (3.12): kameraya göre yön; karakter yürüdüğü yöne döner, itme miktarı hızı belirler
            var js = ArenaMobile.Move;
            if (js.sqrMagnitude > 0.01f && CameraRig.I != null && CameraRig.I.cam != null)
            {
                var ct = CameraRig.I.cam.transform;
                var dir = ct.forward.Flat().normalized * js.y + ct.right.Flat().normalized * js.x;
                if (dir.sqrMagnitude > 0.001f)
                {
                    wantDir = dir.normalized; wantKeepFacing = false;
                    wantMul = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01((js.magnitude - 0.12f) / 0.6f));
                    if (unit.rig) unit.rig.moveDir = 1f;
                    chase = false; moveTarget = null;
                }
            }

            // Gizlilik çubuğu (WoW): gizliyken 1/2 tuşları gizlilik yeteneklerine gider; normal çubuğun aynı tuşları kapanır
            bool sbar = StealthBarActive;
            for (int i = 0; i < abilities.Length; i++)
            {
                var ab = abilities[i];
                if (ab.stealthOnly != sbar && KeyTakenByStealthBar(ab, sbar)) continue;
                if (ab.stealthOnly && !sbar) continue;
                if (Input.GetKeyDown(ab.k1) || Input.GetKeyDown(ab.k2)) Cast(i);
            }
            if (Input.GetKeyDown(KeyCode.B) && !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift)) ApplyClassBuff();
            if (Input.GetKeyDown(KeyCode.Tab)) TabTarget();
            if (Input.GetKeyDown(KeyCode.Z)) ToggleAutoAttack();
            if (Input.GetKeyDown(KeyCode.Space)) Jump();

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            // Kısa tıklama (sürükleme değil): sol = hedef seç / yere yürü, sağ = hedefe saldır (WoW)
            bool rClick = acam != null ? acam.WasClick(1) : Input.GetMouseButtonDown(1);
            bool click = rClick || (acam != null ? acam.WasClick(0) : Input.GetMouseButtonDown(0));
            // Mobil dokunma: kısa dokunuş = sağ tık gibi (hedefe dokununca seç + saldır, yere dokununca yürü)
            Vector2 clickPos = Input.mousePosition;
            bool tapped = acam != null && acam.TapNow;
            if (tapped) { click = true; rClick = true; overUI = false; clickPos = acam.TapPos; }
            if (click && !overUI && CameraRig.I != null)
            {
                var ray = CameraRig.I.cam.ScreenPointToRay(clickPos);
                // Karakterin gövdesine tıklama (WoW): ışının karakterin dikey gövde ekseninden uzaklığı ölçülür;
                // eskiden tıklama yere yansıtılıyordu, gövdeye tıklayınca ıskalıyordu
                Unit best = null; float bd = float.MaxValue;
                foreach (var u in Unit.All)
                {
                    if (u == unit || u.Dead || !CanSee(u) || u.team == unit.team) continue;
                    float h = Mathf.Max(1.2f, u.hpBarHeight);
                    float md = float.MaxValue;
                    for (int k = 0; k <= 6; k++)
                    {
                        var c = u.Pos + Vector3.up * (h * k / 6f);
                        float along = Vector3.Dot(c - ray.origin, ray.direction);
                        if (along < 0f) continue;
                        md = Mathf.Min(md, Vector3.Distance(c, ray.origin + ray.direction * along));
                    }
                    float lim = u.radius + 0.55f;
                    if (md < lim && md - lim < bd) { bd = md - lim; best = u; }
                }
                if (best != null)
                {
                    target = best; moveTarget = null;
                    chase = rClick;   // WoW: sol tık yalnız seçer, sağ tık saldırır
                    // WoW: sağ tık (mobilde dokunuş) hedefe yürür VE otomatik saldırıyı başlatır. Arena178 (kullanıcı: "Aldric savaşırken
                    // silahı sallamıyor, tek vücut gibi hareket ediyor"): PC'de sağ tık yalnız kovalıyordu, vuruş Z'ye basılmadan hiç başlamıyordu
                    if (rClick && !autoAttack) { autoAttack = true; MarkCombat(); }
                    selPulse = 1f;
                }
                else if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d))
                {
                    var p = ray.GetPoint(d);
                    moveTarget = p; chase = false; ClickMarker.Show(p, new Color(0.4f, 1f, 0.5f));
                }
            }
            // Boşta: yakındaki görünür rakibi kendiliğinden hedefle (gizliyken saldırmaz)
            if (target == null && !unit.stealthed && CanFight && foe != null && !foe.unit.Dead && CanSee(foe.unit) && KS.FlatDist(unit.Pos, foe.unit.Pos) < 5f) { target = foe.unit; chase = false; }
        }

        public void TabTarget()
        {
            if (foe != null && !foe.unit.Dead && CanSee(foe.unit)) { target = foe.unit; chase = true; return; }
            Unit best = null; float bd = 25f;
            foreach (var u in Unit.All)
                if (u != unit && !u.Dead && !u.stealthed && u.team == Team.Neutral) { float d = KS.FlatDist(unit.Pos, u.Pos); if (d < bd) { bd = d; best = u; } }
            if (best != null) { target = best; chase = true; }
        }

        // ================================================================== Sınıf buff'ı
        public bool ApplyClassBuff()
        {
            if (classBuff || unit.Dead || match == null || !match.ControlEnabled) return false;
            classBuff = true;
            if (IsRogue)
            {
                unit.rig?.Play("interact", 1f);
                var g = new Color(0.45f, 1f, 0.35f);
                foreach (var p in new[] { unit.rig.weapon, unit.rig.offhand })
                    if (p != null) Fx.Loop(p, Vector3.up * 0.35f, g, 8, 0.15f, 0.1f, 0.7f, 0.4f, 0.15f, false, false);
                Fx.Burst(unit.Pos + Vector3.up * 1f, g, 25, 1.5f, 0.25f, 0.8f, -0.3f);
                FloatingText.Show(unit.Pos + Vector3.up * 2.6f, "Moonshade Venom", g, 1f);
                AudioFX.Play("magic", 0.6f, 0);
            }
            else if (IsHunter)
            {
                unit.rig?.Play("instant", 0.8f);
                var y = KS.Hex("abd473");
                Fx.Burst(unit.Pos + Vector3.up * 1.6f, y, 30, 1.6f, 0.25f, 0.8f, -0.3f, true, 0.4f);
                FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.4f), "Keen Eye", y, 1f);
                AudioFX.Play("magic", 0.5f, 0);
            }
            else if (IsWarlock)
            {
                unit.rig?.Play("instant", 0.9f);
                var pu = KS.Hex("9482c9");
                Fx.Pillar(unit.Pos, pu, 6f, 0.8f, 1.2f);
                Fx.Burst(unit.Pos + Vector3.up * 1.5f, pu, 40, 2f, 0.3f, 0.9f, -0.3f, true, 0.6f);
                FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.4f), "Pact of Gnawrath", pu, 1f);
                AudioFX.Play("magic", 0.6f, 0);
            }
            else
            {
                // kullanıcı: bekleme odasındaki "flex" (victory) pozu kaldırıldı — yalnız efekt
                var o = new Color(1f, 0.55f, 0.2f);
                Fx.Pillar(unit.Pos, o, 6f, 0.8f, 1.4f);
                Fx.Loop(transform, new Vector3(0, 0.2f, 0), o, 6, 0.3f, 0.15f, 1.4f, -0.3f, 0.5f, true, true);
                FloatingText.Show(unit.Pos + Vector3.up * 4f, "Lionheart Fury", o, 1f);
                AudioFX.Play("roar", 0.5f, 0);
            }
            return true;
        }

        public static string ClassBuffName(Champion c) => c switch { Champion.Rogue => "Moonshade Venom", Champion.Warrior => "Lionheart Fury", Champion.Hunter => "Keen Eye", _ => "Pact of Gnawrath" };
        public static string ClassBuffDesc(Champion c) => c switch
        {
            Champion.Rogue => "Main-hand Moonshade Venom (18 damage/s for 4 s; poisoned enemies cast spells 25% slower) and off-hand Crippling Poison (30% slow for 6 s).",
            Champion.Warrior => "Every hit you land gives +3% damage (stacks 5 times). At 5 stacks you can't be slowed.",
            Champion.Hunter => "Your shots deal 8% more damage.",
            _ => "12% of the damage you deal heals you.",
        };

        // ================================================================== Yetenekler
        /// <summary>Süreli büyüler (cast bar / kanal): yalnız dururken. Geri kalan her şey anlık (koşarken, zıplarken de).</summary>
        public const float VanishCooldown = 30f;
        public static bool IsCastTime(string id) => id == "bolt" || id == "fear" || id == "siphon" || id == "aimed";
        public int AbilityIndex(string id) { if (id == "vanish" && IsRogue) id = "stealth"; for (int i = 0; i < abilities.Length; i++) if (abilities[i].id == id) return i; return -1; }
        public bool Ready(string id) { int i = AbilityIndex(id); return i >= 0 && abilities[i].cd <= 0 && resource >= abilities[i].cost; }
        public bool CastId(string id) => Cast(AbilityIndex(id));

        string lastDeny; float lastDenyT;
        void Deny(string msg)
        {
            // Bot teşhisi: yetenek neden basılamadı (bot135: Warrior bütün raunt Charge kullanmadı)
            if (ArenaBot.Enabled && (msg != lastDeny || Time.time - lastDenyT > 3f)) { lastDeny = msg; lastDenyT = Time.time; ArenaBot.Ext($"DENY {champ} {msg}"); }
            if (isPlayer && !autopilot) { ArenaUI.Error(msg); AudioFX.Play("wrong", 0.25f); }   // WoW: ekranın üstünde kırmızı hata
        }

        public bool Cast(int i)
        {
            bool ok = CastCore(i);
            // Kullanıcı (Arena178): "Aldric savaşırken hâlâ silahı sallamıyor" — WoW: yakın dövüş yeteneği otomatik saldırıyı da başlatır
            if (ok && ManualTargeting && !autoAttack && !IsRanged && !unit.stealthed && target != null && !target.Dead && target.team != unit.team
                && KS.FlatDist(unit.Pos, target.Pos) < unit.attackRange + target.radius + 4f) { autoAttack = true; MarkCombat(); }
            return ok;
        }

        bool CastCore(int i)
        {
            if (i < 0 || i >= abilities.Length || unit.Dead || match == null || !match.ControlEnabled) return false;
            var a = abilities[i];
            if (!CanFight && !a.prepOk) { Deny("Wait for the gates!"); return false; }
            if (unit.stunTime > 0f || tempestT > 0f || fearT > 0f) return false;
            if (castingSpell) return false;
            if (rootT > 0f && a.id == "charge") { Deny("Frozen!"); return false; }
            if (a.cd > 0f) { Deny("Not ready"); return false; }
            if (resource < a.cost) { Deny("Not enough " + ResourceName.ToLower()); return false; }
            if (lockT > 0f && a.id != "moonstep") return false;
            if (silenceT > 0f && Silenceable(a.id)) { Deny("Locked out"); return false; }
            if (a.stealthOnly && !unit.stealthed) { Deny("Requires Stealth"); return false; }
            // Kullanıcı (4.12): "hareket halindeyken sadece instant cast yapabilsinler, süreli castler sadece stand" (WoW)
            if (IsCastTime(a.id) && !ProcReady(a.id) && (wantDir.sqrMagnitude > 0.01f || moveTarget.HasValue || jumpT >= 0f))
            {
                if (isPlayer && !autopilot) { Deny(jumpT >= 0f ? "Can't do that while jumping" : "Can't do that while moving"); return false; }
                if (jumpT >= 0f) return false;            // yapay zekâ: inişi bekler
                wantDir = Vector3.zero; moveTarget = null; // yapay zekâ: durup okur
            }

            switch (a.id)
            {
                case "sinister":
                case "ambush":
                {
                    var t = MeleeTarget(2.9f);
                    if (t == null) { Deny(ManualTargeting && (target == null || target.Dead) ? "No target" : "Out of range"); return false; }
                    Pay(a);
                    StartCoroutine(a.id == "ambush" ? DoAmbush(t) : DoSinister(t));
                    return true;
                }
                case "fan": Pay(a); BreakStealth(false); StartCoroutine(DoFan()); return true;
                case "moonstep": Pay(a); StartCoroutine(DoMoonStep()); return true;
                case "stealth":
                {
                    if (unit.stealthed) return false;
                    // 4.12: tek tuş — savaşta ya da görünürken Vanish olur (30 sn bekleme), değilse Gizlilik (3 sn)
                    if (CanFight && (InCombat || FoeSeesMe() || revealedT > 0f)) { a.cooldown = VanishCooldown; goto case "vanish"; }
                    a.cooldown = 3f;
                    unit.rig?.Play("instant", 0.8f);   // kullanıcı (4.12): gizlenirken eller havada, büyü yapar gibi (Mixamo Spell Cast)
                    EnterStealth();
                    return true;
                }
                case "lionstrike": Pay(a); StartCoroutine(DoLionStrike()); return true;
                case "onslaught":
                    Pay(a); lockT = 3.3f / OnslaughtSpeed; MarkCombat();
                    FaceTarget();
                    StartCoroutine(ArslanAI.LionheartOnslaught(unit, FoeTeam, OnslaughtSpeed));
                    Voice("shout", 0.55f, 0.5f);
                    return true;
                case "charge":
                {
                    var t = target != null && CanSee(target) && !target.Dead ? target : (!ManualTargeting && foe != null && CanSee(foe.unit) && !foe.unit.Dead ? foe.unit : null);
                    if (t == null) { Deny("No target"); return false; }
                    // bot136: Brute ölünce bariyer ~3 sn'de iner; o arada Charge kapalı bariyere harcanıyordu (18 sn boşa) → rakibe bariyer açılınca
                    if (t.GetComponent<ArenaFighter>() != null && match.layout != null && match.layout.barrier != null && !match.layout.barrier.IsOpen) { Deny("The barrier is up"); return false; }
                    float d = KS.FlatDist(unit.Pos, t.Pos);
                    if (d < 6f) { Deny("Too close"); return false; }
                    if (d > 20f) { Deny("Too far"); return false; }
                    Pay(a);
                    StartCoroutine(DoCharge(t));
                    return true;
                }
                case "dust":
                {
                    var t = foe != null && !foe.unit.Dead && CanSee(foe.unit) && (!ManualTargeting || target == foe.unit) ? foe : null;
                    if (t == null) { Deny("No target"); return false; }
                    if (KS.FlatDist(unit.Pos, t.unit.Pos) > 10f) { Deny("Too far"); return false; }
                    if (t.tempestT > 0f) { Deny("Immune (Tempest)"); return false; }
                    Pay(a);
                    StartCoroutine(DoDust(t));
                    return true;
                }
                case "vanish":
                {
                    if (unit.stealthed) return false;
                    Pay(a);
                    slowT = 0f; rootT = 0f; rotT = 0f; revealedT = 0f;
                    // Vanish: Hovl duman girdabı + kıvrım (yoksa eski paket dumanı)
                    if (PackFx.SpawnTinted("g_Smokevortex", unit.Pos, 0.7f, 2.2f, new Color(0.3f, 0.2f, 0.5f), null, 0.35f, 0.7f) == null)
                        PackFx.SpawnTinted("smoke_bomb", unit.Pos, 1.1f, 2.5f, new Color(0.3f, 0.3f, 0.5f));
                    PackFx.SpawnTinted("g_Smokepuff", unit.Pos + Vector3.up * 0.3f, 0.9f, 2f, new Color(0.3f, 0.2f, 0.5f), null, 0.35f, 0.75f);
                    unit.rig?.Play("instant", 0.8f);   // kullanıcı (4.12): Vanish'te de Spell Cast
                    EnterStealth();
                    // Rakip hedefini kaybeder (WoW: Vanish hedef bıraktırır, uçan büyüler boşa gider)
                    if (foe != null && foe.target == unit) foe.target = null;
                    if (foe != null && foe.unit.Casting) foe.unit.Interrupt(unit);
                    return true;
                }
                case "pounce":
                case "garrote":
                {
                    var t = MeleeTarget(3.4f);
                    if (t == null) { Deny(ManualTargeting && (target == null || target.Dead) ? "No target" : "Out of range"); return false; }
                    Pay(a);
                    StartCoroutine(a.id == "pounce" ? DoPounce(t) : DoGarrote(t));
                    return true;
                }
                case "flurry":
                {
                    var t = target != null && !target.Dead && target.team != unit.team && CanSee(target) ? target : (!ManualTargeting && foe != null && CanSee(foe.unit) && !foe.unit.Dead ? foe.unit : null);
                    if (t == null) { Deny("No target"); return false; }
                    if (t.GetComponent<ArenaFighter>() != null && match.layout != null && match.layout.barrier != null && !match.layout.barrier.IsOpen) { Deny("The barrier is up"); return false; }
                    if (KS.FlatDist(unit.Pos, t.Pos) > 15f + t.radius) { Deny("Out of range"); return false; }
                    if (match.layout != null && match.layout.LineBlocked(unit.Pos, t.Pos)) { Deny("Not in line of sight"); return false; }
                    Pay(a); MarkCombat();
                    StartCoroutine(DoFlurry(t));
                    return true;
                }
                case "kick":
                case "pummel":
                {
                    // WoW Kick/Pummel: yakın mesafe kesme + 4 sn büyü kilidi
                    var t = MeleeTarget(IsRogue ? 3.2f : unit.attackRange + 0.6f);
                    if (t == null) { Deny(ManualTargeting && (target == null || target.Dead) ? "No target" : "Out of range"); return false; }
                    Pay(a); MarkCombat(); BreakStealth(false);
                    unit.FaceInstant(t.Pos - unit.Pos);
                    if (unit.rig == null || !unit.rig.PlaySkill(IsRogue ? "Kick" : "Pummel")) unit.rig?.Play("attack2", 0.45f);   // 4.12: Mixamo tekme / kabza vuruşu
                    ArenaSfx.Play(IsRogue ? "swing_light" : "swing_heavy", unit.Pos, 0.45f, IsWarrior ? 0.85f : 1.1f); Voice("effort", 0.4f, 1.5f);
                    var tf = t.GetComponent<ArenaFighter>();
                    bool cut = tf != null && tf.castingSpell;
                    if (t.Casting) t.Interrupt(unit);
                    if (cut)
                    {
                        tf.silenceT = SilenceDur; tf.MarkCC(a.id);
                        if (!tf.isPlayer) FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.7f), "Locked", new Color(0.7f, 0.85f, 1f), 1f);
                        if (match != null && (isPlayer || tf.isPlayer)) match.ui?.Toast(isPlayer ? a.name + " interrupted " + tf.displayName + "!" : displayName + " interrupted you: spells locked 4 s", new Color(0.7f, 0.85f, 1f));
                    }
                    Strike(t, 0.35f, false, false, a.id);
                    Vfx(cut ? "holy_light" : "hit_small", t.Pos + Vector3.up * t.hpBarHeight * 0.75f, cut ? 0.6f : 0.5f, 1f);
                    return true;
                }
                case "shout": Pay(a); DoShout(); return true;
                case "tempest": Pay(a); StartCoroutine(DoTempest()); return true;
                case "flame":
                    Pay(a); lockT = 1.5f; MarkCombat();
                    StartCoroutine(Skills.FireNova(unit, unit.damage * 1.1f, FoeTeam, 6.5f));
                    Vfx("g_CFXR3FireExplosionB", unit.Pos + Vector3.up * 0.5f, 0.9f, 2f);   // JMO ateş patlaması
                    CameraRig.I?.HitStop(0.06f);
                    return true;
                default: return CastClass(a);
            }
        }

        void Pay(ArenaAbility a)
        {
            resource -= a.cost; a.cd = a.cooldown;
            if (a.id != "stealth" && a.id != "shout") Draw();
            // Yetenek hasarı istatistikte kendi adıyla (Onslaught/Alev/Kasırga vuruşları Strike dışından da gelir)
            curTag = a.id; StartCoroutine(ResetTag(a.id == "tempest" ? TempestDur + 0.2f : a.id == "onslaught" ? 3.3f / OnslaughtSpeed + 0.3f : a.id == "flame" ? 5f : 1.2f));
        }
        IEnumerator ResetTag(float t) { yield return new WaitForSeconds(t); curTag = "auto"; }

        void FaceTarget()
        {
            var t = target ?? (foe != null && CanSee(foe.unit) ? foe.unit : null);
            if (t != null && KS.FlatDist(unit.Pos, t.Pos) < 8f) unit.FaceInstant(t.Pos - unit.Pos);
        }

        /// <summary>Oyuncu (WoW): yetenekler yalnız seçili hedefe. Yapay zekâ/bot kendi hedefini zaten seçer.</summary>
        bool ManualTargeting => isPlayer && !autopilot;

        /// <summary>Aynı katta mı (köprü üstü/altı): farklı kattakilere yakın dövüş vuruşu ulaşmaz.</summary>
        bool SameLevel(Unit u) => u != null && Mathf.Abs(u.transform.position.y - transform.position.y) < 2.1f;   // kürsü (1.8 m) kenarından vurulur, köprüden (4.6 m) değil

        Unit MeleeTarget(float range)
        {
            var r0 = MeleeTargetAny(range);
            return r0 != null && SameLevel(r0) ? r0 : null;
        }
        Unit MeleeTargetAny(float range)
        {
            var t = target;
            if (ManualTargeting)
            {
                if (t == null || t.Dead || t.team == unit.team || !CanSee(t)) return null;
                return KS.FlatDist(unit.Pos, t.Pos) <= range + t.radius ? t : null;
            }
            if (t != null && !t.Dead && KS.FlatDist(unit.Pos, t.Pos) <= range + t.radius) return t;
            if (foe != null && !foe.unit.Dead && CanSee(foe.unit) && KS.FlatDist(unit.Pos, foe.unit.Pos) <= range + foe.unit.radius) return foe.unit;
            Unit best = null; float bd = range;
            foreach (var u in Unit.All)
                if (u != unit && !u.Dead && !u.stealthed && u.team != unit.team) { float d = KS.FlatDist(unit.Pos, u.Pos) - u.radius; if (d < bd) { bd = d; best = u; } }
            return best;
        }

        List<Unit> Hostiles(Vector3 c, float r)
        {
            var l = Unit.InRadius(c, r, FoeTeam); l.AddRange(Unit.InRadius(c, r, Team.Neutral)); l.RemoveAll(u => !SameLevel(u)); return l;
        }
        List<Unit> HostilesCone(float r, float ang)
        {
            var l = Unit.InCone(unit.Pos, transform.forward, r, ang, FoeTeam); l.AddRange(Unit.InCone(unit.Pos, transform.forward, r, ang, Team.Neutral)); l.RemoveAll(u => !SameLevel(u)); return l;
        }

        IEnumerator DoSinister(Unit t)
        {
            BreakStealth(false);
            target = t; lockT = 0.5f;
            unit.FaceInstant(t.Pos - unit.Pos);
            // İki hançerle çapraz savuruş (Mixamo Dual Weapon Combo, iki elli kesit); klip yoksa normal vuruş
            if (unit.rig == null || !unit.rig.PlaySkill("Sinister")) unit.rig?.Play("attack", 0.5f);
            ArenaSfx.Play("swing_light", unit.Pos, 0.5f, 1.05f); ArenaSfx.Play("swing_light", unit.Pos, 0.4f, 1.2f);   // iki hançer
            yield return new WaitForSeconds(0.22f);
            if (t == null || t.Dead) yield break;
            Strike(t, 2.0f, true);
            Fx.Slash(unit.Pos, transform.eulerAngles.y, KS.Hex("ffd27a"), 2.2f, 120f, 0.25f);
            if (t != null) Vfx("crit_hit", t.Pos + Vector3.up * 1.1f, 0.6f, 1.1f, transform.rotation);   // JMO çapraz kılıç isabeti
        }

        // ---- Shadow Flurry: hedefin arkasına gölge adımı + beş vuruşluk seri (Mixamo Dual Weapon Combo, hızlandırılmış)
        const float FlurrySpeed = 1.75f;
        static readonly float[] FlurryHits = { 0.13f, 0.29f, 0.45f, 0.61f, 0.82f };   // klibin içinde vuruş anları (oran)

        /// <summary>Hedefin sırtına ışınlanır (WoW Shadowstep); sırt kapalıysa yanına.</summary>
        void BlinkBehind(Unit t, Color c)
        {
            float gap = unit.radius + t.radius + 0.25f;
            var back = -t.transform.forward.Flat().normalized; if (back == Vector3.zero) back = (unit.Pos - t.Pos).Flat().normalized;
            var side = Vector3.Cross(Vector3.up, back);
            Vector3 pos = t.Pos + back * gap;
            foreach (var dir in new[] { back, (back + side).normalized, (back - side).normalized, side, -side })
            {
                var want = t.Pos + dir * gap;
                var got = World.Resolve(want, unit.radius);
                if (KS.FlatDist(got, want) < 0.35f) { pos = got; break; }
            }
            pos.y = t.Pos.y;
            // Arena165 botu: iki büyük duman bulutu kediyi ve rakibi tamamen örtüyordu → çıkışta yalnız küçük parçacık, varışta küçük soluk duman
            Fx.Burst(unit.Pos + Vector3.up * 0.9f, new Color(0.25f, 0.18f, 0.45f, 0.7f), 16, 1.6f, 0.2f, 0.45f, 0.3f, false, 0.3f);
            transform.position = pos;
            moveTarget = null; wantDir = Vector3.zero;
            unit.FaceInstant(t.Pos - pos);
            PackFx.SpawnTinted("g_Smokepuff", pos + Vector3.up * 0.2f, 0.22f, 0.8f, new Color(0.35f, 0.25f, 0.6f), null, 0.35f, 0.4f);
            Fx.Burst(pos + Vector3.up * 0.9f, c, 24, 2f, 0.25f, 0.6f, 0.2f, true, 0.4f);
            AudioFX.Play("magic", 0.45f, 0.1f);
        }

        IEnumerator DoFlurry(Unit t)
        {
            BreakStealth(false);
            target = t;
            var c = KS.Hex("8f6bff");
            BlinkBehind(t, c);
            bool clip = unit.rig != null && unit.rig.animator != null && unit.rig.animator.HasState(0, Animator.StringToHash("Combo"));
            float total = clip ? 3.67f / FlurrySpeed : 1.7f;
            lockT = total;
            if (clip) { unit.rig.comboSpeed = FlurrySpeed; unit.rig.Play("combo", total); }
            if (isPlayer || (foe != null && foe.isPlayer)) FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.5f), "Shadow Flurry", c, 1f);
            if (ArenaBot.Enabled && botFlurryShots++ < 2) ArenaBot.RequestShot("flurry_" + champ, 0.6f);
            float t0 = Time.time;
            for (int h = 0; h < FlurryHits.Length; h++)
            {
                bool last = h == FlurryHits.Length - 1;
                if (!clip) unit.rig?.Play(h % 2 == 0 ? "attack" : "attack2", 0.3f);
                while (Time.time - t0 < FlurryHits[h] * total)
                {
                    if (unit.Dead || unit.stunTime > 0f || fearT > 0f || t == null || t.Dead) { lockT = 0f; yield break; }
                    unit.FaceInstant(t.Pos - unit.Pos);
                    yield return null;
                }
                if (unit.Dead || unit.stunTime > 0f || fearT > 0f || t == null || t.Dead) { lockT = 0f; yield break; }
                if (KS.FlatDist(unit.Pos, t.Pos) > 3f) BlinkBehind(t, c);   // kaçan hedefin peşinden yeniden gölge adımı
                Strike(t, last ? 0.8f : 0.45f, last, false, "flurry");
                ArenaSfx.Play("swing_light", unit.Pos, 0.45f, 1f + 0.06f * h);
                Fx.Slash(unit.Pos, transform.eulerAngles.y + (h % 2 == 0 ? 25f : -25f), c, 2f, 110f, 0.2f);
                if (last)
                {
                    Vfx("g_Chargeslashpurple", t.Pos + Vector3.up * 1.1f, 0.6f, 1.2f, transform.rotation);
                    Fx.Burst(t.Pos + Vector3.up * 1f, c, 36, 3.2f, 0.2f, 0.7f, 0.5f, true, 0.3f);
                    CameraRig.I?.Shake(0.15f, 0.2f);
                }
                else Vfx("hit_small", t.Pos + Vector3.up * 1.1f, 0.45f, 0.8f);
            }
            float rest = total - (Time.time - t0);
            if (rest > 0f) yield return new WaitForSeconds(Mathf.Min(rest, 0.35f));
            lockT = 0f;
        }
        static int botFlurryShots;

        /// <summary>İnfaz: gizlilikten ve hedefin arkasından vurulursa +%30.</summary>
        IEnumerator DoAmbush(Unit t)
        {
            bool fromStealth = unit.stealthed;
            bool behind = Vector3.Angle(t.transform.forward.Flat(), (unit.Pos - t.Pos).Flat()) > 110f;
            target = t; lockT = 0.8f;
            unit.FaceInstant(t.Pos - unit.Pos);
            // İki hançeri birden saplama (Mixamo Double Dagger Stab); klip yoksa sol el vuruşu
            bool stabClip = unit.rig != null && unit.rig.PlaySkill("Ambush", 0.06f);
            if (!stabClip) unit.rig?.Play("attack2", 0.6f);
            var purple = KS.Hex("b77bff");
            Fx.Telegraph(t.Pos, 1.2f, 0.3f, purple);
            yield return new WaitForSeconds(stabClip ? 0.45f : 0.22f);
            BreakStealth(false);
            if (t == null || t.Dead) yield break;
            bool bonus = fromStealth && behind;
            Strike(t, 3.2f * (bonus ? 1.3f : 1f) * ExecuteMul(t), true, bonus);   // 4.12: canı %35 altındaki rakibe +%25
            Fx.Slash(unit.Pos, transform.eulerAngles.y, purple, 2.4f, 130f, 0.35f);
            if (t != null) Vfx("g_Chargeslashpurple", t.Pos + Vector3.up * 1.1f, 0.65f, 1.3f, transform.rotation);   // Hovl mor kesik
            Fx.Burst(t.Pos + Vector3.up * 1f, purple, 36, 3.5f, 0.2f, 0.7f, 0.5f, true, 0.3f);
            FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.6f), bonus ? "AMBUSH! +30%" : "EXECUTE", purple, bonus ? 1.3f : 1f);
            CameraRig.I?.Shake(0.2f, 0.25f);
            if (bonus) CameraRig.I?.HitStop(0.08f);
        }

        /// <summary>Gizlilik çubuğu açık mı (rogue gizliyken). UI ve tuş eşlemesi kullanır.</summary>
        public bool StealthBarActive => IsRogue && unit.stealthed;
        bool KeyTakenByStealthBar(ArenaAbility ab, bool sbar)
        {
            if (!sbar || ab.stealthOnly) return false;
            foreach (var o in abilities) if (o.stealthOnly && (o.k1 == ab.k1 || o.k2 == ab.k2)) return true;
            return false;
        }

        /// <summary>Shadow Pounce (WoW Cheap Shot): gölgeden sıçrayıp 4 sn sersemletir.</summary>
        public float lastPounceT = -99f;
        IEnumerator DoPounce(Unit t)
        {
            lastPounceT = Time.time;
            target = t; lockT = 0.5f;
            unit.FaceInstant(t.Pos - unit.Pos);
            var from = unit.Pos; var to = t.Pos - (t.Pos - unit.Pos).Flat().normalized * (unit.radius + t.radius + 0.1f);
            // 4.12: kendi sıçrama klibi (Mixamo Sword And Shield Jump Attack); darbe ~0.4 sn'de → sıçrayış 0.3 sn
            bool leapClip = unit.rig != null && unit.rig.PlaySkill("Pounce", 0.05f);
            if (!leapClip && (unit.rig == null || !unit.rig.PlayState("Ambush", 0.05f))) unit.rig?.Play("attack2", 0.5f);
            var c = KS.Hex("9f8cff");
            PackFx.SpawnTinted("smoke_bomb", unit.Pos, 0.6f, 1.2f, c);
            float leapT = leapClip ? 0.3f : 0.18f;
            for (float k = 0; k < leapT; k += Time.deltaTime) { transform.position = Vector3.Lerp(from, to, k / leapT); yield return null; }
            BreakStealth(false);
            if (t == null || t.Dead) yield break;
            Strike(t, 0.6f, false, false, "pounce");
            var tf = t.GetComponent<ArenaFighter>();
            if (tf != null && tf.tempestT > 0f) FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.4f), "Immune", Color.white, 0.9f);
            else { tf?.MarkCC("pounce"); t.Stun(4f); if (tf == null || !tf.isPlayer) FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.6f), "POUNCED! 4s", c, 1.2f); }
            Fx.Shockwave(t.Pos, c, 2f, 0.3f);
            Fx.Burst(t.Pos + Vector3.up * 1.2f, c, 30, 3f, 0.2f, 0.6f, 0.3f, true, 0.3f);
            Vfx("g_CFXRImpactGlowingHDRBlue", t.Pos + Vector3.up * 1.2f, 0.6f, 1.2f);
            AudioFX.Play("crit", 0.8f, 0.05f);
            CameraRig.I?.Shake(0.15f, 0.2f);
        }

        /// <summary>Moonfang Ambush (WoW Ambush/Garrote): gizlilikten ağır açılış + zehir.</summary>
        IEnumerator DoGarrote(Unit t)
        {
            bool behind = Vector3.Angle(t.transform.forward.Flat(), (unit.Pos - t.Pos).Flat()) > 110f;
            target = t; lockT = 0.8f;
            unit.FaceInstant(t.Pos - unit.Pos);
            bool stabClip = unit.rig != null && (unit.rig.PlaySkill("Garrote", 0.06f) || unit.rig.PlayState("Ambush", 0.06f));   // 4.12: kendi klibi (Mixamo ters tutuşla bıçak saplama)
            if (!stabClip) unit.rig?.Play("attack2", 0.6f);
            var c = KS.Hex("d07bff");
            yield return new WaitForSeconds(stabClip ? 0.4f : 0.2f);
            BreakStealth(false);
            if (t == null || t.Dead) yield break;
            Strike(t, 4.2f * (behind ? 1.25f : 1f), true, behind, "garrote");
            Fx.Slash(unit.Pos, transform.eulerAngles.y, c, 2.6f, 140f, 0.35f);
            Fx.Burst(t.Pos + Vector3.up * 1f, c, 44, 4f, 0.2f, 0.7f, 0.5f, true, 0.3f);
            if (!PackFx.Spawn("crit_hit", t.Pos + Vector3.up * 1.2f, 1.2f, 1.5f)) Fx.Shockwave(t.Pos, c, 2f, 0.3f);
            FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.6f), behind ? "AMBUSH! +25%" : "AMBUSH!", c, 1.3f);
            CameraRig.I?.Shake(0.22f, 0.25f); CameraRig.I?.HitStop(0.08f);
        }

        IEnumerator DoFan()
        {
            lockT = 0.75f; MarkCombat();
            unit.rig.Play("spin", 0.8f);
            AudioFX.Play("spin", 0.4f, 0); ArenaSfx.Play("swing_light", unit.Pos, 0.5f, 0.95f); Voice("effort", 0.4f, 2f);
            for (int k = 0; k < 3; k++)
            {
                yield return new WaitForSeconds(0.22f);
                Fx.Shockwave(unit.Pos, KS.Hex("7ad7ff"), 3.6f, 0.35f);
                Fx.Slash(unit.Pos, transform.eulerAngles.y + k * 120f, KS.Hex("a8e6ff"), 3.4f, 200f, 0.25f);
                if (k == 0) Vfx("g_AoEslashblue", unit.Pos + Vector3.up * 0.8f, 0.7f, 1.2f, transform.rotation);
                foreach (var h in Hostiles(unit.Pos, 3.6f)) Strike(h, 0.7f, true);
            }
        }

        IEnumerator DoMoonStep()
        {
            BreakStealth(false);
            slowT = 0f; rootT = 0f;
            lockT = 0.75f;
            var dir = wantDir.sqrMagnitude > 0.01f ? wantDir : (moveStepDir.sqrMagnitude > 0.01f ? moveStepDir : transform.forward);
            moveStepDir = Vector3.zero;
            PackFx.Spawn("dash", unit.Pos, 1f, 2f);
            Vfx("teleport", unit.Pos, 0.55f, 1.5f);
            var trail = Fx.Loop(transform, Vector3.up * 0.5f, KS.Hex("6f9bff"), 40, 0.6f, 0.25f, 0.5f, 0, 0.3f, true);
            if (unit.rig != null && unit.rig.HasRoll) yield return Hero.RollCo(unit, dir, 7f);
            else
            {
                unit.invulnerable = 0.4f; unit.FaceInstant(dir); unit.rig?.Play("dash", 0.4f);
                for (float t = 0; t < 0.25f; t += Time.deltaTime) { transform.position = World.Resolve(unit.Pos + dir.normalized * 28f * Time.deltaTime, unit.radius); yield return null; }
            }
            if (trail) { trail.Stop(); Destroy(trail.gameObject, 1f); }
        }
        /// <summary>Yapay zekâ Ay Adımı yönünü önceden verir (kaçış yönü).</summary>
        public Vector3 moveStepDir;

        IEnumerator DoLionStrike()
        {
            lockT = IsRogue ? 0.6f : ArslanAI.SwingImpact + 0.35f; MarkCombat(); FaceTarget();
            if (!unit.rig.PlaySkill("LionStrike")) unit.rig.Play("cleave", IsRogue ? 0.7f : ArslanAI.SwingDur);   // 4.12: Great Sword Crouching Slash (darbe 0.57 sn)
            ArenaSfx.Play("swing_heavy", unit.Pos, 0.65f, 0.78f, 0.03f); Voice("effort", 0.45f, 1.5f);
            yield return new WaitForSeconds(IsRogue ? 0.3f : ArslanAI.SwingImpact);   // kılıç inerken
            var hits = HostilesCone(3.4f, 150f);
            Fx.Slash(unit.Pos, transform.eulerAngles.y, KS.Hex("ffcf6b"), 3.4f, 150f, 0.3f);
            Vfx("spin", unit.Pos + Vector3.up * 1.1f + transform.forward * 0.6f, 0.8f, 1.1f, transform.rotation);   // Hovl AoE kılıç kesiği
            foreach (var h in hits)
            {
                Strike(h, 1.55f, true, false, "lionstrike");   // bot137: Warrior–Warlock 4:0 → 1.45x; bot141: Rogue–Warrior 7:1 oldu (Warlock değişmedi) → 1.55x
                var hf = h != null ? h.GetComponent<ArenaFighter>() : null;
                if (hf != null && !h.Dead)
                {
                    if (hf.woundT <= 0f) FloatingText.Show(h.Pos + Vector3.up * (h.hpBarHeight + 0.4f), "Mortal Wound", new Color(1f, 0.35f, 0.3f), 0.85f);
                    hf.woundT = WoundDur;
                    // WoW Hamstring (bot130: Hunter, Warrior'a karşı 6 raunt üst üste kite ile kazandı): vuruş hedefi 3 sn %35 yavaşlatır
                    if (!hf.SlowImmune && hf.tempestT <= 0f) { hf.slowT = Mathf.Max(hf.slowT, 3f); hf.slowPct = Mathf.Max(hf.slowPct, 0.35f); }
                }
            }
            if (hits.Count > 0) { CameraRig.I?.Shake(0.15f, 0.2f); CameraRig.I?.HitStop(0.04f); }
        }

        IEnumerator DoCharge(Unit t)
        {
            if (ArenaBot.Enabled) ArenaBot.Ext($"CHARGE {champ} -> {t.name} d={KS.FlatDist(unit.Pos, t.Pos):0.0}");
            target = t; chase = true; lockT = 1.2f; MarkCombat();
            Gain(20f);
            AudioFX.Play("roar", 0.35f, 0); Voice("shout", 0.6f, 0.5f);
            // Hücum koşu animasyonuyla (Aldric'te "Dash" durumu yuvarlanma klibine düşüyordu → sürekli yere yuvarlanıyordu)
            if (unit.rig != null) unit.rig.speed01 = 1f;
            float time = 0f;
            while (t != null && !t.Dead && time < 1.1f)
            {
                time += Time.deltaTime;
                var to = (t.Pos - unit.Pos).Flat();
                float stop = unit.radius + t.radius + 0.6f;
                if (to.magnitude <= stop) break;
                unit.FaceInstant(to);
                transform.position = World.Resolve(unit.Pos + to.normalized * Mathf.Min(to.magnitude - stop, 26f * Time.deltaTime), unit.radius);
                if (unit.rig) unit.rig.speed01 = 1f;
                Fx.Burst(unit.Pos + Vector3.up * 0.4f, new Color(0.7f, 0.6f, 0.5f, 0.6f), 3, 1f, 0.4f, 0.4f, 0, false, 0.3f);
                yield return null;
            }
            if (t != null && !t.Dead && KS.FlatDist(unit.Pos, t.Pos) < unit.radius + t.radius + 1.5f)
            {
                t.GetComponent<ArenaFighter>()?.MarkCC("charge");
                t.Stun(StunDur);   // kullanıcı (5.12): sersemletmeler 4 sn
                Strike(t, 0.6f, false);
                Fx.Shockwave(t.Pos, new Color(1f, 0.6f, 0.3f), 2.5f, 0.35f);
                Vfx("g_Chargeslashred", t.Pos + Vector3.up * 1.2f, 0.7f, 1.3f, transform.rotation);
                CameraRig.I?.Shake(0.25f, 0.25f);
            }
            lockT = 0.15f;
        }

        void DoShout()
        {
            lockT = 0.5f;
            if (unit.rig == null || !unit.rig.PlaySkill("Shout")) unit.rig?.Play("victory", 1.2f);   // 4.12: Great Sword Power Up
            AudioFX.Play("roar", 0.5f, 0); Voice("shout", 0.75f, 0.5f);   // Battle Shout: gerçek savaş çığlığı
            var red = new Color(1f, 0.35f, 0.2f);
            Fx.Shockwave(unit.Pos, red, ShoutRadius, 0.6f);
            Fx.Shockwave(unit.Pos, new Color(1f, 0.8f, 0.4f), ShoutRadius * 0.7f, 0.5f);
            Vfx("levelup", unit.Pos, 0.7f, 1.4f);   // Hovl "Buff" güç dalgası
            CameraRig.I?.Shake(0.2f, 0.4f);
            FloatingText.Show(unit.Pos + Vector3.up * 4.2f, "BATTLE SHOUT!", red, 1.1f);
            shoutT = 8f;
            foreach (var f in All)
            {
                if (f == this || f.unit.Dead || f.unit.team == unit.team) continue;
                if (KS.FlatDist(f.unit.Pos, unit.Pos) > ShoutRadius + f.unit.radius) continue;
                if (f.unit.stealthed)
                {
                    f.BreakStealth(false);
                    FloatingText.Show(f.unit.Pos + Vector3.up * 2.6f, "REVEALED!", red, 1.2f);
                    Fx.Burst(f.unit.Pos + Vector3.up * 1f, red, 30, 3f, 0.3f, 0.6f, 0f, true, 0.4f);
                    if (f.isPlayer) match.ui?.Toast("Battle Shout revealed you!", red);
                    target = f.unit; chase = true;
                }
                f.revealedT = 4f;
                // Kullanıcı (5.12): Battle Shout pasifi — narayı duyan 3 sn %50 yavaşlar (Piercing Howl gibi)
                if (!f.SlowImmune && f.tempestT <= 0f)
                {
                    f.slowT = Mathf.Max(f.slowT, 3f); f.slowPct = Mathf.Max(f.slowPct, 0.5f);
                    FloatingText.Show(f.unit.Pos + Vector3.up * (f.unit.hpBarHeight + 0.3f), "Slowed", red, 0.9f);
                }
            }
        }
        // ================================================================== Ay Tozu (Blind benzeri kaçış kontrolü)
        public float dustT;   // >0: ay tozuyla sersem; herhangi bir hasar bozar
        /// <summary>Adım eşitleme: Mixamo kliplerinin doğal yer hızları (m/sn, oyun boyunda) → animasyon hızı = gerçek hız / doğal hız.
        /// LocoProbe de bunu kullanır (ölçüp doğrulamak için).</summary>
        public static void ApplyStride(Rig rig, Champion c)
        {
            if (rig == null) return;
            // 3.12: LocoProbe ölçümü (yere basan ayağın kayma hızından geri hesaplanan doğal yer hızları, oyun boyunda m/sn).
            // Eski Blender değerleri özellikle Hunter (6,9 → 4,3) ve Warrior (8,0 → 6,3) için fazlaydı: adımlar yavaş oynuyor, ayaklar kayıyordu.
            if (c == Champion.Rogue) { rig.runRef = 5.75f; rig.backRef = 2.1f; rig.sneakRef = 2.82f; rig.strafeRef = 2.0f; }
            else if (c == Champion.Warrior) { rig.runRef = 6.3f; rig.backRef = 3.8f; rig.strafeRef = 3.7f; }
            else if (c == Champion.Hunter) { rig.runRef = 4.3f; rig.backRef = 4.25f; rig.strafeRef = 4.2f; }
            else { rig.runRef = 6.0f; rig.backRef = 2.5f; rig.strafeRef = 3.85f; }
            if (StrideOverride != null && StrideOverride.TryGetValue(c, out var o)) { rig.runRef = o.x; rig.backRef = o.y; rig.strafeRef = o.z; }
        }
        public static System.Collections.Generic.Dictionary<Champion, Vector3> StrideOverride;
        public const float BlindDur = 8f, StunDur = 4f;
        // 3.12 (kullanıcı): "You're frozen" yazısı yerine kontrol kaybı simgesi: hangi rakip yeteneği bizi bağladı
        public string ccAb; public float ccAt;
        public void MarkCC(string abId) { ccAb = abId; ccAt = Time.time; if (ArenaBot.Enabled) ArenaBot.Ext($"CC {abId} -> {champ} hp=%{unit.hp / unit.maxHp * 100f:0}"); }
        IEnumerator DoDust(ArenaFighter t)
        {
            lockT = 0.35f;
            unit.FaceInstant(t.unit.Pos - unit.Pos);
            unit.rig?.Play("instant", 0.6f);   // kullanıcı (4.12): Blind da Spell Cast ile
            AudioFX.Play("magic", 0.7f, 0);
            var moon = KS.Hex("cfe8ff");
            // Toz bulutu rakibe uçar
            var from = unit.Pos + Vector3.up * 1.3f;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.25f)
            {
                if (t == null || t.unit.Dead) yield break;
                Fx.Burst(Vector3.Lerp(from, t.unit.Pos + Vector3.up * 1.5f, k), moon, 5, 0.6f, 0.25f, 0.4f, 0f, true, 0.2f);
                yield return null;
            }
            if (t == null || t.unit.Dead || t.tempestT > 0f) yield break;
            t.poisonT = 0f; t.unit.burnTime = 0f;   // WoW Blind gibi: üstündeki zehir/yanma silinir (yoksa ilk tikte bozulurdu)
            // Kullanıcı (5.12): Blind 8 sn sürer, herhangi bir hasar bozar; rogue bu sürede kaçıp yeniden gizlenir
            t.MarkCC("dust");
            t.unit.Stun(BlindDur);
            t.dustT = BlindDur;
            t.target = null;
            Fx.Burst(t.unit.Pos + Vector3.up * (t.unit.hpBarHeight * 0.8f), moon, 50, 2.5f, 0.35f, 1.2f, -0.2f, true, 0.8f);
            Vfx("a_vortex", t.unit.Pos, 0.45f, 2.2f);   // Hovl duman girdabı (kör)
            FloatingText.Show(t.unit.Pos + Vector3.up * (t.unit.hpBarHeight + 0.5f), "Disoriented", moon, 1.1f);
            // Ay tozu rogue'u savaştan çıkarmaz ama rakip onu göremez: kaçış penceresi
        }

        // ================================================================== Aslan Kasırgası (Bladestorm benzeri)
        /// <summary>4.12 gece (kullanıcı: "skill'ler seri, WoW tarzı"): Onslaught klibi 0.85 → 1.25 (3.9 sn → 2.6 sn, dört vuruş aynı karelerde).</summary>
        public const float OnslaughtSpeed = 1.25f;
        public float tempestT;
        public const float TempestDur = 4f, TempestRadius = 3.3f;

        const float TempestPoseT = 34f / 56f;   // Mixamo Great Sword High Spin: 35. kare, eller önde yatay, bel hizası
        IEnumerator DoTempest()
        {
            tempestT = TempestDur; MarkCombat();
            pendingHitT = -1f; lockT = 0f;
            unit.stunTime = 0f;
            var gold = KS.Hex("ffd56b");
            AudioFX.Play("roar", 0.35f, 0); Voice("shout", 0.6f, 0.5f);
            // Animasyon: Mixamo "Tempest" klibi varsa döngüde onu oynatır; yoksa kılıç savuruş pozunda koddan döner
            // Kullanıcı (5.12): "dönerken kılıç yukarı bakmasın" — Mixamo High Spin klibi kılıcı havaya kaldırıyordu.
            // WoW Bladestorm: Tempest klibinin iki elin önde-yatay uzandığı karesi (Blender: 35/57) sabitlenir, gövde koddan
            // hızla döner, kılıç ellerden dışarı yere paralel tutulur (ArenaSpin flatBlade).
            var spinner = GetComponent<ArenaSpin>() ?? gameObject.AddComponent<ArenaSpin>();
            bool clip = unit.rig != null && unit.rig.PlayState("Tempest", 0.1f);
            if (!clip) unit.rig?.Play("attack", TempestDur);
            else if (unit.rig != null) { unit.rig.action = "tempest"; }
            // Kullanıcı (4.12 gece): "dönerken döndüğü bile belli olmuyor" — 1000°/sn karede ~33° atlıyor, göz dönüşü seçemiyordu
            // (vagon tekerleği). WoW Bladestorm ~2 tur/sn: 720°/sn + kılıç ucunda ışık izi + her tikte 360° kılıç sarmalı (JMO).
            spinner.Begin(unit.rig, 720f, true);
            var whirl = Fx.Loop(transform, new Vector3(0, 1.1f, 0), gold, 120, 4f, 0.3f, 0.35f, 0f, 2.2f, true);
            var wsh = whirl.shape; wsh.shapeType = ParticleSystemShapeType.Circle; wsh.radius = TempestRadius * 0.8f;
            float tick = 0f;
            int tempestHash = Animator.StringToHash("Tempest");
            while (tempestT > 0f && !unit.Dead)
            {
                tick -= Time.deltaTime;
                // Yatay savuruş karesinde sabit poz (her kare aynı ana çekilir); dönüşü ArenaSpin yapar
                if (clip && unit.rig.animator != null) unit.rig.animator.Play(tempestHash, 0, TempestPoseT);
                if (tick <= 0f)
                {
                    tick = 0.5f;
                    Fx.Shockwave(unit.Pos, gold, TempestRadius, 0.3f);
                    Fx.Slash(unit.Pos, Random.Range(0f, 360f), gold, TempestRadius, 220f, 0.22f);
                    Vfx("g_SwordTrailPLAIN360", unit.Pos + Vector3.up * 1.3f, TempestRadius * 0.42f, 0.9f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), gold);
                    ArenaSfx.Play("swing_heavy", unit.Pos, 0.45f, 0.8f, 0.08f);
                    foreach (var h in Hostiles(unit.Pos, TempestRadius)) Strike(h, 0.45f, true);   // 4.12 (kullanıcı: "bladestorm çok vursun"): 0.3 → 0.45 (8 tik = 3.6x)
                    CameraRig.I?.Shake(0.05f, 0.1f);
                }
                yield return null;
            }
            tempestT = 0f;
            spinner.End();
            if (whirl) { whirl.Stop(); Destroy(whirl.gameObject, 1f); }
            if (clip) unit.rig?.PlayState("Idle", 0.2f);
            if (unit.rig != null) unit.rig.action = "";
        }

        // ================================================================== Zıplama (WoW)
        float jumpT = -1f;
        public bool Airborne => jumpT >= 0f;
        public const float JumpDur = 0.7f, JumpHeight = 1.15f;

        /// <summary>Space: koşarken de zıplar (ileri hız korunur). Sersem/kilitliyken olmaz.</summary>
        public void Jump()
        {
            if (Airborne || unit.Dead || unit.stunTime > 0f || lockT > 0f || match == null || !match.ControlEnabled) return;
            jumpT = 0f;
            unit.rig?.PlayState("Jump", 0.06f);
            AudioFX.Play("dodge", 0.3f, 0.1f);
            Fx.Burst(unit.Pos + Vector3.up * 0.1f, new Color(0.7f, 0.65f, 0.6f, 0.5f), 8, 1.5f, 0.25f, 0.4f, 0.2f, false, 0.3f);
        }

        void UpdateJump(float dt)
        {
            if (unit.rig != null) unit.rig.airborne = jumpT >= 0f;
            if (jumpT < 0f || unit.rig == null) return;
            jumpT += dt;
            bool clip = unit.rig.animator != null && unit.rig.animator.HasState(0, Animator.StringToHash("Jump"));
            // Mixamo klipleri: kedi "Forward Running Jump" 1-24. kare (~0.8 sn, ilk karede kalkar, 22. karede iner),
            // Aldric "Great Sword Running Jump" (~0.65 sn)
            float k = jumpT / (IsRogue ? (clip ? 0.78f : JumpDur) : IsRanged ? (clip ? 0.8f : JumpDur) : (clip ? 0.9f : JumpDur * 1.1f));   // Aldric: Great Sword Jump 0.9 sn
            if (k >= 1f)
            {
                jumpT = -1f; unit.rig.airY = 0f;
                Fx.Burst(unit.Pos + Vector3.up * 0.05f, new Color(0.7f, 0.65f, 0.6f, 0.5f), 10, 1.8f, 0.25f, 0.45f, 0.3f, false, 0.4f);
                if (clip) unit.rig.PlayState(unit.rig.speed01 > 0.3f ? "Run" : "Idle", 0.12f);
                return;
            }
            // Kedinin klibi kalçayı kendisi ~1 m kaldırır → koddan ek yükseklik yok (iki yükselme üst üste binip komik duruyordu).
            // Aldric'in klibi kalçayı az kaldırıp bacakları toplar → koddan biraz yükseklik.
            float extra = clip ? 0f : 1f;   // 4.12: Great Sword Jump da kalçayı kendisi ~0.8 m kaldırır
            unit.rig.airY = (IsRogue ? JumpHeight : JumpHeight * 0.8f) * extra * 4f * k * (1f - k);
        }

        // ================================================================== Gizlilik
        Renderer[] stealthR; Material[][] stealthOrig; Material stealthMat;
        readonly System.Collections.Generic.List<Renderer> stealthFx = new System.Collections.Generic.List<Renderer>();
        // 4.12 (kullanıcı: "stealth çok sırıtıyor"): düz mavi hayalet yerine her malzemenin kendi dokusuyla gizlilik shader'ı
        static Shader stealthShader; static bool stealthShaderTried;
        readonly System.Collections.Generic.Dictionary<Material, Material> stealthCache = new System.Collections.Generic.Dictionary<Material, Material>();
        Material StealthFor(Material orig)
        {
            if (!stealthShaderTried) { stealthShaderTried = true; stealthShader = Resources.Load<Shader>("Shaders/KS_Stealth"); if (stealthShader != null && !stealthShader.isSupported) stealthShader = null; }
            if (stealthShader == null || orig == null) return stealthMat;
            if (stealthCache.TryGetValue(orig, out var sm) && sm != null) return sm;
            sm = new Material(stealthShader);
            Texture tex = orig.HasProperty("_BaseMap") ? orig.GetTexture("_BaseMap") : null;
            if (tex == null && orig.HasProperty("_MainTex")) tex = orig.GetTexture("_MainTex");
            if (tex != null) sm.SetTexture("_BaseMap", tex);
            stealthCache[orig] = sm;
            return sm;
        }

        // Arena163 (kullanıcı Asset Store'dan "Invisible VFX - URP"yi aldı): Vefects görünmezlik pelerini — arkasını kırarak
        // gösteren kromatik titreşim. Oyuncu: kendi dokulu yarı saydam görünüşünün üstüne parlak kenarlı pelerin katmanı;
        // rakip rogue: yakındayken yalnız havanın kırılması (WoW'daki gizli rogue titreşimi), uzakta hiç çizilmez.
        static Material cloakSelfSrc, cloakFoeSrc; static bool cloakTried; static int botStealthShots;
        Material cloakMat; Material[][] stealthTexArr, stealthCloakArr; int stealthMode = -1;
        Material CloakMat()
        {
            if (!cloakTried)
            {
                cloakTried = true;
                cloakSelfSrc = Resources.Load<Material>("Arena/Stealth/StealthCloak_Self");
                cloakFoeSrc = Resources.Load<Material>("Arena/Stealth/StealthCloak_Foe");
                // paket (Assets/Vefects, git'e girmez) yoksa malzeme hata shader'ına düşer → eski gizlilik görünüşü
                bool ok(Material m) => m != null && m.shader != null && m.shader.isSupported && m.shader.name.Contains("Vefects");
                if (!ok(cloakSelfSrc) || !ok(cloakFoeSrc)) cloakSelfSrc = cloakFoeSrc = null;
            }
            if (cloakMat == null) { var src = isPlayer ? cloakSelfSrc : cloakFoeSrc; if (src != null) cloakMat = new Material(src); }
            return cloakMat;
        }

        public bool FoeSeesMe()
        {
            if (foe == null || foe.unit.Dead) return false;
            float d = KS.FlatDist(foe.unit.Pos, unit.Pos);
            if (d >= RestealthDist) return false;
            return match == null || match.layout == null || !match.layout.LineBlocked(foe.unit.Pos, unit.Pos);
        }

        public void EnterStealth()
        {
            if (unit.stealthed) return;
            unit.stealthed = true;
            if (unit.rig) unit.rig.sneak = true;
            pendingHitT = -1f;
            var blue = KS.Hex("6fb0ff");
            // Arena178 kare incelemesi: duman bulutu kamerayı tamamen kaplıyordu (yakın kamerada ekran mora boğuluyordu) → daha küçük, daha saydam
            Fx.Burst(unit.Pos + Vector3.up * 0.8f, new Color(0.08f, 0.14f, 0.32f, 0.7f), 18, 1.3f, 0.4f, 0.55f, -0.2f, false, 0.5f);
            // 4.12 (kullanıcı: "stealth efektini Unity asset'ten bul"): Hovl Magic Effects "Smoke puff" — koyu mor duman kıvrımı
            PackFx.SpawnTinted("g_Smokepuff", unit.Pos + Vector3.up * 0.2f, 0.36f, 1.3f, new Color(0.32f, 0.2f, 0.55f), null, 0.35f, 0.45f);
            AudioFX.Play("magic", 0.5f, 0);
            if (isPlayer) FloatingText.Show(unit.Pos + Vector3.up * 2.4f, "Stealth", blue, 1f);
            if (stealthMat == null) stealthMat = new Material(Mat.FxAlpha(new Color(0.22f, 0.34f, 0.7f, 0.3f)));
            stealthR = unit.rig != null && unit.rig.model != null ? unit.rig.model.GetComponentsInChildren<Renderer>() : new Renderer[0];
            // bot148: silah parıltısının parçacık/iz çizicileri de gizlilik malzemesini alıp beyaz kareler gibi görünüyordu →
            // gizlilik yalnız gövde/silah ağlarına; parçacık ve izler gizliyken kapanır
            {
                var meshes = new System.Collections.Generic.List<Renderer>();
                stealthFx.Clear();
                foreach (var r in stealthR)
                {
                    if (r is MeshRenderer || r is SkinnedMeshRenderer) meshes.Add(r);
                    else if (r.enabled) { r.enabled = false; stealthFx.Add(r); }
                }
                stealthR = meshes.ToArray();
            }
            stealthOrig = new Material[stealthR.Length][];
            stealthTexArr = new Material[stealthR.Length][]; stealthCloakArr = new Material[stealthR.Length][];
            var cloak = CloakMat();
            for (int i = 0; i < stealthR.Length; i++)
            {
                stealthOrig[i] = stealthR[i].sharedMaterials;
                int n = stealthOrig[i].Length;
                // oyuncu: dokulu gizlilik + (varsa) üstte pelerin katmanı (fazladan malzeme son alt ağı bir kez daha çizer)
                var arr = new Material[n + (isPlayer && cloak != null ? 1 : 0)];
                for (int k = 0; k < n; k++) arr[k] = StealthFor(stealthOrig[i][k]);
                if (arr.Length > n) arr[n] = cloak;
                stealthTexArr[i] = arr;
                if (cloak != null) { var ca = new Material[n]; for (int k = 0; k < n; k++) ca[k] = cloak; stealthCloakArr[i] = ca; }
                stealthR[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // gizliyken gölge düşmez (WoW)
                stealthR[i].sharedMaterials = arr;
            }
            stealthMode = 0;
            AudioFX.Play("stealth_on", 0.45f, 0.04f);
            if (ArenaBot.Enabled && botStealthShots++ < 2) ArenaBot.RequestShot("gizlilik_" + (isPlayer ? "oyuncu" : "rakip"), 0.8f);
            // Rakip hedefini kaybeder
            if (foe != null && foe.target == unit) foe.target = null;
        }

        public void BreakStealth(bool silent)
        {
            if (!unit.stealthed) return;
            unit.stealthed = false;
            if (unit.rig) unit.rig.sneak = false;
            if (stealthR != null)
                for (int i = 0; i < stealthR.Length; i++) if (stealthR[i] != null) { stealthR[i].sharedMaterials = stealthOrig[i]; stealthR[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; stealthR[i].forceRenderingOff = false; }
            stealthR = null; stealthTexArr = stealthCloakArr = null; stealthMode = -1;
            if (!silent) AudioFX.Play("stealth_off", 0.45f, 0.04f);
            foreach (var r in stealthFx) if (r != null) r.enabled = true;
            stealthFx.Clear();
            int si = AbilityIndex("stealth"); if (si >= 0) abilities[si].cd = abilities[si].cooldown;
            if (!silent) Fx.Burst(unit.Pos + Vector3.up * 0.8f, new Color(0.08f, 0.14f, 0.32f, 0.7f), 16, 1.4f, 0.4f, 0.7f, -0.2f, false, 0.4f);
        }

        /// <summary>Oyuncunun gizliliği yarı saydam; rakip rogue tamamen görünmez, sadece çok yakında hafif titreşim.</summary>
        /// <summary>
        /// Brute's Might görünür olsun (kimde olduğunu iki oyuncu da anlasın): ayak altında dönen altın halka + altın ışık.
        /// Kendi yarısında parlak, karşı yarıya geçince kaybolur; gizliyken rakip görmesin diye gizlenir.
        /// </summary>
        GameObject mightAura; Light mightLight;
        void UpdateMightAura()
        {
            bool show = bruteMight && !(unit.stealthed && !isPlayer) && !unit.Dead;
            if (show && mightAura == null)
            {
                var gold = new Color(1f, 0.78f, 0.3f, 0.85f);
                var t = KS.Node("BruteGucu", transform, Vector3.zero);
                KS.Part(t, MeshGen.Ring(unit.radius + 0.35f, unit.radius + 0.55f, 48), Mat.FxAdd(gold), Vector3.up * 0.07f, Vector3.one, Vector3.zero, shadows: false, name: "halka");
                KS.Part(t, MeshGen.Ring(unit.radius + 0.7f, unit.radius + 0.78f, 48), Mat.FxAdd(new Color(1f, 0.85f, 0.4f, 0.5f)), Vector3.up * 0.06f, Vector3.one, Vector3.zero, shadows: false, name: "halka2");
                Fx.Loop(t, Vector3.up * 0.1f, new Color(1f, 0.8f, 0.35f, 0.45f), 5, 0.12f, 0.06f, 0.6f, 0.35f, unit.radius + 0.5f, true, false);   // az ve küçük: bacakları sarı "hayalet" gibi kaplamasın
                mightLight = new GameObject("guçIsigi").AddComponent<Light>(); mightLight.transform.SetParent(t, false); mightLight.transform.localPosition = Vector3.up * 1.2f;
                mightLight.type = LightType.Point; mightLight.color = new Color(1f, 0.75f, 0.3f); mightLight.range = 4.5f; mightLight.intensity = 1.6f; mightLight.shadows = LightShadows.None;
                mightAura = t.gameObject;
            }
            if (mightAura != null)
            {
                if (mightAura.activeSelf != show) mightAura.SetActive(show);
                if (!bruteMight) { Destroy(mightAura); mightAura = null; return; }
                mightAura.transform.Rotate(0, 60f * Time.deltaTime, 0, Space.World);
                if (mightLight != null) mightLight.intensity = BruteActive ? 1.6f + 0.3f * Mathf.Sin(Time.time * 5f) : 0.4f;
            }
        }

        void UpdateStealthLook()
        {
            if (!unit.stealthed || stealthMat == null) return;
            float a;
            if (isPlayer) a = 0.5f + 0.06f * Mathf.Sin(Time.time * 4.5f);   // WoW: kendi gizli karakterin yarı saydam ama net seçilir
            else
            {
                var me = ArenaMatch.I != null ? ArenaMatch.I.player : null;
                float d = me != null ? KS.FlatDist(me.unit.Pos, unit.Pos) : 99f;
                a = me != null && me.sightT > 0f ? 0.42f : d < 3.5f ? 0.08f + 0.05f * Mathf.Sin(Time.time * 9f) : 0f;   // Moon Sight: gizli rakip görünür
            }
            // Arena163: Vefects pelerini — oyuncuda doku biraz daha saydam (titreşim katmanı üstte), rakipte yakın mesafe titreşimi
            int mode = 0; float cloakK = 1f;
            if (cloakMat != null && stealthCloakArr != null)
            {
                if (isPlayer) a *= 0.8f;
                else if (a > 0.01f && a < 0.3f) { mode = 1; cloakK = 0.55f + 0.45f * Mathf.Sin(Time.time * 6f); a = 0.2f; }   // yakında: yalnız hava kırılması
                cloakMat.SetFloat("_InvisibilityOverall", cloakK);
            }
            if (mode != stealthMode && stealthR != null)
            {
                stealthMode = mode;
                var src = mode == 1 ? stealthCloakArr : stealthTexArr;
                for (int i = 0; i < stealthR.Length; i++) if (stealthR[i] != null && src[i] != null) stealthR[i].sharedMaterials = src[i];
            }
            var col = isPlayer ? new Color(0.36f, 0.42f, 0.78f, a) : new Color(0.3f, 0.36f, 0.7f, a);   // bot147: çok mavi parlıyordu → soluk mor-gri
            Mat.SetFxColor(stealthMat, col);
            foreach (var sm in stealthCache.Values) if (sm != null) sm.SetColor("_BaseColor", col);
            // Tamamen görünmezken hiç çizilmesin (derinlik geçişi arkadaki efektleri/zemini kesmesin)
            bool hide = a < 0.01f;
            if (stealthR != null) foreach (var r in stealthR) if (r != null && r.forceRenderingOff != hide) r.forceRenderingOff = hide;
        }

        // ================================================================== İnceleme (bekleme odası)
        public bool inspecting;
        Quaternion preInspectRot;

        /// <summary>İnceleme: karakter durur, silahları elinde duruş pozuna geçer (TitleStand); bitince eski yönüne döner.</summary>
        public void SetInspect(bool on)
        {
            if (inspecting == on) return;
            inspecting = on;
            moveTarget = null; target = null; wantDir = Vector3.zero; pendingHitT = -1f;
            if (unit.rig == null) return;
            if (on)
            {
                preInspectRot = transform.rotation;
                unit.rig.SetSheathed(false, true);
                unit.rig.PlayState("Idle", 0.3f);   // kullanıcı 4.12: incelemede düz duruş (stand)
            }
            else
            {
                transform.rotation = preInspectRot;
                unit.rig.PlayState("Idle", 0.3f);
            }
        }

        // ================================================================== Sonuç
        public void Celebrate()
        {
            BreakStealth(true);
            target = null; moveTarget = null; lockT = 99f;
            unit.rig?.Play("victory", 3f);
            unit.invulnerable = 99f;
        }
    }

    /// <summary>Kasırga sırasında modeli kendi ekseninde döndürür (Rig pozunu uyguladıktan sonra çalışır).</summary>
    [DefaultExecutionOrder(10000)]
    public class ArenaSpin : MonoBehaviour
    {
        Rig rig; float speed, angle; bool on, flat;
        public void Begin(Rig r, float degPerSec, bool flatBlade = false)
        {
            rig = r; speed = degPerSec; angle = 0f; on = true; flat = flatBlade;
            var fg = r != null ? r.GetComponent<WeaponFingerGrip>() : null; if (fg != null && flatBlade) fg.suspendAlign = true;   // yatay kılıç pozunu yumruk hizası ezmesin
        }
        public void End()
        {
            on = false; flat = false;
            var fg = rig != null ? rig.GetComponent<WeaponFingerGrip>() : null; if (fg != null) fg.suspendAlign = false;
        }
        void LateUpdate()
        {
            if (rig == null || rig.model == null) return;
            if (on) angle += speed * Time.deltaTime;
            else if (angle != 0f) { angle = Mathf.MoveTowards(Mathf.DeltaAngle(0f, angle), 0f, 900f * Time.deltaTime); if (Mathf.Abs(angle) < 0.5f) angle = 0f; }
            if (angle != 0f) rig.model.localRotation = Quaternion.Euler(0, angle, 0) * rig.model.localRotation;
            // Kılıç yere paralel, gövdeden dışarı (Bladestorm); keskin kenar dönüş yönüne bakar
            if (on && flat && rig.weapon != null)
            {
                var w = rig.weapon;
                var outDir = (w.position - transform.position).Flat();
                if (outDir.sqrMagnitude < 0.01f) outDir = rig.model.right;
                outDir.Normalize();
                var tangent = Vector3.Cross(Vector3.up, outDir) * Mathf.Sign(speed);
                w.rotation = Quaternion.LookRotation(tangent, outDir);
            }
        }
    }
}
