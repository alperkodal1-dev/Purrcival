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
            /// <summary>Doğal kemer köprü (Frostpeak buz kemeri, 6.12): yüzey düz güverte + doğrusal rampa değil, modelden ölçülen yay.
            /// profile[k]: merkezden uca (k+0.5)/N konumunda yükseklik / height. Doluysa SurfaceAt bunu kullanır; halfLen altından
            /// geçilen tünelin yarı uzunluğu, halfLen + rampLen köprünün yarı boyu.</summary>
            public float[] profile;
            /// <summary>Kemer gövdesinin yarı genişliği (6.12, buz köprü): 0 değilse gövde engelleri Resolve'da platformdan gelir —
            /// yerdeki birim gövdenin içine giremez; yürüme şeridinin (halfW) kenarından atlayan, gövdenin dışına kayarak düşer.</summary>
            public float bodyHalfW;
            /// <summary>Merkezden |z| uzaklığındaki yüzey yüksekliği (yan sınır yok); platform boyunun dışında -1.</summary>
            public float HeightAtZ(float a)
            {
                if (profile != null)
                {
                    float end = halfLen + rampLen;
                    if (a > end) return -1f;
                    float f = a / end * profile.Length - 0.5f;
                    int i0 = Mathf.Clamp(Mathf.FloorToInt(f), 0, profile.Length - 1), i1 = Mathf.Min(i0 + 1, profile.Length - 1);
                    float v = f <= 0f ? profile[0] : Mathf.Lerp(profile[i0], profile[i1], f - i0);
                    if (i1 == profile.Length - 1 && f > profile.Length - 1) v = Mathf.Lerp(profile[profile.Length - 1], 0f, Mathf.Clamp01((f - (profile.Length - 1)) * 2f));
                    return height * v;
                }
                if (a <= halfLen) return height;
                if (a <= halfLen + rampLen) return height * (1f - (a - halfLen) / rampLen);
                return -1f;
            }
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
            /// <summary>bot110 (Gnawrath): rampanın yanından (yüksek yarısı, yerden yan engelleri var) geçen yer doğrusu da kapalıdır;
            /// Crosses yalnız güverteye bakıyordu → Warrior kürsünün kuzeyindeki Hunter'a rampanın yan duvarına dayanıp kaldı.</summary>
            public bool CrossesRampSides(Vector3 a, Vector3 b, float pad = 0.6f)
            {
                for (int i = 1; i < 16; i++)
                {
                    var l = Local(Vector3.Lerp(a, b, i / 16f));
                    if (Mathf.Abs(l.x) <= halfW + pad && Mathf.Abs(l.z) <= halfLen + rampLen * 0.55f) return true;
                }
                return false;
            }
            public Vector3 Local(Vector3 p) => Quaternion.Euler(0f, -yaw, 0f) * (p - c);
            /// <summary>Bu noktadaki yüzey yüksekliği (güverte ya da rampa); platformun dışındaysa -1.</summary>
            public float SurfaceAt(Vector3 p)
            {
                var l = Local(p);
                if (Mathf.Abs(l.x) > halfW) return -1f;
                return HeightAtZ(Mathf.Abs(l.z));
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
                // bot110 (Frostpeak): iki birim de yerdeyken düz yol kemer gövdesinin köşesini kesiyor; gövde engel değil (BodyPush itiyor),
                // birim yan duvara sürtünüp kalıyordu (NOREACH). Gövdeyi köşesinden ya da altındaki tünelden (hangisi kısaysa) dolan.
                // bot116: hedef rampanın yürüme yolunun üstündeyse (Frostpeak'te kapının önü = rampa ayağı) dolanma yok, rampadan çıkılır
                // (eskiden gövde köşesine gönderiliyordu → Rogue kapı ağzında köşe ile çıkış arasında gidip geldi)
                if (pf.bodyHalfW > 0f && from.y < 0.3f && to.y < 0.3f && pf.SurfaceAt(to) < 0f)
                {
                    var lf = pf.Local(from); var lt = pf.Local(to);
                    float end = pf.halfLen + pf.rampLen, ow = pf.bodyHalfW + 0.7f;
                    // bot113: tünelin içindeki birim karşıdaki hedefe çapraz yürüyüp tünel duvarına sürtünüyordu → önce tünel ekseninden ağzına
                    if (Mathf.Abs(lf.x) < ow && Mathf.Abs(lf.z) < pf.halfLen + 0.3f && Mathf.Abs(lt.x) > ow - 0.5f && Mathf.Abs(lt.z) > pf.halfLen - 1f)
                    {
                        var mouth = pf.c + Quaternion.Euler(0f, pf.yaw, 0f) * new Vector3(Mathf.Sign(lt.x) * (ow + 0.6f), 0f, Mathf.Clamp(lf.z, -0.8f, 0.8f));
                        if (KS.FlatDist(from, mouth) > 0.8f) return mouth;
                    }
                    bool blocked = false;
                    for (int i = 1; i < 16 && !blocked; i++)
                    {
                        var l = Vector3.Lerp(lf, lt, i / 16f);
                        // bot115: yalnız gövdenin İÇİNDEN geçen yol (eskiden ow payı: gövdenin dibinde aynı taraftaki rakibe giden düz yol da
                        // "kapalı" sayılıyor, Rogue karşı köşeye gönderiliyordu)
                        if (Mathf.Abs(l.x) < pf.bodyHalfW - 0.15f && Mathf.Abs(l.z) > pf.halfLen + 0.3f && Mathf.Abs(l.z) < end - 1.5f) blocked = true;
                    }
                    if (blocked)
                    {
                        float sx = Mathf.Sign(lf.x == 0f ? 1f : lf.x), sz = Mathf.Sign(lf.z == 0f ? 1f : lf.z);
                        var rot = Quaternion.Euler(0f, pf.yaw, 0f);
                        var corner = pf.c + rot * new Vector3(sx * (ow + 0.8f), 0f, sz * (end + 0.6f));
                        var tunnel = pf.c + rot * new Vector3(sx * (ow + 0.5f), 0f, 0f);
                        float viaC = KS.FlatDist(from, corner) + KS.FlatDist(corner, to), viaT = KS.FlatDist(from, tunnel) + KS.FlatDist(tunnel, to);
                        var wp = viaC <= viaT ? corner : tunnel;
                        if (KS.FlatDist(from, wp) > 1.2f) return wp;
                        if (wp == tunnel) return pf.c + rot * new Vector3(-sx * (ow + 0.5f), 0f, 0f);   // tünelin içinden karşıya
                        return pf.c + rot * new Vector3(-sx * (ow + 0.8f), 0f, sz * (end + 0.6f));      // köşedeyiz: ucun önünden karşı köşeye
                    }
                }
                // Arena51 bot (Gnawrath): yerdeki Warrior kürsünün karşısındaki Hunter'a düz yürüyüp kürsünün kenarına dayanıyor,
                // tur boyunca vuramıyordu. Dolu kürsü aradaysa: en yakın rampanın ayağına git (üstünden geçilir; inişi aşağıdaki kol yapar).
                if (pf.solid && from.y < 0.3f && to.y < pf.height * 0.5f && pf.SurfaceAt(from) < 0f && (pf.Crosses(from, to) || pf.CrossesRampSides(from, to)))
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
                    // bot112 (Frostpeak): buz kemerinin korkuluğu yok — rampadaki birim önce tepeye çıkıp sonra atlıyordu (hedeften uzaklaşıp
                    // NOREACH). Kemerde bulunduğun yerden hedef tarafına yana atla (gövde itmesi yere indirir).
                    if (pf.bodyHalfW > 0f)
                        return pf.c + Quaternion.Euler(0f, pf.yaw, 0f) * new Vector3(Mathf.Sign(lt.x == 0f ? 1f : lt.x) * (pf.halfW + 1.2f), 0f, Mathf.MoveTowards(lf.z, lt.z, 1.5f));
                    // Güverte kenarı: hedefin tarafında, güverte boyunca hedefe en yakın nokta
                    float ex = Mathf.Sign(lt.x == 0f ? 1f : lt.x) * (pf.halfW + 1.2f);
                    float ez = Mathf.Clamp(lt.z, -pf.halfLen + 0.8f, pf.halfLen - 0.8f);
                    if (Mathf.Abs(lf.z) > pf.halfLen) ez = Mathf.Sign(lf.z) * (pf.halfLen - 1.2f);   // rampadaysa önce güverteye
                    var edge = pf.c + Quaternion.Euler(0f, pf.yaw, 0f) * new Vector3(Mathf.Abs(lf.z) > pf.halfLen ? 0f : ex, 0f, ez);
                    return edge;
                }
                // bot129 (Gnawrath kürsüsü): rampada 1.1 m'deki hedef "aynı kat" sayılıyordu (eşik 1.2) → Rogue kürsünün yan duvarına yürüdü (NOREACH)
                if (to.y < 0.5f || from.y > to.y - 0.5f) continue;   // hedef üstte değil ya da zaten aynı kattayız
                if (pf.SurfaceAt(from) >= 0f && from.y > 0.3f) continue;          // rampadayız: devam
                // En yakın rampa ayağı
                var f1 = pf.RampFoot(1); var f2 = pf.RampFoot(-1);
                var near = KS.FlatDist(from, f1) < KS.FlatDist(from, f2) ? f1 : f2;
                // bot109 (Frostpeak buz kemeri): gövdenin yanındaki birim ayağa çapraz yürüyüp gövde itmesine (BodyPush) sürtünüyor,
                // 20 sn+ köprü yanında kalıyordu (Hunter tepeden %100 canla kazandı) → önce gövdenin köşesinin dışına
                if (pf.bodyHalfW > 0f)
                {
                    var lf = pf.Local(from); var lFoot = pf.Local(near);
                    float end = pf.halfLen + pf.rampLen;
                    if (Mathf.Abs(lf.z) < end && Mathf.Abs(lf.x) > pf.halfW - 0.2f)
                    {
                        var corner = pf.c + Quaternion.Euler(0f, pf.yaw, 0f) * new Vector3(Mathf.Sign(lf.x) * (pf.bodyHalfW + 1.4f), 0f, Mathf.Sign(lFoot.z) * (end + 1.2f));
                        if (KS.FlatDist(from, corner) > 1.2f) return corner;
                    }
                }
                return near;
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
            foreach (var pf in Platforms) if (pf.bodyHalfW > 0f) pos = BodyPush(pf, pos, inY, radius); else if (pf.solid) pos = SolidPush(pf, pos, inY, radius);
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

        /// <summary>Dolu kürsü (Gnawrath): yerdeki birim güvertenin izdüşümüne giremez. bot107: Warrior Charge/itme ile kürsünün
        /// içine (y=0) girip gövdeden yalnız başı görünür halde takıldı. En yakın çıkışa itilir: yana ya da rampaya (rampada yükselir).</summary>
        static Vector3 SolidPush(Platform pf, Vector3 pos, float inY, float radius)
        {
            if (inY > pf.height * 0.5f) return pos;
            var l = pf.Local(pos);
            float ax = Mathf.Abs(l.x), az = Mathf.Abs(l.z);
            if (ax >= pf.halfW + radius || az >= pf.halfLen) return pos;
            float sx = l.x >= 0f ? 1f : -1f, sz = l.z >= 0f ? 1f : -1f;
            if (pf.halfW + radius - ax <= pf.halfLen - az) l.x = sx * (pf.halfW + radius);
            else l.z = sz * (pf.halfLen + 0.05f);
            var w = pf.c + Quaternion.Euler(0f, pf.yaw, 0f) * new Vector3(l.x, 0f, l.z);
            pos.x = w.x; pos.z = w.z;
            return pos;
        }

        /// <summary>Kemer köprü gövdesi (kullanıcı 6.12: "köprüyü geçilebilir yap, üstünde savaşılabilir ve kenarından atlanabilir"):
        /// yan korkuluk yok. Şeridin kenarından çıkan (havadaki) birim gövdenin dışına doğru kayarak düşer; yerdeki birim gövdenin
        /// yanına/altına giremez (tünel |z| ≤ halfLen serbest); rampanın altına tünelden girilmez.</summary>
        static Vector3 BodyPush(Platform pf, Vector3 pos, float inY, float radius)
        {
            var l = pf.Local(pos);
            float ax = Mathf.Abs(l.x), az = Mathf.Abs(l.z), end = pf.halfLen + pf.rampLen;
            if (az >= end) return pos;
            float sx = l.x >= 0f ? 1f : -1f, sz = l.z >= 0f ? 1f : -1f;
            float outX = pf.bodyHalfW + radius;
            float s = pf.HeightAtZ(az);
            bool changed = false;
            if (ax >= pf.halfW && ax < outX)
            {
                if (inY > 0.05f) { l.x = sx * Mathf.Min(outX, ax + 9f * Mathf.Max(Time.deltaTime, 0.016f)); changed = true; }   // kenardan atladı: dışa kayarak düş
                else if (az > pf.halfLen && s > 0.9f) { l.x = sx * outX; changed = true; }   // alçak ayakta yandan şeride geçilebilir                                      // yerden gövdenin yanına dayandı
            }
            else if (ax < pf.halfW && az > pf.halfLen && s > 0.9f && inY < s - 0.9f)
            {
                // Gövdenin içinde (rampanın altı): en yakın çıkışa — tünele ya da yana
                if (az - pf.halfLen < outX - ax) l.z = sz * (pf.halfLen - 0.05f); else l.x = sx * outX;
                changed = true;
            }
            if (!changed) return pos;
            var w = pf.c + Quaternion.Euler(0f, pf.yaw, 0f) * new Vector3(l.x, 0f, l.z);
            pos.x = w.x; pos.z = w.z;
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
