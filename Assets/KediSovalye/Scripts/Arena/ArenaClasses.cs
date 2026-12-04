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
        // 3.12 TBC temposu: can %9 düştü, yetenek hasarı arttı (ArenaFighter.Burst*) — hata yapan çabuk ölür
        public static int MaxHp(Champion c) => c switch { Champion.Rogue => 2400, Champion.Warrior => 2400, Champion.Hunter => 2320, _ => 2150 };
        public static string IconId(Champion c) => c switch { Champion.Rogue => "shadow", Champion.Warrior => "lion_cleave", Champion.Hunter => "attack", _ => "fire_nova" };
        public static Color IconColor(Champion c) => c switch { Champion.Rogue => KS.Hex("6fb0ff"), Champion.Warrior => KS.Hex("ffcf6b"), Champion.Hunter => KS.Hex("9be36b"), _ => KS.Hex("b77bff") };
        public static string DefaultWeapon(Champion c) => c switch
        {
            Champion.Rogue => "Crimson Wraithblades", Champion.Warrior => "Celestial Aegis", Champion.Hunter => "Gnasher's Abyssal Crossbow", _ => "Serpentwood Staff",
        };
        public static string WeaponType(Champion c) => c switch
        {
            Champion.Rogue => "Twin Daggers", Champion.Warrior => "Two-Hand Sword", Champion.Hunter => "Gun", _ => "Scepter",
        };
        public static string Keys(Champion c) => c switch
        {
            Champion.Rogue => "1 Sinister Strike · 2 Fan of Knives · 3 Moon Step · 4 Stealth\n5 Moon Execution · 6 Moon Dust · 7 Kick · 8 Vanish\nStealth bar: 1 Shadow Pounce (stun) · 2 Moonfang Ambush",
            Champion.Warrior => "1 Lion Strike · 2 Onslaught · 3 Charge · 4 Battle Shout\n5 Lion's Flame · 6 Tempest · 7 Pummel",
            Champion.Hunter => "1 Aimed Shot · 2 Powder Shot · 3 Concussive Shot · 4 Frost Net\n5 Rat Leap · 6 Flare · 7 Freezing Trap",
            _ => "1 Shadow Bolt · 2 Plague Rot · 3 Dread Squeak\n4 Siphon Life · 5 Bone Ward · 6 Rat Burrow",
        };
        public static bool Ranged(Champion c) => c == Champion.Hunter || c == Champion.Warlock;

        /// <summary>
        /// Sınıf gücü çarpanı (hasar). Bot "-arenaTune" ile bütün eşleşmeleri oynar, kazanma oranına göre bu değerleri %50'ye
        /// yaklaştırır (PlayerPrefs "arena_balance_v2"); bulunan değerler buraya yazılır. Kazanmayı sayılar değil oynayış belirlesin.
        /// </summary>
        public static readonly Dictionary<Champion, float> Power = new Dictionary<Champion, float>
        {
            // 5.12 (kullanıcı: "büyü ve saldırı güçleri eşit olsun"): ölçülen saniyedeki hasar (güçsüz) Rogue 18.6, Warrior 27.2, Hunter 18.3, Warlock 13.9 → hepsi ~18.5 (Warlock kendini iyileştirdiği için biraz altında)
            // 3.12 bot104: Warrior AI artık Onslaught/Shout kullanıyor → Hunter'ı 32-37 sn'de %55 canla yendi, Rogue'u 2:0 → Warrior 0.76→0.72, Hunter 1.01→1.08
            [Champion.Rogue] = 0.99f, [Champion.Warrior] = 0.75f, [Champion.Hunter] = 1.04f, [Champion.Warlock] = 1.30f,   // bot108 raunt: Hunter 4-1, Warrior 1-4, Warlock 2-2, Rogue 2-2 → küçük düzeltme
        };
        public const string TuneKey = "arena_balance_v5";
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
    /// <summary>
    /// Tüfek iki elin arasında (kullanıcı 5.12: "ateş ederken tüfek çapraz duruyor"): eskiden yalnız ilk karede (Idle) hizalanıyordu,
    /// ateş/koşu kliplerinde sağ ele bağlı tüfek sol elden kopup çapraz kalıyordu. Artık her kare (animasyondan sonra) dipçik sağ
    /// elde, namlu sol ele doğru; eller çok ayrılırsa (yeniden doldurma vb.) son yönü korur. Ateşte geri tepme (Kick).
    /// </summary>
    public class RifleGrip : MonoBehaviour
    {
        public Transform rifle;
        Transform rh, lh; float refDist; float kick; Quaternion lastRot; bool ready;
        ArenaFighter fighter;
        Transform lU, lF;   // sol kol (IK: sol el namlunun altını tutar)
        IEnumerator Start()
        {
            yield return null; yield return null; yield return null;
            rh = Models.FindDeep(transform, "mixamorig:RightHand");
            lh = Models.FindDeep(transform, "mixamorig:LeftHand");
            if (rifle == null || rh == null || lh == null) yield break;
            refDist = (lh.position - rh.position).magnitude;
            lU = Models.FindDeep(transform, "mixamorig:LeftArm"); lF = Models.FindDeep(transform, "mixamorig:LeftForeArm");
            if (refDist < 0.05f) yield break;
            lastRot = rifle.rotation;
            ready = true;
        }
        public void Kick(float amount = 1f) { kick = Mathf.Max(kick, amount); }
        void LateUpdate()
        {
            if (!ready || rifle == null) return;
            var dir = lh.position - rh.position;
            float dl = dir.magnitude;
            if (dl > refDist * 0.45f && dl < refDist * 1.9f)
            {
                var fwd = dir / dl;
                // Arena43 bot: Mixamo tüfek kliplerinde iki el arası çizgi neredeyse yana bakıyor → tüfek ateş ederken bile
                // rakibe değil yana dönüktü. Namlu artık ateş/nişanda hedefe (yoksa karakterin önüne), bekleme/koşuda öne ve
                // hafif aşağı bakar; el çizgisinden yalnız biraz pay alır (doğal duruş).
                if (fighter == null) fighter = GetComponentInParent<ArenaFighter>();
                var rigC = GetComponent<Rig>();
                bool shooting = fighter != null && (fighter.castingSpell || (rigC != null && rigC.action != "" && rigC.action != "roll"));
                var body = transform.forward.Flat().normalized;
                Vector3 aim;
                if (shooting && fighter.target != null) aim = (fighter.target.Pos + Vector3.up * fighter.target.hpBarHeight * 0.55f - rh.position).normalized;
                else if (shooting) aim = body;
                else aim = (body - Vector3.up * 0.45f).normalized;
                fwd = Vector3.Slerp(fwd, aim, shooting ? 0.92f : 0.75f).normalized;
                var up = Vector3.ProjectOnPlane(transform.up, fwd);
                var want = Quaternion.LookRotation(fwd, up.sqrMagnitude > 1e-4f ? up.normalized : Vector3.up);
                lastRot = Quaternion.Slerp(lastRot, want, 1f - Mathf.Exp(-Time.deltaTime * 30f));
            }
            rifle.rotation = lastRot;
            // Geri tepme: namlu kısa bir an yukarı kalkar, dipçik omza geri vurur
            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 7f);
            float k = kick * kick;
            rifle.rotation = Quaternion.AngleAxis(-9f * k, rifle.right) * rifle.rotation;
            rifle.position = rh.position - rifle.forward * 0.12f * k * refDist;
            // Arena52 bot: sol el tüfekten kopuk, pençe açık boşta sallanıyordu → sol el IK ile namlunun altına (dipçikten el aralığı kadar
            // ileride). Koşuda klip kolu sallar; ulaşılamayacak kadar uzaksa (yeniden doldurma vb.) zorlanmaz.
            if (lU != null && lF != null && lh != null)
            {
                var grip = rh.position + rifle.forward * Mathf.Clamp(refDist, 0.25f, 0.7f) - rifle.up * 0.04f;
                float reach = (lF.position - lU.position).magnitude + (lh.position - lF.position).magnitude;
                if ((grip - lU.position).magnitude < reach * 1.02f)
                    KediSovalye.IK.TwoBone(lU, lF, lh, grip, -transform.right - transform.up * 0.5f);
            }
        }
    }

    /// <summary>
    /// Arena ses havuzu (Resources/Audio/Arena/{grup}_{n}): 8 ayrı kaynak — her sesin kendi perdesi (ortak AudioFX kaynağında
    /// perde değişince üst üste çalan sesler bozuluyordu). Aynı dosya art arda çalmaz; kameradan uzaklığa göre yumuşak kısılır.
    /// </summary>
    public static class ArenaSfx
    {
        static AudioSource[] pool; static int next;
        static readonly Dictionary<string, List<AudioClip>> groups = new Dictionary<string, List<AudioClip>>();
        static readonly Dictionary<string, int> lastPick = new Dictionary<string, int>();
        static List<AudioClip> Group(string g)
        {
            if (groups.TryGetValue(g, out var l)) return l;
            l = new List<AudioClip>();
            for (int i = 1; i <= 9; i++) { var c = Resources.Load<AudioClip>("Audio/Arena/" + g + "_" + i); if (c != null) l.Add(c); }
            groups[g] = l;
            return l;
        }
        public static void Play(string g, Vector3 pos, float vol, float pitch = 1f, float pitchVar = 0.05f)
        {
            if (!SaveSystem.Data.sound) return;
            var l = Group(g);
            if (l.Count == 0) return;
            int k = Random.Range(0, l.Count);
            if (l.Count > 1 && lastPick.TryGetValue(g, out var lp) && lp == k) k = (k + 1) % l.Count;
            lastPick[g] = k;
            if (pool == null || pool[0] == null)
            {
                var host = new GameObject("ArenaSesHavuzu"); Object.DontDestroyOnLoad(host);
                pool = new AudioSource[8];
                for (int i = 0; i < pool.Length; i++) { pool[i] = host.AddComponent<AudioSource>(); pool[i].playOnAwake = false; pool[i].spatialBlend = 0f; }
            }
            var s = pool[next++ % pool.Length];
            s.pitch = pitch * (1f + Random.Range(-pitchVar, pitchVar));
            var cam = Camera.main;
            float d = cam != null ? Vector3.Distance(cam.transform.position, pos) : 0f;
            float att = Mathf.Lerp(1f, 0.3f, Mathf.InverseLerp(10f, 45f, d));
            s.PlayOneShot(l[k], vol * att * SaveSystem.Data.sfxVol);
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
        public const float MightDur = 20f;   // bot134: Brute yarışını kazanan (Hunter menzilden hep önde) 30 sn +%15 ile neredeyse tüm PvP'yi kazanıyordu
        public const float MightBonus = 0.10f;   // +%10 hasar, 20 sn, her yerde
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
                    rig.gameObject.AddComponent<RifleGrip>().rifle = rig.weapon.GetChild(rig.weapon.childCount - 1); { var fg = rig.GetComponent<WeaponFingerGrip>(); if (fg != null) fg.twoHanded = true; }
                }
                resource = 100f;
                abilities = new[]
                {
                    // Kullanıcı (4.12): mobilde rekabetçi ideal sayı → 6 yetenek (Concussive Shot'un yavaşlatması Powder Shot'a geçti)
                    new ArenaAbility { id = "aimed", icon = "attack", key = "1", k1 = KeyCode.Alpha1, k2 = KeyCode.Q, name = "Aimed Shot", cost = 35, cooldown = 7f, color = KS.Hex("ffe08a"),
                        desc = "Your signature shot. 1.4 s aim (stand still): 2.45x damage. Interrupted by stuns, fear and moving. Lock and Load: when Frost Net or Freezing Trap catches the enemy, your next Aimed Shot is instant and can be fired on the move." },
                    new ArenaAbility { id = "powder", icon = "fire_nova", key = "2", k1 = KeyCode.Alpha2, k2 = KeyCode.E, name = "Powder Shot", cost = 25, cooldown = 5f, color = KS.Hex("ff9a3c"),
                        desc = "Instant black-powder blast: 1.3x damage and the target is dazed (40% slow for 3 s). Usable while moving." },
                    new ArenaAbility { id = "net", icon = "spin", key = "3", k1 = KeyCode.Alpha3, k2 = KeyCode.F, name = "Frost Net", cost = 20, cooldown = 22f, color = KS.Hex("8fe8ff"),
                        desc = "Throw a freezing net at a target within 18 m: frozen in place for 2.5 s (it can still attack). Vanish, Rat Burrow and Tempest break it." },
                    new ArenaAbility { id = "disengage", icon = "dash", key = "4", k1 = KeyCode.Alpha4, k2 = KeyCode.LeftShift, name = "Rat Leap", cost = 0, cooldown = 12f, color = KS.Hex("c9e86b"),
                        desc = "Leap 10 m backwards out of melee and shake off slows." },
                    new ArenaAbility { id = "flare", icon = "ulti", key = "5", k1 = KeyCode.Alpha5, k2 = KeyCode.T, name = "Flare", cost = 10, cooldown = 20f, color = KS.Hex("ffd36b"),
                        desc = "Fire a flare over your target (or yourself): reveals hidden enemies within 10 m for 5 s." },
                    new ArenaAbility { id = "trap", icon = "light", key = "6", k1 = KeyCode.Alpha6, k2 = KeyCode.G, name = "Freezing Trap", cost = 20, cooldown = 24f, color = KS.Hex("8fe8ff"),
                        desc = "Drop a trap at your feet. It arms after 1 s; the first enemy to step on it is frozen solid for 4 s (stunned). Lasts 30 s. Trap, then Rat Leap away!" },
                };
            }
            else
            {
                u.radius = 0.6f; u.moveSpeed = 4.9f;
                u.attackRange = 2.2f; u.attackCooldown = 1.7f; u.hpBarHeight = 2.9f;
                u.maxHp = ChampInfo.MaxHp(c); u.armor = 4; u.critChance = 0.1f; baseDamage = WarlockBaseDamage;
                rig = Models.TryCustomPublic(go.transform, "Warlock_RatKing", 2.7f);
                // 6.12: Meshy Serpentwood asa + Swain gibi asayla yürüyüş (StaffWalk); model yoksa eski kral asası
                if (rig != null && rig.weapon != null && !StaffWalk.Build(rig, u.hpBarHeight)) { Models.RatWeapon(rig.weapon, Models.RatKind.Kral); var fgw = rig.GetComponent<WeaponFingerGrip>(); if (fgw != null) { fgw.alignRod = true; fgw.scepter = true; } }
                resource = 100f;
                abilities = new[]
                {
                    // Kullanıcı (4.12): mobilde rekabetçi ideal sayı → 6 yetenek (Siphon Life çıktı; Pact zaten iyileştiriyor)
                    new ArenaAbility { id = "bolt", icon = "fire_nova", key = "1", k1 = KeyCode.Alpha1, k2 = KeyCode.Q, name = "Shadow Bolt", cost = 12, cooldown = 0.5f, color = KS.Hex("b77bff"),
                        desc = "Your signature spell. 1.7 s cast (stand still): a bolt of shadow for 2.6x damage. Nightfall: each Plague Rot tick has a 15% chance to make your next Shadow Bolt instant." },
                    new ArenaAbility { id = "rot", icon = "spin", key = "2", k1 = KeyCode.Alpha2, k2 = KeyCode.E, name = "Plague Rot", cost = 15, cooldown = 3f, color = KS.Hex("8ee06a"),
                        desc = "Instant: the target rots for 2.9x damage over 8 s. Usable while moving." },
                    new ArenaAbility { id = "fear", icon = "shadow", key = "3", k1 = KeyCode.Alpha3, k2 = KeyCode.R, name = "Dread Squeak", cost = 20, cooldown = 22f, color = KS.Hex("d070ff"),
                        desc = "1.0 s cast: the target flees in terror for 4 s. Direct damage breaks it (Plague Rot does not). Tempest is immune." },
                    new ArenaAbility { id = "ward", icon = "ulti", key = "4", k1 = KeyCode.Alpha4, k2 = KeyCode.C, name = "Bone Ward", cost = 25, cooldown = 30f, color = KS.Hex("e8e0ff"),
                        desc = "A shield of bones absorbs 440 damage for 10 s." },
                    new ArenaAbility { id = "burrow", icon = "dash", key = "5", k1 = KeyCode.Alpha5, k2 = KeyCode.LeftShift, name = "Rat Burrow", cost = 10, cooldown = 18f, color = KS.Hex("9c7bff"),
                        desc = "Vanish into the ground and resurface 10 m behind you. Breaks roots and slows." },
                    new ArenaAbility { id = "shadowfury", icon = "shadow", key = "6", k1 = KeyCode.Alpha6, k2 = KeyCode.G, name = "Shadowfury", cost = 25, cooldown = 30f, color = KS.Hex("a46bff"),
                        desc = "Instant, usable while moving: shadow erupts under a visible enemy within 20 m, dealing 0.8x damage and stunning everyone within 3.5 m for 4 s. Tempest is immune." },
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
            // Kullanıcı (6.12): "Gnasher'ın silahı bu olsun" — Meshy Cthulhu esintili arbalet. Blender'da yönlendirildi:
            // orijin kabzada (sağ el), +Z atış yönü, yaylar yatay; kabzadan oka 1.085 birim (eski tüfeğin namlu ağzı ~1.19).
            var xbow = Resources.Load<GameObject>("Props/GnasherCrossbow");
            if (xbow != null)
            {
                var go = Object.Instantiate(xbow, root);
                go.name = "arbalet";
                go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one * 0.8f;
                Models.ApplyTextures(go, "GnasherCrossbow");
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                muzzle = KS.Node("namluAgzi", root, new Vector3(0, 0.05f, 0.88f));
                return;
            }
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
            if (!AutoAttackOn || attackTimer > 0f || castingSpell || (IsHunter && d < HunterMinRange)) return;
            if (Vector3.Angle(transform.forward.Flat(), (t.Pos - unit.Pos).Flat()) > 35f) return;
            attackTimer = unit.attackCooldown;
            MarkCombat();
            // Arena177: kritik zarı atışta atılır — kritikse kendi Mixamo klibi (Hunter: ağır tüfek atışı, Warlock: iki elli büyü savurma)
            int cr = Random.value < unit.critChance ? 1 : 0;
            if (IsHunter) FireShot(t, 1f, "auto", KS.Hex("ffd27a"), crit: cr);
            else ShadowShard(t, cr);
        }

        Vector3 MuzzlePos => muzzle != null ? muzzle.position : unit.Pos + Vector3.up * unit.hpBarHeight * 0.6f + transform.forward * 0.8f;
        Vector3 HandPos => unit.rig != null && unit.rig.weapon != null ? unit.rig.weapon.position + Vector3.up * 0.4f : unit.Pos + Vector3.up * 1.6f;

        void FireShot(Unit t, float mult, string tag, Color col, float speed = 70f, int crit = -1, string clip = null)
        {
            // Kritik atış / Powder Shot kendi klipleriyle (Rig.Play: klip yoksa saldırı klibine düşer)
            unit.rig?.Play(crit == 1 ? "crit" : clip ?? "attack", crit == 1 ? 0.9f : clip != null ? 0.8f : 0.55f);
            AudioFX.Play("crit", 0.55f, 0.15f);
            var mp = MuzzlePos;
            MuzzleFlash(mp, col);
            bool xbow = muzzle != null && muzzle.parent != null && muzzle.parent.Find("arbalet") != null;
            if (!xbow)
            {
                Fx.Burst(mp, new Color(1f, 0.75f, 0.35f), 14, 4f, 0.18f, 0.18f, 0f, true, 0.05f);
                Fx.Burst(mp, new Color(0.35f, 0.32f, 0.3f, 0.6f), 10, 1.2f, 0.4f, 0.8f, -0.3f, false, 0.15f);
            }
            ArenaProjectile.Fire(mp, t, speed, col, 0.16f, () =>
            {
                if (t == null || t.Dead) return;
                critRoll = crit;
                Strike(t, mult, true, false, tag);
                Fx.Burst(t.Pos + Vector3.up * t.hpBarHeight * 0.55f, col, 16, 3f, 0.15f, 0.3f, 0f, true, 0.1f);
                var hp = t.Pos + Vector3.up * t.hpBarHeight * 0.55f;
                if (tag == "powder") Vfx("g_CFXR3HitFireBAir", hp, 0.6f, 1.2f);          // JMO ateşli isabet
                else if (tag == "aimed") Vfx("g_CFXR4SwordHitFIRECross", hp, 0.55f, 1.2f);   // nişanlı atış: belirgin çarpı isabet
            }, true);
        }

        void ShadowShard(Unit t, int crit = -1)
        {
            unit.rig?.Play(crit == 1 ? "crit" : "attack2", crit == 1 ? 1.1f : 0.7f);
            var purple = KS.Hex("b77bff");
            ArenaProjectile.Fire(HandPos, t, 26f, purple, 0.3f, () =>
            {
                if (t == null || t.Dead) return;
                critRoll = crit;
                Strike(t, 0.8f, true, false, "auto");
                Fx.Burst(t.Pos + Vector3.up * t.hpBarHeight * 0.55f, purple, 14, 2f, 0.2f, 0.4f, 0f, true, 0.15f);
            });
        }

        IEnumerator Delayed(float s, System.Action a) { yield return new WaitForSeconds(s); a?.Invoke(); }

        /// <summary>Gerçek ateş hissi: namlu alevi (yıldız + ışık çakması), barut dumanı, tüfekte geri tepme, oyuncuda hafif sarsıntı.</summary>
        void MuzzleFlash(Vector3 mp, Color tint)
        {
            unit.rig?.GetComponent<RifleGrip>()?.Kick(1f);
            var dir = muzzle != null ? muzzle.forward : transform.forward;
            // Arbalet (6.12): barut alevi/dumanı yok — kiriş şaklaması: uçta kısa camgöbeği kıvılcım
            if (muzzle != null && muzzle.parent != null && muzzle.parent.Find("arbalet") != null)
            {
                Fx.Burst(mp, Color.Lerp(tint, KS.Hex("7fffe0"), 0.6f), 10, 2.2f, 0.12f, 0.16f, 0f, true, 0.04f);
                if (isPlayer) CameraRig.I?.Shake(0.025f, 0.05f);
                return;
            }
            var fl = new GameObject("namluAlevi").transform;
            fl.position = mp; fl.rotation = Quaternion.LookRotation(dir);
            var hot = Mat.FxAdd(new Color(1f, 0.85f, 0.45f, 1f));
            KS.Part(fl, MeshGen.Cone(6, 0.11f, 0.55f), hot, Vector3.forward * 0.25f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            KS.Part(fl, KS.Sphere, Mat.FxAdd(new Color(1f, 0.95f, 0.75f, 1f)), Vector3.zero, Vector3.one * 0.22f, shadows: false);
            for (int i = 0; i < 4; i++)
                KS.Part(fl, MeshGen.Cone(4, 0.04f, 0.32f), hot, Vector3.zero, Vector3.one, new Vector3(0, 0, i * 90f) + new Vector3(90f - 60f, 0, 0), shadows: false);
            var l = fl.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.75f, 0.4f); l.range = 6f; l.intensity = 5f; l.shadows = LightShadows.None;
            fl.localScale = Vector3.one * Random.Range(0.9f, 1.15f);
            fl.Rotate(0, 0, Random.Range(0f, 90f), Space.Self);
            Destroy(fl.gameObject, 0.06f);
            PackFx.SpawnTinted("smoke", mp + dir * 0.2f, 0.35f, 1.4f, new Color(0.55f, 0.52f, 0.48f), null, 0.3f, 0.45f);
            if (isPlayer) CameraRig.I?.Shake(0.04f, 0.06f);
        }

        // ================================================================== Büyü süresi (cast bar)
        public bool castingSpell; string castLabel;
        /// <summary>Sabit dururken süre dolunca büyü çıkar. Hareket, sersemletme, korku, Ay Tozu keser (WoW).</summary>
        IEnumerator CastTime(string name, float dur, Unit t, string anim, System.Action done)
        {
            // WoW Mind-numbing Poison: Rogue'un Moonshade Venom'u üzerindeyken büyü süresi %25 uzar
            // (bot143: Warlock–Rogue 2:0/1:2/%64 — Rogue büyücüye karşı baskı kuramıyordu)
            if (poisonT > 0f) dur *= 1.25f;
            castingSpell = true; castLabel = name;
            if (ArenaBot.Enabled && IsHunter) ArenaBot.Ext($"CAST {champ} {name} d={(t != null ? KS.FlatDist(unit.Pos, t.Pos) : 0f):0.0} res={resource:0}");
            unit.BeginCast(name, dur, true);
            if (anim == "Cast") unit.rig?.Play("cast", dur + 0.2f); else unit.rig?.Play(anim, dur + 0.2f);
            var glow = Fx.Loop(unit.rig != null && unit.rig.weapon != null ? unit.rig.weapon : transform, Vector3.up * 0.4f, IsWarlock ? KS.Hex("b77bff") : KS.Hex("ffe08a"), 30, 0.4f, 0.15f, 0.5f, -0.2f, 0.2f, true);
            float time = 0f; bool ok = true;
            while (time < dur)
            {
                time += Time.deltaTime;
                if (unit.Dead || unit.stunTime > 0f || fearT > 0f || unit.castInterrupted || wantDir.sqrMagnitude > 0.01f || moveTarget.HasValue || jumpT >= 0f || t == null || t.Dead)
                { ok = false; break; }
                if (t != null) unit.Face(t.Pos - unit.Pos, Time.deltaTime, 10f);
                yield return null;
            }
            unit.EndCast(); castingSpell = false;
            if (glow) { glow.Stop(); Destroy(glow.gameObject, 1f); }
            if (!ok)
            {
                if (ArenaBot.Enabled) ArenaBot.Ext($"CASTFAIL {champ} {name} t={time:0.0}/{dur:0.0} stun={unit.stunTime > 0f} fear={fearT > 0f} intr={unit.castInterrupted} wd={wantDir.sqrMagnitude > 0.01f} mt={moveTarget.HasValue} dead={(t == null || t.Dead)} brain={(brain != null ? brain.state : "-")}");
                if (!unit.Dead) FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "Interrupted", new Color(1f, 0.55f, 0.4f), 0.85f);
                if (unit.rig != null) unit.rig.action = "";
                yield break;
            }
            bool los = t != null && (match == null || match.layout == null || !match.layout.LineBlocked(unit.Pos, t.Pos));
            if (!los) { Deny("Target not in line of sight"); yield break; }
            // Büyü toplandı → fırlatma hareketi (Mixamo "Casting Spell" sonu): mermi el öne savrulunca çıkar
            bool area = name == "Dread Squeak";
            if (IsWarlock && unit.rig != null && unit.rig.PlayState(area ? "Area" : "Throw", 0.08f))
            {
                lockT = Mathf.Max(lockT, area ? 0.55f : 0.45f);
                var hand = HandPos;
                Fx.Burst(hand, KS.Hex("b77bff"), 16, 1.2f, 0.2f, 0.4f, 0f, true, 0.15f);
                yield return new WaitForSeconds(area ? 0.47f : 0.36f);
                if (unit.Dead || t == null || t.Dead) yield break;
            }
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
                    if (lockLoad)   // 4.12: Lock and Load — anlık atış
                    {
                        lockLoad = false; unit.FaceInstant(t.Pos - unit.Pos);
                        unit.rig?.Play("attack", 0.45f);
                        FireShot(t, 2.45f, "aimed", KS.Hex("fff0a0"), 95f); CameraRig.I?.Shake(0.08f, 0.1f);
                        return true;
                    }
                    StartCoroutine(CastTime("Aimed Shot", 1.4f, t, "aimed", () => { FireShot(t, 2.45f, "aimed", KS.Hex("fff0a0"), 95f); CameraRig.I?.Shake(0.08f, 0.1f); }));
                    return true;
                }
                case "powder":
                {
                    var t = SpellTarget(HunterRange); if (t == null) return false;
                    if (KS.FlatDist(unit.Pos, t.Pos) < HunterMinRange) { Deny("Too close"); return false; }
                    Pay(a); MarkCombat(); unit.FaceInstant(t.Pos - unit.Pos);
                    FireShot(t, 1.3f, "powder", KS.Hex("ff9a3c"), 80f, clip: "powder");   // Arena177: Mixamo "Fire Rifle While Crouched"
                    // 4.12: Concussive Shot çubuktan kalktı → sersemletici yavaşlatma Powder Shot'ta (isabet anına yakın)
                    { var pf = t.GetComponent<ArenaFighter>(); var pt = t;
                      StartCoroutine(Delayed(0.25f, () => { if (pf != null && pt != null && !pt.Dead && !pf.SlowImmune && pf.tempestT <= 0f) { pf.slowPct = pf.slowT > 0f ? Mathf.Max(pf.slowPct, 0.4f) : 0.4f; pf.slowT = Mathf.Max(pf.slowT, 3f); } })); }   // bot132: Hunter tüm eşleşmelerde önde, Powder raunt başına ~800 → 1.4x/4 sn → 1.3x/5 sn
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
                        Vfx("g_CFXRImpactGlowingHDRBlue", t.Pos + Vector3.up * 1.2f, 0.6f, 1.2f);
                    }, true);
                    return true;
                }
                case "net":
                {
                    var t = SpellTarget(18f); if (t == null) return false;
                    Pay(a); MarkCombat(); unit.FaceInstant(t.Pos - unit.Pos);
                    unit.rig?.Play("instant", 0.7f);   // anlık büyü: Spell Cast
                    var tf = t.GetComponent<ArenaFighter>();
                    ArenaProjectile.Fire(HandPos, t, 30f, KS.Hex("8fe8ff"), 0.35f, () =>
                    {
                        if (tf == null || tf.unit.Dead) return;
                        if (tf.tempestT > 0f) { FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.2f), "Immune", Color.white, 0.8f); return; }
                        tf.MarkCC("net"); tf.Root(2.5f);
                        if (tf.rootT > 0.05f) GrantLockLoad();   // 4.12: Lock and Load   // bot131: Warrior–Hunter 1:4 → kök 3→2.5 sn, bekleme 18→22 sn
                        Vfx("a_snowhit", t.Pos + Vector3.up * 1f, 0.7f, 1.4f);   // Hovl buz isabeti
                    });
                    return true;
                }
                case "disengage": Pay(a); StartCoroutine(DoLeapBack(10f, KS.Hex("c9e86b"))); return true;
                case "trap":
                {
                    Pay(a);
                    unit.rig?.Play("interact", 0.5f);
                    ArenaTrap.Drop(unit.Pos, this);
                    return true;
                }
                case "flare":
                {
                    var c = target != null && !target.Dead && KS.FlatDist(unit.Pos, target.Pos) < 30f ? target.Pos : unit.Pos;
                    Pay(a); unit.rig?.Play("instant", 0.6f);
                    StartCoroutine(DoFlare(c));
                    return true;
                }
                // ---------------- Warlock
                case "bolt":
                {
                    var t = SpellTarget(WarlockRange); if (t == null) return false;
                    Pay(a); MarkCombat();
                    if (nightfall)   // 4.12: Nightfall — anlık Shadow Bolt
                    {
                        nightfall = false; unit.FaceInstant(t.Pos - unit.Pos);
                        unit.rig?.Play("instant", 0.6f);
                        var tt = t;
                        StartCoroutine(Delayed(0.3f, () => { if (tt != null && !tt.Dead && !unit.Dead) ShadowBolt(tt, 2.6f); }));
                        return true;
                    }
                    StartCoroutine(CastTime("Shadow Bolt", 1.7f, t, "Cast", () => ShadowBolt(t, 2.6f)));
                    return true;
                }
                case "rot":
                {
                    var t = SpellTarget(WarlockRange); if (t == null) return false;
                    Pay(a); MarkCombat(); unit.FaceInstant(t.Pos - unit.Pos);
                    unit.rig?.Play("instant", 0.7f);   // anlık büyü: Spell Cast (klip yoksa Cast)
                    var tf = t.GetComponent<ArenaFighter>();
                    var g = KS.Hex("8ee06a");
                    StartCoroutine(Delayed(0.4f, () =>   // el öne savrulunca (Mixamo 1H Magic Attack)
                    {
                        if (t == null || t.Dead || unit.Dead) return;
                        ArenaProjectile.Fire(HandPos, t, 22f, g, 0.25f, () =>
                        {
                            if (tf == null || tf.unit.Dead) return;
                            tf.ApplyRot(unit, unit.damage * 2.9f / 8f, 8f);
                            Fx.Burst(t.Pos + Vector3.up * 1f, g, 24, 1.6f, 0.3f, 0.8f, -0.2f);
                            Vfx("a_greenhit", t.Pos + Vector3.up * 1f, 0.6f, 1.3f);   // Hovl zehir isabeti
                        });
                    }));
                    return true;
                }
                case "fear":
                {
                    var t = SpellTarget(20f); if (t == null) return false;
                    Pay(a); MarkCombat();
                    var tf = t.GetComponent<ArenaFighter>();
                    StartCoroutine(CastTime("Dread Squeak", 1.0f, t, "Cast", () =>
                    {
                        if (tf == null || tf.unit.Dead) return;
                        if (tf.tempestT > 0f) { FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.2f), "Immune", Color.white, 0.8f); return; }
                        tf.MarkCC("fear"); tf.Fear(unit.Pos, 4f);
                        Vfx("g_Debuff", t.Pos, 0.6f, 1.8f);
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
                    unit.absorb = 440f; wardT = 10f;
                    unit.rig?.Play("instant", 0.9f);
                    ShowWardBubble();
                    var w = KS.Hex("e8e0ff");
                    Fx.Shockwave(unit.Pos, w, 2.2f, 0.4f);
                    Fx.Burst(unit.Pos + Vector3.up * 1.4f, w, 40, 2f, 0.3f, 0.8f, -0.3f, true, 0.6f);
                    FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "Bone Ward", w, 1f);
                    AudioFX.Play("magic", 0.6f, 0);
                    return true;
                }
                case "burrow": Pay(a); StartCoroutine(DoLeapBack(10f, KS.Hex("9c7bff"), true)); return true;
                case "shadowfury":
                {
                    var t = SpellTarget(20f); if (t == null) return false;
                    if (t.GetComponent<ArenaFighter>() is ArenaFighter tf0 && tf0.tempestT > 0f) { Deny("Immune (Tempest)"); return false; }
                    Pay(a); MarkCombat(); unit.FaceInstant(t.Pos - unit.Pos);
                    unit.rig?.Play("instant", 0.7f);
                    StartCoroutine(DoShadowfury(t.Pos));
                    return true;
                }
            }
            return false;
        }

        /// <summary>Shadowfury (WoW): hedefin ayağının altında gölge patlaması; 3.5 m içindeki herkes 4 sn sersemler (DR'lı).</summary>
        IEnumerator DoShadowfury(Vector3 at)
        {
            var pu = KS.Hex("a46bff");
            const float R = 3.5f;
            // Kısa uyarı halkası (kaçılamayacak kadar kısa ama görünsün)
            Fx.Shockwave(at, new Color(0.35f, 0.15f, 0.6f), R, 0.25f);
            yield return new WaitForSeconds(0.25f);
            if (unit.Dead) yield break;
            Fx.Shockwave(at, pu, R * 1.1f, 0.4f);
            Fx.Pillar(at, pu, 3.5f, 0.6f, 0.9f);
            Fx.Burst(at + Vector3.up * 0.6f, pu, 60, 3.2f, 0.35f, 0.9f, 0.4f, true, 0.7f);
            Fx.Burst(at + Vector3.up * 0.3f, new Color(0.08f, 0.02f, 0.15f, 0.9f), 30, 2.4f, 0.5f, 1f, 0.2f, false, 0.6f);
            Vfx("g_Debuff", at, 0.9f, 1.6f);
            AudioFX.Play("magic", 0.8f, 0.05f);
            AudioFX.Play("roar", 0.35f, 0.4f);
            foreach (var f in All.ToArray())
            {
                if (f == null || f == this || f.unit.Dead || f.unit.team == unit.team) continue;
                if (KS.FlatDist(f.unit.Pos, at) > R + f.unit.radius) continue;
                if (f.tempestT > 0f) { FloatingText.Show(f.unit.Pos + Vector3.up * (f.unit.hpBarHeight + 0.2f), "Immune", Color.white, 0.8f); continue; }
                f.unit.TakeDamage(unit.damage * 0.8f, unit);
                if (f.unit.Dead) continue;
                f.MarkCC("shadowfury");
                f.unit.Stun(StunDur);
                if (f.unit.stealthed) f.BreakStealth(true);
            }
            // Arena ortağı / Brute gibi başka düşman birimleri de sersemler
            foreach (var u in Unit.All.ToArray())
            {
                if (u == null || u.Dead || u.team == unit.team || u.GetComponent<ArenaFighter>() != null) continue;
                if (KS.FlatDist(u.Pos, at) > R + u.radius) continue;
                u.TakeDamage(unit.damage * 0.8f, unit); if (!u.Dead) u.Stun(StunDur);
            }
            if (ArenaBot.Enabled && botFuryShots++ < 2) ArenaBot.RequestShot("shadowfury_" + champ, 0.15f);
        }
        static int botFuryShots;

        void ShadowBolt(Unit t, float mult)
        {
            var purple = KS.Hex("a050ff");
            ArenaProjectile.Fire(HandPos, t, 24f, purple, 0.45f, () =>
            {
                if (t == null || t.Dead) return;
                Strike(t, mult, true, false, "bolt");
                Fx.Burst(t.Pos + Vector3.up * t.hpBarHeight * 0.55f, purple, 40, 3f, 0.3f, 0.6f, 0f, true, 0.3f);
                Fx.Shockwave(t.Pos, purple, 1.8f, 0.3f);
                Vfx("a_electro", t.Pos + Vector3.up * t.hpBarHeight * 0.55f, 0.6f, 1.2f, null, purple);   // Hovl yıldırım isabeti, mor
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
            Vfx("g_CFXR2SoulsEscape", t.Pos + Vector3.up * 1f, 0.6f, 2.5f);   // ruh çekme
            float time = 0f, tick = 0.5f;
            while (time < 3f)
            {
                time += Time.deltaTime; tick -= Time.deltaTime;
                if (unit.Dead || unit.stunTime > 0f || fearT > 0f || unit.castInterrupted || wantDir.sqrMagnitude > 0.01f || jumpT >= 0f || t == null || t.Dead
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
                    unit.hp = Mathf.Min(unit.maxHp, unit.hp + got * HealMul);
                    FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.1f), "+" + Mathf.RoundToInt(got * HealMul), new Color(0.4f, 1f, 0.5f), 0.8f);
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
            Vfx("g_Sparksflashingyellow", at + Vector3.up * 7f, 0.8f, 2.5f);
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = gold; l.range = 16f; l.intensity = 4f; l.shadows = LightShadows.None;
            KS.Part(go.transform, KS.Sphere, Mat.FxAdd(new Color(1f, 0.85f, 0.4f, 0.95f)), Vector3.zero, Vector3.one * 0.6f, shadows: false);
            Fx.Loop(go.transform, Vector3.zero, gold, 40, 0.8f, 0.2f, 1.2f, 0.6f, 0.3f, true);
            KS.Part(go.transform, MeshGen.Ring(9.6f, 10f, 64), Mat.FxAdd(new Color(1f, 0.8f, 0.35f, 0.5f)), new Vector3(0, -6.9f, 0), Vector3.one, Vector3.zero, shadows: false);
            AudioFX.Play("magic", 0.6f, 0.2f);
            float time = 0f;
            while (time < 5f)
            {
                time += Time.deltaTime;
                foreach (var f in All.ToArray())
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
                Vfx("poof", from, 0.7f, 1.5f);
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
        public void Root(float dur, bool dr = true)
        {
            if (tempestT > 0f || unit.Dead) return;
            if (dr) { dur = Diminish(DrRoot, dur); if (dur <= 0f) return; }   // Arena163: kök DR'ı
            rootT = dur;
            if (!isPlayer) FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "Frozen", KS.Hex("8fe8ff"), 1f);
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
            // Kullanıcı (5.12): ayak altındaki parlak buz diski kaldırıldı (karakter halkanın ortasında duruyor gibiydi);
            // durum artık ayaktaki küçük WoW simgesiyle gösteriliyor (UpdateFeetIcon)
            while (rootT > 0f && !unit.Dead) yield return null;
            Fx.Burst(unit.Pos + Vector3.up * 0.4f, KS.Hex("8fe8ff"), 20, 2.5f, 0.25f, 0.5f, -0.3f, true, 0.6f);
            Destroy(t.gameObject);
        }

        /// <summary>
        /// Kullanıcı (5.12): "yavaşlaması ayağında bir simgeyle olsun, WoW tarzı". Kontrol/yavaşlatma etkisi varken
        /// ayakların önünde kameraya dönük küçük kare simge (altın kenarlı, kırmızı çerçeveli debuff): sersem › korku ›
        /// donma › kör › yavaşlama sırasıyla en önemlisi. Simge dosyası buff satırıyla aynı (Resources/Arena/Icons/debuff_*).
        /// </summary>
        SpriteRenderer feetIcon, feetFrame; string feetKey;
        void UpdateFeetIcon()
        {
            string file = null, fb = null; Color col = Color.white;
            if (!unit.Dead)
            {
                if (unit.stunTime > 0f) { file = "debuff_stun"; fb = "light"; col = KS.Hex("fff07a"); }
                else if (fearT > 0f) { file = "debuff_fear"; fb = "shadow"; col = KS.Hex("d070ff"); }
                else if (rootT > 0f) { file = "debuff_frozen"; fb = "spin"; col = KS.Hex("8fe8ff"); }
                else if (dustT > 0f) { file = "ab_dust"; fb = "shadow"; col = KS.Hex("cfe8ff"); }
                else if (slowT > 0f && !SlowImmune) { file = "debuff_slow"; fb = "spin"; col = KS.Hex("9ad0ff"); }
            }
            if (file == null || (unit.stealthed && !isPlayer))
            {
                if (feetIcon != null && feetIcon.gameObject.activeSelf) feetIcon.transform.parent.gameObject.SetActive(false);
                return;
            }
            if (feetIcon == null)
            {
                var root = new GameObject("ayakSimgesi").transform;
                root.SetParent(transform, false);
                feetFrame = new GameObject("cerceve").AddComponent<SpriteRenderer>();
                feetFrame.transform.SetParent(root, false);
                feetFrame.sprite = UISkin.Square; feetFrame.color = new Color(0.8f, 0.05f, 0.05f, 0.95f);
                feetFrame.sortingOrder = 10;
                feetIcon = new GameObject("simge").AddComponent<SpriteRenderer>();
                feetIcon.transform.SetParent(root, false);
                feetIcon.sortingOrder = 11;
                feetIcon.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            }
            var r = feetIcon.transform.parent;
            if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
            if (feetKey != file) { feetIcon.sprite = ArenaBuffRow.Icon(file, fb, col); feetKey = file; }
            // Boyut: ~0.5 m kare (sprite piksel boyundan bağımsız), çerçeve biraz büyük
            float size = 0.5f;
            void Fit(SpriteRenderer sr, float s)
            {
                if (sr.sprite == null) return;
                var b = sr.sprite.bounds.size;
                sr.transform.localScale = new Vector3(s / Mathf.Max(0.0001f, b.x), s / Mathf.Max(0.0001f, b.y), 1f);
            }
            Fit(feetIcon, size); Fit(feetFrame, size * 1.12f);
            // Ayakların önünde, kameraya dönük; son 1 sn yanıp söner
            var cam = Camera.main;
            var toCam = cam != null ? (cam.transform.position - unit.Pos).Flat().normalized : Vector3.back;
            r.position = unit.Pos + toCam * (unit.radius + 0.35f) + Vector3.up * 0.32f;
            if (cam != null) r.rotation = Quaternion.LookRotation(r.position - cam.transform.position, Vector3.up);
            float left = unit.stunTime > 0f ? unit.stunTime : fearT > 0f ? fearT : rootT > 0f ? rootT : dustT > 0f ? dustT : slowT;
            float a = left < 1f ? 0.45f + 0.55f * Mathf.Abs(Mathf.Cos(Time.time * 8f)) : 1f;
            feetIcon.color = new Color(1f, 1f, 1f, a);
        }

        /// <summary>
        /// Büyü efekti (kullanıcı 5.12): Hovl Magic Effects / JMO Cartoon FX paket efekti, küçük ve kısa — karmaşık görünmesin.
        /// Paket yoksa sessizce atlanır (mevcut basit efekt zaten oynuyor). tint: parçacıklar o renge boyanır.
        /// </summary>
        public static void Vfx(string key, Vector3 pos, float scale, float life = 1.5f, Quaternion? rot = null, Color? tint = null)
        {
            GameObject g = tint.HasValue ? PackFx.SpawnTinted(key, pos, scale, life, tint.Value) : PackFx.SpawnRot(key, pos, rot ?? Quaternion.identity, scale, life);
            if (g != null && tint.HasValue && rot.HasValue) g.transform.rotation = rot.Value;
        }

        // ================================================================== Savaş sesleri (kullanıcı 3.12: WoW tarzı, abartısız)
        /// <summary>Sınıfa göre ses perdesi: Aldric derin, kedi tiz, fareler daha tiz.</summary>
        float VoicePitch => IsWarrior ? 0.84f : IsRogue ? 1.22f : IsHunter ? 1.32f : 1.12f;
        float voiceNext;
        /// <summary>Ses (inilti/efor/bağırış/ölüm): sınıf perdesiyle, sık tekrar etmez (WoW: her darbede bağırmaz).</summary>
        public void Voice(string kind, float vol, float minGap = 1.6f)
        {
            if (Time.time < voiceNext && kind != "death") return;
            voiceNext = Time.time + minGap;
            ArenaSfx.Play("v_" + kind, unit.Pos, vol, VoicePitch, 0.04f);
        }
        void OnHurtSound(float dmg)
        {
            if (unit.Dead || dmg <= 0f) return;
            bool big = dmg > unit.maxHp * 0.06f;
            if (Random.value < (big ? 0.7f : 0.22f)) Voice("hurt", big ? 0.55f : 0.4f, 1.8f);
        }
        void OnDodgeSound()
        {
            // Savuşturma/kaçınma: yakın dövüşçüye karşı metal çarpışması, değilse kısa savrulma
            ArenaSfx.Play(foe != null && !foe.IsRanged ? "clash" : "swing_light", unit.Pos, 0.42f, 1f, 0.08f);
        }

        // ================================================================== Sakin mod: silahla oyalanma
        /// <summary>
        /// Kullanıcı (5.12): "Mixamo'dan silahı elinde çevirme, omzuna takma gibi hareketler — savaşta değil, sakin moddayken".
        /// Savaş dışı, silah kınında, kıpırdamadan ~9-15 sn durunca: Aldric kılıcı çeker, Mixamo "Great Sword Admiring Idle"
        /// ya da "Strike A Pose" oynar, geri takar. Kedi (Mixamo'da çevirme klibi yok): hançerleri çeker, iki elde ters yönde
        /// takla attırır (kodla, kabzanın etrafında), geri takar. Hareket/savaş/hedef yaklaşınca anında kesilir.
        /// </summary>
        float fidgetIdleT, fidgetNext = 8f;
        bool fidgeting; Coroutine fidgetCo;
        Transform twirlW, twirlO; Quaternion twirlW0, twirlO0;
        void UpdateFidget(float dt)
        {
            var rig = unit.rig;
            if (rig == null || rig.weapon == null || rig.backSocket == null || !(IsWarrior || IsRogue)) return;
            bool foeNear = match != null && match.FightOn && foe != null && !foe.unit.Dead && CanSee(foe.unit) && KS.FlatDist(unit.Pos, foe.unit.Pos) < 14f;
            bool calm = !unit.Dead && !InCombat && !unit.stealthed && !inspecting && lockT <= 0f && unit.stunTime <= 0f && fearT <= 0f
                && rig.animSpeed01 < 0.2f && !rig.Busy && !castingSpell && !foeNear && !Airborne
                && match != null && (match.phase == ArenaMatch.Phase.Prep || match.phase == ArenaMatch.Phase.Fight);
            if (fidgeting) { if (!calm) StopFidget(); return; }
            if (!calm || !rig.sheathed) { fidgetIdleT = 0f; return; }
            fidgetIdleT += dt;
            if (fidgetIdleT >= fidgetNext) { fidgetIdleT = 0f; fidgetNext = Random.Range(9f, 15f); fidgetCo = StartCoroutine(Fidget()); }
        }
        /// <summary>Bot/test: oyalanmayı hemen başlat.</summary>
        public void ForceFidget() { if (!fidgeting && unit.rig != null && unit.rig.weapon != null && unit.rig.backSocket != null) { if (!unit.rig.sheathed) unit.rig.SetSheathed(true, true); fidgetCo = StartCoroutine(Fidget()); } }
        void StopFidget()
        {
            if (fidgetCo != null) { StopCoroutine(fidgetCo); fidgetCo = null; }
            RestoreTwirl();
            fidgeting = false;
            var rig = unit.rig;
            if (rig != null && !unit.Dead && rig.animSpeed01 < 0.3f && rig.action == "") rig.PlayState("Idle", 0.2f);
        }
        void RestoreTwirl()
        {
            var fgT = unit.rig != null ? unit.rig.GetComponent<WeaponFingerGrip>() : null; if (fgT != null) fgT.suspendAlign = false;
            if (twirlW != null) twirlW.localRotation = twirlW0;
            if (twirlO != null) twirlO.localRotation = twirlO0;
            twirlW = twirlO = null;
        }
        IEnumerator Fidget()
        {
            fidgeting = true;
            var rig = unit.rig;
            rig.SetSheathed(false);
            yield return new WaitForSeconds(0.9f);
            if (IsWarrior)
            {
                string st = Random.value < 0.55f ? "FidgetAdmire" : "FidgetPose";
                if (rig.PlayState(st, 0.3f)) yield return new WaitForSeconds(Mathf.Max(1f, rig.StateClipLength(st) * 0.94f));
                else yield return new WaitForSeconds(1.2f);
            }
            else
            {
                for (int k = 0; k < 2; k++) { yield return Twirl(rig); yield return new WaitForSeconds(0.45f); }
            }
            yield return new WaitForSeconds(0.3f);
            fidgetCo = null;
            fidgeting = false;
            rig.SetSheathed(true);
        }
        IEnumerator Twirl(Rig rig)
        {
            var fgT = rig.GetComponent<WeaponFingerGrip>(); if (fgT != null) fgT.suspendAlign = true;
            twirlW = rig.weapon; twirlO = rig.offhand;
            twirlW0 = twirlW.localRotation; twirlO0 = twirlO != null ? twirlO.localRotation : Quaternion.identity;
            const float D = 0.7f, Lag = 0.12f;
            for (float t = 0f; t < D + Lag + 0.02f; t += Time.deltaTime)
            {
                // Kabzanın etrafında 2 tam takla (bıçak ekseni up; dönüş ekseni yana); sol el biraz geriden, ters yöne
                float a = KS.EaseInOut(Mathf.Clamp01(t / D)) * 720f;
                float b = KS.EaseInOut(Mathf.Clamp01((t - Lag) / D)) * -720f;
                if (twirlW != null) twirlW.localRotation = twirlW0 * Quaternion.AngleAxis(a, Vector3.right);
                if (twirlO != null) twirlO.localRotation = twirlO0 * Quaternion.AngleAxis(b, Vector3.right);
                yield return null;
            }
            RestoreTwirl();
        }

        public void Fear(Vector3 from, float dur)
        {
            if (tempestT > 0f || unit.Dead) return;
            dur = Diminish(DrFear, dur); if (dur <= 0f) return;   // Arena163: korku DR'ı
            fearT = dur; fearFrom = from; fearSafeT = 0.4f;
            if (unit.stealthed) BreakStealth(false);
            target = null; moveTarget = null;
            FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "Feared", KS.Hex("d070ff"), 1.1f);
            Fx.Burst(unit.Pos + Vector3.up * (unit.hpBarHeight * 0.8f), KS.Hex("8040c0"), 30, 1.5f, 0.35f, 1f, -0.3f, false, 0.6f);
        }

        float rotT, rotDps, rotTick; Unit rotSrc;
        public float RotLeft => rotT;
        /// <summary>Kick/Pummel kilidi: döküm süreli büyüler ve nişanlı atış 4 sn kullanılamaz (anlık yetenekler serbest).</summary>
        public float silenceT;
        public const float SilenceDur = 4f;
        public static bool Silenceable(string id) => id == "bolt" || id == "fear" || id == "siphon" || id == "rot" || id == "aimed";
        public void ApplyRot(Unit src, float dps, float dur) { rotSrc = src; rotDps = dps; rotT = dur; if (rotTick <= 0f) rotTick = 1f; }
        public static bool DotTick;

        // ---- Bone Ward kalkanı: karakterin etrafında saydam kemik-mor küre (WoW Shadow Ward/PW:Shield gibi),
        //      dönen rün halkaları; kalkan emdikçe solar, bitince kırılma efektiyle kaybolur
        Transform wardBubble; Material wardMat, wardRingMat; float wardShown;
        void ShowWardBubble()
        {
            if (wardBubble == null)
            {
                float r = Mathf.Max(1.1f, unit.hpBarHeight * 0.45f);
                wardBubble = KS.Node("BoneWard", transform, Vector3.up * r * 0.95f);
                // bot113: düz saydam küre ekranda yassı mor disk gibiydi → kameraya dönük "baloncuk" (kenarı parlak, ortası saydam,
                // sol üstte cam parıltısı): her açıdan WoW Power Word: Shield gibi küre görünür
                wardMat = Mat.FxAdd(new Color(0.75f, 0.6f, 1f, 0.9f), BubbleTex());
                KS.Part(wardBubble, KS.Quad, wardMat, Vector3.zero, Vector3.one * r * 2.1f, shadows: false);
                wardRingMat = Mat.FxAdd(new Color(0.95f, 0.88f, 1f, 0.8f));
                // Arena42 bot: üç halka + paket "shield" efekti ikinci, iç içe bir küre gibi görünüyordu → tek küre
            }
            wardBubble.gameObject.SetActive(true);
            wardShown = 1f;
            ArenaBot.RequestShot("boneward_" + (isPlayer ? "oyuncu" : "rakip"));
            if (ArenaBot.Enabled) StartCoroutine(WardDiag());
            Fx.Burst(unit.Pos + Vector3.up * 1.2f, KS.Hex("cdb8ff"), 24, 2f, 0.25f, 0.5f, -0.2f, true, 0.4f);
        }
        System.Collections.IEnumerator WardDiag()
        {
            yield return new WaitForSeconds(0.25f);
            if (wardBubble == null) yield break;
            var r = wardBubble.GetComponentInChildren<MeshRenderer>(true);
            var cam = Camera.main;
            ArenaBot.Ext($"WARD {champ} active={wardBubble.gameObject.activeInHierarchy} absorb={unit.absorb:0} r={(r != null ? r.enabled.ToString() : "null")} vis={(r != null && r.isVisible)} layer={(r != null ? r.gameObject.layer : -1)} " +
                $"camMask={(cam != null ? (cam.cullingMask & (1 << (r != null ? r.gameObject.layer : 0))) != 0 : false)} b={(r != null ? r.bounds.size.ToString() : "-")} sh={(r != null && r.sharedMaterial != null ? r.sharedMaterial.shader.name : "-")} " +
                $"tint={(wardMat != null && wardMat.HasProperty("_TintColor") ? wardMat.GetColor("_TintColor").ToString() : "-")} tex={(wardMat != null && wardMat.mainTexture != null ? wardMat.mainTexture.name : "-")} shadow={(r != null ? r.shadowCastingMode.ToString() : "-")}");
        }
        static Texture2D bubbleTex;
        static Texture2D BubbleTex()
        {
            if (bubbleTex != null) return bubbleTex;
            const int N = 256;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "wardBubble" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, rr = Mathf.Sqrt(u * u + v * v);
                    float a = 0f;
                    if (rr < 1f)
                    {
                        // Not: Mathf.SmoothStep(a,b,t) GLSL smoothstep DEĞİL (a..b arası değer döndürür) → kendi eğrimiz
                        float edge = Mathf.Clamp01((rr - 0.93f) / 0.07f); edge = edge * edge * (3f - 2f * edge);
                        float rim = Mathf.Pow(rr, 5f) * (1f - edge);                                       // kenar (fresnel benzeri)
                        float body = 0.07f + 0.05f * Mathf.Sin(rr * 18f) * rr;                            // hafif iç dalga
                        float hx = u + 0.38f, hy = v - 0.42f;
                        float spot = Mathf.Clamp01(1f - Mathf.Sqrt(hx * hx * 1.6f + hy * hy * 3.2f) / 0.34f); // cam parıltısı
                        a = Mathf.Clamp01(rim * 1.25f + body + spot * spot * 0.8f);
                    }
                    byte b8 = (byte)(a * 255f);
                    px[y * N + x] = new Color32(b8, b8, b8, b8);
                }
            t.SetPixels32(px); t.Apply(false, true);
            return bubbleTex = t;
        }
        void UpdateWardBubble(float dt)
        {
            if (wardBubble == null) return;
            bool on = unit.absorb > 0f && !unit.Dead && !(unit.stealthed && !isPlayer);
            if (!on)
            {
                if (wardBubble.gameObject.activeSelf)
                {
                    wardBubble.gameObject.SetActive(false);
                    if (!unit.Dead) { Fx.Burst(unit.Pos + Vector3.up * 1.4f, KS.Hex("e8e0ff"), 30, 3f, 0.25f, 0.6f, -0.2f, true, 0.4f); AudioFX.Play("crit", 0.4f, 0.2f); }
                }
                return;
            }
            float frac = Mathf.Clamp01(unit.absorb / 440f);
            wardShown = Mathf.MoveTowards(wardShown, frac, dt * 2f);
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 4f);
            if (wardMat) { var wc = new Color(0.78f, 0.62f, 1f, (0.45f + 0.5f * wardShown) * pulse); wardMat.color = wc; wardMat.SetColor("_TintColor", wc * 0.5f); wardMat.SetColor("_BaseColor", wc); }
            if (wardRingMat) wardRingMat.color = new Color(0.95f, 0.88f, 1f, 0.25f + 0.55f * wardShown);
            var wcam = Camera.main;
            if (wcam != null) wardBubble.rotation = Quaternion.LookRotation(wardBubble.position - wcam.transform.position, wcam.transform.up);
        }

        /// <summary>Her kare: kök, korku, Bone Ward, Plague Rot, Brute's Might süresi.</summary>
        void UpdateClassEffects(float dt)
        {
            if (rootT > 0f) rootT -= dt;
            if (silenceT > 0f) silenceT -= dt;
            if (fearSafeT > 0f) fearSafeT -= dt;
            if (fearT > 0f) fearT -= dt;
            if (wardT > 0f) { wardT -= dt; if (wardT <= 0f) unit.absorb = 0f; }
            UpdateWardBubble(dt);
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
                    if (rotSrc != null) { var rf = rotSrc.GetComponent<ArenaFighter>(); if (rf != null) rf.RotTicked(); }   // 4.12: Nightfall
                    Fx.Burst(unit.Pos + Vector3.up * 1.2f, KS.Hex("8ee06a"), 6, 1f, 0.25f, 0.6f, -0.3f);
                }
            }
        }

        /// <summary>WoW seçim halkası: oyuncunun hedefinin altında kırmızı halka (düşman), dönen ince iç halka.</summary>
        Transform selRing; Unit selFor;
        /// <summary>Tıklayınca halka kısa bir an büyüyüp parlar (WoW seçim geri bildirimi).</summary>
        public float selPulse;
        void UpdateSelectionRing()
        {
            if (!isPlayer) return;
            var t = target != null && !target.Dead && CanSee(target) ? target : null;
            if (t == null) { if (selRing) selRing.gameObject.SetActive(false); return; }
            if (selRing == null)
            {
                // WoW seçim dairesi: kalın kırmızı dış halka + yumuşak iç dolgu + ince dönen iç çizgi
                selRing = KS.Node("SecimHalkasi", null, Vector3.zero);
                KS.Part(selRing, MeshGen.Ring(0.86f, 1f, 64), Mat.FxAdd(new Color(1f, 0.2f, 0.15f, 1f)), Vector3.zero, Vector3.one, Vector3.zero, shadows: false);
                KS.Part(selRing, MeshGen.Ring(0.0f, 0.86f, 64), Mat.FxAdd(new Color(0.9f, 0.1f, 0.05f, 0.18f)), Vector3.zero, Vector3.one, Vector3.zero, shadows: false);
                KS.Part(selRing, MeshGen.Ring(0.7f, 0.75f, 64), Mat.FxAdd(new Color(1f, 0.5f, 0.35f, 0.6f)), Vector3.zero, Vector3.one, Vector3.zero, shadows: false);
            }
            if (selFor != t) { selFor = t; selPulse = 1f; }
            selPulse = Mathf.MoveTowards(selPulse, 0f, Time.deltaTime * 3f);
            float r = (t.radius + 0.5f) * (1f + 0.35f * selPulse);
            selRing.localScale = Vector3.one * r;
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
