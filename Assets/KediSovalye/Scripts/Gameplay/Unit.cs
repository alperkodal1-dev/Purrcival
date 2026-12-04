using System;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    public enum Team { Player, Enemy, Neutral }

    /// <summary>Tüm savaşan birimlerin ortak sınıfı: can, hasar, hareket, ölüm.</summary>
    public class Unit : MonoBehaviour
    {
        public static readonly List<Unit> All = new List<Unit>();

        public string displayName = "Unit";
        public Team team = Team.Enemy;
        public float maxHp = 100, hp = 100, armor = 0, damage = 10;
        public float attackRange = 1.5f, attackCooldown = 1.2f, moveSpeed = 3.5f, radius = 0.45f, critChance = 0.05f;
        public float aggroRange = 8f;
        public float frontBlock;
        /// <summary>Kımıldamaz (mancınık, totem): itilmez, diğerleri ondan tamamen ayrılır.</summary>
        public bool immovable;
        /// <summary>Gizlilik (rogue): düşmanlar bu birimi hedef alamaz.</summary>
        public bool stealthed;
        /// <summary>Sadece otomatik testte (AutoPlay): oyuncu tarafının verdiği hasar çarpanı.</summary>
        public static float BotDamageMul = 1f;   // 0..1: önden gelen hasar kesintisi (kalkanlı fare)
        public int xpReward = 20, goldReward = 2;
        public bool isBoss;
        public bool isElite;   // Güçlü elit düşman: can barında altın taç
        public bool showHpBar = true;
        public float hpBarHeight = 2f;
        public Rig rig;

        public float stunTime;         // Sersemlemiş: hareket/saldırı yok
        public float invulnerable;     // Ay Adımı sırasında hasar alınmaz
        public float shieldTime;      // Kutsal Işık: alınan hasar yarıya iner
        public float absorb;          // Arena (Warlock Bone Ward): hasarı önce bu kalkan emer
        public float burnTime, burnDps;
        Unit burnSource;
        float burnTick;
        float stuckT;

        public bool Dead => hp <= 0;

        // ---- Büyü (WoW): isim çubuğunun altında gösterilir; kesilebilirse kahramanın yeteneği keser, sersemletme de keser
        public string castName; public float castT, castDur; public bool castInterruptible, castInterrupted;
        public bool Casting => castDur > 0f && castT < castDur;
        public float CastPct => castDur > 0f ? Mathf.Clamp01(castT / castDur) : 0f;
        public void BeginCast(string n, float d, bool interruptible) { castName = n; castDur = Mathf.Max(0.1f, d); castT = 0f; castInterruptible = interruptible; castInterrupted = false; }
        public void EndCast() { castDur = 0f; }
        /// <summary>Kesilebilir büyüyü keser ("Kesildi!"); başarılıysa true.</summary>
        public bool Interrupt(Unit src)
        {
            if (!Casting || !castInterruptible) return false;
            castInterrupted = true; castDur = 0f;
            FloatingText.Show(Pos + Vector3.up * (hpBarHeight + 0.4f), "Interrupted!", new Color(0.75f, 0.85f, 1f), 1.2f);
            Fx.Burst(Pos + Vector3.up * 1.2f, new Color(0.7f, 0.85f, 1f), 18, 3f, 0.2f, 0.4f, 0f, true, 0.3f);
            AudioFX.Play("crit", 0.6f);
            return true;
        }
        public Vector3 Pos => transform.position;

        public event Action<Unit, Unit> Died;           // (ölen, öldüren)
        public event Action<float, Unit> Damaged;
        public event Action Dodged;

        GameObject marker;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Init(Rig r, Color minimapColor, float markerSize = 1f)
        {
            rig = r;
            hp = maxHp;
            // Minimap işareti (sadece minimap kamerası görür)
            marker = new GameObject("minimapMarker");
            marker.transform.SetParent(transform, false);
            marker.transform.localPosition = new Vector3(0, 20f, 0);
            marker.transform.localScale = Vector3.one * 1.6f * markerSize;
            marker.AddComponent<MeshFilter>().sharedMesh = MeshGen.Ring(0f, 1f, 16);
            var mr = marker.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAlpha(minimapColor);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            marker.layer = KS.LayerMinimap;
        }

        // Boss arenası: oyuncu tarafı hep, düşmanlar bir kez içeri girdikten sonra dairede kalır
        // (itme kahramanı çitin dışına atamaz; Kral'ın duman kaçışı dairenin dışına ışınlayıp dövüşü kilitleyemez;
        // kapıda doğan Muhafız ise önce içeri yürüyebilir)
        bool arenaInside;
        void LateUpdate()
        {
            if (Dead) return;
            Separate();
            if (!World.ArenaCenter.HasValue) { arenaInside = false; return; }
            if (team == Team.Player || arenaInside) transform.position = World.ClampArena(transform.position, radius);
            else if (KS.FlatDist(transform.position, World.ArenaCenter.Value) <= World.ArenaRadius - radius) arenaInside = true;
        }

        /// <summary>
        /// Birimler iç içe girmesin: yarıçap toplamından yakın olan her birimden uzaklaşır (yumuşak).
        /// Ağır olan (boss) daha az itilir; ara sahnede ve ölü birimlerde kapalı.
        /// </summary>
        void Separate()
        {
            if (!BlockActive || immovable) return;
            float myW = isBoss ? 0.15f : 1f;
            Vector3 push = Vector3.zero; var p = transform.position;
            foreach (var o in All)
            {
                if (o == this || o == null || o.Dead || !o.isActiveAndEnabled) continue;
                var d = p - o.transform.position; d.y = 0;
                float min = radius + o.radius, dist = d.magnitude;
                if (dist >= min) continue;
                if (dist < 0.001f) d = new Vector3(Mathf.Sin(GetInstanceID()), 0, Mathf.Cos(GetInstanceID()));
                float otherW = o.immovable ? 0f : o.isBoss ? 0.15f : 1f;
                float share = myW / Mathf.Max(0.01f, myW + otherW);
                push += d.normalized * (min - dist) * share;
            }
            // Üst üste doğanlar / itilenler birkaç karede tamamen ayrılır (eskiden 0.12 m sınırı yüzünden iç içe kalıyorlardı)
            if (push.sqrMagnitude > 1e-6f) transform.position = World.Resolve(p + Vector3.ClampMagnitude(push, 0.35f), radius);
        }

        /// <summary>Çarpışma ara sahnede kapalı (karakterler sahneye göre elle dizilir).</summary>
        static bool BlockActive => GameManager.I == null || GameManager.I.state != GameManager.State.Cutscene;

        /// <summary>
        /// Sert birim çarpışması: hareket başka bir birimin içine giremez, kenarından kayar.
        /// Zaten iç içe olan birim uzaklaşabilir ama daha fazla yaklaşamaz.
        /// </summary>
        Vector3 BlockByUnits(Vector3 from, Vector3 to)
        {
            if (!BlockActive) return to;
            for (int pass = 0; pass < 2; pass++)
                foreach (var o in All)
                {
                    if (o == this || o == null || o.Dead || !o.isActiveAndEnabled) continue;
                    var op = o.transform.position;
                    float min = radius + o.radius;
                    float dx = to.x - op.x, dz = to.z - op.z, dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist >= min) continue;
                    float before = KS.FlatDist(from, op);
                    if (dist >= before - 1e-4f) continue;   // uzaklaşıyor: serbest
                    float keep = Mathf.Min(min, before);    // iç içeyse en azından yaklaşmasın
                    Vector3 n = dist > 1e-4f ? new Vector3(dx / dist, 0, dz / dist) : (from - op).Flat().normalized;
                    if (n.sqrMagnitude < 0.5f) n = transform.right;
                    to = new Vector3(op.x + n.x * keep, to.y, op.z + n.z * keep);   // daire kenarına it: teğet yönde kayar
                }
            return to;
        }

        /// <summary>Yakın dövüşçü hedefe ne kadar yaklaşsın: saldırı menzilinin ucundan vurur, gövdeler değmez.</summary>
        public static float MeleeStop(Unit self, Unit target)
        {
            float reach = self.attackRange + target.radius;
            return Mathf.Max(reach * 0.9f, self.radius + target.radius + 0.25f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Dead) return;
            if (shieldTime > 0) shieldTime -= dt;
            if (invulnerable > 0) invulnerable -= dt;
            if (stunTime > 0) stunTime -= dt;
            if (castDur > 0f && castT < castDur) castT += dt;
            if (burnTime > 0)
            {
                burnTime -= dt;
                burnTick -= dt;
                if (burnTick <= 0)
                {
                    burnTick = 0.5f;
                    TakeDamage(burnDps * 0.5f, burnSource, false, true, true);
                    Fx.Burst(Pos + Vector3.up * 0.8f, new Color(1f, 0.45f, 0.1f), 5, 1.2f, 0.25f, 0.5f, -0.3f);
                }
            }
            // Birimlerin iç içe girmesi: Move içinde sert engel (BlockByUnits) + LateUpdate'te Separate
        }

        public void SetBurn(float dps, float dur, Unit src)
        {
            if (dps <= 0) return;
            burnDps = Mathf.Max(burnDps, dps);
            burnTime = Mathf.Max(burnTime, dur);
            burnSource = src;
        }

        /// <summary>Arena (WoW): menzilli atış ve büyüler kaçınılamaz — vuran taraf TakeDamage çağrısı boyunca açar.</summary>
        public static bool NoDodge;
        public float dodgeChance;   // 0..1, sadece kahraman (Hero.RecalcStats)

        /// <summary>Kaçış: saldırganın vuruş yönüne dik yana hızlı bir adım, arkada soluk iz, kısa "Kaçtı!" yazısı.</summary>
        System.Collections.IEnumerator DodgeStep(Unit src)
        {
            var away = (Pos - src.Pos).Flat().normalized; if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            var side = Vector3.Cross(Vector3.up, away) * (UnityEngine.Random.value < 0.5f ? 1f : -1f);
            var dir = (side * 0.8f + away * 0.4f).normalized;
            FloatingText.Show(Pos + Vector3.up * hpBarHeight, "Dodge!", new Color(0.7f, 0.9f, 1f), 0.7f);
            Fx.Burst(Pos + Vector3.up * 0.6f, new Color(0.7f, 0.85f, 1f, 0.6f), 10, 2f, 0.25f, 0.35f, 0f, false);
            AudioFX.Play("dash", 0.4f, 0.1f);
            var from = Pos; var to = World.Resolve(from + dir * 1.1f, radius);
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.16f)
            {
                transform.position = Vector3.Lerp(from, to, 1f - (1f - k) * (1f - k));
                yield return null;
            }
            transform.position = to;
        }

        public const float EnemyCritChance = 0.1f;
        public void TakeDamage(float amount, Unit src, bool crit = false, bool showNumber = true, bool isBurn = false)
        {
            if (Dead || amount <= 0) return;
            if (BotDamageMul > 1f && src != null && src.team == Team.Player && team == Team.Enemy) amount *= BotDamageMul;   // bot testi: dövüşler kısa sürsün
            if (invulnerable > 0) return;   // dokunulmazken (Ay Adımı, ara sahne) yazı yok
            if (src != null && src.isBoss && team == Team.Player) amount *= BossAI.DamageScaleNow;   // denge
            // Gerçek kaçınma: kahraman yakın dövüş vuruşlarının bir kısmından yana kayarak kaçar (görünür kaçış hareketi)
            if (src != null && !isBurn && !NoDodge && dodgeChance > 0 && UnityEngine.Random.value < dodgeChance) { Dodged?.Invoke(); StartCoroutine(DodgeStep(src)); return; }   // dodgeChance sadece kahraman ve arena dövüşçülerinde > 0
            // Düşman kritiği (WoW): kahramana gelen vuruşların %10'u 1.5 kat; tepki animasyonu sadece bunlarda oynar
            if (team == Team.Player && src != null && src.team == Team.Enemy && !crit && !isBurn && UnityEngine.Random.value < EnemyCritChance) { crit = true; amount *= 1.5f; }
            float reduced = amount * 100f / (100f + armor * 6f);
            if (shieldTime > 0) reduced *= 0.5f;
            // Kalkanlı birim: önden gelen vuruşun büyük kısmını keser (arkasından/yandan vurmak gerekir)
            if (frontBlock > 0 && src != null && !isBurn && Vector3.Dot(transform.forward.Flat().normalized, (src.Pos - Pos).Flat().normalized) > 0.35f)
            {
                reduced *= 1f - frontBlock;
                Fx.Burst(Pos + Vector3.up * 1f + transform.forward * 0.5f, new Color(1f, 0.85f, 0.5f), 10, 3f, 0.1f, 0.3f, 1.5f, true, 0.15f);
                AudioFX.Play("hit", 0.3f, 0.2f);
            }
            reduced = Mathf.Max(1f, Mathf.Round(reduced));
            if (absorb > 0f)
            {
                float take = Mathf.Min(absorb, reduced); absorb -= take; reduced -= take;
                if (reduced <= 0f) { if (showNumber) FloatingText.Show(Pos + Vector3.up * hpBarHeight, "Absorbed", new Color(0.75f, 0.6f, 1f), 0.75f); Damaged?.Invoke(0f, src); return; }
            }
            hp -= reduced;
            if (Casting && castInterruptible && src != null && Hero.I != null && src == Hero.I.unit && Time.time < Hero.AbilityHitUntil) Interrupt(src);
            // Uzaktan isabet (ok, sapan, büyü küresi): kaynak 3.5 m'den uzaktaysa ayrı tepki klibi (kullanıcı, 2.12 gece)
            // Kullanıcı (2.12 gece): her hasarda sarsılmasın, sadece kritik hasarda tepki animasyonu
            if (!isBurn && crit && rig) rig.Hit(src != null && (src.Pos - Pos).Flat().magnitude > 3.5f);
            Damaged?.Invoke(reduced, src);
            if (showNumber)
            {
                Color c = team == Team.Player ? new Color(1f, 0.35f, 0.3f) : isBurn ? new Color(1f, 0.6f, 0.2f) : crit ? new Color(1f, 0.85f, 0.2f) : Color.white;
                // Kahramanın aldığı hasar biraz küçük (WoW: gelen hasar ikincil), verdiği hasar hedef başına birleşir
                FloatingText.Damage(isBurn ? (object)(this.GetInstanceID() * 2 + 1) : this, Pos + Vector3.up * hpBarHeight, reduced, c, crit && team != Team.Player, team == Team.Player ? 0.8f : 1f);
            }
            if (!isBurn) Fx.Burst(Pos + Vector3.up * 0.8f, team == Team.Enemy ? new Color(1f, 0.9f, 0.7f) : new Color(1f, 0.4f, 0.3f), crit ? 14 : 7, 3.5f, 0.2f, 0.35f, 1f, true);
            if (hp <= 0)
            {
                hp = 0;
                Die(src);
            }
        }

        // 3.12 TBC azalan etki (DR): arenada aynı birime art arda gelen sersemletmeler %100 → %50 → %25 → bağışık;
        // son sersemletme bittikten 15 sn sonra sıfırlanır (bot106: Rogue Warlock'u 4 sn'lik sersemletmelerle sürekli kilitledi)
        float stunDrEnd = -99f; int stunDrN;
        public int StunDrStage => Time.time - stunDrEnd > 15f ? 0 : stunDrN;
        public void Stun(float dur)
        {
            if (Dead) return;
            if (GetComponent<KediSovalye.PvP.ArenaFighter>() != null && dur > 0.7f)   // Arena163: Guardian'ın 0.6 sn mini sersemletmesi DR saymaz
            {
                if (Time.time - stunDrEnd > 15f) stunDrN = 0;
                float k = stunDrN == 0 ? 1f : stunDrN == 1 ? 0.5f : stunDrN == 2 ? 0.25f : 0f;
                if (k <= 0f) { FloatingText.Show(Pos + Vector3.up * (hpBarHeight + 0.2f), "IMMUNE", Color.white, 0.9f); return; }
                stunDrN++; dur *= k;
                stunDrEnd = Mathf.Max(stunDrEnd, Time.time + dur);
            }
            stunTime = Mathf.Max(stunTime, isBoss ? dur * 0.4f : dur);
            if (Casting) { castInterrupted = true; castDur = 0f; }   // sersemletme büyüyü bozar
            var af = GetComponent<KediSovalye.PvP.ArenaFighter>();   // 3.12: arenadaki oyuncuya yazı yerine kontrol kaybı simgesi gösterilir
            if (af == null || !af.isPlayer) FloatingText.Show(Pos + Vector3.up * (hpBarHeight + 0.2f), "STUNNED", new Color(1f, 0.95f, 0.5f), 0.9f);
        }

        public void Heal(float amount)
        {
            if (Dead) return;
            float before = hp;
            hp = Mathf.Min(maxHp, hp + amount);
            if (hp - before >= 1) FloatingText.Show(Pos + Vector3.up * hpBarHeight, "+" + (hp - before).ToString("0"), new Color(0.4f, 1f, 0.5f), 1.1f);
        }

        void Die(Unit killer)
        {
            if (rig) rig.Die();
            if (marker) Destroy(marker);
            AudioFX.Play("die", 0.5f);
            Died?.Invoke(this, killer);
        }

        /// <summary>Engellerden kayarak yönlü hareket.</summary>
        float stepT;
        // Oturaklı hareket: hız anında değil kısa bir ivmeyle artar/azalır; keskin dönüşte önce yavaşlar (yerinde döner).
        float curSpeed; Vector3 lastDir;
        public float CurrentSpeed => curSpeed;
        const float AccelTime = 0.22f, DecelTime = 0.14f;
        /// <summary>Çevik kontrol (kahraman, kullanıcı 2.12 gece: "kontrol etmekte zorlanıyorum"): anında hızlanır/durur,
        /// keskin dönüşte yavaşlamaz, yönü hemen döner. Düşmanlar ve Aldric ağır kalır.</summary>
        public bool snappy;
        float Accel => snappy ? 0.07f : AccelTime;
        float Decel => snappy ? 0.05f : DecelTime;

        /// <summary>keepFacing: yüz dönmez (WoW geri yürüme / yana kayma).</summary>
        /// <summary>Anında dur (dövüşte ayak kaymasın): hız sıfırlanır, koşu animasyonu söner.</summary>
        public void StopNow()
        {
            curSpeed = 0f;
            if (rig) rig.speed01 = Mathf.MoveTowards(rig.speed01, 0f, Time.deltaTime * 6f);
        }

        public void Move(Vector3 dir, float dt, float speedMul = 1f, bool keepFacing = false)
        {
            dir.y = 0;
            float full = moveSpeed * speedMul;
            if (dir.sqrMagnitude < 0.0001f)
            {
                // Durma: kısa bir yavaşlama (hemen kesilmez), sonra bekleme pozuna yumuşak geçiş
                curSpeed = Mathf.MoveTowards(curSpeed, 0f, Mathf.Max(0.01f, moveSpeed) / Decel * dt);
                if (curSpeed > 0.05f && lastDir.sqrMagnitude > 0.5f) transform.position = World.Resolve(BlockByUnits(Pos, Pos + lastDir * curSpeed * dt), radius);
                if (rig) rig.speed01 = Mathf.Lerp(rig.speed01, moveSpeed > 0 ? curSpeed / moveSpeed : 0, dt * 12f);
                return;
            }
            dir.Normalize();
            var before = Pos;
            // Keskin dönüşte yavaşla: arkaya dönerken neredeyse yerinde döner
            float turn = keepFacing ? 0f : Vector3.Angle(transform.forward.Flat(), dir);
            float want = snappy ? full : full * (turn > 110f ? 0.3f : turn > 50f ? 0.7f : 1f);
            curSpeed = Mathf.MoveTowards(curSpeed, want, (curSpeed < want ? full / Accel : full / Decel) * dt);
            lastDir = snappy ? dir : Vector3.Slerp(lastDir.sqrMagnitude > 0.5f ? lastDir : dir, dir, Mathf.Clamp01(dt * 14f)).normalized;
            var target = BlockByUnits(Pos, Pos + lastDir * curSpeed * dt);
            transform.position = World.Resolve(target, radius);
            if (!keepFacing) Face(dir, dt, snappy ? 22f : 10f);
            float moved = KS.FlatDist(before, Pos) / Mathf.Max(0.0001f, full * dt);
            if (rig) rig.speed01 = Mathf.Lerp(rig.speed01, Mathf.Clamp01(moved), dt * 10f);
            if (team == Team.Player && Hero.I != null && Hero.I.unit == this && moved > 0.3f)
            {
                stepT -= dt;
                if (stepT <= 0) { stepT = 0.34f; AudioFX.Step(); }
            }
        }

        /// <summary>Hedefe doğru yürü; takılırsa yana kaçarak engeli dolan.</summary>
        public bool MoveTo(Vector3 target, float stopDist, float dt, float speedMul = 1f)
        {
            var to = (target - Pos).Flat();
            if (to.magnitude <= stopDist) { Move(Vector3.zero, dt); return true; }
            var dir = to.normalized;
            var before = Pos;
            if (stuckT > 0)
            {
                stuckT -= dt;
                dir = (dir + Vector3.Cross(Vector3.up, dir) * 1.4f).normalized;
            }
            Move(dir, dt, speedMul);
            if (curSpeed > moveSpeed * speedMul * 0.6f && KS.FlatDist(before, Pos) < curSpeed * dt * 0.25f && stuckT <= 0) stuckT = 0.6f;   // ivmelenirken takılma sanılmasın
            return false;
        }

        public float turnMul = 1f;   // <1: ağır dönüş (zırhlı şövalye)

        public void Face(Vector3 dir, float dt, float speed = 10f)
        {
            speed *= turnMul;
            dir.y = 0;
            if (dir.sqrMagnitude < 0.0001f) return;
            var q = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, q, Mathf.Clamp01(dt * speed));
        }

        public void FaceInstant(Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        public static Unit Nearest(Vector3 from, Team team, float maxDist, Unit except = null)
        {
            Unit best = null;
            float bd = maxDist;
            foreach (var u in All)
            {
                if (u.Dead || u.team != team || u == except || u.stealthed) continue;
                float d = KS.FlatDist(from, u.Pos);
                if (d < bd) { bd = d; best = u; }
            }
            return best;
        }

        public static List<Unit> InRadius(Vector3 c, float r, Team team)
        {
            var list = new List<Unit>();
            foreach (var u in All)
                if (!u.Dead && u.team == team && KS.FlatDist(c, u.Pos) <= r + u.radius) list.Add(u);
            return list;
        }

        /// <summary>Önündeki koni içindeki birimler.</summary>
        public static List<Unit> InCone(Vector3 c, Vector3 fwd, float r, float angleDeg, Team team)
        {
            var list = new List<Unit>();
            fwd.y = 0; fwd.Normalize();
            foreach (var u in All)
            {
                if (u.Dead || u.team != team) continue;
                var to = (u.Pos - c).Flat();
                if (to.magnitude > r + u.radius) continue;
                if (to.magnitude < 0.6f || Vector3.Angle(fwd, to) <= angleDeg * 0.5f) list.Add(u);
            }
            return list;
        }
    }

    /// <summary>
    /// Kahraman ve dostlarının görsellerini siluet katmanına (KS.LayerHeroXRay) alır: bir duvarın/kulenin arkasında kalınca
    /// URP "HeroXRay" özelliği görünmeyen kısmı altın siluet olarak çizer. Sonradan eklenen parçalar (yeni kılıç, ekipman)
    /// için saniyede bir yeniden uygulanır. Portre/mini harita katmanındaki parçalara dokunmaz.
    /// </summary>
    public class XRayLayer : MonoBehaviour
    {
        float t; Unit unit; bool? lastOn;
        void Start() { unit = GetComponent<Unit>(); Apply(true); }
        void Update()
        {
            t -= Time.unscaledDeltaTime;
            if (t > 0f) return;
            t = 0.25f;
            // Siluet bir oynanış yardımı: ara sahnelerde (sinematik kamera) ve ölüyken kapalı
            bool on = unit != null && !unit.Dead && (CameraRig.I == null || !CameraRig.I.InOrbit);
            Apply(on);
        }
        void Apply(bool on)
        {
            int want = on ? KS.LayerHeroXRay : 0;
            if (lastOn == on && on == false) return;   // kapalıyken her seferinde gezinme
            lastOn = on;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                int l = r.gameObject.layer;
                if (l == KS.LayerPortrait || l == KS.LayerMinimap) continue;
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (r.bounds.size.y < 0.08f) continue;   // yassı: seçim halkası, gölge diski (zeminle aynı derinlikte titrerdi)
                if (l != want && (l == 0 || l == KS.LayerHeroXRay)) r.gameObject.layer = want;
            }
        }
    }
}
