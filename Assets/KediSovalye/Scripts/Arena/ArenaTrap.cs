using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Hunter Freezing Trap (WoW): ayağının dibine bırakılır, 1 sn sonra kurulur; üstüne basan ilk düşman 3 sn buzda donar
    /// (sersemletme). 30 sn sonra kaybolur. Rakip tuzağı görür (kurulunca soluk buz halkası) — üstünden geçmemek oyuncunun işi.
    /// </summary>
    public class ArenaTrap : MonoBehaviour
    {
        ArenaFighter owner; float t; bool armed; Material ringMat;
        const float ArmTime = 1f, Life = 30f, Radius = 1.4f, Freeze = 4f;
        static readonly Color Ice = new Color(0.56f, 0.91f, 1f);

        public static ArenaTrap Drop(Vector3 p, ArenaFighter owner)
        {
            var go = new GameObject("FreezingTrap");
            go.transform.position = new Vector3(p.x, p.y + 0.05f, p.z);
            var tr = go.AddComponent<ArenaTrap>();
            tr.owner = owner;
            tr.ringMat = Mat.FxAdd(new Color(Ice.r, Ice.g, Ice.b, 0.9f));
            KS.Part(go.transform, MeshGen.Ring(Radius * 0.85f, Radius, 48), tr.ringMat, Vector3.zero, Vector3.one, Vector3.zero, shadows: false);
            // Kapan dişleri: altı küçük buz sivrisi
            var spike = Mat.FxAdd(new Color(0.7f, 0.95f, 1f, 0.7f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                KS.Part(go.transform, MeshGen.Cone(5, 0.08f, 0.35f), spike, Quaternion.Euler(0, a, 0) * Vector3.forward * Radius * 0.6f, Vector3.one, new Vector3(0, a, 0), shadows: false);
            }
            Fx.Burst(go.transform.position + Vector3.up * 0.3f, Ice, 14, 1.2f, 0.2f, 0.4f, 0f, true, 0.2f);
            AudioFX.Play("click", 0.6f, 0.1f);
            return tr;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (owner == null || t > Life) { Destroy(gameObject); return; }
            if (!armed && t >= ArmTime) armed = true;
            if (ringMat) ringMat.color = new Color(Ice.r, Ice.g, Ice.b, armed ? 0.35f + 0.15f * Mathf.Sin(t * 3f) : 0.9f);
            if (!armed || owner.match == null || !owner.match.FightOn) return;
            var f = owner.foe;
            if (f == null || f.unit.Dead || KS.FlatDist(f.unit.Pos, transform.position) > Radius + f.unit.radius * 0.5f) return;
            Spring(f);
        }

        void Spring(ArenaFighter f)
        {
            if (f.tempestT > 0f) { FloatingText.Show(f.unit.Pos + Vector3.up * (f.unit.hpBarHeight + 0.2f), "Immune", Color.white, 0.8f); Destroy(gameObject); return; }
            if (f.unit.stealthed) f.BreakStealth(false);
            f.MarkCC("trap");
            f.unit.Stun(Freeze);
            if (f.unit.stunTime > 0.05f) { f.Root(f.unit.stunTime, false); owner.GrantLockLoad(); }   // 4.12: Lock and Load   // buz görseli (sersemletme DR'ı süreyi zaten kısalttı; kök DR'ı sayılmaz)
            if (!f.isPlayer) FloatingText.Show(f.unit.Pos + Vector3.up * (f.unit.hpBarHeight + 0.6f), "FREEZING TRAP!", Ice, 1.2f);
            Fx.Shockwave(transform.position, Ice, 2.4f, 0.35f);
            ArenaFighter.Vfx("a_snowhit", f.unit.Pos + Vector3.up * 1f, 0.9f, 1.5f);
            Fx.Burst(f.unit.Pos + Vector3.up * 1f, Ice, 50, 3f, 0.3f, 0.8f, -0.2f, true, 0.6f);
            AudioFX.Play("crit", 0.7f, 0.2f);
            if (owner.match != null && (owner.isPlayer || f.isPlayer)) owner.match.ui?.Toast(f.isPlayer ? "You stepped into a Freezing Trap!" : "Freezing Trap caught " + f.displayName + "!", Ice);
            Destroy(gameObject);
        }
    }
}
