using System.Collections;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Dünyayı canlandıran karakterler (Meshy modelleri + Meshy iskeleti + aktarılan animasyonlar):
    /// köylü kediler (Villager_Baker/Fisher/Smith/Kid), Pawhaven muhafızı (CatGuard), Porsuk Klanı (Badger_Warrior, Badger_King).
    /// Villager: bir merkezin çevresinde yavaşça dolaşır, ara sıra durur; cheer() ile sevinir.
    /// AllyAI: kahramanı takip eden, yakındaki düşmana saldıran müttefik asker (muhafız, porsuk).
    /// </summary>
    public static class Folk
    {
        public static readonly string[] VillagerKinds = { "Villager_Baker", "Villager_Fisher", "Villager_Smith", "Villager_Kid" };

        public static Rig Model(Transform parent, string kind)
        {
            float h = kind == "Villager_Kid" ? 1.05f : kind == "Badger_King" ? 1.55f : kind.StartsWith("Badger") ? 1.45f : kind == "CatGuard" ? 1.6f : 1.45f;
            var r = Models.TryCustomPublic(parent, kind, h);
            if (r == null) return Models.CatKnight(parent, new Models.CatOpts { fur = KS.Hex("c9a27a") });
            if (r.weapon != null && !kind.StartsWith("Villager")) Models.NpcWeapon(r.weapon, kind);   // muhafız, porsuklar: elde silah
            return r;
        }

        public static Villager SpawnVillager(Transform parent, string kind, Vector3 pos, float wander = 4f)
        {
            var go = new GameObject("Koylu_" + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            var v = go.AddComponent<Villager>();
            v.rig = Model(go.transform, kind);
            v.home = pos; v.wander = wander;
            return v;
        }

        public static AllyAI SpawnAlly(Transform parent, string kind, Vector3 pos, float yaw)
        {
            var go = new GameObject("Muttefik_" + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var u = go.AddComponent<Unit>();
            u.team = Team.Player;
            bool badger = kind.StartsWith("Badger");
            u.displayName = kind == "CatGuard" ? "Pawhaven Guard" : kind == "Badger_King" ? "Bromgar, Badger King" : "Badger Warrior";
            u.maxHp = badger ? 420 : 260; u.damage = badger ? 16 : 11; u.armor = badger ? 8 : 5;
            u.moveSpeed = badger ? 4.2f : 4.8f; u.attackRange = 1.4f; u.attackCooldown = badger ? 1.6f : 1.3f;
            u.radius = 0.42f; u.hpBarHeight = 1.9f;
            var ai = go.AddComponent<AllyAI>(); ai.unit = u;
            u.Init(Model(go.transform, kind), new Color(0.35f, 0.75f, 1f));
            return ai;
        }
    }

    /// <summary>Köylü: merkez çevresinde dolaşır, bekler; Cheer() ile zafer animasyonu + zıplama.</summary>
    public class Villager : MonoBehaviour
    {
        public Rig rig;
        public Vector3 home;
        public float wander = 4f;
        Vector3 target; float waitT;
        bool cheering;

        void Start() { target = home; waitT = Random.Range(0.5f, 3f); }

        public void Cheer() { cheering = true; rig?.Play("victory", 3f); }

        void Update()
        {
            if (rig == null) return;
            float dt = Time.deltaTime;
            if (cheering)
            {
                rig.speed01 = Mathf.Lerp(rig.speed01, 0f, dt * 8f);
                if (Random.value < dt * 0.4f) rig.Play("victory", 3f);
                return;
            }
            if (waitT > 0) { waitT -= dt; rig.speed01 = Mathf.Lerp(rig.speed01, 0f, dt * 8f); return; }
            var d = (target - transform.position).Flat();
            if (d.magnitude < 0.4f)
            {
                waitT = Random.Range(2f, 6f);
                var off = Random.insideUnitCircle * wander;
                target = World.Resolve(home + new Vector3(off.x, 0, off.y), 0.4f);
                return;
            }
            var dir = d.normalized;
            transform.position = World.Resolve(transform.position + dir * 1.3f * dt, 0.35f);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 5f);
            rig.speed01 = Mathf.Lerp(rig.speed01, 0.38f, dt * 6f);   // yavaş yürüyüş
        }
    }

    /// <summary>Müttefik asker: kahramanın yakınında kalır, 10 m içindeki düşmana saldırır, düşman yoksa geri döner.</summary>
    public class AllyAI : MonoBehaviour
    {
        public Unit unit;
        Unit target; float atkT, thinkT;
        bool busy;
        public float followDist = 3.5f;

        void Update()
        {
            if (unit == null || unit.Dead) return;
            float dt = Time.deltaTime;
            if (!GameManager.CanControl && !GameManager.Simulating) { unit.Move(Vector3.zero, dt); return; }
            if (atkT > 0) atkT -= dt;
            if (busy || unit.stunTime > 0) { unit.Move(Vector3.zero, dt); return; }
            var hero = Hero.I;
            thinkT -= dt;
            if (thinkT <= 0)
            {
                thinkT = 0.3f;
                var near = Unit.Nearest(unit.Pos, Team.Enemy, 10f);
                // Kahramandan çok uzaklaşmasın
                if (near != null && hero != null && KS.FlatDist(near.Pos, hero.unit.Pos) > 16f) near = null;
                target = near;
            }
            if (target != null && !target.Dead)
            {
                float reach = unit.attackRange + target.radius;
                if (KS.FlatDist(unit.Pos, target.Pos) > reach) unit.MoveTo(target.Pos, Unit.MeleeStop(unit, target), dt);
                else
                {
                    unit.Move(Vector3.zero, dt);
                    unit.Face(target.Pos - unit.Pos, dt);
                    if (atkT <= 0) StartCoroutine(Attack(target));
                }
                return;
            }
            if (hero != null && KS.FlatDist(unit.Pos, hero.unit.Pos) > followDist)
            {
                // Kahramanın arkasında yarım halka (kendi sırasına göre yana kayar)
                var slot = hero.unit.Pos - hero.transform.forward * 2f + hero.transform.right * ((GetInstanceID() % 3) - 1) * 1.6f;
                unit.MoveTo(slot, 0.8f, dt, KS.FlatDist(unit.Pos, hero.unit.Pos) > 9f ? 1.3f : 1f);
            }
            else unit.Move(Vector3.zero, dt);
        }

        IEnumerator Attack(Unit t)
        {
            busy = true;
            atkT = unit.attackCooldown * Random.Range(0.9f, 1.15f);
            unit.rig?.Play("attack", 0.6f);
            AudioFX.Play("swing", 0.3f, 0.1f);
            yield return new WaitForSeconds(0.35f);
            if (t != null && !t.Dead && KS.FlatDist(unit.Pos, t.Pos) <= unit.attackRange + t.radius + 0.5f)
            {
                t.TakeDamage(unit.damage * Random.Range(0.85f, 1.15f), unit);
                AudioFX.Play("hit", 0.35f, 0.1f);
            }
            yield return new WaitForSeconds(0.25f);
            busy = false;
        }
    }
}
