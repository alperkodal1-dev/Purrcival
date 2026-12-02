using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KediSovalye.PvP
{
    public enum Champion { Rogue, Warrior }

    public class ArenaAbility
    {
        public string id, icon, key, name, desc;
        public float cooldown, cost, cd;
        public Color color;
        public KeyCode k1, k2;
        public bool prepOk;   // bekleme odasında da kullanılabilir (gizlilik)
    }

    /// <summary>
    /// Arena dövüşçüsü (1v1). Oyuncu ya da yapay zekâ (ArenaBrain) yönetir; ikisi de aynı yetenekleri aynı kurallarla kullanır.
    /// Rogue (Purrcival): Enerji, kalıcı gizlilik, Ay Zehri. Warrior (Aldric): Öfke, Hücum, Savaş Narası, Aslan Hiddeti.
    /// </summary>
    public class ArenaFighter : MonoBehaviour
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
        public ArenaBrain brain;

        public bool IsRogue => champ == Champion.Rogue;
        public string ResourceName => IsRogue ? "Energy" : "Rage";
        public Team FoeTeam => unit.team == Team.Player ? Team.Enemy : Team.Player;

        // ---- Bufflar
        public bool classBuff;              // Ay Zehri (rogue) / Aslan Hiddeti (warrior)
        public int furyStacks; float furyT;
        public bool bruteMight;             // Brute'u son vuran: kendi yarısında +%20 hasar
        public float shoutT;                // Savaş Narası: +%10 hasar
        public float revealedT;             // Nara ile açığa çıktı: gizlenemez
        public float slowT, slowPct;
        float poisonT, poisonDps, poisonTick; Unit poisonSrc;
        public float lastCombat = -99f;
        public bool InCombat => Time.time - lastCombat < 4f;
        public bool BruteActive => bruteMight && match != null && match.layout != null && match.layout.HalfOf(unit.Pos) == homeHalf;
        public bool SlowImmune => !IsRogue && classBuff && furyStacks >= 5;

        // ---- Kontrol
        public Unit target;
        public bool chase = true;
        public Vector3 wantDir;             // bu kare istenen yürüme yönü (oyuncu tuşları / yapay zekâ)
        public Vector3? moveTarget;
        public float lockT;
        float attackTimer, pendingHitT = -1f; Unit pendingTarget; bool altSwing;

        public static float PoisonDps = 9f, PoisonDur = 4f, VenomSlow = 0.3f, VenomSlowDur = 2.5f;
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
            f.weapon = ArenaShop.Equipped(c == Champion.Rogue ? "rogue" : "warrior");
            Rig rig;
            if (c == Champion.Rogue)
            {
                u.radius = 0.42f; u.moveSpeed = 5.2f; u.snappy = true;
                u.attackRange = 1.75f; u.attackCooldown = 0.7f; u.hpBarHeight = 2.1f;
                u.maxHp = 2200; u.armor = 6; u.critChance = 0.15f; f.baseDamage = 30f;
                rig = Models.CatKnight(go.transform, new Models.CatOpts { swordId = "patikoy" });
                f.resource = 100f;
                f.abilities = new[]
                {
                    new ArenaAbility { id = "sinister", icon = "attack", key = "1", k1 = KeyCode.Alpha1, k2 = KeyCode.Q, name = "Sinister Strike", cost = 40, cooldown = 2.5f, color = KS.Hex("ffd27a"),
                        desc = "A vicious dagger strike: 1.7x damage." },
                    new ArenaAbility { id = "fan", icon = "spin", key = "2", k1 = KeyCode.Alpha2, k2 = KeyCode.E, name = "Fan of Knives", cost = 45, cooldown = 9f, color = KS.Hex("7ad7ff"),
                        desc = "Three spinning slashes around you. Applies venom. Hits hidden enemies." },
                    new ArenaAbility { id = "moonstep", icon = "dash", key = "3", k1 = KeyCode.Alpha3, k2 = KeyCode.LeftShift, name = "Moon Step", cost = 20, cooldown = 14f, color = KS.Hex("6f9bff"),
                        desc = "Roll 7 m, dodging all damage and shaking off slows." },
                    new ArenaAbility { id = "stealth", icon = "shadow", key = "4", k1 = KeyCode.Alpha4, k2 = KeyCode.V, name = "Stealth", cost = 0, cooldown = 3f, color = KS.Hex("6fb0ff"), prepOk = true,
                        desc = "Vanish until you deal or take damage. Moves slowly and quietly. Can't be used in combat or while the enemy can see you (break line of sight or get 14 m away)." },
                    new ArenaAbility { id = "ambush", icon = "combo", key = "5", k1 = KeyCode.Alpha5, k2 = KeyCode.R, name = "Moon Execution", cost = 60, cooldown = 12f, color = KS.Hex("b77bff"),
                        desc = "Execute strike: 3x damage. From stealth and from behind the target: +30% damage." },
                };
            }
            else
            {
                // HeavyKnight hızı/saldırı temposunu 0.85'e çeker (yürüyüş ~4.25 m/sn, vuruş ~1.8 sn) → hasar buna göre
                u.radius = 0.75f; u.moveSpeed = 5f;
                u.attackRange = 2.6f; u.attackCooldown = 1.55f; u.hpBarHeight = 3.6f;
                u.maxHp = 2800; u.armor = 12; u.critChance = 0.12f; f.baseDamage = 82f;
                rig = Models.Arslan(go.transform);
                go.AddComponent<HeavyKnight>();
                f.resource = 0f;
                f.abilities = new[]
                {
                    new ArenaAbility { id = "lionstrike", icon = "lion_cleave", key = "1", k1 = KeyCode.Alpha1, k2 = KeyCode.Q, name = "Lion Strike", cost = 15, cooldown = 4.5f, color = KS.Hex("ffcf6b"),
                        desc = "Wide two-handed sweep: 1.9x damage to everyone in front." },
                    new ArenaAbility { id = "onslaught", icon = "lion_onslaught", key = "2", k1 = KeyCode.Alpha2, k2 = KeyCode.E, name = "Lionheart Onslaught", cost = 35, cooldown = 16f, color = KS.Hex("ffb347"),
                        desc = "Four heavy strikes stepping forward. The last one stuns." },
                    new ArenaAbility { id = "charge", icon = "shield_charge", key = "3", k1 = KeyCode.Alpha3, k2 = KeyCode.C, name = "Charge", cost = 0, cooldown = 14f, color = KS.Hex("ff8a4a"),
                        desc = "Rush to a visible target 6-25 m away (even behind a pillar), stunning it for 1.2 s. Generates 20 Rage." },
                    new ArenaAbility { id = "shout", icon = "ulti", key = "4", k1 = KeyCode.Alpha4, k2 = KeyCode.F, name = "Battle Shout", cost = 0, cooldown = 10f, color = KS.Hex("ff5a3c"),
                        desc = "No target needed. A roar within 10 yards: hidden rogues are revealed and can't vanish for 4 s. +10% damage for 8 s." },
                    new ArenaAbility { id = "flame", icon = "fire_nova", key = "5", k1 = KeyCode.Alpha5, k2 = KeyCode.R, name = "Lion's Flame", cost = 50, cooldown = 40f, color = KS.Hex("ff7a2e"),
                        desc = "ULTIMATE: three waves of fire around you, with burning." },
                    new ArenaAbility { id = "tempest", icon = "lion_onslaught", key = "6", k1 = KeyCode.Alpha6, k2 = KeyCode.T, name = "Lion's Tempest", cost = 25, cooldown = 30f, color = KS.Hex("ffd56b"),
                        desc = "Become a whirlwind of steel for 4 s: you keep moving, hit everyone around you every 0.5 s (hidden rogues too) and can't be stunned or slowed." },
                };
            }
            // Takımlar arası eşitlik: Unit, oyuncu tarafına gelen "düşman" vuruşlarına %10 ek kritik verir → rakipten düşülür
            if (!player) u.critChance = Mathf.Max(0f, u.critChance - 0.1f);
            u.dodgeChance = 0f;
            u.damage = f.baseDamage;
            u.Init(rig, player ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.3f, 0.3f), 1.4f);
            u.showHpBar = false;
            if (player) go.AddComponent<XRayLayer>();
            u.Damaged += f.OnDamaged;
            f.ApplyWeaponLook();
            All.Add(f);
            return f;
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (stealthMat) Destroy(stealthMat);
        }

        /// <summary>Efsanevi silah: kılıç/hançer parlaması silahın renginde.</summary>
        void ApplyWeaponLook()
        {
            if (weapon == null || unit.rig == null) return;
            foreach (var p in new[] { unit.rig.weapon, unit.rig.offhand })
            {
                if (p == null) continue;
                foreach (var r in p.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
                    var mats = r.materials;
                    foreach (var m in mats) Mat.SetEmission(m, weapon.color * 1.6f);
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
            else if (!InCombat) resource = Mathf.Max(0f, resource - 3f * dt);
            foreach (var a in abilities) if (a.cd > 0) a.cd -= dt;
            if (attackTimer > 0) attackTimer -= dt;
            if (lockT > 0) lockT -= dt;
            if (shoutT > 0) shoutT -= dt;
            if (revealedT > 0) revealedT -= dt;
            if (slowT > 0) slowT -= dt;
            if (furyT > 0) { furyT -= dt; if (furyT <= 0) furyStacks = 0; }
            if (poisonT > 0)
            {
                poisonT -= dt; poisonTick -= dt;
                if (poisonTick <= 0f)
                {
                    poisonTick = 1f;
                    unit.TakeDamage(poisonDps, poisonSrc, false, true, true);
                    Fx.Burst(unit.Pos + Vector3.up * 1f, new Color(0.45f, 1f, 0.35f), 6, 1.2f, 0.2f, 0.5f, -0.3f);
                }
            }
            // Savaş dışı can yenilenmesi (savaş sırasında): saklanıp toparlanma
            if (CanFight && !InCombat && unit.hp < unit.maxHp) unit.hp = Mathf.Min(unit.maxHp, unit.hp + unit.maxHp * 0.025f * dt);
            // Brute'un Gücü: karşı yarıya geçince kaybolur
            if (bruteMight && match != null && match.layout != null && match.layout.HalfOf(unit.Pos) != homeHalf)
            {
                bruteMight = false;
                if (isPlayer) match.ui?.Toast("Brute's Might lost: you crossed into enemy territory!", new Color(1f, 0.5f, 0.4f));
                FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.4f), "Might lost", new Color(1f, 0.5f, 0.4f), 0.9f);
            }
            unit.damage = baseDamage * DamageMul();
            UpdateStealthLook();
            UpdateJump(dt);
            if (tempestT > 0f) { tempestT -= dt; unit.stunTime = 0f; slowT = 0f; }

            if (pendingHitT >= 0f) { pendingHitT -= dt; if (pendingHitT < 0f) ResolveAuto(); }

            if (target != null && (target.Dead || !target.isActiveAndEnabled || (target.stealthed && target != unit))) target = null;
            if (unit.rig) unit.rig.lookTarget = target != null ? target.transform : null;

            if (!Controllable) { wantDir = Vector3.zero; unit.Move(Vector3.zero, dt); return; }
            if (unit.stunTime > 0f) { pendingHitT = -1f; moveTarget = null; unit.Move(Vector3.zero, dt); return; }

            wantDir = Vector3.zero;
            if (isPlayer) ReadPlayer();
            else brain?.Tick(dt);
            Drive(dt);
        }

        public float DamageMul()
        {
            float m = 1f + (weapon != null ? weapon.dmgPct : 0f);
            if (BruteActive) m *= 1.2f;
            if (classBuff && !IsRogue) m *= 1f + 0.05f * furyStacks;
            if (shoutT > 0) m *= 1.1f;
            return m;
        }

        public float SpeedMul
        {
            get
            {
                float m = 1f;
                if (unit.stealthed) m *= StealthSpeed;
                if (slowT > 0 && !SlowImmune) m *= 1f - slowPct;
                return m;
            }
        }

        void Drive(float dt)
        {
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
            if (wantDir.sqrMagnitude > 0.01f)
            {
                moveTarget = null;
                unit.Move(wantDir, dt, SpeedMul);
                SwingIfInReach(60f);
                return;
            }
            if (moveTarget.HasValue)
            {
                if (unit.MoveTo(moveTarget.Value, 0.25f, dt, SpeedMul)) moveTarget = null;
                SwingIfInReach(60f);
                return;
            }
            if (target != null && CanFight)
            {
                float reach = unit.attackRange + target.radius;
                if (KS.FlatDist(unit.Pos, target.Pos) > reach)
                {
                    if (chase) unit.MoveTo(target.Pos, Unit.MeleeStop(unit, target), dt, SpeedMul);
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

        void SwingIfInReach(float maxAngle)
        {
            var t = target;
            if (t == null || !CanFight || unit.stealthed || attackTimer > 0f || pendingHitT >= 0f) return;
            if (KS.FlatDist(unit.Pos, t.Pos) > unit.attackRange + t.radius) return;
            if (Vector3.Angle(transform.forward.Flat(), (t.Pos - unit.Pos).Flat()) > maxAngle) return;
            attackTimer = unit.attackCooldown;
            unit.rig.Play(altSwing ? "attack2" : "attack", IsRogue ? 0.55f : ArslanAI.SwingDur);
            altSwing = !altSwing;
            pendingHitT = IsRogue ? 0.24f : ArslanAI.SwingImpact;
            pendingTarget = t;
            AudioFX.Play("swing", 0.45f);
        }

        void ResolveAuto()
        {
            var t = pendingTarget; pendingTarget = null;
            if (t == null || t.Dead || unit.Dead) return;
            if (KS.FlatDist(unit.Pos, t.Pos) > unit.attackRange + t.radius + 0.6f) return;
            Strike(t, 1f, true);
            if (!IsRogue) Gain(12f);
            Fx.Slash(unit.Pos, transform.eulerAngles.y + (altSwing ? 20 : -20), weapon != null ? weapon.color : new Color(1f, 0.95f, 0.8f), IsRogue ? 1.8f : 3f, 110f);
        }

        /// <summary>Tek hedefe vuruş: kritik, buff tetikleri (zehir / hiddet), savaş durumu.</summary>
        public void Strike(Unit t, float mult, bool applyProcs, bool forceCrit = false)
        {
            if (t == null || t.Dead) return;
            bool crit = forceCrit || Random.value < unit.critChance;
            float dmg = unit.damage * mult * Random.Range(0.93f, 1.07f) * (crit ? 1.6f : 1f);
            MarkCombat();
            t.TakeDamage(dmg, unit, crit);
            AudioFX.Play(crit ? "crit" : "hit", 0.7f);
            if (crit) CameraRig.I?.Shake(0.1f, 0.12f);
            if (applyProcs) OnLanded(t);
        }

        void OnLanded(Unit t)
        {
            if (!classBuff || t == null || t.Dead) return;
            var tf = t.GetComponent<ArenaFighter>();
            if (IsRogue)
            {
                // Ay Zehri: zaman içinde hasar + yavaşlatma
                if (tf != null) tf.ApplyVenom(unit);
                else t.SetBurn(PoisonDps * 0.6f, 3f, unit);
            }
            else
            {
                furyStacks = Mathf.Min(5, furyStacks + 1); furyT = 6f;
                if (furyStacks == 5) Fx.Burst(unit.Pos + Vector3.up * 1.5f, new Color(1f, 0.4f, 0.2f), 12, 2f, 0.3f, 0.5f, -0.3f, true);
            }
        }

        public void ApplyVenom(Unit src)
        {
            poisonSrc = src; poisonDps = PoisonDps; poisonT = PoisonDur; if (poisonTick <= 0f) poisonTick = 1f;
            if (!SlowImmune) { slowT = VenomSlowDur; slowPct = VenomSlow; }
        }

        public void Gain(float r) { if (!IsRogue) resource = Mathf.Min(maxResource, resource + r); }
        public void MarkCombat()
        {
            lastCombat = Time.time;
            if (unit.stealthed) BreakStealth(false);
        }

        void OnDamaged(float dmg, Unit src)
        {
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
            var k = Vector3.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) k.z += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) k.z -= 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) k.x -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) k.x += 1;
            if (k.sqrMagnitude > 0.01f) wantDir = CameraRig.I.ToWorldDir(k.normalized);

            for (int i = 0; i < abilities.Length; i++)
                if (Input.GetKeyDown(abilities[i].k1) || Input.GetKeyDown(abilities[i].k2)) Cast(i);
            if (Input.GetKeyDown(KeyCode.B)) ApplyClassBuff();
            if (Input.GetKeyDown(KeyCode.Tab)) TabTarget();
            if (Input.GetKeyDown(KeyCode.Space)) Jump();

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if ((Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) && !overUI && CameraRig.I != null)
            {
                var ray = CameraRig.I.cam.ScreenPointToRay(Input.mousePosition);
                if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d))
                {
                    var p = ray.GetPoint(d);
                    Unit best = null; float bd = 2.2f;
                    foreach (var u in Unit.All)
                    {
                        if (u == unit || u.Dead || u.stealthed || u.team == unit.team) continue;
                        float dd = KS.FlatDist(p, u.Pos) - u.radius;
                        if (dd < bd) { bd = dd; best = u; }
                    }
                    if (best != null) { target = best; chase = true; moveTarget = null; ClickMarker.Show(best.Pos, new Color(1f, 0.3f, 0.3f)); }
                    else { moveTarget = p; chase = false; ClickMarker.Show(p, new Color(0.4f, 1f, 0.5f)); }
                }
            }
            // Boşta: yakındaki görünür rakibi kendiliğinden hedefle (gizliyken saldırmaz)
            if (target == null && !unit.stealthed && CanFight && foe != null && !foe.unit.Dead && !foe.unit.stealthed && KS.FlatDist(unit.Pos, foe.unit.Pos) < 5f) { target = foe.unit; chase = false; }
        }

        public void TabTarget()
        {
            if (foe != null && !foe.unit.Dead && !foe.unit.stealthed) { target = foe.unit; chase = true; return; }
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
            else
            {
                unit.rig?.Play("victory", 1.6f);
                var o = new Color(1f, 0.55f, 0.2f);
                Fx.Pillar(unit.Pos, o, 6f, 0.8f, 1.4f);
                Fx.Loop(transform, new Vector3(0, 0.2f, 0), o, 6, 0.3f, 0.15f, 1.4f, -0.3f, 0.5f, true, true);
                FloatingText.Show(unit.Pos + Vector3.up * 4f, "Lionheart Fury", o, 1f);
                AudioFX.Play("roar", 0.5f, 0);
            }
            return true;
        }

        public static string ClassBuffName(Champion c) => c == Champion.Rogue ? "Moonshade Venom" : "Lionheart Fury";
        public static string ClassBuffDesc(Champion c) => c == Champion.Rogue
            ? "Coat your daggers: every hit poisons (9 damage/s for 4 s) and slows the target by 30%."
            : "Every hit you land gives +5% damage (stacks 5 times). At 5 stacks you can't be slowed.";

        // ================================================================== Yetenekler
        public int AbilityIndex(string id) { for (int i = 0; i < abilities.Length; i++) if (abilities[i].id == id) return i; return -1; }
        public bool Ready(string id) { int i = AbilityIndex(id); return i >= 0 && abilities[i].cd <= 0 && resource >= abilities[i].cost; }
        public bool CastId(string id) => Cast(AbilityIndex(id));

        void Deny(string msg)
        {
            if (isPlayer) { FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), msg, new Color(0.85f, 0.75f, 1f), 0.85f); AudioFX.Play("wrong", 0.25f); }
        }

        public bool Cast(int i)
        {
            if (i < 0 || i >= abilities.Length || unit.Dead || match == null || !match.ControlEnabled) return false;
            var a = abilities[i];
            if (!CanFight && !a.prepOk) { Deny("Wait for the gates!"); return false; }
            if (unit.stunTime > 0f || tempestT > 0f) return false;
            if (a.cd > 0f) { Deny("Not ready"); return false; }
            if (resource < a.cost) { Deny("Not enough " + ResourceName.ToLower()); return false; }
            if (lockT > 0f && a.id != "moonstep") return false;

            switch (a.id)
            {
                case "sinister":
                case "ambush":
                {
                    var t = MeleeTarget(2.9f);
                    if (t == null) { Deny("Out of range"); return false; }
                    Pay(a);
                    StartCoroutine(a.id == "ambush" ? DoAmbush(t) : DoSinister(t));
                    return true;
                }
                case "fan": Pay(a); BreakStealth(false); StartCoroutine(DoFan()); return true;
                case "moonstep": Pay(a); StartCoroutine(DoMoonStep()); return true;
                case "stealth":
                {
                    if (unit.stealthed) return false;
                    if (revealedT > 0f) { Deny("Revealed!"); return false; }
                    if (CanFight && InCombat) { Deny("You are in combat"); return false; }
                    if (CanFight && FoeSeesMe()) { Deny("The enemy is watching you"); return false; }
                    EnterStealth();
                    return true;
                }
                case "lionstrike": Pay(a); StartCoroutine(DoLionStrike()); return true;
                case "onslaught":
                    Pay(a); lockT = 3.3f / 0.85f; MarkCombat();
                    FaceTarget();
                    StartCoroutine(ArslanAI.LionheartOnslaught(unit, FoeTeam));
                    return true;
                case "charge":
                {
                    var t = target != null && !target.stealthed ? target : (foe != null && !foe.unit.stealthed && !foe.unit.Dead ? foe.unit : null);
                    if (t == null) { Deny("No visible target"); return false; }
                    float d = KS.FlatDist(unit.Pos, t.Pos);
                    if (d < 6f) { Deny("Too close"); return false; }
                    if (d > 25f) { Deny("Too far"); return false; }
                    Pay(a);
                    StartCoroutine(DoCharge(t));
                    return true;
                }
                case "shout": Pay(a); DoShout(); return true;
                case "tempest": Pay(a); StartCoroutine(DoTempest()); return true;
                case "flame":
                    Pay(a); lockT = 1.5f; MarkCombat();
                    StartCoroutine(Skills.FireNova(unit, unit.damage * 1.8f, FoeTeam, 6.5f));
                    CameraRig.I?.HitStop(0.06f);
                    return true;
            }
            return false;
        }

        void Pay(ArenaAbility a) { resource -= a.cost; a.cd = a.cooldown; }

        void FaceTarget()
        {
            var t = target ?? (foe != null && !foe.unit.stealthed ? foe.unit : null);
            if (t != null && KS.FlatDist(unit.Pos, t.Pos) < 8f) unit.FaceInstant(t.Pos - unit.Pos);
        }

        Unit MeleeTarget(float range)
        {
            var t = target;
            if (t != null && !t.Dead && KS.FlatDist(unit.Pos, t.Pos) <= range + t.radius) return t;
            if (foe != null && !foe.unit.Dead && (!foe.unit.stealthed) && KS.FlatDist(unit.Pos, foe.unit.Pos) <= range + foe.unit.radius) return foe.unit;
            Unit best = null; float bd = range;
            foreach (var u in Unit.All)
                if (u != unit && !u.Dead && !u.stealthed && u.team != unit.team) { float d = KS.FlatDist(unit.Pos, u.Pos) - u.radius; if (d < bd) { bd = d; best = u; } }
            return best;
        }

        List<Unit> Hostiles(Vector3 c, float r)
        {
            var l = Unit.InRadius(c, r, FoeTeam); l.AddRange(Unit.InRadius(c, r, Team.Neutral)); return l;
        }
        List<Unit> HostilesCone(float r, float ang)
        {
            var l = Unit.InCone(unit.Pos, transform.forward, r, ang, FoeTeam); l.AddRange(Unit.InCone(unit.Pos, transform.forward, r, ang, Team.Neutral)); return l;
        }

        IEnumerator DoSinister(Unit t)
        {
            BreakStealth(false);
            target = t; lockT = 0.4f;
            unit.FaceInstant(t.Pos - unit.Pos);
            unit.rig.Play("attack", 0.5f);
            AudioFX.Play("swing", 0.7f, 0.05f);
            yield return new WaitForSeconds(0.2f);
            if (t == null || t.Dead) yield break;
            Strike(t, 1.7f, true);
            Fx.Slash(unit.Pos, transform.eulerAngles.y, KS.Hex("ffd27a"), 2.2f, 120f, 0.25f);
        }

        /// <summary>İnfaz: gizlilikten ve hedefin arkasından vurulursa +%30.</summary>
        IEnumerator DoAmbush(Unit t)
        {
            bool fromStealth = unit.stealthed;
            bool behind = Vector3.Angle(t.transform.forward.Flat(), (unit.Pos - t.Pos).Flat()) > 110f;
            target = t; lockT = 0.6f;
            unit.FaceInstant(t.Pos - unit.Pos);
            unit.rig.Play("attack2", 0.6f);
            var purple = KS.Hex("b77bff");
            Fx.Telegraph(t.Pos, 1.2f, 0.3f, purple);
            yield return new WaitForSeconds(0.22f);
            BreakStealth(false);
            if (t == null || t.Dead) yield break;
            bool bonus = fromStealth && behind;
            Strike(t, 3f * (bonus ? 1.3f : 1f), true, bonus);
            Fx.Slash(unit.Pos, transform.eulerAngles.y, purple, 2.4f, 130f, 0.35f);
            Fx.Burst(t.Pos + Vector3.up * 1f, purple, 36, 3.5f, 0.2f, 0.7f, 0.5f, true, 0.3f);
            FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.6f), bonus ? "AMBUSH! +30%" : "EXECUTE", purple, bonus ? 1.3f : 1f);
            CameraRig.I?.Shake(0.2f, 0.25f);
            if (bonus) CameraRig.I?.HitStop(0.08f);
        }

        IEnumerator DoFan()
        {
            lockT = 0.75f; MarkCombat();
            unit.rig.Play("spin", 0.8f);
            AudioFX.Play("spin", 0.8f, 0);
            for (int k = 0; k < 3; k++)
            {
                yield return new WaitForSeconds(0.22f);
                Fx.Shockwave(unit.Pos, KS.Hex("7ad7ff"), 3.6f, 0.35f);
                Fx.Slash(unit.Pos, transform.eulerAngles.y + k * 120f, KS.Hex("a8e6ff"), 3.4f, 200f, 0.25f);
                foreach (var h in Hostiles(unit.Pos, 3.6f)) Strike(h, 0.7f, true);
            }
        }

        IEnumerator DoMoonStep()
        {
            BreakStealth(false);
            slowT = 0f;
            lockT = 0.75f;
            var dir = wantDir.sqrMagnitude > 0.01f ? wantDir : (moveStepDir.sqrMagnitude > 0.01f ? moveStepDir : transform.forward);
            moveStepDir = Vector3.zero;
            PackFx.Spawn("dash", unit.Pos, 1f, 2f);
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
            lockT = 0.6f; MarkCombat(); FaceTarget();
            unit.rig.Play("cleave", 0.7f);
            AudioFX.Play("swing", 0.8f, 0.02f);
            yield return new WaitForSeconds(0.3f);
            var hits = HostilesCone(3.4f, 150f);
            Fx.Slash(unit.Pos, transform.eulerAngles.y, KS.Hex("ffcf6b"), 3.4f, 150f, 0.3f);
            foreach (var h in hits) Strike(h, 1.9f, true);
            if (hits.Count > 0) { CameraRig.I?.Shake(0.15f, 0.2f); CameraRig.I?.HitStop(0.04f); }
        }

        IEnumerator DoCharge(Unit t)
        {
            target = t; chase = true; lockT = 1.2f; MarkCombat();
            Gain(20f);
            AudioFX.Play("roar", 0.6f, 0);
            unit.rig?.Play("dash", 0.6f);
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
                t.Stun(1.2f);
                Strike(t, 0.6f, false);
                Fx.Shockwave(t.Pos, new Color(1f, 0.6f, 0.3f), 2.5f, 0.35f);
                CameraRig.I?.Shake(0.25f, 0.25f);
            }
            lockT = 0.15f;
        }

        void DoShout()
        {
            lockT = 0.5f;
            unit.rig?.Play("victory", 1.2f);
            AudioFX.Play("roar", 1f, 0);
            var red = new Color(1f, 0.35f, 0.2f);
            Fx.Shockwave(unit.Pos, red, ShoutRadius, 0.6f);
            Fx.Shockwave(unit.Pos, new Color(1f, 0.8f, 0.4f), ShoutRadius * 0.7f, 0.5f);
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
            }
        }
        // ================================================================== Aslan Kasırgası (Bladestorm benzeri)
        public float tempestT;
        public const float TempestDur = 4f, TempestRadius = 3.3f;

        IEnumerator DoTempest()
        {
            tempestT = TempestDur; MarkCombat();
            pendingHitT = -1f; lockT = 0f;
            unit.stunTime = 0f;
            var gold = KS.Hex("ffd56b");
            AudioFX.Play("roar", 0.7f, 0);
            // Animasyon: Mixamo "Tempest" klibi varsa döngüde onu oynatır; yoksa kılıç savuruş pozunda koddan döner
            var spinner = GetComponent<ArenaSpin>() ?? gameObject.AddComponent<ArenaSpin>();
            bool clip = unit.rig != null && unit.rig.PlayState("Tempest", 0.1f);
            spinner.Begin(unit.rig, clip ? 0f : 900f);
            if (!clip) unit.rig?.Play("attack", TempestDur);
            var whirl = Fx.Loop(transform, new Vector3(0, 1.1f, 0), gold, 120, 4f, 0.3f, 0.35f, 0f, 2.2f, true);
            var wsh = whirl.shape; wsh.shapeType = ParticleSystemShapeType.Circle; wsh.radius = TempestRadius * 0.8f;
            float tick = 0f;
            int tempestHash = Animator.StringToHash("Tempest");
            while (tempestT > 0f && !unit.Dead)
            {
                tick -= Time.deltaTime;
                // Mixamo dönüş klibi bitmeden (beklemeye dönüş geçişinden önce) baştan oynatılır: kesintisiz kasırga
                if (clip && unit.rig.animator != null)
                {
                    var st = unit.rig.animator.GetCurrentAnimatorStateInfo(0);
                    if (st.shortNameHash != tempestHash || st.normalizedTime >= 0.88f) unit.rig.PlayState("Tempest", 0.08f);
                }
                if (tick <= 0f)
                {
                    tick = 0.5f;
                    Fx.Shockwave(unit.Pos, gold, TempestRadius, 0.3f);
                    Fx.Slash(unit.Pos, Random.Range(0f, 360f), gold, TempestRadius, 220f, 0.22f);
                    AudioFX.Play("swing", 0.6f, 0.1f);
                    foreach (var h in Hostiles(unit.Pos, TempestRadius)) Strike(h, 0.55f, true);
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
            if (jumpT < 0f || unit.rig == null) return;
            jumpT += dt;
            bool clip = unit.rig.animator != null && unit.rig.animator.HasState(0, Animator.StringToHash("Jump"));
            // Mixamo klipleri: kedi "Jumping While Running" ~1.05 sn, Aldric "Great Sword Running Jump" ~0.65 sn
            float k = jumpT / (IsRogue ? (clip ? 0.9f : JumpDur) : (clip ? 0.65f : JumpDur * 1.1f));
            if (k >= 1f)
            {
                jumpT = -1f; unit.rig.airY = 0f;
                Fx.Burst(unit.Pos + Vector3.up * 0.05f, new Color(0.7f, 0.65f, 0.6f, 0.5f), 10, 1.8f, 0.25f, 0.45f, 0.3f, false, 0.4f);
                if (clip) unit.rig.PlayState(unit.rig.speed01 > 0.3f ? "Run" : "Idle", 0.12f);
                return;
            }
            // Klibin kendi kalça yükselmesi var: koddan sadece ek yükseklik (iki yükselme üst üste binmesin)
            unit.rig.airY = (IsRogue ? JumpHeight : JumpHeight * 0.8f) * (clip ? 0.45f : 1f) * 4f * k * (1f - k);
        }

        // ================================================================== Gizlilik
        Renderer[] stealthR; Material[][] stealthOrig; Material stealthMat;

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
            Fx.Burst(unit.Pos + Vector3.up * 0.8f, new Color(0.08f, 0.14f, 0.32f, 0.85f), 30, 1.6f, 0.5f, 0.9f, -0.2f, false, 0.6f);
            AudioFX.Play("magic", 0.5f, 0);
            if (isPlayer) FloatingText.Show(unit.Pos + Vector3.up * 2.4f, "Stealth", blue, 1f);
            if (stealthMat == null) stealthMat = new Material(Mat.FxAlpha(new Color(0.22f, 0.34f, 0.7f, 0.3f)));
            stealthR = unit.rig != null && unit.rig.model != null ? unit.rig.model.GetComponentsInChildren<Renderer>() : new Renderer[0];
            stealthOrig = new Material[stealthR.Length][];
            for (int i = 0; i < stealthR.Length; i++)
            {
                stealthOrig[i] = stealthR[i].sharedMaterials;
                var arr = new Material[stealthOrig[i].Length]; for (int k = 0; k < arr.Length; k++) arr[k] = stealthMat;
                stealthR[i].sharedMaterials = arr;
            }
            // Rakip hedefini kaybeder
            if (foe != null && foe.target == unit) foe.target = null;
        }

        public void BreakStealth(bool silent)
        {
            if (!unit.stealthed) return;
            unit.stealthed = false;
            if (unit.rig) unit.rig.sneak = false;
            if (stealthR != null)
                for (int i = 0; i < stealthR.Length; i++) if (stealthR[i] != null) stealthR[i].sharedMaterials = stealthOrig[i];
            stealthR = null;
            int si = AbilityIndex("stealth"); if (si >= 0) abilities[si].cd = abilities[si].cooldown;
            if (!silent) Fx.Burst(unit.Pos + Vector3.up * 0.8f, new Color(0.08f, 0.14f, 0.32f, 0.7f), 16, 1.4f, 0.4f, 0.7f, -0.2f, false, 0.4f);
        }

        /// <summary>Oyuncunun gizliliği yarı saydam; rakip rogue tamamen görünmez, sadece çok yakında hafif titreşim.</summary>
        void UpdateStealthLook()
        {
            if (!unit.stealthed || stealthMat == null) return;
            float a;
            if (isPlayer) a = 0.3f + 0.06f * Mathf.Sin(Time.time * 4.5f);
            else
            {
                var me = ArenaMatch.I != null ? ArenaMatch.I.player : null;
                float d = me != null ? KS.FlatDist(me.unit.Pos, unit.Pos) : 99f;
                a = d < 3.5f ? 0.08f + 0.05f * Mathf.Sin(Time.time * 9f) : 0f;
            }
            Mat.SetFxColor(stealthMat, new Color(0.25f, 0.38f, 0.75f, a));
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
        Rig rig; float speed, angle; bool on;
        public void Begin(Rig r, float degPerSec) { rig = r; speed = degPerSec; angle = 0f; on = true; }
        public void End() { on = false; }
        void LateUpdate()
        {
            if (rig == null || rig.model == null) return;
            if (on) angle += speed * Time.deltaTime;
            else if (angle != 0f) { angle = Mathf.MoveTowards(Mathf.DeltaAngle(0f, angle), 0f, 900f * Time.deltaTime); if (Mathf.Abs(angle) < 0.5f) angle = 0f; }
            if (angle != 0f) rig.model.localRotation = Quaternion.Euler(0, angle, 0) * rig.model.localRotation;
        }
    }
}
