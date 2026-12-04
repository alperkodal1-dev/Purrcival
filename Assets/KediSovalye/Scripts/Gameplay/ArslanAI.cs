using System.Collections;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Ulti: Aldric the Undying. Kahramanı korur, büyük alan darbeleriyle savaşır, süresi dolunca ışığa dönüşür.</summary>
    public class ArslanAI : MonoBehaviour
    {
        public Unit unit;
        Hero owner;
        public float lifetime = 25f;
        public float remaining;
        float attackTimer;
        bool busy;
        Unit target;
        ParticleSystem aura;
        float healCd = 3f, novaCd = 6f;
        public bool permanent;   // Bölüm IV: süre sınırı yok

        static readonly string[] Lines =
        {
            "My oath still stands!",
            "By the light of the Moonstone!",
            "I've got your back, little knight!",
            "Let the darkness retreat!"
        };

        public static ArslanAI Spawn(Vector3 pos, float yaw, Hero owner)
        {
            var go = new GameObject("Aldric_the_Undying");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var u = go.AddComponent<Unit>();
            u.team = Team.Player;
            u.displayName = "Aldric the Undying";
            u.maxHp = 700 + owner.Level * 60;
            u.armor = 14;
            u.damage = (42 + owner.Level * 6) * 1.4f;   // vuruşlar daha ağır ve seyrek (1.8 sn)
            u.attackRange = 2.6f;
            u.attackCooldown = 1.25f;
            u.moveSpeed = 5f;
            u.radius = 0.75f;
            u.hpBarHeight = 3.6f;
            var ai = go.AddComponent<ArslanAI>();
            ai.unit = u; ai.owner = owner; ai.remaining = ai.lifetime;
            var rig = Models.Arslan(go.transform);
            u.Init(rig, new Color(0.4f, 0.9f, 1f), 1.6f);
            go.AddComponent<XRayLayer>();   // engel arkasında altın siluet
            go.AddComponent<HeavyKnight>();
            go.AddComponent<GroundSnap>();   // ayaklar zemine otursun (bekleme animasyonunda havada sallanıyordu)
            u.Died += (a, b) => ai.StartCoroutine(ai.Vanish());
            ai.aura = Fx.Loop(go.transform, new Vector3(0, 0.3f, 0), new Color(0.4f, 0.85f, 1f), 18, 0.8f, 0.25f, 1.4f, -0.4f, 0.8f, true);
            FloatingText.Show(pos + Vector3.up * 4f, KS.Pick(Lines, new KS.Rng(Random.Range(0, 999))), new Color(0.6f, 0.95f, 1f), 1.2f);
            go.AddComponent<SpawnRise>();
            ai.baseHp = u.maxHp; ai.baseArmor = u.armor; ai.baseDmg = u.damage;
            GearVisuals.Refresh(go, true);   // Aldric'e takılan miğfer/zırh/çizme görünür
            ai.ApplyGearStats();
            return ai;
        }

        float lastCombat = -99f;
        bool engaged;
        public float baseHp, baseArmor, baseDmg;
        /// <summary>Aldric'e takılan ekipmanın statları (can, zırh, hasar %) eklenir.</summary>
        public void ApplyGearStats()
        {
            if (unit == null || baseHp <= 0f) return;
            float hp = 0, ar = 0, dp = 0;
            foreach (var g in Gear.AldricEquipped()) { hp += g.hp; ar += g.armor; dp += g.dmgPct; }
            float pct = unit.maxHp > 0 ? unit.hp / unit.maxHp : 1f;
            unit.maxHp = baseHp + hp * 2f; unit.hp = unit.maxHp * pct;   // Aldric ağır şövalye: can bonusu iki kat
            unit.armor = baseArmor + ar; unit.damage = baseDmg * (1f + dp);
        }

        /// <summary>Yakında düşman yoksa 4 sn sonra kılıç sırta, düşman yaklaşınca ele.</summary>
        void UpdateSheath()
        {
            var rig = unit.rig;
            if (rig == null || rig.backSocket == null) return;
            if (Unit.Nearest(unit.Pos, Team.Enemy, 9f) != null || busy) lastCombat = Time.time;
            bool want = Time.time - lastCombat > 4f && !rig.Busy;
            if (want != rig.sheathed) rig.SetSheathed(want);
        }

        void Update()
        {
            if (unit.Dead) return;
            float dt = Time.deltaTime;
            UpdateSheath();
            if (!GameManager.CanControl) { unit.Move(Vector3.zero, dt); return; }
            if (!permanent) remaining -= dt;
            if (remaining <= 0) { unit.hp = 0; StartCoroutine(Vanish()); enabled = false; return; }
            healCd -= dt; novaCd -= dt;
            // Kutsal Lütuf: kedinin canı azalınca ya da düzenli aralıklarla can basar
            var cat = owner != null ? owner.unit : null;
            if (!busy && cat != null && !cat.Dead && healCd <= 0)
            {
                float pct = cat.hp / cat.maxHp;
                if (pct < 0.4f) { healCd = 10f; StartCoroutine(Busy(Skills.HolyHeal(unit, cat, 0.35f, true), 1.2f)); return; }
                if (pct < 0.85f) { healCd = 8f; StartCoroutine(Busy(Skills.HolyHeal(unit, cat, 0.15f, false), 1f)); return; }
            }
            // Aslan'ın Alevi: etrafında 3+ düşman varsa
            if (!busy && novaCd <= 0 && Unit.InRadius(unit.Pos, 6f, Team.Enemy).Count >= 3)
            {
                novaCd = 14f;
                StartCoroutine(Busy(Skills.FireNova(unit, unit.damage * 3f, Team.Enemy, 7f), 1.5f));
                return;
            }
            if (attackTimer > 0) attackTimer -= dt;
            if (busy) { unit.Move(Vector3.zero, dt); return; }

            // ---- Bire bir evre (WoW raid düellosu): Aldric arenanın kenarına çekilir, kahraman boss'la yalnız kalır
            if (DuelActive)
            {
                unit.invulnerable = Mathf.Max(unit.invulnerable, 0.3f);
                var c = World.ArenaCenter ?? DuelBoss.Pos;
                var away = (owner.unit.Pos - DuelBoss.Pos).Flat(); if (away.sqrMagnitude < 0.01f) away = -DuelBoss.transform.forward;
                float rr = World.ArenaCenter.HasValue ? World.ArenaRadius * 0.85f : 12f;
                var edge = World.Resolve(c + away.normalized * rr, unit.radius);
                if (KS.FlatDist(unit.Pos, edge) > 1.2f) unit.MoveTo(edge, 0.6f, dt);
                else { unit.Move(Vector3.zero, dt); unit.Face(DuelBoss.Pos - unit.Pos, dt, 3f); }
                return;
            }

            // ---- Boss yeteneklerinden kaçış (kullanıcı, 2.12 gece): uyarı halkası/konisi içindeyse yana kayar (Great Sword Strafe)
            var esc = DangerEscape(unit.Pos, unit.radius);
            if (esc.HasValue)
            {
                var dir = (esc.Value - unit.Pos).Flat();
                if (dir.magnitude > 0.3f && Vector3.Dot(dir.normalized, transform.right) > 0.35f && unit.rig != null && unit.rig.animator != null
                    && unit.rig.animator.HasState(0, Animator.StringToHash("Strafe")))
                { StartCoroutine(Busy(SideStep(dir.normalized), 0.85f)); return; }
                if (dir.magnitude > 0.3f && unit.rig != null && unit.rig.HasRoll && Time.time - lastRoll > 3f)
                { lastRoll = Time.time; StartCoroutine(Busy(Hero.RollCo(unit, dir.normalized, 4.5f), 1.15f)); return; }   // Stand To Roll
                unit.Move(dir.normalized, dt, 1.25f);   // yuvarlanma beklemedeyse koşarak çık
                return;
            }

            if (target == null || target.Dead || KS.FlatDist(target.Pos, owner.unit.Pos) > 14f)
                target = Unit.Nearest(unit.Pos, Team.Enemy, 12f);

            if (target != null)
            {
                float reach = unit.attackRange + target.radius;
                float dist = KS.FlatDist(unit.Pos, target.Pos);
                // Gecikme payı: menzile girince ancak hedef belirgin uzaklaşırsa tekrar yürür (yürü-dur titremesi ayakları kaydırıyordu)
                if ((!engaged && dist > reach) || (engaged && dist > reach + 0.9f)) { engaged = false; unit.MoveTo(target.Pos, Unit.MeleeStop(unit, target), dt); }
                else
                {
                    engaged = true;
                    unit.StopNow();   // kayarak yavaşlama yok: ayaklar sabit
                    if (Vector3.Angle(transform.forward.Flat(), (target.Pos - unit.Pos).Flat()) > 25f) unit.Face(target.Pos - unit.Pos, dt, 6f);
                    // Boss yetenek atarken (büyü çubuğu) saldırıya girişmez, bekler ve izler (kaçış yukarıda)
                    var bai = target.isBoss ? target.GetComponent<BossAI>() : null;
                    bool bossCasting = bai != null && bai.castName != null && Time.time - bai.castStart < 2.2f;
                    if (attackTimer <= 0 && !bossCasting) { StartCoroutine(Strike()); if (target.isBoss) attackTimer += 0.9f; }
                }
            }
            else
            {
                // Kahramanın sağ arkasında dur
                var slot = owner.unit.Pos - owner.transform.forward * 1.8f + owner.transform.right * 1.6f;
                if (KS.FlatDist(unit.Pos, slot) > 1.2f) unit.MoveTo(slot, 0.6f, dt, 1.1f);
                else { unit.Move(Vector3.zero, dt); unit.Face(owner.transform.forward, dt, 4f); }
            }
        }

        float furyT;

        /// <summary>Bölüm IV: R tuşu — Aldric'in Öfkesi (geçici çift hasar).</summary>
        public void Fury(float dur)
        {
            if (furyT <= 0) unit.damage *= 2f;
            furyT = dur;
            Fx.Pillar(unit.Pos, new Color(1f, 0.5f, 0.2f), 12f, 1f, 2f);
            AudioFX.Play("roar", 0.8f, 0);
            StartCoroutine(FuryEnd());
        }

        IEnumerator FuryEnd()
        {
            while (furyT > 0) { furyT -= Time.deltaTime; yield return null; }
            unit.damage /= 2f;
        }

        /// <summary>
        /// Aslan Yüreği Hücumu (kullanıcının Mixamo "Two Hand Sword Combo" klibi): Aldric ileri adımlarla dört ağır iki elli vuruş yapar;
        /// her vuruş öndeki düşmanlara hasar verir, sonuncusu en ağırı: yere şok dalgası + sersemletme. Oynanan Aldric (E) ve yardımcı Aldric kullanır.
        /// </summary>
        /// <param name="speed">Klip hızı (hikâye: HeavyKnight temposu 0.85; arena 4.12 gece: WoW gibi seri → 1.25)</param>
        public static IEnumerator LionheartOnslaught(Unit u, Team enemies, float speed = 0.85f)
        {
            float Dur = 3.3f / speed;   // klip 99 kare / 30 fps
            float[] hitAt = { 0.78f, 1.57f, 2.0f, 2.75f };   // 5.12: Two Hand Sword Combo vuruş kareleri 20/40/51/70 (tempo 0.85)
            for (int i = 0; i < hitAt.Length; i++) hitAt[i] *= 0.85f / speed;
            if (u.rig != null) u.rig.comboSpeed = speed;
            u.rig?.Play("combo", Dur);
            AudioFX.Play("roar", 0.5f, 0);
            float t = 0; int hi = 0; var gold = new Color(1f, 0.75f, 0.35f);
            while (t < Dur && !u.Dead)
            {
                t += Time.deltaTime;
                if (hi < hitAt.Length && t >= hitAt[hi])
                {
                    bool last = hi == hitAt.Length - 1;
                    u.transform.position = World.Resolve(u.Pos + u.transform.forward * 0.45f, u.radius);   // her vuruşta ileri adım
                    AudioFX.Play(last ? "slam" : "swing", 0.9f, 0.05f);
                    Fx.Slash(u.Pos, u.transform.eulerAngles.y + (hi % 2 == 0 ? 25f : -25f), gold, 3.4f, 150f, 0.3f);
                    bool any = false;
                    foreach (var h in Unit.InCone(u.Pos, u.transform.forward, 3.4f, 150f, enemies))
                    {
                        bool crit = Random.value < 0.15f;
                        h.TakeDamage(u.damage * (last ? 2.2f : 1.2f) * (crit ? 2 : 1), u, crit);
                        if (last) h.Stun(4f);   // 5.12: sersemletmeler 4 sn
                        any = true;
                    }
                    if (last)
                    {
                        var c = u.Pos + u.transform.forward * 1.8f;
                        Fx.Shockwave(c, gold, 4.2f, 0.5f);
                        Fx.Burst(c + Vector3.up * 0.3f, gold, 40, 5f, 0.3f, 0.7f, 1f, true, 1.2f);
                        CameraRig.I?.Shake(0.3f, 0.35f);
                    }
                    else if (any) CameraRig.I?.Shake(0.1f, 0.12f);
                    if (any) AudioFX.Play("hit", 0.8f);
                    hi++;
                }
                yield return null;
            }
        }

        float lastOnslaught = -99f, lastRoll = -99f;

        // ---------------------------------------------------------------- Boss dövüşü: düello evresi ve kaçış
        /// <summary>Düello: bu süreye kadar Aldric dövüşe karışmaz (bossun bazı evreleri kahramanla bire bir).</summary>
        public static float DuelUntil; public static Unit DuelBoss;
        static bool DuelActive => DuelBoss != null && !DuelBoss.Dead && Time.time < DuelUntil;

        public static void StartDuel(Unit boss, float dur)
        {
            if (Object.FindObjectOfType<ArslanAI>() == null || boss == null) return;   // Aldric yoksa düello uyarısı da yok
            DuelBoss = boss; DuelUntil = Time.time + dur;
            UI.I?.RaidWarning(string.Format(Loc.T("DUEL! Face {0} alone!"), Loc.T(boss.displayName)), new Color(1f, 0.8f, 0.35f), 3f);
            UI.I?.Toast(Loc.T("Aldric: This fight is yours alone, Purrcival. Show it what you are!"));
        }
        public static void EndDuel() { DuelBoss = null; DuelUntil = 0f; }

        /// <summary>Uyarı alanı (halka ya da koni) içindeyse dışına çıkış noktası; değilse null. Arena geneli (r &gt; 12) sayılmaz.</summary>
        public static Vector3? DangerEscape(Vector3 pos, float radius)
        {
            foreach (var tg in TelegraphFx.Active)
            {
                if (tg == null) continue;
                var cpos = tg.transform.position; float r = tg.Radius;
                var d = (pos - cpos).Flat(); if (d.magnitude > r + radius || r > 12f) continue;
                var dir = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.right;
                return cpos + dir * (r + radius + 1f);
            }
            foreach (var cf in ConeFx.Active)
            {
                if (cf == null) continue;
                var o = cf.transform.position; var to = (pos - o).Flat();
                if (to.magnitude > cf.range + radius || Vector3.Angle(cf.transform.forward, to) > cf.angle * 0.5f + 8f) continue;
                return pos + Vector3.Cross(Vector3.up, cf.transform.forward).normalized * 4f * (Vector3.Dot(to, cf.transform.right) >= 0 ? 1f : -1f);
            }
            return null;
        }

        /// <summary>Yana kayma (Mixamo Great Sword Strafe): yüzü bossa dönük, sağa hızlı adımlar.</summary>
        IEnumerator SideStep(Vector3 dir)
        {
            unit.rig.PlayState("Strafe", 0.12f);
            for (float t = 0; t < 0.8f && !unit.Dead; t += Time.deltaTime)
            {
                transform.position = World.Resolve(unit.Pos + dir * 4.2f * Time.deltaTime, unit.radius);
                yield return null;
            }
        }

        /// <summary>
        /// Kutsal ışık (kullanıcı, 2.12 gece: "cast yaparken holy light üstüne gelsin"): büyü süresince gökten Aldric'in üstüne
        /// yumuşak altın huzme iner, tepeden aşağı ışık zerreleri yağar, ayağının altında parlayan halka, büyü bitince söner.
        /// </summary>
        public static void HolyLight(Transform t, float dur)
        {
            if (t == null) return;
            var mb = t.GetComponent<MonoBehaviour>();
            if (mb != null) mb.StartCoroutine(HolyLightCo(t, Mathf.Clamp(dur, 0.8f, 3.5f)));
        }

        static IEnumerator HolyLightCo(Transform t, float dur)
        {
            var gold = new Color(1f, 0.88f, 0.55f);
            var root = new GameObject("KutsalIsik").transform; root.SetParent(t, false);
            Fx.Pillar(t.position, new Color(gold.r, gold.g, gold.b, 0.45f), 16f, dur + 0.4f, 1.3f);
            var motes = Fx.Loop(root, Vector3.up * 6f, gold, 45, 0.6f, 0.1f, 1.4f, 0.9f, 1.1f, true);   // tepeden aşağı yağan zerreler
            var ring = KS.Part(root, KS.Quad, Mat.FxAdd(new Color(gold.r, gold.g, gold.b, 0.5f), Tex.SoftDot()), Vector3.up * 0.05f, Vector3.one * 3.2f, new Vector3(90, 0, 0), shadows: false);
            var spot = new GameObject("kutsalSpot").AddComponent<Light>(); spot.transform.SetParent(root, false);
            spot.transform.localPosition = Vector3.up * 9f; spot.transform.localRotation = Quaternion.Euler(90, 0, 0);
            spot.type = LightType.Spot; spot.spotAngle = 30f; spot.range = 14f; spot.color = gold; spot.intensity = 0f; spot.shadows = LightShadows.None;
            AudioFX.Play("heal", 0.6f, 0);
            for (float k = 0; k < dur && t != null; k += Time.deltaTime)
            {
                float a = Mathf.Min(1f, k / 0.35f) * Mathf.Min(1f, (dur - k) / 0.4f);
                spot.intensity = 9f * a;
                if (ring) ring.transform.localScale = Vector3.one * (3.2f + Mathf.Sin(k * 4f) * 0.15f);
                yield return null;
            }
            if (motes) motes.Stop();
            if (root) Object.Destroy(root.gameObject, 1.5f);
            if (spot) spot.intensity = 0f;
        }

        /// <summary>Aldric'in normal vuruşları (kullanıcının Mixamo klipleri): sırayla Standing Melee Attack Horizontal / Downward.</summary>
        // Saldırı klipleri kırpıldı (Attack 14-66, Attack2 12-60; 3.12): doğal hızda (HeavyKnight 0.85 × 1.176 = 1.0) oynar, kılıç ~0.57 sn'de iner
        // Arena178 (kullanıcı: "WoW tarzı hızlı olacak şekilde seç ya da hızlandır, fight akışına göre"): savuruşlar 1.35 kat hızlı —
        // kılıç ~0.4 sn'de iner (eskiden 0.57/0.73 sn: yavaş, rakip çoktan uzaklaşıyordu)
        const float SwingFast = 1.35f;
        public const float CritAnimSpeed = SwingFast;   // kritik (Great Sword Jump Attack) da hızlı
        public const float SwingAnimSpeed = SwingFast / 0.85f, SwingDur = 1.27f / SwingFast, SwingImpact = 0.57f / SwingFast, Swing2Dur = 0.9f / SwingFast, Swing2Impact = 0.73f / SwingFast;   // 5.12: Attack = Great Sword Downward Slash, Attack2 = kullanıcının Two Hand Sword Combo kesiti (18-44); eski Power Slash dönüyordu   // 4.12: Mixamo Great Sword Power/Downward Slash (iki elli)

        /// <summary>Kombo: Aldric hedefin yanına ışınlanır ve kılıcını yere vurur.</summary>
        public void JoinCombo(Vector3 center)
        {
            StartCoroutine(Busy(ComboCo(center), 1.3f));
        }

        IEnumerator ComboCo(Vector3 center)
        {
            var side = World.Resolve(center + (unit.Pos - center).Flat().normalized * 2.2f, unit.radius);
            Fx.Burst(unit.Pos + Vector3.up * 1.5f, new Color(0.6f, 0.9f, 1f), 30, 3f, 0.3f, 0.5f, 0, true);
            transform.position = side;
            Fx.Burst(unit.Pos + Vector3.up * 1.5f, new Color(0.6f, 0.9f, 1f), 30, 3f, 0.3f, 0.5f, 0, true);
            unit.FaceInstant(center - unit.Pos);
            unit.rig.Play("slam", 1.1f);
            yield return null;
        }

        IEnumerator Busy(IEnumerator skill, float lockTime)
        {
            busy = true;
            StartCoroutine(skill);
            yield return new WaitForSeconds(lockTime);
            busy = false;
        }

        IEnumerator Strike()
        {
            busy = true;
            attackTimer = unit.attackCooldown;
            if (Time.time - lastOnslaught > 14f && unit.rig != null && unit.rig.animator != null && unit.rig.animator.HasState(0, Animator.StringToHash("Combo")))
            {
                lastOnslaught = Time.time;
                yield return LionheartOnslaught(unit, Team.Enemy);
                busy = false;
                yield break;
            }
            // Kullanıcı (2.12 gece): vuruşlar sırayla değişir: yatay kesik (Horizontal) → tepeden darbe (Downward); her üçüncüde
            // tepeden darbe yere şok dalgası da çıkarır
            bool slam = comboStep % 4 == 3;
            string act = comboStep % 2 == 0 ? "attack" : "attack2";
            comboStep++;
            float dur = SwingDur;
            unit.rig.Play(act, dur);
            float impact = SwingImpact;
            yield return new WaitForSeconds(impact - 0.18f);
            AudioFX.Play("swing", 0.7f);   // ses kılıç inerken
            yield return new WaitForSeconds(0.18f);
            if (unit.Dead) { busy = false; yield break; }
            if (slam)
            {
                var c = unit.Pos + transform.forward * 1.6f;
                Fx.Shockwave(c, new Color(0.5f, 0.9f, 1f), 3.6f, 0.45f);
                Fx.Burst(c + Vector3.up * 0.3f, new Color(0.5f, 0.9f, 1f), 30, 4f, 0.3f, 0.6f, 1f, true, 1f);
                foreach (var h in Unit.InRadius(c, 3.5f, Team.Enemy)) h.TakeDamage(unit.damage * 1.6f, unit);
                CameraRig.I.Shake(0.25f, 0.3f);
                AudioFX.Play("slam", 0.9f);
            }
            else
            {
                Fx.Slash(unit.Pos, transform.eulerAngles.y + (act == "attack" ? 25f : -25f), new Color(0.55f, 0.92f, 1f), 3f, 150f, 0.28f);
                bool any = false;
                foreach (var h in Unit.InCone(unit.Pos, transform.forward, 3f, 150f, Team.Enemy))
                {
                    bool crit = Random.value < 0.15f;
                    h.TakeDamage(unit.damage * (crit ? 2 : 1), unit, crit);
                    any = true;
                }
                if (any) { AudioFX.Play("hit", 0.8f); CameraRig.I.Shake(0.08f, 0.12f); }
            }
            yield return new WaitForSeconds(dur - impact);   // toparlanma bitene dek yürümez (kayma yok)
            busy = false;
        }
        int comboStep;

        public IEnumerator Vanish()
        {
            FloatingText.Show(unit.Pos + Vector3.up * 4f, "Your quest is not over, little knight...", new Color(0.6f, 0.95f, 1f), 1f);
            if (aura) aura.Stop();
            Fx.Pillar(unit.Pos, new Color(0.5f, 0.9f, 1f), 14f, 1.2f, 1.6f);
            Fx.Burst(unit.Pos + Vector3.up * 1.5f, new Color(0.6f, 0.95f, 1f), 60, 3f, 0.3f, 1.5f, -0.8f, true, 1f);
            // Yavaşça yükselir, ışık zerrelerine dağılarak küçülür, en sonda yumuşak bir parlama
            float t = 0; const float Dur = 2.2f;
            var start = transform.localScale; var p0 = transform.position;
            var motes = Fx.Loop(transform, Vector3.up * 1.2f, new Color(0.65f, 0.95f, 1f), 30, 0.9f, 0.12f, 1.6f, -1.2f, 0.9f, true);
            while (t < Dur)
            {
                t += Time.deltaTime;
                float k = t / Dur, e = k * k * (3 - 2 * k);
                transform.position = p0 + Vector3.up * 1.4f * e;
                float s = Mathf.Lerp(1f, 0.05f, Mathf.Clamp01((k - 0.35f) / 0.65f));
                transform.localScale = new Vector3(start.x * s, start.y * Mathf.Lerp(1f, 1.15f, e) * Mathf.Max(s, 0.2f), start.z * s);
                if (Random.value < 0.3f) Fx.Burst(transform.position + Vector3.up * Random.Range(0.5f, 2.5f), new Color(0.6f, 0.95f, 1f), 4, 1.5f, 0.12f, 1.2f, -1f, true);
                yield return null;
            }
            Fx.Burst(transform.position + Vector3.up * 1.2f, new Color(0.8f, 1f, 1f), 40, 2.5f, 0.2f, 1.4f, -1.2f, true, 0.6f);
            AudioFX.Play("magic", 0.6f, 0);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Işıktan beliriş (kullanıcı, 2.12 gece: "bir anda büyüyerek beliriyor, kalitesiz"): model büyümez; görünmez başlar,
    /// yerden yükselen ışık zerreleri ve yumuşak ışık toplanır, ~0.6 sn'de hafif bir parlamayla tam boyda belirir.
    /// </summary>
    public class SpawnRise : MonoBehaviour
    {
        const float ShowAt = 0.6f, End = 1.4f;
        float t; bool shown; Light glow; ParticleSystem motes;
        readonly System.Collections.Generic.HashSet<Renderer> wasOff = new System.Collections.Generic.HashSet<Renderer>();
        static readonly Color Holy = new Color(0.75f, 0.92f, 1f);
        void Start()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (!r.enabled) wasOff.Add(r);
            Hide();
            motes = Fx.Loop(transform, Vector3.up * 0.2f, Holy, 40, 1.4f, 0.08f, 1.1f, -1.4f, 0.9f, true);
            var lg = new GameObject("belirisIsigi"); lg.transform.SetParent(transform, false); lg.transform.localPosition = Vector3.up * 1.4f;
            glow = lg.AddComponent<Light>(); glow.type = LightType.Point; glow.color = Holy; glow.range = 6f; glow.intensity = 0f; glow.shadows = LightShadows.None;
            Fx.Shockwave(transform.position + Vector3.up * 0.05f, Holy, 2.2f, 0.9f);
        }
        void Hide() { foreach (var r in GetComponentsInChildren<Renderer>(true)) if (!wasOff.Contains(r) && !(r is ParticleSystemRenderer) && !(r is TrailRenderer)) r.enabled = false; }
        void Update()
        {
            t += Time.deltaTime;
            if (!shown)
            {
                Hide();   // sonradan eklenen parçalar (gözler, kılıç) da erken görünmesin
                if (glow) glow.intensity = Mathf.Lerp(0f, 2.4f, t / ShowAt);
                if (t >= ShowAt)
                {
                    shown = true;
                    foreach (var r in GetComponentsInChildren<Renderer>(true)) if (!wasOff.Contains(r)) r.enabled = true;
                    Fx.Burst(transform.position + Vector3.up * 1.2f, Holy, 26, 1.8f, 0.14f, 0.9f, -0.5f, true, 0.6f);
                    if (motes) motes.Stop();
                }
            }
            else if (glow) glow.intensity = Mathf.Lerp(2.4f, 0f, (t - ShowAt) / (End - ShowAt));
            if (t >= End) { if (glow) Destroy(glow.gameObject); Destroy(this); }
        }
    }

    /// <summary>
    /// Ağır zırhlı şövalye hissi: animasyonlar %15 yavaş (adımlar, savuruşlar ağırlaşır), yürüme hızı animasyona uygun düşer
    /// (ayak kayması olmaz), dönüşler yavaş ve yumuşak. Poz klibi (TitleKnight) oynarken karışmaz.
    /// </summary>
    public class HeavyKnight : MonoBehaviour
    {
        static readonly int[] FastStates = { Animator.StringToHash("LionStrike"), Animator.StringToHash("Pummel"), Animator.StringToHash("Shout"), Animator.StringToHash("Instant") };
        static readonly int[] FastStatesU = { Animator.StringToHash("LionStrikeU"), Animator.StringToHash("PummelU"), Animator.StringToHash("ShoutU"), Animator.StringToHash("InstantU") };
        public float tempo = 0.85f;
        public float turnMul = 0.45f;   // arena (5.12): 0.85 — yavaş dönünce etrafında dolaşan rakibe hiç vuramıyordu
        Unit u; Rig rig; bool applied;
        void Start()
        {
            u = GetComponent<Unit>(); rig = GetComponentInChildren<Rig>();
            if (u != null && !applied) { applied = true; u.moveSpeed *= tempo; u.turnMul = turnMul; u.attackCooldown /= tempo; u.damage /= tempo; }
        }
        void LateUpdate()
        {
            if (rig == null || rig.animator == null || GetComponent<TitleKnight>() != null) return;
            // Adım eşitlemeli karakterde yürürken/koşarken animasyon hızına dokunma (Rig ayak kaymasın diye ayarlıyor)
            if (rig.runRef > 0f && rig.action == "") return;
            // Mixamo saldırı klipleri (Horizontal/Downward ~2.4 sn) oyunda 1.6 kat hızlı: vuruş ~1.8 sn, kılıç inerken hasar
            if (Time.timeScale <= 0.5f) return;
            if (rig.action == "roll") { rig.animator.speed = Rig.RollAnimSpeed; return; }
            if (rig.action == "combo") { rig.animator.speed = rig.comboSpeed; return; }   // Onslaught kendi hızını verir (vuruş anları ona göre)
            // Kullanıcı (4.12 gece): "skill hareketlerini incele, seri olsun, WoW tarzı" — yetenek klipleri (PlaySkill eylem adı koymaz:
            // LionStrike, Pummel, Shout, Instant) 0.85 tempoda ağır kalıyor, hasar da kılıç inmeden geliyordu (kod 1.35x'e göre bekliyor)
            // → otomatik saldırıyla aynı hız (klip 1.35x)
            bool skill = false;
            if (rig.action == "")
            {
                var st = rig.animator.GetCurrentAnimatorStateInfo(0); var nx = rig.animator.GetNextAnimatorStateInfo(0);
                foreach (var h in FastStates) if (st.shortNameHash == h || nx.shortNameHash == h) { skill = true; break; }
                if (!skill && rig.animator.layerCount > 1)
                {
                    var su = rig.animator.GetCurrentAnimatorStateInfo(1);
                    foreach (var h in FastStatesU) if (su.shortNameHash == h) { skill = true; break; }
                }
            }
            rig.animator.speed = tempo * (rig.action == "attack" || rig.action == "attack2" || rig.action == "slam" || rig.action == "cleave" || skill ? ArslanAI.SwingAnimSpeed : rig.action == "crit" ? ArslanAI.CritAnimSpeed : 1f);
        }
    }
}
