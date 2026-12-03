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
            if (right && rh != null) CurlHand(rh, rig.weapon);
            if ((left || twoHanded) && lh != null) CurlHand(lh, left && rig.offhand != null ? rig.offhand : rig.weapon);
        }

        static Vector3 Center(Transform w)
        {
            var rs = w.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return w.position;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.center;
        }

        void CurlHand(Hand h, Transform weapon)
        {
            var wc = Center(weapon);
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
                    var w = rig.weapon; var ax = w.up;
                    var q = w.position + ax * Vector3.Dot(f[0].position - w.position, ax);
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
