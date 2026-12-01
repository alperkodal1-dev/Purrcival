using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Basit çarpışma dünyası: daire engeller + bölüm sınırları. Fizik motoru gerektirmez (mobilde hızlı).</summary>
    public static class World
    {
        public class Obstacle
        {
            public Vector3 p; public float r; public bool active = true; public object tag;
        }

        public static readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public static Rect Bounds = new Rect(-40, -40, 80, 80);

        public static void Clear() { Obstacles.Clear(); ArenaCenter = null; }   // yeni bölüm: arena sınırı kalmasın

        /// <summary>Bir objeye bağlı engelleri aç/kapat (gizli sandık belirene dek üstünden geçilebilsin).</summary>
        public static void SetActive(object tag, bool on) { foreach (var o in Obstacles) if (o.tag == tag) o.active = on; }

        public static Obstacle Add(Vector3 p, float r, object tag = null)
        {
            var o = new Obstacle { p = p.Flat(), r = r, tag = tag };
            Obstacles.Add(o);
            return o;
        }

        /// <summary>a'dan b'ye daire dizisi (duvar, çit).</summary>
        public static List<Obstacle> AddLine(Vector3 a, Vector3 b, float r, object tag = null)
        {
            var list = new List<Obstacle>();
            float len = KS.FlatDist(a, b);
            int n = Mathf.Max(1, Mathf.CeilToInt(len / (r * 1.2f)));
            for (int i = 0; i <= n; i++) list.Add(Add(Vector3.Lerp(a, b, (float)i / n), r, tag));
            return list;
        }

        public static Vector3 Resolve(Vector3 pos, float radius)
        {
            for (int iter = 0; iter < 3; iter++)
            {
                foreach (var o in Obstacles)
                {
                    if (!o.active) continue;
                    float dx = pos.x - o.p.x, dz = pos.z - o.p.z;
                    float min = o.r + radius;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < min * min)
                    {
                        float d = Mathf.Sqrt(d2);
                        if (d < 0.0001f) { dx = 1; dz = 0; d = 1; }
                        pos.x = o.p.x + dx / d * min;
                        pos.z = o.p.z + dz / d * min;
                    }
                }
            }
            pos.x = Mathf.Clamp(pos.x, Bounds.xMin + radius, Bounds.xMax - radius);
            pos.z = Mathf.Clamp(pos.z, Bounds.yMin + radius, Bounds.yMax - radius);
            pos.y = 0;
            return pos;
        }

        /// <summary>Boss arenasındayken oyuncu tarafının yürünebilir dairesi (ChapterBase.EnterArena kurar, LeaveArena kaldırır).
        /// Unit.LateUpdate uygular: itme/hücum kahramanı engel halkasının içinden dışarı atamaz. Boss'lar kapıdan girebilsin diye düşmanlara uygulanmaz.</summary>
        public static Vector3? ArenaCenter; public static float ArenaRadius;
        public static Vector3 ClampArena(Vector3 pos, float radius)
        {
            if (!ArenaCenter.HasValue) return pos;
            var c = ArenaCenter.Value; float max = Mathf.Max(1f, ArenaRadius - radius);
            float dx = pos.x - c.x, dz = pos.z - c.z, d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d > max) { pos.x = c.x + dx / d * max; pos.z = c.z + dz / d * max; }
            return pos;
        }

        public static bool Blocked(Vector3 p, float r)
        {
            foreach (var o in Obstacles)
                if (o.active && KS.FlatDist(p, o.p) < o.r + r) return true;
            return false;
        }
    }
}
