using System.Collections;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Fare ordusunun yapay zekâsı: devriye/bekle → fark et → kovala → saldır → geri dön.</summary>
    public class EnemyAI : MonoBehaviour
    {
        public Unit unit;
        public Models.RatKind kind;
        /// <summary>Denge: sıradan düşman hasarı (ölümlü bot testinde kamplar Bölüm I'de 4 kez öldürdü).</summary>
        public const float TrashDamageScale = 0.65f;
        public Vector3 home;
        public bool alerted;
        public float leash = 20f;
        bool returning; float returnT;   // zincirden koptu, kampına dönüyor (en fazla 8 sn: yol kapalıysa takılmasın)
        public System.Action<EnemyAI> onDeath;

        Unit target;
        float attackTimer;
        float healT = 3f;   // büyücü: yaralı arkadaşı iyileştirme beklemesi
        float thinkT;
        protected bool busy;

        public static EnemyAI Spawn(Models.RatKind kind, Vector3 pos, float yaw = 180f, Transform parent = null)
        {
            var go = new GameObject("Fare_" + kind);
            if (parent) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var u = go.AddComponent<Unit>();
            u.team = Team.Enemy;
            EnemyAI ai = kind == Models.RatKind.Kral ? go.AddComponent<RatKingAI>() : kind == Models.RatKind.Kaptan ? go.AddComponent<CaptainAI>() : go.AddComponent<EnemyAI>();
            ai.unit = u; ai.kind = kind; ai.home = pos;
            switch (kind)
            {
                case Models.RatKind.Asker:
                    u.displayName = "Gnawling Soldier"; u.maxHp = 70; u.damage = 9; u.moveSpeed = 3.6f; u.attackRange = 1.2f; u.attackCooldown = 1.3f;
                    u.xpReward = 25; u.goldReward = 3; u.radius = 0.38f; u.hpBarHeight = 1.4f; break;
                case Models.RatKind.Sapanci:
                    u.displayName = "Gnawling Slinger"; u.maxHp = 50; u.damage = 8; u.moveSpeed = 3.3f; u.attackRange = 8f; u.attackCooldown = 2f;
                    u.xpReward = 30; u.goldReward = 4; u.radius = 0.38f; u.hpBarHeight = 1.4f; break;
                case Models.RatKind.Buyucu:
                    u.displayName = "Gnawling Shaman"; u.maxHp = 60; u.damage = 13; u.moveSpeed = 3.2f; u.attackRange = 9f; u.attackCooldown = 2.4f;
                    u.xpReward = 40; u.goldReward = 5; u.radius = 0.38f; u.hpBarHeight = 1.5f; break;
                case Models.RatKind.Okcu:
                    u.displayName = "Gnawling Archer"; u.maxHp = 55; u.damage = 10; u.moveSpeed = 3.4f; u.attackRange = 11f; u.attackCooldown = 2.2f;
                    u.xpReward = 32; u.goldReward = 4; u.radius = 0.38f; u.hpBarHeight = 1.5f; break;
                case Models.RatKind.Kalkan:
                    u.displayName = "Gnawling Shieldbearer"; u.maxHp = 150; u.damage = 12; u.moveSpeed = 3.0f; u.attackRange = 1.3f; u.attackCooldown = 1.7f; u.armor = 6;
                    u.frontBlock = 0.7f;   // önden gelen hasarın %70'ini kalkanla keser: arkasına dolaş
                    u.xpReward = 45; u.goldReward = 6; u.radius = 0.48f; u.hpBarHeight = 1.7f; break;
                case Models.RatKind.Iri:
                    u.displayName = "Brute Rat"; u.maxHp = 230; u.damage = 20; u.moveSpeed = 2.9f; u.attackRange = 1.6f; u.attackCooldown = 1.8f; u.armor = 4;
                    u.xpReward = 70; u.goldReward = 10; u.radius = 0.55f; u.hpBarHeight = 1.9f; break;
                case Models.RatKind.Kaptan:
                    u.displayName = "Captain Gnasher"; u.maxHp = 1100; u.damage = 22; u.moveSpeed = 3.2f; u.attackRange = 2f; u.attackCooldown = 1.7f; u.armor = 6;
                    u.xpReward = 250; u.goldReward = 60; u.radius = 1.1f * Models.BossGrow; u.isBoss = true; u.hpBarHeight = 3.8f * Models.BossGrow; u.attackRange = 2.5f * Models.BossGrow; u.showHpBar = false; u.aggroRange = 12f; break;
                case Models.RatKind.Kral:
                    u.displayName = "King Gnawrath"; u.maxHp = 2800; u.damage = 26; u.moveSpeed = 3f; u.attackRange = 2.2f; u.attackCooldown = 1.6f; u.armor = 8;
                    u.xpReward = 500; u.goldReward = 150; u.radius = 1.05f * Models.BossGrow; u.isBoss = true; u.hpBarHeight = 3.6f * Models.BossGrow; u.attackRange = 2.7f * Models.BossGrow; u.showHpBar = false; u.aggroRange = 14f; break;
            }
            // Bölüm ilerledikçe biraz güçlensinler
            float chap = GameManager.I != null ? GameManager.I.Chapter : 0;
            if (!u.isBoss) { u.maxHp *= 1f + chap * 0.25f; u.damage *= (1f + chap * 0.2f) * TrashDamageScale; }
            // Elit: Brute Rat her zaman, diğer fareler %15 ihtimalle
            if (!u.isBoss && (kind == Models.RatKind.Iri || Random.value < 0.15f))
            {
                u.isElite = true;
                u.maxHp *= 1.8f; u.damage *= 1.4f; u.armor += 3;
                u.xpReward *= 2; u.goldReward *= 3;
                u.displayName = "Elite " + u.displayName;
            }
            var rig = Models.Rat(go.transform, kind);
            if (u.isElite)
            {
                go.transform.localScale = Vector3.one * 1.15f;
                Fx.Loop(go.transform, new Vector3(0, 0.2f, 0), new Color(1f, 0.8f, 0.3f), 8, 0.4f, 0.18f, 1.2f, -0.3f, 0.5f, true);
            }
            u.Init(rig, new Color(1f, 0.25f, 0.25f), kind == Models.RatKind.Kral ? 2f : 1f);
            u.Died += ai.OnDied;
            return ai;
        }

        /// <summary>Fare olmayan sıradan düşman (ör. ejderha yavrusu).</summary>
        public static EnemyAI SpawnCustom(string name, Vector3 pos, Transform parent, System.Func<Transform, Rig> model,
            float hp, float dmg, float speed, float range, float radius, int xp, float barHeight)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 180, 0);
            var u = go.AddComponent<Unit>();
            u.team = Team.Enemy; u.displayName = name;
            u.maxHp = hp; u.damage = dmg; u.moveSpeed = speed; u.attackRange = range; u.attackCooldown = 1.3f;
            u.radius = radius; u.xpReward = xp; u.goldReward = 0; u.hpBarHeight = barHeight;
            var ai = go.AddComponent<EnemyAI>();
            ai.unit = u; ai.kind = Models.RatKind.Asker; ai.home = pos;
            u.Init(model(go.transform), new Color(1f, 0.25f, 0.25f));
            u.Died += ai.OnDied;
            return ai;
        }

        protected virtual void OnDied(Unit self, Unit killer)
        {
            var hero = Hero.I;
            if (hero != null)
            {
                hero.AddXp(unit.xpReward);
                SaveSystem.Data.gold += unit.goldReward;
                // Altın yazısı gösterilmez (ekran sade kalsın; altın sayacı HUD'da artar)
                AudioFX.Play("coin", 0.4f);
            }
            Fx.Burst(unit.Pos + Vector3.up * 0.5f, Pal.UIGold, 12, 2.5f, 0.18f, 0.7f, 1.5f, true);
            Loot.OnEnemyDied(unit);
            AudioFX.Play("die", 0.6f);
            Fx.Burst(unit.Pos + Vector3.up * 0.5f, new Color(0.75f, 0.72f, 0.7f, 0.85f), 26, 2.2f, 0.9f, 1.1f, -0.4f, false, 0.6f);
            Fx.Burst(unit.Pos + Vector3.up * 0.8f, unit.isElite || unit.isBoss ? new Color(1f, 0.75f, 0.25f) : new Color(1f, 1f, 1f), unit.isElite ? 30 : 14, 4f, 0.18f, 0.5f, 1f, true, 0.3f);
            if (unit.isElite || unit.isBoss) PackFx.Spawn("death_elite", unit.Pos + Vector3.up * 0.6f, unit.isBoss ? 1.3f : 0.8f, 2.5f);
            else PackFx.Spawn("death", unit.Pos + Vector3.up * 0.4f, 0.6f, 1.5f);
            onDeath?.Invoke(this);
            Destroy(gameObject, 3f);
            enabled = false;
        }

        protected virtual void Update()
        {
            if (unit.Dead) return;
            float dt = Time.deltaTime;
            if (!GameManager.CanControl && !GameManager.Simulating) { unit.Move(Vector3.zero, dt); return; }
            if (attackTimer > 0) attackTimer -= dt;
            if (unit.stunTime > 0) { unit.Move(Vector3.zero, dt); return; }
            if (busy) { unit.Move(Vector3.zero, dt); return; }

            thinkT -= dt;
            if (thinkT <= 0)
            {
                thinkT = 0.25f;
                // WC3 creep: zincirden kopan düşman kampına varana dek kimseyi hedef almaz (eskiden sınırda ileri geri titriyordu)
                if (returning && (KS.FlatDist(unit.Pos, home) < 2f || Time.time - returnT > 8f)) returning = false;
                var near = returning ? null : Unit.Nearest(unit.Pos, Team.Player, alerted ? 30f : unit.aggroRange);
                if (near != null)
                {
                    if (!alerted) Alert();
                    target = near;
                }
                if (target != null && (target.Dead || KS.FlatDist(unit.Pos, home) > leash)) { if (!target.Dead) { returning = true; returnT = Time.time; } target = null; alerted = false; }
            }

            if (target == null)
            {
                if (KS.FlatDist(unit.Pos, home) > 0.5f) unit.MoveTo(home, 0.3f, dt, 1.1f);
                else unit.Move(Vector3.zero, dt);
                // Kampına dönen düşman (WC3 creep) hızla iyileşir: kovalayıp bırakınca can yenilenir
                if (!unit.isBoss && unit.hp < unit.maxHp) unit.hp = Mathf.Min(unit.maxHp, unit.hp + unit.maxHp * 0.12f * dt);
                return;
            }

            float d = KS.FlatDist(unit.Pos, target.Pos);
            float reach = unit.attackRange + target.radius;
            if (kind == Models.RatKind.Buyucu)
            {
                healT -= dt;
                if (healT <= 0)
                {
                    healT = 1f;
                    var ally = HurtAlly(9f);
                    if (ally != null) { healT = 7f; StartCoroutine(HealAlly(ally)); return; }
                }
            }
            if ((kind == Models.RatKind.Sapanci || kind == Models.RatKind.Buyucu || kind == Models.RatKind.Okcu) && d < 3.5f)
            {
                // Sapancı mesafesini korur
                unit.Move(unit.Pos - target.Pos, dt, 0.9f);
                return;
            }
            if (d > reach) unit.MoveTo(target.Pos, Unit.MeleeStop(unit, target), dt);   // menzilin ucundan vurur, gövdeler değmez
            else
            {
                unit.Move(Vector3.zero, dt);
                unit.Face(target.Pos - unit.Pos, dt, 10f);
                // PvP hissi: rolüne göre okunaklı (uyarılı) özel yetenek
                if (!unit.isBoss && specialT <= Time.time)
                {
                    IEnumerator sp = null; float next = 9f;
                    switch (kind)
                    {
                        case Models.RatKind.Kalkan: sp = ShieldBash(target); next = 9f; break;
                        case Models.RatKind.Iri: sp = BruteSmash(target); next = 10f; break;
                        case Models.RatKind.Asker: sp = Rend(target); next = 10f; break;
                        case Models.RatKind.Okcu: sp = Volley(target); next = 11f; break;
                        case Models.RatKind.Sapanci: sp = AimedShot(target); next = 10f; break;
                    }
                    specialT = Time.time + next + Random.Range(0f, 3f);
                    if (sp != null) { StartCoroutine(sp); return; }
                }
                if (kind == Models.RatKind.Iri && !frenzied && unit.hp < unit.maxHp * 0.3f) Frenzy();
                if (attackTimer <= 0) StartCoroutine(Attack(target));
            }
        }

        public void Alert()
        {
            if (alerted) return;
            alerted = true;
            FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "!", new Color(1f, 0.3f, 0.2f), 1.5f);
            if (!unit.isBoss) Barks.Rat(unit, 0.6f);
            // Yakındaki arkadaşlarını da uyandır
            foreach (var u in Unit.All)
            {
                if (u == unit || u.team != Team.Enemy || u.Dead) continue;
                if (KS.FlatDist(u.Pos, unit.Pos) < 7f)
                {
                    var ai = u.GetComponent<EnemyAI>();
                    if (ai != null && !ai.alerted) { ai.alerted = true; }
                }
            }
        }

        float specialT = 3f;

        /// <summary>Hedef gizlendi (rogue): izini kaybeder.</summary>
        public void LoseTarget(Unit u) { if (target == u) target = null; }

        /// <summary>Kalkanlı fare: kalkanını kaldırır (0.7 sn uyarı), öne atılıp vurur; isabet ederse sersemletir ve geri iter.</summary>
        IEnumerator ShieldBash(Unit t)
        {
            busy = true;
            var red = new Color(1f, 0.35f, 0.2f);
            var dir = (t.Pos - unit.Pos).Flat().normalized;
            var hitPos = unit.Pos + dir * 1.6f;
            Fx.Telegraph(hitPos, 1.3f, 1.0f, new Color(red.r, red.g, red.b, 0.7f));
            unit.BeginCast("Shield Bash", 1.0f, false);
            FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "!", red, 1.2f);
            unit.rig.Play("cast", 1.0f);
            yield return new WaitForSeconds(1.0f);
            if (unit.Dead || unit.stunTime > 0) { busy = false; yield break; }
            unit.rig.Play("attack", 0.5f);
            transform.position = World.Resolve(unit.Pos + dir * 0.8f, unit.radius);
            AudioFX.Play("slam", 0.6f);
            Fx.Shockwave(hitPos, red, 1.3f, 0.3f);
            foreach (var u in Unit.InRadius(hitPos, 1.3f, Team.Player))
            {
                u.TakeDamage(unit.damage * 0.8f, unit);
                if (!u.isBoss) { u.Stun(0.9f); u.transform.position = World.Resolve(u.Pos + dir * 1.5f, u.radius); }
            }
            yield return new WaitForSeconds(0.5f);
            busy = false;
        }

        /// <summary>İri fare: sopasını kaldırır (1 sn uyarı çemberi), yere vurur; alanda kalan ağır hasar alır.</summary>
        IEnumerator BruteSmash(Unit t)
        {
            busy = true;
            var orange = new Color(1f, 0.55f, 0.15f);
            var p = t.Pos;
            Fx.Telegraph(p, 1.9f, 1.4f, new Color(orange.r, orange.g, orange.b, 0.7f));
            unit.BeginCast("Crushing Blow", 1.4f, false);
            unit.FaceInstant(p - unit.Pos);
            unit.rig.Play("slam", 1.5f);
            yield return new WaitForSeconds(1.4f);
            if (unit.Dead || unit.stunTime > 0) { busy = false; yield break; }
            Fx.Shockwave(p, orange, 1.9f, 0.35f);
            Fx.Burst(p + Vector3.up * 0.2f, new Color(0.6f, 0.5f, 0.4f), 18, 3f, 0.3f, 0.6f, 0.8f, false, 0.6f);
            AudioFX.Play("slam", 0.8f);
            CameraRig.I?.Shake(0.12f, 0.15f);
            foreach (var u in Unit.InRadius(p, 1.9f, Team.Player)) u.TakeDamage(unit.damage * 1.7f, unit);
            yield return new WaitForSeconds(0.6f);
            busy = false;
        }

        // ---------------------------------------------------------------- WoW tarzı büyü (isim çubuğunda)
        bool frenzied;
        /// <summary>Büyü yap: isim çubuğunun altında dolan çubuk; kesilebilirse kahramanın yeteneği keser.</summary>
        protected IEnumerator CastFor(string name, float dur, bool interruptible, Unit face)
        {
            unit.BeginCast(name, dur, interruptible);
            unit.rig.Play("cast", dur);
            while (unit.Casting && !unit.Dead)
            {
                if (face != null && !face.Dead) unit.Face(face.Pos - unit.Pos, Time.deltaTime, 6f);
                yield return null;
            }
        }
        protected bool CastOk => !unit.Dead && !unit.castInterrupted;

        /// <summary>Asker: Yarık — kısa hazırlık, isabet ederse 6 sn kanama.</summary>
        IEnumerator Rend(Unit t)
        {
            if (t == null || KS.FlatDist(unit.Pos, t.Pos) > unit.attackRange + t.radius + 0.4f) yield break;
            busy = true;
            yield return CastFor("Rend", 0.7f, false, t);
            if (CastOk && t != null && !t.Dead && KS.FlatDist(unit.Pos, t.Pos) <= unit.attackRange + t.radius + 0.6f)
            {
                unit.rig.Play("attack", 0.5f);
                t.TakeDamage(unit.damage * 0.8f, unit);
                t.SetBurn(unit.damage * 0.18f, 6f, unit);
                FloatingText.Show(t.Pos + Vector3.up * (t.hpBarHeight + 0.2f), "Bleeding", new Color(0.9f, 0.15f, 0.15f), 0.9f);
                Fx.Burst(t.Pos + Vector3.up * 0.9f, new Color(0.7f, 0.05f, 0.05f), 16, 2.5f, 0.15f, 0.5f, 3f, false, 0.2f);
                AudioFX.Play("claw", 0.7f);
            }
            yield return new WaitForSeconds(0.4f);
            busy = false;
        }

        /// <summary>Okçu: Ok Yağmuru — hedefin olduğu yere uzun uyarılı ok yağdırır (kaçılabilir).</summary>
        IEnumerator Volley(Unit t)
        {
            if (t == null) yield break;
            busy = true;
            var p = t.Pos; var col = new Color(0.95f, 0.75f, 0.3f);
            Fx.Telegraph(p, 2.6f, 2.4f, new Color(col.r, col.g, col.b, 0.65f));
            yield return CastFor("Volley", 1.8f, false, t);
            if (CastOk)
            {
                unit.rig.Play("attack", 0.5f);
                AudioFX.Play("swing", 0.5f);
                yield return new WaitForSeconds(0.6f);
                for (int i = 0; i < 7; i++) Fx.Burst(p + new Vector3(Random.Range(-2f, 2f), 0.2f, Random.Range(-2f, 2f)), new Color(0.6f, 0.45f, 0.3f), 6, 2f, 0.12f, 0.3f, 2f);
                Fx.Shockwave(p, col, 2.6f, 0.3f);
                foreach (var u in Unit.InRadius(p, 2.6f, Team.Player)) u.TakeDamage(unit.damage * 1.6f, unit);
            }
            yield return new WaitForSeconds(0.3f);
            busy = false;
        }

        /// <summary>Sapancı: Nişanlı Atış — uzun, kesilebilir nişan; tamamlanırsa ağır taş.</summary>
        IEnumerator AimedShot(Unit t)
        {
            if (t == null) yield break;
            busy = true;
            yield return CastFor("Aimed Shot", 2f, true, t);
            if (CastOk && t != null && !t.Dead)
            {
                unit.rig.Play("attack", 0.5f);
                Projectile.Fire(unit, unit.Pos + Vector3.up * 1f + transform.forward * 0.4f, t, 16f, unit.damage * 2.2f, new Color(0.85f, 0.7f, 0.5f), false);
                AudioFX.Play("swing", 0.6f);
            }
            yield return new WaitForSeconds(0.3f);
            busy = false;
        }

        /// <summary>İri fare: canı %30'un altına inince Çılgınlık — daha hızlı vurur, kızıl hale.</summary>
        void Frenzy()
        {
            frenzied = true;
            unit.attackCooldown *= 0.7f; unit.moveSpeed *= 1.15f;
            FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.4f), "Frenzy!", new Color(1f, 0.25f, 0.15f), 1.2f);
            Fx.Loop(transform, Vector3.up * 0.8f, new Color(1f, 0.2f, 0.1f), 14, 0.6f, 0.25f, 0.8f, -0.4f, unit.radius, true);
            AudioFX.Play("roar", 0.5f);
        }

        Unit HurtAlly(float range)
        {
            Unit best = null; float bestPct = 0.7f;
            foreach (var u in Unit.All)
            {
                if (u.team != Team.Enemy || u.Dead || u.isBoss) continue;
                if (KS.FlatDist(u.Pos, unit.Pos) > range) continue;
                float pct = u.hp / u.maxHp;
                if (pct < bestPct) { bestPct = pct; best = u; }
            }
            return best;
        }

        /// <summary>Büyücü: asasını kaldırır, yaralı arkadaşına yeşil ışıkla can basar (WC3 şaman gibi).</summary>
        IEnumerator HealAlly(Unit ally)
        {
            busy = true;
            unit.FaceInstant(ally.Pos - unit.Pos);
            var green = new Color(0.45f, 1f, 0.3f);
            Fx.Burst(unit.Pos + Vector3.up * 1.4f, green, 12, 1.5f, 0.15f, 0.5f, 0.5f, true);
            // WoW: uzun, kesilebilir şifa büyüsü (yetenekle vur -> kesilir)
            yield return CastFor("Healing Wave", 2.2f, true, ally);
            if (!CastOk) { busy = false; yield break; }
            unit.rig.Play("attack", 0.5f);
            if (!unit.Dead && ally != null && !ally.Dead)
            {
                ally.Heal(ally.maxHp * 0.3f);
                Fx.Burst(ally.Pos + Vector3.up * 0.8f, green, 20, 2f, 0.18f, 0.8f, -1.5f, true, 0.5f);
                Fx.Shockwave(ally.Pos, green, 1.2f, 0.35f);
                AudioFX.Play("heal", 0.35f);
            }
            yield return new WaitForSeconds(0.3f);
            busy = false;
        }

        IEnumerator Attack(Unit t)
        {
            busy = true;
            attackTimer = unit.attackCooldown * Random.Range(0.9f, 1.15f);
            if (kind == Models.RatKind.Buyucu)
            {
                yield return CastFor("Venom Bolt", 1.4f, true, t);
                if (!CastOk) { busy = false; yield break; }
            }
            unit.rig.Play(kind == Models.RatKind.Iri ? "slam" : "attack", kind == Models.RatKind.Iri ? 0.9f : 0.6f);
            AudioFX.Play("enemy_swing", 0.35f);
            Barks.Rat(unit, 0.2f);
            yield return new WaitForSeconds(kind == Models.RatKind.Iri ? 0.6f : 0.3f);
            if (!unit.Dead && t != null && !t.Dead)
            {
                if (kind == Models.RatKind.Buyucu)
                {
                    Projectile.Fire(unit, unit.Pos + Vector3.up * 1.3f + transform.forward * 0.4f, t, 9f, unit.damage, new Color(0.45f, 1f, 0.3f), true);
                    AudioFX.Play("magic", 0.3f);
                }
                else if (kind == Models.RatKind.Okcu)
                {
                    Projectile.Fire(unit, unit.Pos + Vector3.up * 1.1f + transform.forward * 0.4f, t, 17f, unit.damage, new Color(0.55f, 0.4f, 0.25f), false);
                    AudioFX.Play("swing", 0.25f);
                }
                else if (kind == Models.RatKind.Sapanci)
                {
                    Projectile.Fire(unit, unit.Pos + Vector3.up * 1f + transform.forward * 0.4f, t, 11f, unit.damage, new Color(0.6f, 0.55f, 0.5f), false);
                    AudioFX.Play("swing", 0.3f);
                }
                else if (KS.FlatDist(unit.Pos, t.Pos) <= unit.attackRange + t.radius + 0.5f)
                {
                    t.TakeDamage(unit.damage * Random.Range(0.85f, 1.15f), unit);
                    AudioFX.Play(Random.value < 0.5f ? "claw" : "bite", 0.6f);
                    Fx.Burst(t.Pos + Vector3.up * 0.9f, new Color(1f, 0.35f, 0.25f), 10, 3f, 0.12f, 0.35f, 2f, true, 0.2f);
                    if (kind == Models.RatKind.Iri) { Fx.Shockwave(t.Pos, new Color(0.8f, 0.6f, 0.4f), 1.6f, 0.3f); CameraRig.I.Shake(0.15f, 0.2f); }
                }
            }
            yield return new WaitForSeconds(0.25f);
            busy = false;
        }
    }

    /// <summary>King Gnawrath: 3 evre. Alan darbesi, büyü mermileri, asker çağırma; son evrede öfkelenir.</summary>
    public class RatKingAI : BossAI
    {
        protected override int Tier => 3;
        protected override float SkillInterval() => phase >= 2 ? 3f : 4.2f;

        protected override Line[] PhaseLines(int ph) => ph == 1
            ? new[] { new Line("king", "Guards! GUARDS! Protect your king!") }
            : new[] { new Line("king", "You think you've won? My whole army is coming, kitty!") };
        protected override Line[] EnrageLines() => new[] { new Line("king", "ENOUGH! I'll make a rug out of you, kitty!") };

        bool poisoned;

        protected override void CheckPhases()
        {
            // Yarı canda: zehir şişesi fırlatır (kahraman sersemler + zehirlenir), duman bombasıyla salonun öbür ucuna kaçar
            if (!poisoned && HpPct < 0.5f) { poisoned = true; StartCoroutine(PoisonFlee()); return; }
            if (phase == 0 && HpPct < 0.7f) { phase = 1; onPhase?.Invoke(1); PhaseBanner(1); StartCoroutine(PhaseTalk(1, Intermission(Models.RatKind.Kalkan, Models.RatKind.Okcu, Models.RatKind.Buyucu))); }
            else if (phase == 1 && HpPct < 0.4f) { phase = 2; onPhase?.Invoke(2); PhaseBanner(2); StartCoroutine(PhaseTalk(2, SummonAdds(Models.RatKind.Iri, Models.RatKind.Sapanci, Models.RatKind.Asker, Models.RatKind.Sapanci))); }
        }

        IEnumerator PoisonFlee()
        {
            busy = true;
            yield return Talk(new[] { new Line("king", "Hehehe! Half my fur for your whole hide? Never! Taste THIS!") });
            var t = Target;
            if (t != null)
            {
                var green = new Color(0.45f, 0.95f, 0.25f);
                unit.FaceInstant(t.Pos - unit.Pos);
                unit.rig.Play("attack", 0.7f);
                AudioFX.Play("swing", 0.7f);
                yield return new WaitForSeconds(0.25f);
                // Kavisli uçan şişe; düşeceği yer yeşil uyarıyla önceden görünür (kaçmak için kısa süre)
                var land = t.Pos;
                Fx.Telegraph(land, 3f, 0.9f, new Color(green.r, green.g, green.b, 0.7f));
                var flask = KS.Node("ZehirSisesi", transform.parent, unit.Pos + Vector3.up * 2.2f);
                KS.Part(flask, KS.Sphere, Mat.Lit(green, 0.2f, 0.8f, green * 1.5f), Vector3.zero, Vector3.one * 0.4f);
                KS.Part(flask, KS.Cylinder, Mat.Lit(KS.Hex("7a5a3a"), 0, 0.3f), new Vector3(0, 0.25f, 0), new Vector3(0.14f, 0.09f, 0.14f));
                var from = flask.position; float k = 0;
                while (k < 1f)
                {
                    k += Time.deltaTime / 0.9f;
                    flask.position = Vector3.Lerp(from, land, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 4f;
                    flask.Rotate(400 * Time.deltaTime, 200 * Time.deltaTime, 0);
                    yield return null;
                }
                Destroy(flask.gameObject);
                Fx.Burst(land + Vector3.up * 0.3f, green, 60, 6f, 0.4f, 1f, 2f, true, 0.5f);
                Fx.Shockwave(land, green, 4f, 0.6f);
                AudioFX.Play("slam", 0.8f);
                foreach (var u in Unit.InRadius(land, 3f, Team.Player))
                {
                    u.Stun(2.2f);
                    u.SetBurn(10f, 4f, unit);
                    FloatingText.Show(u.Pos + Vector3.up * 2.6f, "POISONED!", green, 1.1f);
                }
                yield return new WaitForSeconds(0.5f);
            }
            // Kaçış: duman bombası, kahramandan uzak tarafta belirir, muhafız çağırır
            FleeingKing.SmokeBomb(unit.Pos);
            var away = t != null ? (unit.Pos - t.Pos).Flat() : Vector3.forward;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            transform.position = World.Resolve(home + away.normalized * 9f, unit.radius);
            FleeingKing.SmokeBomb(unit.Pos);
            FloatingText.Show(unit.Pos + Vector3.up * 3.6f, "Catch me if you can! Hehehe!", KS.Hex("d59cff"), 1.1f);
            yield return SummonAdds(Models.RatKind.Asker, Models.RatKind.Sapanci);
            busy = false;
        }

        int kingSkill;
        protected override IEnumerator UseSkill()
        {
            // Sabit sıra (2.12 gece, "düzenli"): Zehir Oku (kes!) → Gölge Okları → Veba İşareti → Yer Darbesi → Karanlık Onarım (kes!) → Ay Yağmuru
            // Zehir Oku: kullanıcı (2.12 gece) Kral asasıyla zehir oku büyüsü yapsın
            int s = kingSkill++ % 6;
            return s == 0 ? PoisonBolt() : s == 1 ? Bolts() : s == 2 ? PlagueMark() : s == 3 ? Slam() : s == 4 ? DarkMending() : MoonRain();
        }

        IEnumerator DarkMending()
        {
            var c = new Color(0.6f, 0.25f, 1f);
            yield return InterruptibleCast("Dark Mending", 3f, () =>
            {
                unit.Heal(unit.maxHp * 0.1f);
                Fx.Burst(unit.Pos + Vector3.up * 1.5f, c, 40, 3f, 0.3f, 0.9f, -1f, true, 1f);
                UI.I?.RaidWarning(Loc.T("The king mends his wounds!"), c, 2.2f);
            }, c);
        }

        /// <summary>Zehir Oku: asayla kesilebilir büyü (2 sn); kesilmezse kahramanı izleyen iri yeşil ok, isabette 5 sn zehir.</summary>
        IEnumerator PoisonBolt()
        {
            var green = new Color(0.45f, 1f, 0.25f);
            yield return InterruptibleCast("Poison Bolt", 2f, () =>
            {
                var t = Target; if (t == null) return;
                unit.FaceInstant(t.Pos - unit.Pos);
                unit.rig.Play("attack", 0.6f);
                var pr = Projectile.Fire(unit, unit.Pos + Vector3.up * 2.4f + unit.transform.forward * 0.8f, t, 11f, 40, green, true);
                pr.size = 0.7f; pr.poisonDps = 9f; pr.poisonDur = 5f;
                AudioFX.Play("magic", 0.9f);
            }, green);
        }

        IEnumerator PlagueMark()
        {
            yield return MarkTarget("Plague Mark", 5f, 2.8f, 36f, new Color(0.5f, 1f, 0.25f), 14f, true);
        }

        IEnumerator Slam()
        {
            busy = true;
            var t = Target; if (t == null) { busy = false; yield break; }
            unit.FaceInstant(t.Pos - unit.Pos);
            unit.rig.Play("slam", 1.5f);
            AudioFX.Play("roar", 0.7f, 0);
            yield return CircleStrike(t.Pos, 3.8f, 1.2f, 55, new Color(0.7f, 0.3f, 1f));
            yield return new WaitForSeconds(0.4f);
            busy = false;
        }

        IEnumerator Bolts()
        {
            busy = true;
            unit.rig.Play("cast", 1.2f);
            AudioFX.Play("magic", 0.7f);
            for (int i = 0; i < (phase >= 2 ? 5 : 3); i++)
            {
                yield return new WaitForSeconds(0.3f);
                var t = Target; if (t == null) break;
                unit.FaceInstant(t.Pos - unit.Pos);
                Projectile.Fire(unit, unit.Pos + Vector3.up * 2f, t, 9f, 22, new Color(0.7f, 0.3f, 1f), true);
                AudioFX.Play("magic", 0.5f);
            }
            yield return new WaitForSeconds(0.3f);
            busy = false;
        }

        IEnumerator MoonRain()
        {
            busy = true;
            unit.rig.Play("cast", 1.6f);
            AudioFX.Play("magic", 1f, 0);
            var t = Target;
            for (int i = 0; i < (phase >= 1 ? 7 : 4); i++)
            {
                var c = (t != null ? t.Pos : unit.Pos) + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f));
                StartCoroutine(CircleStrike(c, 1.8f, 1.2f + i * 0.12f, 30, new Color(0.55f, 0.2f, 1f), false, 2.5f));
            }
            yield return new WaitForSeconds(1.8f);
            busy = false;
        }
    }

    /// <summary>Mermi: sapan taşı ya da büyü küresi.</summary>
    public class Projectile : MonoBehaviour
    {
        /// <summary>Büyü küresi düştüğü yerde kısa süre yanan küçük bir alev bırakır (sapan taşı bırakmaz).</summary>
        void Scorch(Vector3 at)
        {
            if (!homing || src == null || !src.isBoss) return;   // sıradan büyücü küresi kahramanın dibinde yeşil alev sütunu bırakıyordu
            var g = at; g.y = target != null ? target.Pos.y : 0f;
            GroundFire.Spawn(g, 0.9f, 2f, dmg * 0.2f, src, col);
        }

        Unit src, target; float speed, dmg; bool homing; Vector3 dir; float life = 4f; Team hitTeam; Color col;
        /// <summary>İsabette zehir (Kral'ın Zehir Oku); size: küre büyüklüğü çarpanı.</summary>
        public float poisonDps, poisonDur, size = 1f;

        public static Projectile Fire(Unit src, Vector3 from, Unit target, float speed, float dmg, Color c, bool magic)
        {
            var go = new GameObject("mermi");
            go.transform.position = from;
            var p = go.AddComponent<Projectile>();
            p.src = src; p.target = target; p.speed = speed; p.dmg = dmg; p.homing = magic;
            p.hitTeam = target.team; p.col = c;
            p.dir = ((target.Pos + Vector3.up) - from).normalized;
            if (magic)
            {
                KS.Part(go.transform, KS.Sphere, Mat.Lit(c, 0, 1, c * 3f), Vector3.zero, Vector3.one * 0.35f, shadows: false);
                Fx.Loop(go.transform, Vector3.zero, c, 40, 0.3f, 0.35f, 0.4f, 0, 0.1f);
            }
            else KS.Part(go.transform, KS.Sphere, Mat.Lit(c, 0, 0.3f), Vector3.zero, Vector3.one * 0.18f);
            return p;
        }

        void Start() { if (size != 1f) transform.localScale = Vector3.one * size; }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0) { Destroy(gameObject); return; }
            if (homing && target != null && !target.Dead)
            {
                var want = ((target.Pos + Vector3.up) - transform.position).normalized;
                dir = Vector3.Slerp(dir, want, dt * 2.5f).normalized;
            }
            transform.position += dir * speed * dt;
            if (transform.position.y < 0.2f) { Scorch(transform.position); Destroy(gameObject); return; }
            foreach (var u in Unit.All)
            {
                if (u.Dead || u.team != hitTeam) continue;
                var p = u.Pos + Vector3.up * 0.9f;
                if ((p - transform.position).sqrMagnitude < (u.radius + 0.35f) * (u.radius + 0.35f) * 2.2f)
                {
                    u.TakeDamage(dmg, src);
                    if (poisonDps > 0) { u.SetBurn(poisonDps, poisonDur, src); FloatingText.Show(u.Pos + Vector3.up * 2.6f, Loc.T("POISONED!"), col, 1f); }
                    Scorch(u.Pos);
                    Fx.Burst(transform.position, homing ? new Color(0.7f, 0.3f, 1f) : new Color(0.7f, 0.6f, 0.5f), 10, 2.5f, 0.25f, 0.4f);
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }
}
