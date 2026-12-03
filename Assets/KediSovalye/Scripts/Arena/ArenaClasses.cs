using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Dört arena sınıfının tek bilgi tablosu (ad, sınıf rengi, kaynak, buff, model, can). UI ve dövüş kodu buradan okur.
    /// Sınıf renkleri WoW'unki: Rogue sarı, Warrior kahve, Hunter yeşil, Warlock mor.
    /// </summary>
    public static class ChampInfo
    {
        public static readonly Champion[] All = { Champion.Rogue, Champion.Warrior, Champion.Hunter, Champion.Warlock };

        public static string Name(Champion c) => c switch
        {
            Champion.Rogue => "Sir Purrcival", Champion.Warrior => "Aldric", Champion.Hunter => "Captain Gnasher", _ => "King Gnawrath",
        };
        public static string Class(Champion c) => c.ToString();
        public static Color ClassColor(Champion c) => c switch
        {
            Champion.Rogue => KS.Hex("fff569"), Champion.Warrior => KS.Hex("c79c6e"), Champion.Hunter => KS.Hex("abd473"), _ => KS.Hex("9482c9"),
        };
        public static string ClassHex(Champion c) => ColorUtility.ToHtmlStringRGB(ClassColor(c));
        public static string Resource(Champion c) => c switch { Champion.Rogue => "Energy", Champion.Warrior => "Rage", Champion.Hunter => "Focus", _ => "Mana" };
        public static Color ResourceColor(Champion c) => c switch
        {
            Champion.Rogue => KS.Hex("e8c83a"), Champion.Warrior => KS.Hex("c8352a"), Champion.Hunter => KS.Hex("ff8a3c"), _ => KS.Hex("3d6bff"),
        };
        public static string Key(Champion c) => c.ToString().ToLowerInvariant();
        public static Champion FromKey(string k)
        {
            foreach (var c in All) if (Key(c) == k) return c;
            return Champion.Rogue;
        }
        public static int MaxHp(Champion c) => c switch { Champion.Rogue => 2650, Champion.Warrior => 2600, Champion.Hunter => 2550, _ => 2350 };
        public static string IconId(Champion c) => c switch { Champion.Rogue => "shadow", Champion.Warrior => "lion_cleave", Champion.Hunter => "attack", _ => "fire_nova" };
        public static Color IconColor(Champion c) => c switch { Champion.Rogue => KS.Hex("6fb0ff"), Champion.Warrior => KS.Hex("ffcf6b"), Champion.Hunter => KS.Hex("9be36b"), _ => KS.Hex("b77bff") };
        public static string DefaultWeapon(Champion c) => c switch
        {
            Champion.Rogue => "Moonsteel Daggers", Champion.Warrior => "Lionheart", Champion.Hunter => "Gnasher's Blunderbuss", _ => "Scepter of the Rat King",
        };
        public static string WeaponType(Champion c) => c switch
        {
            Champion.Rogue => "Twin Daggers", Champion.Warrior => "Two-Hand Sword", Champion.Hunter => "Gun", _ => "Scepter",
        };
        public static string Keys(Champion c) => c switch
        {
            Champion.Rogue => "1 Sinister Strike · 2 Fan of Knives · 3 Moon Step\n4 Stealth · 5 Moon Execution · 6 Moon Dust",
            Champion.Warrior => "1 Lion Strike · 2 Onslaught · 3 Charge\n4 Battle Shout · 5 Lion's Flame · 6 Tempest",
            Champion.Hunter => "1 Aimed Shot · 2 Powder Shot · 3 Concussive Shot\n4 Frost Net · 5 Rat Leap · 6 Flare",
            _ => "1 Shadow Bolt · 2 Plague Rot · 3 Dread Squeak\n4 Siphon Life · 5 Bone Ward · 6 Rat Burrow",
        };
        public static bool Ranged(Champion c) => c == Champion.Hunter || c == Champion.Warlock;

        /// <summary>
        /// Sınıf gücü çarpanı (hasar). Bot "-arenaTune" ile bütün eşleşmeleri oynar, kazanma oranına göre bu değerleri %50'ye
        /// yaklaştırır (PlayerPrefs "arena_balance_v2"); bulunan değerler buraya yazılır. Kazanmayı sayılar değil oynayış belirlesin.
        /// </summary>
        public static readonly Dictionary<Champion, float> Power = new Dictionary<Champion, float>
        {
            // Bot dengeleme koşuları (4.12 gece, 4 koşu × 12 maç) sonrası
            [Champion.Rogue] = 1.02f, [Champion.Warrior] = 0.85f, [Champion.Hunter] = 1.06f, [Champion.Warlock] = 0.96f,
        };
        public const string TuneKey = "arena_balance_v4";
        public static void LoadTune()
        {
            if (!ArenaBot.Enabled) return;
            var s = PlayerPrefs.GetString(TuneKey, "");
            foreach (var part in s.Split(';'))
            {
                var kv = part.Split('=');
                if (kv.Length == 2 && float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v))
                    foreach (var c in All) if (c.ToString() == kv[0]) Power[c] = v;
            }
        }
        public static string TuneString()
        {
            var l = new List<string>();
            foreach (var c in All) l.Add(c + "=" + Power[c].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
            return string.Join(";", l);
        }
    }

    /// <summary>Mermi / büyü küresi: hedefe uçar, çarpınca geri çağırır. Görsel: parlayan çekirdek + iz + ışık.</summary>
    public class ArenaProjectile : MonoBehaviour
    {
        Unit target; float speed; System.Action onHit; Vector3 aimOffset;
        public static void Fire(Vector3 from, Unit target, float speed, Color col, float size, System.Action onHit, bool bullet = false)
        {
            var go = new GameObject(bullet ? "mermi" : "buyuKuresi");
            go.transform.position = from;
            var p = go.AddComponent<ArenaProjectile>();
            p.target = target; p.speed = speed; p.onHit = onHit; p.aimOffset = Vector3.up * (target != null ? target.hpBarHeight * 0.55f : 1f);
            KS.Part(go.transform, KS.Sphere, Mat.FxAdd(new Color(col.r, col.g, col.b, 0.95f)), Vector3.zero, Vector3.one * size, shadows: false, name: "cekirdek");
            KS.Part(go.transform, KS.Sphere, Mat.FxAdd(new Color(1f, 1f, 1f, 0.9f)), Vector3.zero, Vector3.one * size * 0.45f, shadows: false, name: "ic");
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = bullet ? 0.12f : 0.35f; tr.startWidth = size * (bullet ? 0.7f : 0.9f); tr.endWidth = 0f;
            tr.material = Mat.FxAdd(new Color(col.r, col.g, col.b, 0.8f)); tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = col; l.range = bullet ? 2.5f : 4.5f; l.intensity = bullet ? 1.5f : 2.5f; l.shadows = LightShadows.None;
            if (!bullet) Fx.Loop(go.transform, Vector3.zero, col, 30, 0.3f, size * 0.5f, 0.35f, 0f, size * 0.4f, true);
        }

        void Update()
        {
            if (target == null || target.Dead) { Destroy(gameObject); return; }
            var goal = target.Pos + aimOffset;
            var to = goal - transform.position;
            float step = speed * Time.deltaTime;
            if (to.magnitude <= step + 0.3f) { onHit?.Invoke(); Destroy(gameObject); return; }
            transform.position += to.normalized * step;
        }
    }

    /// <summary>Tüfek tutuşu: bekleme pozunda sağ elden sol ele yön = namlu yönü; tüfek bu açıya sabitlenir.</summary>
    public class RifleGrip : MonoBehaviour
    {
        public Transform rifle;
        IEnumerator Start()
        {
            yield return null; yield return null; yield return null;
            var rh = Models.FindDeep(transform, "mixamorig:RightHand");
            var lh = Models.FindDeep(transform, "mixamorig:LeftHand");
            if (rifle == null || rh == null || lh == null) yield break;
            var dir = (lh.position - rh.position);
            if (dir.magnitude < 0.05f) yield break;
            var fwd = dir.normalized;
            var up = Vector3.ProjectOnPlane(transform.up, fwd);
            rifle.rotation = Quaternion.LookRotation(fwd, up.sqrMagnitude > 1e-4f ? up.normalized : Vector3.up);
            rifle.position = rh.position;
        }
    }

    public partial class ArenaFighter
    {
        public bool IsWarrior => champ == Champion.Warrior;
        public bool IsHunter => champ == Champion.Hunter;
        public bool IsWarlock => champ == Champion.Warlock;
        public bool IsRanged => IsHunter || IsWarlock;

        // ---- Kontrol etkileri (dört sınıfın birbirine karşı araçları)
        public float rootT;                  // Frost Net: yerinden kıpırdayamaz (saldırı/büyü serbest)
        public float fearT; Vector3 fearFrom; // Dread Squeak: kaçar, kontrol yok; doğrudan hasar bozar
        float fearSafeT;
        public float wardT;                  // Bone Ward süresi (kalkan Unit.absorb'da)
        public float mightT;                 // Brute's Might kalan süre
        public const float MightDur = 45f;
        public const float HunterRange = 28f, HunterMinRange = 3.5f, WarlockRange = 26f;
        Transform muzzle;

        /// <summary>Hunter / Warlock kurulumu (Spawn çağırır). Model, silah, can, kaynak, yetenekler.</summary>
        Rig SetupRanged(Champion c, GameObject go)
        {
            var u = unit;
            Rig rig;
            if (c == Champion.Hunter)
            {
                u.radius = 0.55f; u.moveSpeed = 5.0f;
                u.attackRange = 2.4f; u.attackCooldown = 2.1f; u.hpBarHeight = 2.7f;
                u.maxHp = ChampInfo.MaxHp(c); u.armor = 6; u.critChance = 0.16f; baseDamage = HunterBaseDamage;
                rig = Models.TryCustomPublic(go.transform, "Hunter_Gnasher", 2.5f);
                if (rig != null && rig.weapon != null)
                {
                    BuildRifle(rig.weapon);
                    rig.gameObject.AddComponent<RifleGrip>().rifle = rig.weapon.GetChild(rig.weapon.childCount - 1);
                }
                resource = 100f;
                abilities = new[]
                {
                    new ArenaAbility { id = "aimed", icon = "attack", key = "1", k1 = KeyCode.Alpha1, k2 = KeyCode.Q, name = "Aimed Shot", cost = 35, cooldown = 7f, color = KS.Hex("ffe08a"),
                        desc = "1.4 s aim (stand still): 2.4x damage. Interrupted by stuns, fear and moving." },
                    new ArenaAbility { id = "powder", icon = "fire_nova", key = "2", k1 = KeyCode.Alpha2, k2 = KeyCode.E, name = "Powder Shot", cost = 25, cooldown = 4f, color = KS.Hex("ff9a3c"),
                        desc = "Instant black-powder blast: 1.4x damage. Usable while moving." },
                    new ArenaAbility { id = "concussive", icon = "light", key = "3", k1 = KeyCode.Alpha3, k2 = KeyCode.R, name = "Concussive Shot", cost = 15, cooldown = 11f, color = KS.Hex("9fd6ff"),
                        desc = "Dazes the target: 50% slow for 4 s." },
                    new ArenaAbility { id = "net", icon = "spin", key = "4", k1 = KeyCode.Alpha4, k2 = KeyCode.F, name = "Frost Net", cost = 20, cooldown = 18f, color = KS.Hex("8fe8ff"),
                        desc = "Throw a freezing net at a target within 18 m: frozen in place for 3 s (it can still attack). Moon Step, Rat Burrow and Tempest break it." },
                    new ArenaAbility { id = "disengage", icon = "dash", key = "5", k1 = KeyCode.Alpha5, k2 = KeyCode.LeftShift, name = "Rat Leap", cost = 0, cooldown = 12f, color = KS.Hex("c9e86b"),
                        desc = "Leap 10 m backwards out of melee and shake off slows." },
                    new ArenaAbility { id = "flare", icon = "ulti", key = "6", k1 = KeyCode.Alpha6, k2 = KeyCode.T, name = "Flare", cost = 10, cooldown = 20f, color = KS.Hex("ffd36b"),
                        desc = "Fire a flare over your target (or yourself): reveals hidden enemies within 10 m for 5 s." },
                };
            }
            else
            {
                u.radius = 0.6f; u.moveSpeed = 4.9f;
                u.attackRange = 2.2f; u.attackCooldown = 1.7f; u.hpBarHeight = 2.9f;
                u.maxHp = ChampInfo.MaxHp(c); u.armor = 4; u.critChance = 0.1f; baseDamage = WarlockBaseDamage;
                rig = Models.TryCustomPublic(go.transform, "Warlock_RatKing", 2.7f);
                if (rig != null && rig.weapon != null) Models.RatWeapon(rig.weapon, Models.RatKind.Kral);
                resource = 100f;
                abilities = new[]
                {
                    new ArenaAbility { id = "bolt", icon = "fire_nova", key = "1", k1 = KeyCode.Alpha1, k2 = KeyCode.Q, name = "Shadow Bolt", cost = 12, cooldown = 0.5f, color = KS.Hex("b77bff"),
                        desc = "1.7 s cast (stand still): a bolt of shadow for 2.6x damage." },
                    new ArenaAbility { id = "rot", icon = "spin", key = "2", k1 = KeyCode.Alpha2, k2 = KeyCode.E, name = "Plague Rot", cost = 15, cooldown = 3f, color = KS.Hex("8ee06a"),
                        desc = "Instant: the target rots for 2.4x damage over 8 s. Usable while moving." },
                    new ArenaAbility { id = "fear", icon = "shadow", key = "3", k1 = KeyCode.Alpha3, k2 = KeyCode.R, name = "Dread Squeak", cost = 20, cooldown = 22f, color = KS.Hex("d070ff"),
                        desc = "1.2 s cast: the target flees in terror for 4 s. Direct damage breaks it (Plague Rot does not). Tempest is immune." },
                    new ArenaAbility { id = "siphon", icon = "light", key = "4", k1 = KeyCode.Alpha4, k2 = KeyCode.F, name = "Siphon Life", cost = 20, cooldown = 12f, color = KS.Hex("ff5a7a"),
                        desc = "Channel 3 s: drains 3x0.9x damage, heals you for all of it and slows the target by 40%." },
                    new ArenaAbility { id = "ward", icon = "ulti", key = "5", k1 = KeyCode.Alpha5, k2 = KeyCode.C, name = "Bone Ward", cost = 25, cooldown = 30f, color = KS.Hex("e8e0ff"),
                        desc = "A shield of bones absorbs 480 damage for 10 s." },
                    new ArenaAbility { id = "burrow", icon = "dash", key = "6", k1 = KeyCode.Alpha6, k2 = KeyCode.LeftShift, name = "Rat Burrow", cost = 10, cooldown = 18f, color = KS.Hex("9c7bff"),
                        desc = "Vanish into the ground and resurface 10 m behind you. Breaks roots and slows." },
                };
            }
            return rig;
        }

        public const float HunterBaseDamage = 70f, WarlockBaseDamage = 42f;

        /// <summary>Gnasher'ın tüfeği (blunderbuss): koyu ahşap dipçik, pirinç kuşaklı uzun namlu, ağızda çan. Yerel +Z = namlu.</summary>
        public static void BuildRifleStatic(Transform socket) { var tmp = new GameObject("tmp").AddComponent<ArenaFighter>(); tmp.BuildRifleInto(socket); Destroy(tmp.gameObject); }
        void BuildRifle(Transform socket) => BuildRifleInto(socket);
        void BuildRifleInto(Transform socket)
        {
            var root = KS.Node("tufek", socket, Vector3.zero);
            var wood = Mat.Lit(KS.Hex("4a2e1a"), 0.05f, 0.35f);
            var iron = Mat.Lit(KS.Hex("2e2c30"), 0.85f, 0.55f);
            var brass = Mat.Lit(KS.Hex("c9a14a"), 0.9f, 0.7f, KS.Hex("2a1800"));
            float s = 1.25f;
            KS.Part(root, KS.Cube, wood, new Vector3(0, -0.03f, -0.26f) * s, new Vector3(0.07f, 0.11f, 0.42f) * s, name: "dipcik");
            KS.Part(root, KS.Cube, wood, new Vector3(0, -0.01f, 0.16f) * s, new Vector3(0.06f, 0.06f, 0.5f) * s, name: "govde");
            KS.Part(root, KS.Cylinder, iron, new Vector3(0, 0.035f, 0.42f) * s, new Vector3(0.045f, 0.44f, 0.045f) * s, new Vector3(90, 0, 0), name: "namlu");
            KS.Part(root, MeshGen.Cone(12, 0.06f * s, 0.12f * s), iron, new Vector3(0, 0.035f, 0.86f) * s, Vector3.one, new Vector3(-90, 0, 0), name: "can");
            foreach (var z in new[] { 0.1f, 0.35f, 0.62f })
                KS.Part(root, KS.Cylinder, brass, new Vector3(0, 0.035f, z) * s, new Vector3(0.058f, 0.012f, 0.058f) * s, new Vector3(90, 0, 0), name: "kusak");
            KS.Part(root, KS.Cube, brass, new Vector3(0, 0.03f, -0.02f) * s, new Vector3(0.03f, 0.05f, 0.08f) * s, name: "horoz");
            muzzle = KS.Node("namluAgzi", root, new Vector3(0, 0.035f, 0.95f) * s);
        }

        // ================================================================== Uzak saldırı (otomatik atış)
        /// <summary>
        /// Menzilli sürüş: hedef menzilde ve görüş açığı varsa durur ve atış yapar; uzaksa yaklaşır. Hunter yakın menzilde
        /// (4.5 m altı) tüfeği kullanamaz: dipçikle vurur (WoW'un "ölü bölgesi").
        /// </summary>
        void RangedDrive(float dt)
        {
            var t = target;
            float range = IsHunter ? HunterRange : WarlockRange;
            float d = KS.FlatDist(unit.Pos, t.Pos);
            bool los = match == null || match.layout == null || !match.layout.LineBlocked(unit.Pos, t.Pos);
            if (IsHunter && d < unit.attackRange + t.radius + 0.2f)
            {
                unit.Move(Vector3.zero, dt); unit.Face(t.Pos - unit.Pos, dt, 18f);
                SwingIfInReach(40f);   // dipçik
                return;
            }
            if (d > range || !los)
            {
                if (chase) { var wp = Steer(t.Pos); unit.MoveTo(wp, 0.01f, dt, SpeedMul); }
                else unit.Move(Vector3.zero, dt);
                return;
            }
            unit.Move(Vector3.zero, dt);
            unit.Face(t.Pos - unit.Pos, dt, 14f);
            if (attackTimer > 0f || castingSpell || (IsHunter && d < HunterMinRange)) return;
            if (Vector3.Angle(transform.forward.Flat(), (t.Pos - unit.Pos).Flat()) > 35f) return;
            attackTimer = unit.attackCooldown;
            MarkCombat();
            if (IsHunter) FireShot(t, 1f, "auto", KS.Hex("ffd27a"));
            else ShadowShard(t);
        }

        Vector3 MuzzlePos => muzzle != null ? muzzle.position : unit.Pos + Vector3.up * unit.hpBarHeight * 0.6f + transform.forward * 0.8f;
        Vector3 HandPos => unit.rig != null && unit.rig.weapon != null ? unit.rig.weapon.position + Vector3.up * 0.4f : unit.Pos + Vector3.up * 1.6f;

        void FireShot(Unit t, float mult, string tag, Color col, float speed = 70f)
        {
            unit.rig?.Play("attack", 0.55f);
            AudioFX.Play("crit", 0.55f, 0.15f);
            var mp = MuzzlePos;
            Fx.Burst(mp, new Color(1f, 0.75f, 0.35f), 14, 4f, 0.18f, 0.18f, 0f, true, 0.05f);
            Fx.Burst(mp, new Color(0.35f, 0.32f, 0.3f, 0.6f), 10, 1.2f, 0.4f, 0.8f, -0.3f, false, 0.15f);
            ArenaProjectile.Fire(mp, t, speed, col, 0.16f, () =>
            {
                if (t == null || t.Dead) return;
                Strike(t, mult, true, false, tag);
                Fx.Burst(t.Pos + Vector3.up * t.hpBarHeight * 0.55f, col, 16, 3f, 0.15f, 0.3f, 0f, true, 0.1f);
            }, true);
        }

        void ShadowShard(Unit t)
        {
            unit.rig?.Play("attack2", 0.7f);
            var purple = KS.Hex("b77bff");
            ArenaProjectile.Fire(HandPos, t, 26f, purple, 0.3f, () =>
            {
                if (t == null || t.Dead) return;
                Strike(t, 0.8f, true, false, "auto");
                Fx.Burst(t.Pos + Vector3.up * t.hpBarHeight * 0.55f, purple, 14, 2f, 0.2f, 0.4f, 0f, true, 0.15f);
            });
        }

        // ================================================================== Büyü süresi (cast bar)
        public bool castingSpell; string castLabel;
        /// <summary>Sabit dururken süre dolunca büyü çıkar. Hareket, sersemletme, korku, Ay Tozu keser (WoW).</summary>
        IEnumerator CastTime(string name, float dur, Unit t, string anim, System.Action done)
        {
            castingSpell = true; castLabel = name;
            unit.BeginCast(name, dur, true);
            if (anim == "Cast") unit.rig?.Play("cast", dur + 0.2f); else unit.rig?.Play(anim, dur + 0.2f);
            var glow = Fx.Loop(unit.rig != null && unit.rig.weapon != null ? unit.rig.weapon : transform, Vector3.up * 0.4f, IsWarlock ? KS.Hex("b77bff") : KS.Hex("ffe08a"), 30, 0.4f, 0.15f, 0.5f, -0.2f, 0.2f, true);
            float time = 0f; bool ok = true;
            while (time < dur)
            {
                time += Time.deltaTime;
                if (unit.Dead || unit.stunTime > 0f || fearT > 0f || unit.castInterrupted || wantDir.sqrMagnitude > 0.01f || moveTarget.HasValue || t == null || t.Dead)
                { ok = false; break; }
                if (t != null) unit.Face(t.Pos - unit.Pos, Time.deltaTime, 10f);
                yield return null;
            }
            unit.EndCast(); castingSpell = false;
            if (glow) { glow.Stop(); Destroy(glow.gameObject, 1f); }
            if (!ok)
            {
                if (!unit.Dead) FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "Interrupted", new Color(1f, 0.55f, 0.4f), 0.85f);
                if (unit.rig != null) unit.rig.action = "";
                yield break;
            }
            bool los = t != null && (match == null || match.layout == null || !match.layout.LineBlocked(unit.Pos, t.Pos));
            if (!los) { Deny("Target not in line of sight"); yield break; }
            done?.Invoke();
        }

        // ================================================================== Hedef (WoW: yetenekler seçili hedefe)
        /// <summary>Seçili düşman hedef (görünür, menzilde). Yoksa null + uyarı. Gizlilik hariç bütün yetenekler bunu ister.</summary>
        Unit SpellTarget(float range, bool needLos = true)
        {
            var t = target;
            if (t == null || t.Dead || t.team == unit.team || !CanSee(t))
            {
                // Yapay zekâ ve "Tab"sız oyuncu: görünür rakip
                if (foe != null && !foe.unit.Dead && CanSee(foe.unit) && !ManualTargeting) t = foe.unit; else { Deny("No target"); return null; }
            }
            if (KS.FlatDist(unit.Pos, t.Pos) > range + t.radius) { Deny("Out of range"); return null; }
            if (needLos && match != null && match.layout != null && match.layout.LineBlocked(unit.Pos, t.Pos)) { Deny("Not in line of sight"); return null; }
            target = t;
            return t;
        }

        // ================================================================== Hunter / Warlock yetenekleri
        bool CastClass(ArenaAbility a)
        {
            switch (a.id)
            {
                // ---------------- Hunter
                case "aimed":
                {
                    var t = SpellTarget(HunterRange); if (t == null) return false;
                    if (KS.FlatDist(unit.Pos, t.Pos) < HunterMinRange) { Deny("Too close"); return false; }
                    Pay(a); MarkCombat();
                    StartCoroutine(CastTime("Aimed Shot", 1.4f, t, "attack", () => { FireShot(t, 2.4f, "aimed", KS.Hex("fff0a0"), 95f); CameraRig.I?.Shake(0.08f, 0.1f); }));
                    return true;
                }
                case "powder":
                {
                    var t = SpellTarget(HunterRange); if (t == null) return false;
                    if (KS.FlatDist(unit.Pos, t.Pos) < HunterMinRange) { Deny("Too close"); return false; }
                    Pay(a); MarkCombat(); unit.FaceInstant(t.Pos - unit.Pos);
                    FireShot(t, 1.4f, "powder", KS.Hex("ff9a3c"), 80f);
                    Fx.Burst(MuzzlePos, new Color(1f, 0.5f, 0.15f), 30, 5f, 0.25f, 0.25f, 0f, true, 0.1f);
                    return true;
                }
                case "concussive":
                {
                    var t = SpellTarget(HunterRange); if (t == null) return false;
                    Pay(a); MarkCombat(); unit.FaceInstant(t.Pos - unit.Pos);
                    var tf = t.GetComponent<ArenaFighter>();
                    unit.rig?.Play("attack", 0.55f);
                    ArenaProjectile.Fire(MuzzlePos, t, 60f, KS.Hex("9fd6ff"), 0.2f, () =>
                    {
                        if (t == null || t.Dead) return;
                        Strike(t, 0.4f, false, false, "concussive");
                        if (tf != null && !tf.SlowImmune && tf.tempestT <= 0f) { tf.slowT = 4f; tf.slowPct = 0.5f; FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.2f), "Dazed", KS.Hex("9fd6ff"), 0.9f); }
                        Fx.Shockwave(t.Pos, KS.Hex("9fd6ff"), 1.6f, 0.3f);
                    }, true);
                    return true;
                }
                case "net":
                {
                    var t = SpellTarget(18f); if (t == null) return false;
                    Pay(a); MarkCombat(); unit.FaceInstant(t.Pos - unit.Pos);
                    unit.rig?.Play("cast", 0.7f);
                    var tf = t.GetComponent<ArenaFighter>();
                    ArenaProjectile.Fire(HandPos, t, 30f, KS.Hex("8fe8ff"), 0.35f, () =>
                    {
                        if (tf == null || tf.unit.Dead) return;
                        if (tf.tempestT > 0f) { FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.2f), "Immune", Color.white, 0.8f); return; }
                        tf.Root(3f);
                    });
                    return true;
                }
                case "disengage": Pay(a); StartCoroutine(DoLeapBack(10f, KS.Hex("c9e86b"))); return true;
                case "flare":
                {
                    var c = target != null && !target.Dead && KS.FlatDist(unit.Pos, target.Pos) < 30f ? target.Pos : unit.Pos;
                    Pay(a); unit.rig?.Play("cast", 0.6f);
                    StartCoroutine(DoFlare(c));
                    return true;
                }
                // ---------------- Warlock
                case "bolt":
                {
                    var t = SpellTarget(WarlockRange); if (t == null) return false;
                    Pay(a); MarkCombat();
                    StartCoroutine(CastTime("Shadow Bolt", 1.7f, t, "Cast", () => ShadowBolt(t, 2.6f)));
                    return true;
                }
                case "rot":
                {
                    var t = SpellTarget(WarlockRange); if (t == null) return false;
                    Pay(a); MarkCombat(); unit.FaceInstant(t.Pos - unit.Pos);
                    unit.rig?.Play("attack2", 0.7f);
                    var tf = t.GetComponent<ArenaFighter>();
                    var g = KS.Hex("8ee06a");
                    ArenaProjectile.Fire(HandPos, t, 22f, g, 0.25f, () =>
                    {
                        if (tf == null || tf.unit.Dead) return;
                        tf.ApplyRot(unit, unit.damage * 2.4f / 8f, 8f);
                        Fx.Burst(t.Pos + Vector3.up * 1f, g, 24, 1.6f, 0.3f, 0.8f, -0.2f);
                    });
                    return true;
                }
                case "fear":
                {
                    var t = SpellTarget(20f); if (t == null) return false;
                    Pay(a); MarkCombat();
                    var tf = t.GetComponent<ArenaFighter>();
                    StartCoroutine(CastTime("Dread Squeak", 1.2f, t, "Cast", () =>
                    {
                        if (tf == null || tf.unit.Dead) return;
                        if (tf.tempestT > 0f) { FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.2f), "Immune", Color.white, 0.8f); return; }
                        tf.Fear(unit.Pos, 4f);
                        AudioFX.Play("roar", 0.5f, 0.3f);
                    }));
                    return true;
                }
                case "siphon":
                {
                    var t = SpellTarget(20f); if (t == null) return false;
                    Pay(a); MarkCombat();
                    StartCoroutine(DoSiphon(t));
                    return true;
                }
                case "ward":
                {
                    Pay(a);
                    unit.absorb = 480f; wardT = 10f;
                    unit.rig?.Play("interact", 0.9f);
                    var w = KS.Hex("e8e0ff");
                    Fx.Shockwave(unit.Pos, w, 2.2f, 0.4f);
                    Fx.Burst(unit.Pos + Vector3.up * 1.4f, w, 40, 2f, 0.3f, 0.8f, -0.3f, true, 0.6f);
                    FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "Bone Ward", w, 1f);
                    AudioFX.Play("magic", 0.6f, 0);
                    return true;
                }
                case "burrow": Pay(a); StartCoroutine(DoLeapBack(10f, KS.Hex("9c7bff"), true)); return true;
            }
            return false;
        }

        void ShadowBolt(Unit t, float mult)
        {
            var purple = KS.Hex("a050ff");
            ArenaProjectile.Fire(HandPos, t, 24f, purple, 0.45f, () =>
            {
                if (t == null || t.Dead) return;
                Strike(t, mult, true, false, "bolt");
                Fx.Burst(t.Pos + Vector3.up * t.hpBarHeight * 0.55f, purple, 40, 3f, 0.3f, 0.6f, 0f, true, 0.3f);
                Fx.Shockwave(t.Pos, purple, 1.8f, 0.3f);
                CameraRig.I?.Shake(0.06f, 0.1f);
            });
            AudioFX.Play("magic", 0.7f, 0.1f);
        }

        IEnumerator DoSiphon(Unit t)
        {
            castingSpell = true;
            unit.BeginCast("Siphon Life", 3f, true);
            if (unit.rig == null || !unit.rig.PlayState("Channel", 0.15f)) unit.rig?.Play("cast", 3f);
            var red = KS.Hex("ff5a7a");
            var tf = t.GetComponent<ArenaFighter>();
            float time = 0f, tick = 0.5f;
            while (time < 3f)
            {
                time += Time.deltaTime; tick -= Time.deltaTime;
                if (unit.Dead || unit.stunTime > 0f || fearT > 0f || unit.castInterrupted || wantDir.sqrMagnitude > 0.01f || t == null || t.Dead
                    || KS.FlatDist(unit.Pos, t.Pos) > 24f || (match != null && match.layout != null && match.layout.LineBlocked(unit.Pos, t.Pos))) break;
                unit.Face(t.Pos - unit.Pos, Time.deltaTime, 10f);
                // Kan ipliği: hedeften büyücüye akan kırmızı parçacıklar
                Fx.Burst(Vector3.Lerp(t.Pos + Vector3.up * 1.4f, HandPos, Random.value), red, 2, 0.4f, 0.2f, 0.3f, 0f, true, 0.1f);
                if (tf != null && !tf.SlowImmune && tf.tempestT <= 0f) { tf.slowT = Mathf.Max(tf.slowT, 0.3f); tf.slowPct = Mathf.Max(tf.slowPct, 0.4f); }
                if (tick <= 0f && time > 0.3f)
                {
                    tick = 1f;
                    float before = t.hp;
                    Strike(t, 0.9f, false, false, "siphon");
                    float got = Mathf.Max(0f, before - t.hp);
                    unit.hp = Mathf.Min(unit.maxHp, unit.hp + got);
                    FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.1f), "+" + Mathf.RoundToInt(got), new Color(0.4f, 1f, 0.5f), 0.8f);
                }
                yield return null;
            }
            unit.EndCast(); castingSpell = false;
            if (unit.rig != null) { unit.rig.action = ""; unit.rig.PlayState("Idle", 0.2f); }
        }

        IEnumerator DoFlare(Vector3 at)
        {
            var gold = KS.Hex("ffd36b");
            var go = new GameObject("isaretFisegi");
            go.transform.position = at + Vector3.up * 7f;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = gold; l.range = 16f; l.intensity = 4f; l.shadows = LightShadows.None;
            KS.Part(go.transform, KS.Sphere, Mat.FxAdd(new Color(1f, 0.85f, 0.4f, 0.95f)), Vector3.zero, Vector3.one * 0.6f, shadows: false);
            Fx.Loop(go.transform, Vector3.zero, gold, 40, 0.8f, 0.2f, 1.2f, 0.6f, 0.3f, true);
            KS.Part(go.transform, MeshGen.Ring(9.6f, 10f, 64), Mat.FxAdd(new Color(1f, 0.8f, 0.35f, 0.5f)), new Vector3(0, -6.9f, 0), Vector3.one, new Vector3(90, 0, 0), shadows: false);
            AudioFX.Play("magic", 0.6f, 0.2f);
            float time = 0f;
            while (time < 5f)
            {
                time += Time.deltaTime;
                foreach (var f in All)
                {
                    if (f == this || f.unit.Dead || f.unit.team == unit.team || KS.FlatDist(f.unit.Pos, at) > 10f) continue;
                    if (f.unit.stealthed)
                    {
                        f.BreakStealth(false);
                        FloatingText.Show(f.unit.Pos + Vector3.up * 2.6f, "REVEALED!", gold, 1.2f);
                        Fx.Burst(f.unit.Pos + Vector3.up, gold, 30, 3f, 0.3f, 0.6f, 0f, true, 0.4f);
                    }
                    f.revealedT = Mathf.Max(f.revealedT, 1f);
                }
                yield return null;
            }
            Destroy(go);
        }

        /// <summary>Geri sıçrama (Rat Leap) / yeraltından geri çıkma (Rat Burrow): kök ve yavaşlatmayı kırar.</summary>
        IEnumerator DoLeapBack(float dist, Color col, bool burrow = false)
        {
            rootT = 0f; slowT = 0f;
            lockT = 0.5f;
            var dir = -transform.forward.Flat().normalized;
            if (foe != null && !foe.unit.Dead && KS.FlatDist(unit.Pos, foe.unit.Pos) < 12f) dir = (unit.Pos - foe.unit.Pos).Flat().normalized;
            var from = unit.Pos;
            var to = World.Resolve(from + dir * dist, unit.radius);
            if (match != null && match.layout != null) { var c = match.layout.center; if (KS.FlatDist(to, c) > match.layout.ringR - 1f) to = c + (to - c).Flat().normalized * (match.layout.ringR - 1f); }
            if (burrow)
            {
                Fx.Burst(from + Vector3.up * 0.3f, col, 40, 2.5f, 0.35f, 0.7f, -0.4f, false, 0.6f);
                PackFx.Spawn("smoke_bomb", from, 0.8f, 2f);
                unit.invulnerable = 0.35f;
                if (unit.rig != null && unit.rig.model != null) unit.rig.model.gameObject.SetActive(false);
                yield return new WaitForSeconds(0.3f);
                transform.position = to;
                if (unit.rig != null && unit.rig.model != null) unit.rig.model.gameObject.SetActive(true);
                Fx.Burst(to + Vector3.up * 0.3f, col, 40, 2.5f, 0.35f, 0.7f, -0.4f, false, 0.6f);
                PackFx.Spawn("teleport", to, 0.8f, 2f);
            }
            else
            {
                unit.rig?.PlayState("Jump", 0.05f);
                Fx.Burst(from + Vector3.up * 0.2f, new Color(0.7f, 0.65f, 0.6f, 0.6f), 12, 2f, 0.3f, 0.5f, 0.2f, false, 0.3f);
                for (float k = 0; k < 1f; k += Time.deltaTime / 0.45f)
                {
                    transform.position = World.Resolve(Vector3.Lerp(from, to, KS.EaseInOut(k)), unit.radius);
                    if (unit.rig != null) unit.rig.airY = 2.4f * 4f * k * (1f - k);
                    yield return null;
                }
                if (unit.rig != null) unit.rig.airY = 0f;
            }
            AudioFX.Play("dodge", 0.5f, 0.1f);
        }

        // ---- Etkiler
        public void Root(float dur)
        {
            if (tempestT > 0f || unit.Dead) return;
            rootT = dur;
            FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "Frozen", KS.Hex("8fe8ff"), 1f);
            var ice = KS.Hex("8fe8ff");
            Fx.Burst(unit.Pos + Vector3.up * 0.4f, ice, 40, 2f, 0.3f, 0.8f, -0.3f, true, 0.6f);
            StartCoroutine(RootVisual(dur));
        }
        IEnumerator RootVisual(float dur)
        {
            var t = KS.Node("buzAgi", transform, Vector3.zero);
            var ice = Mat.FxAdd(new Color(0.55f, 0.9f, 1f, 0.55f));
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * 360f;
                KS.Part(t, MeshGen.Cone(5, 0.18f, 0.9f), ice, Quaternion.Euler(0, a, 0) * Vector3.forward * (unit.radius + 0.15f), Vector3.one, new Vector3(Random.Range(-18f, 18f), a, Random.Range(-18f, 18f)), shadows: false);
            }
            KS.Part(t, MeshGen.Ring(0f, unit.radius + 0.6f, 32, true), Mat.FxAdd(new Color(0.6f, 0.95f, 1f, 0.35f)), Vector3.up * 0.05f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            while (rootT > 0f && !unit.Dead) yield return null;
            Fx.Burst(unit.Pos + Vector3.up * 0.4f, KS.Hex("8fe8ff"), 20, 2.5f, 0.25f, 0.5f, -0.3f, true, 0.6f);
            Destroy(t.gameObject);
        }

        public void Fear(Vector3 from, float dur)
        {
            if (tempestT > 0f || unit.Dead) return;
            fearT = dur; fearFrom = from; fearSafeT = 0.4f;
            if (unit.stealthed) BreakStealth(false);
            target = null; moveTarget = null;
            FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "Feared", KS.Hex("d070ff"), 1.1f);
            Fx.Burst(unit.Pos + Vector3.up * (unit.hpBarHeight * 0.8f), KS.Hex("8040c0"), 30, 1.5f, 0.35f, 1f, -0.3f, false, 0.6f);
        }

        float rotT, rotDps, rotTick; Unit rotSrc;
        public float RotLeft => rotT;
        public void ApplyRot(Unit src, float dps, float dur) { rotSrc = src; rotDps = dps; rotT = dur; if (rotTick <= 0f) rotTick = 1f; }
        public static bool DotTick;

        /// <summary>Her kare: kök, korku, Bone Ward, Plague Rot, Brute's Might süresi.</summary>
        void UpdateClassEffects(float dt)
        {
            if (rootT > 0f) rootT -= dt;
            if (fearSafeT > 0f) fearSafeT -= dt;
            if (fearT > 0f) fearT -= dt;
            if (wardT > 0f) { wardT -= dt; if (wardT <= 0f) unit.absorb = 0f; }
            if (mightT > 0f)
            {
                mightT -= dt;
                if (mightT <= 0f && bruteMight)
                {
                    bruteMight = false;
                    FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.4f), "Brute's Might faded", new Color(1f, 0.75f, 0.4f), 0.9f);
                }
            }
            if (rotT > 0f)
            {
                rotT -= dt; rotTick -= dt;
                if (rotTick <= 0f)
                {
                    rotTick = 1f; DotTick = true;
                    unit.TakeDamage(rotDps, rotSrc, false, true, true);
                    DotTick = false;
                    Fx.Burst(unit.Pos + Vector3.up * 1.2f, KS.Hex("8ee06a"), 6, 1f, 0.25f, 0.6f, -0.3f);
                }
            }
        }

        /// <summary>WoW seçim halkası: oyuncunun hedefinin altında kırmızı halka (düşman), dönen ince iç halka.</summary>
        Transform selRing; Unit selFor;
        void UpdateSelectionRing()
        {
            if (!isPlayer) return;
            var t = target != null && !target.Dead && CanSee(target) ? target : null;
            if (t == null) { if (selRing) selRing.gameObject.SetActive(false); return; }
            if (selRing == null)
            {
                selRing = KS.Node("SecimHalkasi", null, Vector3.zero);
                KS.Part(selRing, MeshGen.Ring(0.92f, 1f, 48), Mat.FxAdd(new Color(1f, 0.25f, 0.2f, 0.9f)), Vector3.zero, Vector3.one, new Vector3(90, 0, 0), shadows: false);
                KS.Part(selRing, MeshGen.Ring(0.7f, 0.74f, 48), Mat.FxAdd(new Color(1f, 0.45f, 0.35f, 0.5f)), Vector3.zero, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            }
            if (selFor != t) { selFor = t; float r = t.radius + 0.45f; selRing.localScale = Vector3.one * r; }
            selRing.gameObject.SetActive(true);
            selRing.position = t.Pos + Vector3.up * 0.06f;
            selRing.Rotate(0, 40f * Time.deltaTime, 0, Space.World);
        }
        void OnDisable() { if (selRing) Destroy(selRing.gameObject); }

        /// <summary>Korkudaki dövüşçü: saldırgandan uzağa, siperlere çarpmadan kaçar; kontrol yok.</summary>
        bool DriveFear(float dt)
        {
            if (fearT <= 0f) return false;
            var away = (unit.Pos - fearFrom).Flat();
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            var dir = (away.normalized + new Vector3(Mathf.Sin(Time.time * 1.7f), 0, Mathf.Cos(Time.time * 1.3f)) * 0.35f).normalized;
            var wp = Steer(unit.Pos + dir * 6f);
            unit.MoveTo(wp, 0.01f, dt, SpeedMul * 0.9f);
            return true;
        }
    }
}
