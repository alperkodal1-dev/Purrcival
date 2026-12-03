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
            /// <summary>Yalnız bu yükseklik aralığındaki birimleri engeller (köprü ayağı: alttan geçeni durdurur, güvertedekini değil).</summary>
            public float yMin = -999f, yMax = 999f;
        }

        // ------------------------------------------------------------------ Platformlar (köprü, kürsü)
        /// <summary>
        /// Yürünebilir yükselti (kullanıcı 3.12: "Blade's Edge gibi köprülü arena"): uzun ekseni yerel z olan güverte (yarı uzunluk
        /// halfLen, yarı genişlik halfW, yükseklik height) ve iki ucunda rampLen boyunda rampa. Dünya eskiden tamamen düzdü (y = 0).
        /// </summary>
        public class Platform
        {
            public Vector3 c; public float yaw, halfLen, halfW, height, rampLen;
            /// <summary>Dolu blok (kürsü): altından geçilmez — yerdeki birim karşı tarafa ya rampadan üstünden ya da etrafından gider.</summary>
            public bool solid;
            /// <summary>a→b yer doğrusu güverte izdüşümünü (payıyla) kesiyor mu?</summary>
            public bool Crosses(Vector3 a, Vector3 b, float pad = 0.6f)
            {
                for (int i = 1; i < 16; i++)
                {
                    var l = Local(Vector3.Lerp(a, b, i / 16f));
                    if (Mathf.Abs(l.x) <= halfW + pad && Mathf.Abs(l.z) <= halfLen + pad) return true;
                }
                return false;
            }
            public Vector3 Local(Vector3 p) => Quaternion.Euler(0f, -yaw, 0f) * (p - c);
            /// <summary>Bu noktadaki yüzey yüksekliği (güverte ya da rampa); platformun dışındaysa -1.</summary>
            public float SurfaceAt(Vector3 p)
            {
                var l = Local(p);
                if (Mathf.Abs(l.x) > halfW) return -1f;
                float a = Mathf.Abs(l.z);
                if (a <= halfLen) return height;
                if (a <= halfLen + rampLen) return height * (1f - (a - halfLen) / rampLen);
                return -1f;
            }
            public bool OnDeckFootprint(Vector3 p) { var l = Local(p); return Mathf.Abs(l.x) <= halfW && Mathf.Abs(l.z) <= halfLen; }
            /// <summary>Rampanın yerdeki ayağı (bu yarıda).</summary>
            public Vector3 RampFoot(int sign) => c + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, sign * (halfLen + rampLen + 0.8f));
        }
        public static readonly List<Platform> Platforms = new List<Platform>();

        /// <summary>
        /// Zemin yüksekliği: üstünden geldiğin yüzey (önceki yükseklik yüzeyin en fazla 0.9 m altındaysa çıkılır — rampa adım
        /// adım). Altından geçiyorsan (güvertenin altı) zemin 0. Platform yoksa her zaman 0 (hikâye modu değişmez).
        /// </summary>
        public static float GroundAt(Vector3 p, float prevY)
        {
            float g = 0f;
            foreach (var pf in Platforms)
            {
                float h = pf.SurfaceAt(p);
                if (h > g && prevY >= h - 0.9f) g = h;
            }
            return g;
        }

        /// <summary>a ile b arasındaki görüşü bir güverte kesiyor mu? (biri üstte, biri altta ve çizgi güvertenin altından geçiyor)</summary>
        public static bool DeckBlocks(Vector3 a, Vector3 b)
        {
            foreach (var pf in Platforms)
            {
                bool aUp = a.y > pf.height - 0.6f, bUp = b.y > pf.height - 0.6f;
                if (aUp == bUp) continue;
                for (int i = 1; i < 12; i++) if (pf.OnDeckFootprint(Vector3.Lerp(a, b, i / 12f))) return true;
            }
            return false;
        }

        /// <summary>Farklı kattaki hedefe gitmek için ara nokta (aşağıdan yukarı: rampanın ayağı). Gerek yoksa null.</summary>
        public static Vector3? LevelWaypoint(Vector3 from, Vector3 to)
        {
            foreach (var pf in Platforms)
            {
                // Arena51 bot (Gnawrath): yerdeki Warrior kürsünün karşısındaki Hunter'a düz yürüyüp kürsünün kenarına dayanıyor,
                // tur boyunca vuramıyordu. Dolu kürsü aradaysa: en yakın rampanın ayağına git (üstünden geçilir; inişi aşağıdaki kol yapar).
                if (pf.solid && from.y < 0.3f && to.y < pf.height * 0.5f && pf.SurfaceAt(from) < 0f && pf.Crosses(from, to))
                {
                    var fa = pf.RampFoot(1); var fb = pf.RampFoot(-1);
                    var foot = KS.FlatDist(from, fa) < KS.FlatDist(from, fb) ? fa : fb;
                    if (KS.FlatDist(from, foot) > 1f) return foot;
                    return pf.c;   // ayaktayız: rampadan yukarı (güverte merkezine)
                }
                // Arena51 bot: rampadaki birim yandaki hedefe gitmeye çalışıp korkuluğa dayanıyor, tur boyunca kıpırdamıyordu.
                // Platformun üstündeyken (rampa ya da güverte) hedef platformun dışındaysa: hedef rampanın ilerisindeyse rampadan
                // aşağı yürü; değilse güverteye çık ve en yakın kenardan aşağı atla.
                float sf = pf.SurfaceAt(from);
                if (sf >= 0f && from.y > 0.3f && pf.SurfaceAt(to) < 0f)
                {
                    var lf = pf.Local(from); var lt = pf.Local(to);
                    float rampEnd = pf.halfLen + pf.rampLen;
                    if (Mathf.Abs(lt.z) > rampEnd - 1f && Mathf.Sign(lt.z) == Mathf.Sign(lf.z) && Mathf.Abs(lf.z) > pf.halfLen)
                        return pf.RampFoot((int)Mathf.Sign(lf.z));
                    // Güverte kenarı: hedefin tarafında, güverte boyunca hedefe en yakın nokta
                    float ex = Mathf.Sign(lt.x == 0f ? 1f : lt.x) * (pf.halfW + 1.2f);
                    float ez = Mathf.Clamp(lt.z, -pf.halfLen + 0.8f, pf.halfLen - 0.8f);
                    if (Mathf.Abs(lf.z) > pf.halfLen) ez = Mathf.Sign(lf.z) * (pf.halfLen - 1.2f);   // rampadaysa önce güverteye
                    var edge = pf.c + Quaternion.Euler(0f, pf.yaw, 0f) * new Vector3(Mathf.Abs(lf.z) > pf.halfLen ? 0f : ex, 0f, ez);
                    return edge;
                }
                if (to.y < pf.height * 0.5f || from.y > to.y - 1.2f) continue;   // hedef üstte değil ya da zaten aynı kattayız
                if (pf.SurfaceAt(from) >= 0f && from.y > 0.3f) continue;          // rampadayız: devam
                // En yakın rampa ayağı
                var f1 = pf.RampFoot(1); var f2 = pf.RampFoot(-1);
                return KS.FlatDist(from, f1) < KS.FlatDist(from, f2) ? f1 : f2;
            }
            return null;
        }

        public static readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public static Rect Bounds = new Rect(-40, -40, 80, 80);

        public static void Clear() { Obstacles.Clear(); Platforms.Clear(); ArenaCenter = null; }   // yeni bölüm: arena sınırı kalmasın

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
            float inY = pos.y;
            for (int iter = 0; iter < 3; iter++)
            {
                foreach (var o in Obstacles)
                {
                    if (!o.active || inY < o.yMin || inY > o.yMax) continue;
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
            if (Platforms.Count == 0) pos.y = 0;
            else
            {
                // Yüzeye çık ya da yerçekimiyle düş (güverteden kenara yürüyen anında yere ışınlanmasın)
                float g = GroundAt(pos, inY);
                pos.y = g >= inY - 0.05f ? g : Mathf.Max(g, inY - 12f * Mathf.Max(Time.deltaTime, 0.016f));
            }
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
                if (o.active && p.y >= o.yMin && p.y <= o.yMax && KS.FlatDist(p, o.p) < o.r + r) return true;
            return false;
        }
    }
}
