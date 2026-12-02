using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Fare mancınığı (WC3 kuşatma birimi): başında 2 mürettebat faresi. Kahraman menzildeyse (6-24 m) düşeceği yer önce
    /// belirgin hasar alanıyla işaretlenir, sonra kaya yay çizerek gelir. Mürettebat ölünce mancınık susar ve alev alır.
    /// Model: Resources/Props/Catapult (Meshy), yoksa koddan.
    /// </summary>
    public class RatCatapult : MonoBehaviour
    {
        readonly List<EnemyAI> crew = new List<EnemyAI>();
        Transform arm;
        float fireT = 3f;
        bool silenced;
        public Unit unit;   // mancınığın kendisi: saldırılıp yıkılabilir

        public static RatCatapult Spawn(Transform parent, Vector3 pos, float yaw, List<EnemyAI> crewOut)
        {
            var root = KS.Node("Mancinik", parent, pos);
            root.rotation = Quaternion.Euler(0, yaw, 0);
            var c = root.gameObject.AddComponent<RatCatapult>();
            World.Add(pos, 1.6f);
            if (Props.Fit("Catapult", root, pos, yaw, 2.8f) == null)
            {
                var wood = Mat.Lit(Color.white, 0, 0.25f, default, Tex.Wood());
                KS.Part(root, KS.Cube, wood, new Vector3(0, 0.55f, 0), new Vector3(1.6f, 0.3f, 2.6f));
                foreach (var sx in new[] { -0.85f, 0.85f })
                    foreach (var sz in new[] { -0.9f, 0.9f })
                        KS.Part(root, KS.Cylinder, wood, new Vector3(sx, 0.4f, sz), new Vector3(0.75f, 0.08f, 0.75f), new Vector3(0, 0, 90));
                c.arm = KS.Node("kol", root, pos + Vector3.up * 0.9f);
                c.arm.rotation = root.rotation;
                KS.Part(c.arm, KS.Cube, wood, new Vector3(0, 0.1f, -1.2f), new Vector3(0.22f, 0.22f, 2.6f));
                KS.Part(c.arm, KS.Sphere, Mat.Lit(KS.Hex("6e6a66"), 0, 0.2f), new Vector3(0, 0.35f, -2.4f), Vector3.one * 0.5f);
            }
            // Kendi canı olan, kımıldamayan düşman birimi: kahraman (ve Aldric) mancınığı da yıkabilir
            var u = root.gameObject.AddComponent<Unit>();
            float chap = GameManager.I != null ? GameManager.I.Chapter : 0;
            u.team = Team.Enemy; u.displayName = "Rat Catapult"; u.immovable = true;
            u.maxHp = u.hp = 320f * (1f + chap * 0.35f); u.armor = 6; u.damage = 0; u.attackRange = 0; u.moveSpeed = 0;
            u.radius = 1.35f; u.hpBarHeight = 3.1f; u.showHpBar = true; u.xpReward = 60; u.goldReward = 8; u.isElite = true;
            u.Init(null, new Color(1f, 0.45f, 0.2f), 1.4f);
            u.maxHp = 320f * (1f + chap * 0.35f); u.hp = u.maxHp;
            u.Died += c.OnDestroyed;
            c.unit = u;
            for (int i = 0; i < 2; i++)
            {
                var side = root.right * (i == 0 ? -1.6f : 1.6f) - root.forward * 0.6f;
                var e = EnemyAI.Spawn(Models.RatKind.Asker, World.Resolve(pos + side, 0.4f), yaw, parent);
                e.leash = 8f;   // mancınığın başından uzaklaşmaz
                c.crew.Add(e); crewOut?.Add(e);
            }
            return c;
        }

        void Update()
        {
            if (silenced) return;
            // Mürettebatı ölen mancınık susar ve yıkılır
            if (crew.TrueForAll(e => e == null || e.unit.Dead)) { if (unit != null && !unit.Dead) unit.TakeDamage(unit.hp + 9999f, Hero.I != null ? Hero.I.unit : null, false, false); else { StartCoroutine(Burn()); silenced = true; } return; }
            if (!GameManager.CanControl || Hero.I == null || Hero.I.unit.Dead) return;
            var hp = Hero.I.unit.Pos;
            float d = KS.FlatDist(transform.position, hp);
            // Mancınık hedefe döner (yavaşça)
            if (d < 26f)
            {
                var want = Quaternion.LookRotation((hp - transform.position).Flat());
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 40f * Time.deltaTime);
            }
            fireT -= Time.deltaTime;
            if (fireT <= 0 && d > 6f && d < 24f)
            {
                fireT = Random.Range(5f, 6.5f);
                // Biraz önüne nişan alır (hareket eden kahramanı ıskalayabilsin)
                var aim = hp + Hero.I.transform.forward * Random.Range(0f, 1.5f);
                StartCoroutine(Throw(World.Resolve(aim, 0.1f)));
            }
        }

        IEnumerator Throw(Vector3 to)
        {
            var warn = new Color(1f, 0.45f, 0.2f, 0.85f);
            Fx.Telegraph(to, 2.3f, 1.8f, warn);
            // Kol geriye gerilir, sonra fırlar
            if (arm) for (float t = 0; t < 0.5f; t += Time.deltaTime) { arm.localRotation = Quaternion.Euler(-25f * (t / 0.5f), 0, 0); yield return null; }
            AudioFX.Play("swing", 0.8f, 0.1f);
            if (arm) arm.localRotation = Quaternion.Euler(70f, 0, 0);
            var from = transform.position + Vector3.up * 2.4f - transform.forward * 1.5f;
            var rock = KS.Node("Kaya", transform.parent, from);
            KS.Part(rock, KS.Sphere, Mat.Lit(KS.Hex("6e6a66"), 0, 0.2f), Vector3.zero, Vector3.one * 0.6f);
            float dur = 1.3f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = t / dur;
                rock.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 7f;
                rock.Rotate(400f * Time.deltaTime, 200f * Time.deltaTime, 0);
                yield return null;
            }
            Destroy(rock.gameObject);
            Fx.Burst(to + Vector3.up * 0.3f, new Color(0.55f, 0.48f, 0.4f, 0.9f), 28, 4f, 0.45f, 0.9f, -0.3f, false, 0.5f);
            Fx.Burst(to + Vector3.up * 0.3f, new Color(0.45f, 0.42f, 0.4f), 14, 5f, 0.18f, 0.7f, 2.5f, false, 0.3f);
            Fx.Shockwave(to, new Color(0.8f, 0.6f, 0.4f), 2.6f, 0.4f);
            AudioFX.Play("slam", 0.8f, 0.1f);
            if (Hero.I != null && KS.FlatDist(Hero.I.unit.Pos, to) < 6f) CameraRig.I.Shake(0.2f, 0.3f);
            foreach (var u in Unit.InRadius(to, 2.3f, Team.Player)) u.TakeDamage(28, null);
            yield return new WaitForSeconds(0.6f);
            if (arm) for (float t = 0; t < 0.8f; t += Time.deltaTime) { arm.localRotation = Quaternion.Euler(Mathf.Lerp(70f, 0f, t / 0.8f), 0, 0); yield return null; }
        }

        void OnDestroyed(Unit self, Unit killer)
        {
            if (silenced) return;
            silenced = true;
            if (Hero.I != null) { Hero.I.AddXp(unit.xpReward); SaveSystem.Data.gold += unit.goldReward; }
            FloatingText.Show(transform.position + Vector3.up * 3.2f, "Catapult destroyed!", new Color(1f, 0.75f, 0.3f), 1.1f);
            CameraRig.I?.Shake(0.15f, 0.25f);
            foreach (var e in crew) if (e != null && !e.unit.Dead) e.Alert();
            StartCoroutine(Burn());
            // Yıkılınca kol ve gövde çöker
            if (arm) arm.localRotation = Quaternion.Euler(25f, 0, 15f);
            transform.rotation *= Quaternion.Euler(0, 0, 8f);
        }

        IEnumerator Burn()
        {
            // Mürettebatsız mancınık alev alır ve söner (yıkıldı)
            var fire = new Color(1f, 0.55f, 0.15f);
            Fx.Loop(transform, Vector3.up * 1f, fire, 30, 1.2f, 0.4f, 0.8f, -0.6f, 0.8f);
            Fx.Burst(transform.position + Vector3.up, fire, 30, 4f, 0.3f, 0.8f, -1f, true, 0.5f);
            AudioFX.Play("slam", 0.6f, 0.1f);
            yield return new WaitForSeconds(4f);
            Fx.Burst(transform.position + Vector3.up, new Color(0.25f, 0.22f, 0.2f, 0.8f), 30, 3f, 0.8f, 1.5f, -0.5f, false, 0.8f);
            foreach (var r in GetComponentsInChildren<Renderer>())
                foreach (var m in r.materials) if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * 0.25f);
        }
    }
}
