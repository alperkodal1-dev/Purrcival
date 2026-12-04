using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Kullanıcı (5.12): "silahı kavramıyor, karmakarışık tutuyor". Mixamo kliplerinin çoğu silahsız çekilmiş (koşu, saplama,
    /// büyü): parmaklar açık/gevşek kalıyor, silah elde ama kavranmamış görünüyor. Animasyondan sonra (en son) silah tutan elin
    /// parmakları avuca doğru kıvrılır: her boğumun bir önceki kemiğe göre açısı yumruk açısına tamamlanır.
    /// Avuç yönü: başparmak varsa başparmak tarafı, yoksa (Aldric eldiveni) kılıç ekseninin en yakın noktası.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class WeaponFingerGrip : MonoBehaviour
    {
        public bool right = true, left;
        /// <summary>İki elli silah (kılıç/tüfek): sol el de kavrar; eksen = silahın bu ekseni (kılıç: up).</summary>
        public bool twoHanded;
        /// <summary>
        /// Asa/değnek (Warlock, Arena42 bot): animasyon değneği parmak doğrultusunda tutuyordu → koşarken, zıplarken küre yere
        /// bakıyordu (ucundan tutulmuş gibi). Açıkken değnek her kare yumruğun içinden geçen çizgiye (serçe → işaret) hizalanır,
        /// küre işaret parmağı/başparmak tarafında (yumruğun üstünde) kalır; dönüş avuç ortası etrafında.
        /// </summary>
        public bool alignRod;
        /// <summary>
        /// Asa (Warlock, Arena48 bot): baş (küre/süs) tarafı sınır ortasından seçilince ters çıkıyordu — uzun ince çubuk ağır
        /// basıyor, küre elde kalıp çubuk yukarı uzanıyordu. Açıkken: eksen en uzun parçadan (çubuk), baş = diğer parçaların
        /// (küre, taç) bulunduğu uç; yumruk çubuğun alt üçte birini tutar, baş yumruğun üstünde.
        /// </summary>
        public bool scepter;
        /// <summary>Hizalamayı kısa süre durdur (hançer taklası: silahı kod çeviriyor).</summary>
        public bool suspendAlign;
        /// <summary>Arena şampiyonları (Arena42 bot): Aldric'in kılıcı bekleme/savuruş hazırlığında yana yatay duruyordu —
        /// kılıç/hançer de yumruk çizgisine hizalanır (bıçak işaret parmağı tarafından çıkar). Hikâye modellerine dokunulmaz.</summary>
        public static void EnableAlign(Rig rig) { var fg = rig != null ? rig.GetComponent<WeaponFingerGrip>() : null; if (fg != null) fg.alignRod = true; }
        Rig rig;
        public class Hand { public Transform hand, thumb1; public Transform[][] fingers; public bool isRight, hasBind; public Vector3 lF, lLat, lPalm; }
        Hand rh, lh; bool ready;
        static readonly string[] Names = { "Index", "Middle", "Ring", "Pinky" };
        static readonly float[] Curl = { 55f, 80f, 50f };   // boğum başına hedef büküm (derece)

        void Start()
        {
            rig = GetComponent<Rig>() ?? GetComponentInChildren<Rig>();
            rh = Build("Right"); lh = Build("Left");
            ready = rig != null;
        }

        public Hand BuildHand(string side) => Build(side);
        Hand Build(string side)
        {
            var h = new Hand { hand = Models.FindDeep(transform, "mixamorig:" + side + "Hand"), isRight = side == "Right" };
            if (h.hand == null) return null;
            h.thumb1 = Models.FindDeep(transform, "mixamorig:" + side + "HandThumb1");
            var list = new System.Collections.Generic.List<Transform[]>();
            foreach (var n in Names)
            {
                var b1 = Models.FindDeep(transform, "mixamorig:" + side + "Hand" + n + "1");
                var b2 = Models.FindDeep(transform, "mixamorig:" + side + "Hand" + n + "2");
                var b3 = Models.FindDeep(transform, "mixamorig:" + side + "Hand" + n + "3");
                var b4 = Models.FindDeep(transform, "mixamorig:" + side + "Hand" + n + "4");
                if (b1 && b2 && b3 && b4) list.Add(new[] { b1, b2, b3, b4 });
            }
            h.fingers = list.ToArray();
            h.hasBind = BindFrame(transform, h.hand, h.isRight, out h.lF, out h.lLat, out h.lPalm);
            return h.fingers.Length > 0 || h.hasBind ? h : null;
        }

        void LateUpdate()
        {
            if (!ready || rig == null || rig.weapon == null || rig.sheathed || !rig.weapon.gameObject.activeInHierarchy) return;
            if (alignRod && !suspendAlign && rh != null) AlignRod(rh, rig.weapon);
            if (alignRod && !suspendAlign && twoHanded && rh != null && lh != null) LeftOnHandle();
            if (alignRod && !suspendAlign && left && lh != null && rig.offhand != null) AlignRod(lh, rig.offhand);
            if (right && rh != null) CurlHand(rh, rig.weapon);
            if ((left || twoHanded) && lh != null) CurlHand(lh, left && rig.offhand != null ? rig.offhand : rig.weapon);
        }

        /// <summary>Silahın uzun ekseni (en büyük parçanın yerel sınırlarından): kılıçta namlu, tüfekte namlu doğrultusu.
        /// Avuç tarafı = elden bu eksene en yakın nokta (sap). Eskiden silah sınırlarının ortası kullanılıyordu; uzun kılıçta
        /// orta nokta parmak sırasına paralel kalıyor, işaret rastgele dönüp parmaklar ters bükülebiliyordu.</summary>
        public static bool Axis(Transform w, out Vector3 c, out Vector3 ax)
        {
            c = w.position; ax = w.up;
            Renderer best = null; float bestV = 0f;
            foreach (var r in w.GetComponentsInChildren<Renderer>())
            {
                if (!IsMesh(r)) continue;
                var e = r.localBounds.size; var s = r.transform.lossyScale;
                float v = Mathf.Abs(e.x * s.x * e.y * s.y * e.z * s.z);
                if (v > bestV) { bestV = v; best = r; }
            }
            if (best == null) return false;
            var lb = best.localBounds; var sz = Vector3.Scale(lb.size, best.transform.lossyScale);
            var la = sz.x >= sz.y && sz.x >= sz.z ? Vector3.right : sz.y >= sz.z ? Vector3.up : Vector3.forward;
            c = best.transform.TransformPoint(lb.center);
            ax = best.transform.TransformDirection(la).normalized;
            return true;
        }

        /// <summary>
        /// Kullanıcı (3.12): "silahlar ellerinin içinden geçmesin, tam kavrasın". Eskiden sap ekseni avuç İÇİNDEN (el kemiği ile
        /// orta parmak kökü arası) geçiyordu: sap avucu deliyor, parmaklar sabit açıyla sapın içine giriyordu. Artık:
        /// sap avucun ÖNÜNDE (avuç normali yönünde, sap yarıçapı + avuç kalınlığı kadar), parmak köklerine yakın ve hafif çapraz
        /// (serçe tarafı bileğe, işaret tarafı parmaklara doğru — gerçek çekiç kavrayışı). Parmaklar CurlHand'de sapa değene dek kıvrılır.
        /// </summary>
        /// <summary>
        /// El ekseni iskeletin bağlama (T) pozundan (3.12): Aldric'in eldiveninde tek parmak zinciri var (eldiven), işaret–serçe
        /// çizgisi çıkmıyordu → hizalama hiç çalışmıyordu. T-pozunda: parmaklar kol yönünde, avuç aşağı, işaret parmağı öne.
        /// Bu yönler el kemiğinin yerel uzayına çevrilir; kemik dönünce eksen de döner.
        /// </summary>
        public static bool BindFrame(Transform root, Transform hand, bool right, out Vector3 lF, out Vector3 lLat, out Vector3 lPalm)
        {
            lF = lLat = lPalm = Vector3.zero;
            if (hand == null) return false;
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bones = smr.bones; var mesh = smr.sharedMesh;
                if (bones == null || mesh == null) continue;
                var bp = mesh.bindposes;
                int hi = System.Array.IndexOf(bones, hand);
                if (hi < 0 || hi >= bp.Length) continue;
                bool okAll = true;
                Vector3 P(string n)
                {
                    for (int i = 0; i < bones.Length && i < bp.Length; i++) if (bones[i] != null && bones[i].name == n) return bp[i].inverse.GetColumn(3);
                    okAll = false; return Vector3.zero;
                }
                var rA = P("mixamorig:RightArm"); var lA = P("mixamorig:LeftArm"); var hips = P("mixamorig:Hips"); var head = P("mixamorig:Head");
                if (!okAll) continue;
                var R = (rA - lA).normalized; var U = (head - hips).normalized; var Fw = Vector3.Cross(R, U).normalized;
                var m = bp[hi];
                lF = m.MultiplyVector(right ? R : -R).normalized;
                lLat = m.MultiplyVector(Fw).normalized;
                lPalm = m.MultiplyVector(-U).normalized;
                return lF.sqrMagnitude > 0.5f && lLat.sqrMagnitude > 0.5f;
            }
            return false;
        }

        public static bool GripFrame(Hand h, out Vector3 grip, out Vector3 axis, out Vector3 palmN, out float handLen)
        {
            grip = axis = palmN = Vector3.zero; handLen = 0f;
            if (h == null) return false;
            if (h.fingers.Length < 2)
            {
                if (!h.hasBind) return false;
                var fd = h.hand.TransformDirection(h.lF).normalized; var la = h.hand.TransformDirection(h.lLat).normalized;
                palmN = h.hand.TransformDirection(h.lPalm).normalized;
                handLen = h.fingers.Length > 0 ? (h.fingers[0][0].position - h.hand.position).magnitude * 1.15f : 0.1f * h.hand.lossyScale.x;
                if (handLen < 1e-4f) handLen = 0.1f;
                grip = h.hand.position + fd * (handLen * 0.86f) + palmN * (handLen * 0.30f);
                axis = (la + fd * 0.27f).normalized;
                return true;
            }
            var idx = h.fingers[0][0].position; var pinky = h.fingers[h.fingers.Length - 1][0].position;
            var lat = idx - pinky;
            var mid = h.fingers[1][0].position;
            var fdir = mid - h.hand.position;
            handLen = fdir.magnitude;
            if (lat.sqrMagnitude < 1e-8f || handLen < 1e-4f) return false;
            lat.Normalize(); fdir /= handLen;
            // Mixamo T-pozu: sağ elde parmaklar +X, işaret +Z, avuç −Y → avuç = parmak × yan; sol elde ters
            palmN = (h.isRight ? Vector3.Cross(fdir, lat) : Vector3.Cross(lat, fdir)).normalized;
            grip = Vector3.Lerp(h.hand.position, mid, 0.86f) + palmN * (handLen * 0.30f);
            axis = (lat + fdir * 0.27f).normalized;
            return true;
        }
        public static float HandleRadius(float handLen) => handLen * 0.2f;

        void AlignRod(Hand h, Transform weapon)
        {
            if (h.fingers.Length < 2 && !h.hasBind) return;
            if (scepter) { AlignScepter(h, weapon); return; }
            if (!Axis(weapon, out var wcen, out var wax)) return;
            if (!GripFrame(h, out var palmC, out var lat, out _, out _)) return;
            // Eksenin baş (bıçak) tarafı: sınırların ortası avuçtan hangi yöndeyse — işaret parmağı tarafından çıkar
            if (Vector3.Dot(wcen - palmC, wax) < 0f) wax = -wax;
            var rot = Quaternion.FromToRotation(wax, lat);
            // Sap avucun önündeki kavrama noktasından geçsin: önce eksenin o noktaya en yakın yeri oraya, sonra döndür
            var onAxis = wcen + wax * Vector3.Dot(palmC - wcen, wax);
            weapon.position += palmC - onAxis;
            weapon.rotation = rot * weapon.rotation;
            weapon.position = palmC + rot * (weapon.position - palmC);
        }

        /// <summary>
        /// İki elli kılıç (Aldric, GripProbe 3.12: sol el neredeyse her klipte sapın İÇİNDEN geçiyordu): sağ el kavrayınca sol el
        /// sapın üzerinde, sağ elin hemen altına (topuz tarafına) IK ile yerleşir; avucu sağ elinkiyle aynı yöne bakar, işaret parmağı
        /// bıçağa doğru. Klip sol eli sapa yakın tutmuyorsa (tek elli an: savuruş açılışı, büyü) dokunulmaz.
        /// </summary>
        void LeftOnHandle()
        {
            if (!lh.hasBind && lh.fingers.Length < 2) return;
            if (!GripFrame(rh, out var gR, out var ax, out var pN, out var hl)) return;
            if (!Axis(rig.weapon, out var wc, out var wax)) return;
            if (Vector3.Dot(wax, ax) < 0f) wax = -wax;   // bıçak yönü
            var gL = gR - wax * (hl * 1.05f);
            // 3.12 (kullanıcı: "kılıcı tam tutamıyor"; GripProbe: Warrior saldırılarında sol el sapa 0,2-0,3 boy uzaktaydı):
            // eskiden 3,5 el boyundan uzaksa hiç düzeltilmiyordu. Artık 6 el boyuna kadar tam kilit, 6-10 arası yumuşak geçiş
            // (kın/zafer gibi el bilerek ayrıldığında bırakır); ağırlık kare kare yumuşar, kilit sıçramaz.
            float dist = (lh.hand.position - gL).magnitude;
            float want = Mathf.Clamp01(1f - (dist - hl * 6f) / (hl * 4f));
            leftW = Mathf.MoveTowards(leftW, want, Time.deltaTime * 6f);
            if (leftW <= 0.01f) return;
            if (lU == null) { lU = Models.FindDeep(transform, "mixamorig:LeftArm"); lFa = Models.FindDeep(transform, "mixamorig:LeftForeArm"); }
            if (lU == null || lFa == null) return;
            var palmN = Vector3.ProjectOnPlane(pN, wax).normalized;
            var fdir = Vector3.Cross(palmN, wax).normalized;   // sol el: avuç = yan × parmak → parmak = avuç × yan
            var wrist = gL - fdir * (hl * 0.86f) - palmN * (hl * 0.30f);
            if (leftW < 0.999f) wrist = Vector3.Lerp(lh.hand.position, wrist, leftW);
            IK.TwoBone(lU, lFa, lh.hand, wrist, -transform.right - transform.up * 0.5f);
            if (lh.hasBind)
            {
                var rot = Quaternion.LookRotation(fdir, wax) * Quaternion.Inverse(Quaternion.LookRotation(lh.lF, lh.lLat));
                lh.hand.rotation = leftW < 0.999f ? Quaternion.Slerp(lh.hand.rotation, rot, leftW) : rot;
            }
        }
        Transform lU, lFa; float leftW;

        /// <summary>Yalnız gerçek parçalar (Arena49: silah izi/çizgisi TrailRenderer "en uzun parça" seçiliyordu → asa ters).</summary>
        static bool IsMesh(Renderer r) => r != null && r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer);

        void AlignScepter(Hand h, Transform weapon)
        {
            // En uzun parça = çubuk
            Renderer rod = null; float bestL = 0f;
            var rs = weapon.GetComponentsInChildren<Renderer>();
            foreach (var r in rs)
            {
                if (!IsMesh(r)) continue;
                var sz = Vector3.Scale(r.localBounds.size, r.transform.lossyScale);
                float l = Mathf.Max(Mathf.Abs(sz.x), Mathf.Abs(sz.y), Mathf.Abs(sz.z));
                if (l > bestL) { bestL = l; rod = r; }
            }
            if (rod == null) return;
            var lb = rod.localBounds; var s3 = Vector3.Scale(lb.size, rod.transform.lossyScale);
            var la = Mathf.Abs(s3.x) >= Mathf.Abs(s3.y) && Mathf.Abs(s3.x) >= Mathf.Abs(s3.z) ? Vector3.right : Mathf.Abs(s3.y) >= Mathf.Abs(s3.z) ? Vector3.up : Vector3.forward;
            var c = rod.transform.TransformPoint(lb.center);
            var ax = rod.transform.TransformDirection(la).normalized;
            // Baş: diğer parçaların ortalaması hangi uçtaysa
            float side = 0f;
            foreach (var r in rs) { if (r == rod || !IsMesh(r)) continue; side += Vector3.Dot(r.bounds.center - c, ax); }
            if (side < 0f) ax = -ax;
            var idx = h.fingers[0][0].position; var pinky = h.fingers[h.fingers.Length - 1][0].position;
            var lat = (idx - pinky);
            if (lat.sqrMagnitude < 1e-8f) return;
            lat.Normalize();
            var mid = h.fingers[1][0].position;
            var palmC = Vector3.Lerp(h.hand.position, mid, 0.55f);
            // Döndür (baş işaret parmağı tarafına), sonra çubuğun alt %30'u avuca
            var rot = Quaternion.FromToRotation(ax, lat);
            weapon.rotation = rot * weapon.rotation;
            c = rod.transform.TransformPoint(lb.center); ax = lat;
            var grip = c - ax * bestL * 0.5f + ax * bestL * 0.3f;
            weapon.position += palmC - grip;
        }

        /// <summary>
        /// Parmaklar sapı sarar (3.12): her parmak için büküm oranı (0 → animasyon pozu, 1.25 → tam yumruk) ikili aramayla seçilir —
        /// boğumlar sap silindirinin (yarıçap r) içine girmeden en çok kıvrılan oran. Böylece parmak sapın içinden geçmez, üstüne kapanır.
        /// </summary>
        void CurlHand(Hand h, Transform weapon)
        {
            if (!Axis(weapon, out var wcen, out var wax)) return;
            float handLen = (h.fingers.Length > 1 ? (h.fingers[1][0].position - h.hand.position).magnitude : 0.08f);
            float r = HandleRadius(handLen);
            var hp = h.hand.position;
            var wc = wcen + wax * Vector3.Dot(hp - wcen, wax);
            if ((wc - hp).sqrMagnitude < 1e-6f) wc = wcen;
            // Sap ele çok uzaksa (silah başka elde / iki elli kılıçta sol el sapta değil): eski sabit yumruk
            bool far = (wc - hp).magnitude > handLen * 1.6f;
            var lat = h.fingers.Length > 1 ? h.fingers[h.fingers.Length - 1][0].position - h.fingers[0][0].position : Vector3.zero;
            foreach (var f in h.fingers)
            {
                var d0 = f[1].position - f[0].position;
                if (d0.sqrMagnitude < 1e-8f) continue;
                var palm = lat.sqrMagnitude > 1e-8f ? Vector3.Cross(d0, lat) : wc - hp;
                if (Vector3.Dot(palm, wc - hp) < 0f) palm = -palm;
                var q0 = f[0].localRotation; var q1 = f[1].localRotation; var q2 = f[2].localRotation;
                if (far) { Bend(f, palm, 1f); continue; }
                // GripProbe (3.12): parmak animasyon pozunda zaten sapa değiyorsa arama hiç kıvırmıyordu (kedi bekleme/koşu, büyücü
                // büyü klibinde el açık kalıyordu) → o zaman tam yumruk (zaten sapın üstünde; kapanınca kavramış görünür)
                Bend(f, palm, 0f);
                if (Penetrates(f, wcen, wax, r)) { f[0].localRotation = q0; f[1].localRotation = q1; f[2].localRotation = q2; Bend(f, palm, 1f); continue; }
                float lo = 0f, hi = 1.25f;
                for (int it = 0; it < 6; it++)
                {
                    float mid = (lo + hi) * 0.5f;
                    f[0].localRotation = q0; f[1].localRotation = q1; f[2].localRotation = q2;
                    Bend(f, palm, mid);
                    if (Penetrates(f, wcen, wax, r)) hi = mid; else lo = mid;
                }
                f[0].localRotation = q0; f[1].localRotation = q1; f[2].localRotation = q2;
                Bend(f, palm, lo);
            }
        }

        static bool Penetrates(Transform[] f, Vector3 c, Vector3 ax, float r)
        {
            for (int i = 1; i < 4; i++)
            {
                var p = f[i].position; var q = (f[i].position + f[i - 1].position) * 0.5f;
                if (Vector3.Cross(p - c, ax).magnitude < r * 0.92f || Vector3.Cross(q - c, ax).magnitude < r * 0.92f) return true;
            }
            return false;
        }

        /// <summary>Boğum başına hedef bükümün k katına tamamlar (açmaz, yalnız kapatır).</summary>
        public static void Bend(Transform[] f, Vector3 palm, float k)
        {
            Transform parentT = f[0].parent;
            Vector3 parentDir = parentT != null ? (f[0].position - parentT.position) : f[1].position - f[0].position;
            for (int i = 0; i < 3; i++)
            {
                var bone = f[i]; var child = f[i + 1];
                var dir = child.position - bone.position;
                if (dir.sqrMagnitude < 1e-8f || parentDir.sqrMagnitude < 1e-8f) break;
                dir.Normalize(); var pd = parentDir.normalized;
                var perp = Vector3.ProjectOnPlane(palm, dir);
                if (perp.sqrMagnitude < 1e-8f) break;
                var axis = Vector3.Cross(dir, perp.normalized);
                if (axis.sqrMagnitude < 1e-8f) break;
                axis.Normalize();
                float cur = Vector3.SignedAngle(pd, dir, axis);
                float need = Curl[i] * k - cur;
                if (need > 0.5f) bone.rotation = Quaternion.AngleAxis(Mathf.Min(need, 120f), axis) * bone.rotation;
                parentDir = child.position - bone.position;
            }
        }

        // ---- Ölçüm (GripProbe): bu karede elin kavrayış kalitesi
        public struct GripStat { public float gripErr, penDepth; public int penCount; public bool ok; }
        /// <summary>Sağ (ya da sol) elin silahı kavrayışı: gripErr = sap ekseninin ideal kavrama noktasına uzaklığı (el boyuna oranla),
        /// penCount/penDepth = sap yarıçapının içine giren parmak/el noktaları (silahın içinden geçme).</summary>
        public GripStat Measure(bool rightHand)
        {
            var st = new GripStat();
            var h = rightHand ? rh : lh; var w = rightHand || rig == null || rig.offhand == null ? rig?.weapon : rig.offhand;
            if (h == null || w == null || !Axis(w, out var c, out var ax) || !GripFrame(h, out var g, out _, out _, out var hl)) return st;
            float r = HandleRadius(hl);
            st.gripErr = Vector3.Cross(g - c, ax).magnitude / hl;
            foreach (var f in h.fingers)
                for (int i = 1; i < 4; i++)
                {
                    float d = Vector3.Cross(f[i].position - c, ax).magnitude;
                    if (d < r * 0.85f) { st.penCount++; st.penDepth = Mathf.Max(st.penDepth, (r - d) / hl); }
                }
            float dh = Vector3.Cross(h.hand.position - c, ax).magnitude;
            if (dh < r) { st.penCount++; st.penDepth = Mathf.Max(st.penDepth, (r - dh) / hl); }
            st.ok = true;
            return st;
        }
    }
}
