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
        class Hand { public Transform hand, thumb1; public Transform[][] fingers; }
        Hand rh, lh; bool ready;
        static readonly string[] Names = { "Index", "Middle", "Ring", "Pinky" };
        static readonly float[] Curl = { 55f, 80f, 50f };   // boğum başına hedef büküm (derece)

        void Start()
        {
            rig = GetComponent<Rig>() ?? GetComponentInChildren<Rig>();
            rh = Build("Right"); lh = Build("Left");
            ready = rig != null;
        }

        Hand Build(string side)
        {
            var h = new Hand { hand = Models.FindDeep(transform, "mixamorig:" + side + "Hand") };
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
            return h.fingers.Length > 0 ? h : null;
        }

        void LateUpdate()
        {
            if (!ready || rig == null || rig.weapon == null || rig.sheathed || !rig.weapon.gameObject.activeInHierarchy) return;
            if (alignRod && !suspendAlign && rh != null) AlignRod(rh, rig.weapon);
            if (alignRod && !suspendAlign && left && lh != null && rig.offhand != null) AlignRod(lh, rig.offhand);
            if (right && rh != null) CurlHand(rh, rig.weapon);
            if ((left || twoHanded) && lh != null) CurlHand(lh, left && rig.offhand != null ? rig.offhand : rig.weapon);
        }

        /// <summary>Silahın uzun ekseni (en büyük parçanın yerel sınırlarından): kılıçta namlu, tüfekte namlu doğrultusu.
        /// Avuç tarafı = elden bu eksene en yakın nokta (sap). Eskiden silah sınırlarının ortası kullanılıyordu; uzun kılıçta
        /// orta nokta parmak sırasına paralel kalıyor, işaret rastgele dönüp parmaklar ters bükülebiliyordu.</summary>
        static bool Axis(Transform w, out Vector3 c, out Vector3 ax)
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

        void AlignRod(Hand h, Transform weapon)
        {
            if (h.fingers.Length < 2) return;
            if (scepter) { AlignScepter(h, weapon); return; }
            if (!Axis(weapon, out var wcen, out var wax)) return;
            var idx = h.fingers[0][0].position; var pinky = h.fingers[h.fingers.Length - 1][0].position;
            var lat = idx - pinky;
            if (lat.sqrMagnitude < 1e-8f) return;
            lat.Normalize();
            // Avuç ortası: el kemiği ile orta parmak kökünün ortası
            var mid = h.fingers.Length > 1 ? h.fingers[1][0].position : h.fingers[0][0].position;
            var palmC = Vector3.Lerp(h.hand.position, mid, 0.55f);
            // Eksenin küre tarafı: sınırların ortası (küre/baş) avuçtan hangi yöndeyse
            if (Vector3.Dot(wcen - palmC, wax) < 0f) wax = -wax;
            var rot = Quaternion.FromToRotation(wax, lat);
            // Avuç ortası eksen üzerinde kalsın: önce eksenin avuca en yakın noktası avuç ortasına, sonra döndür
            var onAxis = wcen + wax * Vector3.Dot(palmC - wcen, wax);
            weapon.position += palmC - onAxis;
            weapon.rotation = rot * weapon.rotation;
            weapon.position = palmC + rot * (weapon.position - palmC);
        }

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

        void CurlHand(Hand h, Transform weapon)
        {
            Axis(weapon, out var wcen, out var wax);
            var hp = h.hand.position;
            var wc = wcen + wax * Vector3.Dot(hp - wcen, wax);   // sap: eksenin ele en yakın noktası
            if ((wc - hp).sqrMagnitude < 1e-6f) wc = wcen;
            foreach (var f in h.fingers)
            {
                // Avuç yönü (parmak doğrultusuna dik)
                var d0 = (f[1].position - f[0].position);
                if (d0.sqrMagnitude < 1e-8f) continue;
                Vector3 palm;
                // Yan eksen (işaret→serçe ya da işaret→başparmak); avuç normali = parmak × yan, işareti silah tarafına
                Vector3 lat = h.fingers.Length > 1 ? h.fingers[h.fingers.Length - 1][0].position - h.fingers[0][0].position
                            : h.thumb1 != null ? h.thumb1.position - f[0].position : Vector3.zero;
                if (lat.sqrMagnitude > 1e-8f)
                {
                    palm = Vector3.Cross(d0, lat);
                    if (Vector3.Dot(palm, wc - h.hand.position) < 0f) palm = -palm;
                }
                else
                {
                    // Kılıç ekseni (silahın up'ı) üzerindeki en yakın nokta
                    var q = wcen + wax * Vector3.Dot(f[0].position - wcen, wax);
                    palm = q - f[0].position;
                }
                Transform parentT = f[0].parent;
                Vector3 parentDir = parentT != null ? (f[0].position - parentT.position) : d0;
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
                    // Şu anki büküm (avuç tarafına doğru, işaretli) → hedefe tamamla (açmaz, sadece kapatır)
                    float cur = Vector3.SignedAngle(pd, dir, axis);
                    float need = Curl[i] - cur;
                    if (need > 0.5f) bone.rotation = Quaternion.AngleAxis(Mathf.Min(need, 110f), axis) * bone.rotation;
                    parentDir = child.position - bone.position;
                }
            }
        }
    }
}
