using System.Collections;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Fare ordusunun yapay zekâsı: devriye/bekle → fark et → kovala → saldır → geri dön.</summary>
    public class EnemyAI : MonoBehaviour
    {
        public Unit unit;
        public Models.RatKind kind;
        public Vector3 home;
        public bool alerted;
        public float leash = 20f;
        public System.Action<EnemyAI> onDeath;

        Unit target;
        float attackTimer;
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
            EnemyAI ai = kind == Models.RatKind.Kral ? go.AddComponent<RatKingAI>() : go.AddComponent<EnemyAI>();
            ai.unit = u; ai.kind = kind; ai.home = pos;
            switch (kind)
            {
                case Models.RatKind.Asker:
                    u.displayName = "Gnawling Soldier"; u.maxHp = 70; u.damage = 9; u.moveSpeed = 3.6f; u.attackRange = 1.2f; u.attackCooldown = 1.3f;
                    u.xpReward = 25; u.goldReward = 3; u.radius = 0.38f; u.hpBarHeight = 1.4f; break;
                case Models.RatKind.Sapanci:
                    u.displayName = "Gnawling Slinger"; u.maxHp = 50; u.damage = 8; u.moveSpeed = 3.3f; u.attackRange = 8f; u.attackCooldown = 2f;
                    u.xpReward = 30; u.goldReward = 4; u.radius = 0.38f; u.hpBarHeight = 1.4f; break;
                case Models.RatKind.Iri:
                    u.displayName = "Brute Rat"; u.maxHp = 230; u.damage = 20; u.moveSpeed = 2.9f; u.attackRange = 1.6f; u.attackCooldown = 1.8f; u.armor = 4;
                    u.xpReward = 70; u.goldReward = 10; u.radius = 0.55f; u.hpBarHeight = 1.9f; break;
                case Models.RatKind.Kral:
                    u.displayName = "King Gnawrath"; u.maxHp = 1900; u.damage = 26; u.moveSpeed = 3f; u.attackRange = 2.2f; u.attackCooldown = 1.6f; u.armor = 8;
                    u.xpReward = 500; u.goldReward = 150; u.radius = 0.8f; u.isBoss = true; u.hpBarHeight = 2.6f; u.showHpBar = false; u.aggroRange = 14f; break;
            }
            // Bölüm ilerledikçe biraz güçlensinler
            float chap = GameManager.I != null ? GameManager.I.Chapter : 0;
            if (kind != Models.RatKind.Kral) { u.maxHp *= 1f + chap * 0.25f; u.damage *= 1f + chap * 0.2f; }
            var rig = Models.Rat(go.transform, kind);
            u.Init(rig, new Color(1f, 0.25f, 0.25f), kind == Models.RatKind.Kral ? 2f : 1f);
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
                FloatingText.Show(unit.Pos + Vector3.up * 1.2f, "+" + unit.goldReward + " altın", Pal.UIGold, 0.8f);
                AudioFX.Play("coin", 0.4f);
            }
            Fx.Burst(unit.Pos + Vector3.up * 0.5f, Pal.UIGold, 12, 2.5f, 0.18f, 0.7f, 1.5f, true);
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
            if (busy) { unit.Move(Vector3.zero, dt); return; }

            thinkT -= dt;
            if (thinkT <= 0)
            {
                thinkT = 0.25f;
                var near = Unit.Nearest(unit.Pos, Team.Player, alerted ? 30f : unit.aggroRange);
                if (near != null)
                {
                    if (!alerted) Alert();
                    target = near;
                }
                if (target != null && (target.Dead || KS.FlatDist(unit.Pos, home) > leash)) { target = null; alerted = false; }
            }

            if (target == null)
            {
                if (KS.FlatDist(unit.Pos, home) > 0.5f) unit.MoveTo(home, 0.3f, dt, 0.8f);
                else unit.Move(Vector3.zero, dt);
                return;
            }

            float d = KS.FlatDist(unit.Pos, target.Pos);
            float reach = unit.attackRange + target.radius;
            if (kind == Models.RatKind.Sapanci && d < 3.5f)
            {
                // Sapancı mesafesini korur
                unit.Move(unit.Pos - target.Pos, dt, 0.9f);
                return;
            }
            if (d > reach) unit.MoveTo(target.Pos, reach * 0.85f, dt);
            else
            {
                unit.Move(Vector3.zero, dt);
                unit.Face(target.Pos - unit.Pos, dt, 10f);
                if (attackTimer <= 0) StartCoroutine(Attack(target));
            }
        }

        public void Alert()
        {
            if (alerted) return;
            alerted = true;
            FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "!", new Color(1f, 0.3f, 0.2f), 1.5f);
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

        IEnumerator Attack(Unit t)
        {
            busy = true;
            attackTimer = unit.attackCooldown * Random.Range(0.9f, 1.15f);
            unit.rig.Play(kind == Models.RatKind.Iri ? "slam" : "attack", kind == Models.RatKind.Iri ? 0.9f : 0.6f);
            yield return new WaitForSeconds(kind == Models.RatKind.Iri ? 0.6f : 0.3f);
            if (!unit.Dead && t != null && !t.Dead)
            {
                if (kind == Models.RatKind.Sapanci)
                {
                    Projectile.Fire(unit, unit.Pos + Vector3.up * 1f + transform.forward * 0.4f, t, 11f, unit.damage, new Color(0.6f, 0.55f, 0.5f), false);
                    AudioFX.Play("swing", 0.3f);
                }
                else if (KS.FlatDist(unit.Pos, t.Pos) <= unit.attackRange + t.radius + 0.5f)
                {
                    t.TakeDamage(unit.damage * Random.Range(0.85f, 1.15f), unit);
                    AudioFX.Play("hit", 0.5f);
                    if (kind == Models.RatKind.Iri) { Fx.Shockwave(t.Pos, new Color(0.8f, 0.6f, 0.4f), 1.6f, 0.3f); CameraRig.I.Shake(0.15f, 0.2f); }
                }
            }
            yield return new WaitForSeconds(0.25f);
            busy = false;
        }
    }

    /// <summary>Fare Kral: alan darbesi (uyarı dairesi), büyü mermileri, asker çağırma.</summary>
    public class RatKingAI : EnemyAI
    {
        float skillT = 4f;
        int phase;
        public System.Action<int> onPhase;

        protected override void Update()
        {
            if (unit.Dead) return;
            base.Update();
            if (!alerted || busy || !GameManager.CanControl) return;
            skillT -= Time.deltaTime;
            float hpPct = unit.hp / unit.maxHp;
            if (phase == 0 && hpPct < 0.7f) { phase = 1; StartCoroutine(Summon()); return; }
            if (phase == 1 && hpPct < 0.35f) { phase = 2; StartCoroutine(Summon()); return; }
            if (skillT <= 0)
            {
                skillT = phase >= 2 ? 3.2f : 4.5f;
                if (Random.value < 0.5f) StartCoroutine(Slam());
                else StartCoroutine(Bolts());
            }
        }

        IEnumerator Slam()
        {
            busy = true;
            var t = Hero.I != null ? Hero.I.unit : null;
            if (t == null) { busy = false; yield break; }
            var pos = t.Pos;
            float r = 3.6f;
            Fx.Telegraph(pos, r, 1.3f, new Color(1f, 0.15f, 0.1f, 0.75f));
            unit.FaceInstant(pos - unit.Pos);
            unit.rig.Play("slam", 1.5f);
            AudioFX.Play("roar", 0.7f, 0);
            yield return new WaitForSeconds(1.3f);
            Fx.Shockwave(pos, new Color(0.7f, 0.3f, 1f), r, 0.45f);
            Fx.Burst(pos + Vector3.up * 0.3f, new Color(0.6f, 0.2f, 1f), 40, 5f, 0.35f, 0.7f, 1f, true, r * 0.5f);
            AudioFX.Play("slam", 1f, 0);
            CameraRig.I.Shake(0.4f, 0.4f);
            foreach (var u in Unit.InRadius(pos, r, Team.Player)) u.TakeDamage(55, unit);
            yield return new WaitForSeconds(0.4f);
            busy = false;
        }

        IEnumerator Bolts()
        {
            busy = true;
            unit.rig.Play("cast", 1.2f);
            AudioFX.Play("magic", 0.7f);
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.3f);
                var t = Unit.Nearest(unit.Pos, Team.Player, 40f);
                if (t == null) break;
                unit.FaceInstant(t.Pos - unit.Pos);
                Projectile.Fire(unit, unit.Pos + Vector3.up * 2f, t, 9f, 22, new Color(0.7f, 0.3f, 1f), true);
                AudioFX.Play("magic", 0.5f);
            }
            yield return new WaitForSeconds(0.3f);
            busy = false;
        }

        IEnumerator Summon()
        {
            busy = true;
            onPhase?.Invoke(phase);
            unit.rig.Play("cast", 1.4f);
            AudioFX.Play("roar", 1f, 0);
            Fx.Pillar(unit.Pos, new Color(0.6f, 0.2f, 1f), 10f, 1.2f, 2f);
            yield return new WaitForSeconds(0.8f);
            int n = phase == 1 ? 3 : 4;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                var p = World.Resolve(unit.Pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 3.5f, 0.4f);
                var kind = i == 0 && phase == 2 ? Models.RatKind.Iri : (i % 2 == 0 ? Models.RatKind.Asker : Models.RatKind.Sapanci);
                var e = Spawn(kind, p, 180, transform.parent);
                e.alerted = true;
                Fx.Burst(p + Vector3.up * 0.5f, new Color(0.6f, 0.2f, 1f), 20, 3f, 0.3f, 0.6f, 0, true);
            }
            yield return new WaitForSeconds(0.6f);
            busy = false;
        }
    }

    /// <summary>Mermi: sapan taşı ya da büyü küresi.</summary>
    public class Projectile : MonoBehaviour
    {
        Unit src, target; float speed, dmg; bool homing; Vector3 dir; float life = 4f; Team hitTeam;

        public static void Fire(Unit src, Vector3 from, Unit target, float speed, float dmg, Color c, bool magic)
        {
            var go = new GameObject("mermi");
            go.transform.position = from;
            var p = go.AddComponent<Projectile>();
            p.src = src; p.target = target; p.speed = speed; p.dmg = dmg; p.homing = magic;
            p.hitTeam = target.team;
            p.dir = ((target.Pos + Vector3.up) - from).normalized;
            if (magic)
            {
                KS.Part(go.transform, KS.Sphere, Mat.Lit(c, 0, 1, c * 3f), Vector3.zero, Vector3.one * 0.35f, shadows: false);
                Fx.Loop(go.transform, Vector3.zero, c, 40, 0.3f, 0.35f, 0.4f, 0, 0.1f);
            }
            else KS.Part(go.transform, KS.Sphere, Mat.Lit(c, 0, 0.3f), Vector3.zero, Vector3.one * 0.18f);
        }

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
            if (transform.position.y < 0.2f) { Destroy(gameObject); return; }
            foreach (var u in Unit.All)
            {
                if (u.Dead || u.team != hitTeam) continue;
                var p = u.Pos + Vector3.up * 0.9f;
                if ((p - transform.position).sqrMagnitude < (u.radius + 0.35f) * (u.radius + 0.35f) * 2.2f)
                {
                    u.TakeDamage(dmg, src);
                    Fx.Burst(transform.position, homing ? new Color(0.7f, 0.3f, 1f) : new Color(0.7f, 0.6f, 0.5f), 10, 2.5f, 0.25f, 0.4f);
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }
}
