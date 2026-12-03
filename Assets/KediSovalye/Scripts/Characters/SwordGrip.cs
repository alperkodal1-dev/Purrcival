using System.Collections;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>İki kemikli IK (omuz-dirsek-bilek): bileği hedefe götürür, dirseği mevcut düzleminde büker. Generic rig için.</summary>
    public static class IK
    {
        public static void TwoBone(Transform upper, Transform fore, Transform hand, Vector3 target, Vector3 poleHint)
        {
            if (upper == null || fore == null || hand == null) return;
            Vector3 S = upper.position, E = fore.position, H = hand.position;
            float a = (E - S).magnitude, b = (H - E).magnitude;
            if (a < 1e-4f || b < 1e-4f) return;
            var toT = target - S;
            float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(a - b) + 1e-3f, a + b - 1e-3f);
            var dir = toT.sqrMagnitude > 1e-8f ? toT.normalized : (H - S).normalized;
            // Dirsek, şu anki dirsek yönünde kalır (doğal bükülme); dik bileşen yoksa ipucu yön
            var pole = E - S; pole -= dir * Vector3.Dot(pole, dir);
            if (pole.sqrMagnitude < 1e-6f) { pole = poleHint - dir * Vector3.Dot(poleHint, dir); }
            pole.Normalize();
            float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));
            var E2 = S + dir * (a * cosA) + pole * (a * sinA);
            upper.rotation = Quaternion.FromToRotation(E - S, E2 - S) * upper.rotation;
            var En = fore.position; var Hn = hand.position;
            fore.rotation = Quaternion.FromToRotation(Hn - En, S + dir * d - En) * fore.rotation;
        }
    }

    /// <summary>
    /// Aldric'in kılıcı iki elle: sağ el kılıcı tutar (el soketi), sol el IK ile kabzaya uzanır.
    /// Kılıç ilk karede karakterin önüne-yukarı, nöbet duruşu açısına çevrilir. Kılıç sırttayken (kınında) devre dışı.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public class TwoHandedGrip : MonoBehaviour
    {
        public float gripGap = 0.17f;    // sol bileğin sağ bileğe göre kabza boyunca uzaklığı (m)
        Rig rig;
        Transform lU, lF, lH;
        bool ready;

        IEnumerator Start()
        {
            rig = GetComponent<Rig>();
            yield return null; yield return null;   // bekleme animasyonu otursun
            if (rig == null || rig.weapon == null) yield break;
            lU = Models.FindDeep(transform, "mixamorig:LeftArm");
            lF = Models.FindDeep(transform, "mixamorig:LeftForeArm");
            lH = Models.FindDeep(transform, "mixamorig:LeftHand");
            if (lU == null || lF == null || lH == null) yield break;
            // Kabza ekseni (4.12, Mixamo Great Sword seti): klipte iki el kabzada → sol elden sağ ele giden yön kılıcın ağız yönüdür.
            // Bekleme klibinin ilk karelerinde ölçülür, el soketine göre sabitlenir (her klipte el ile birlikte döner).
            var rHand = Models.FindDeep(transform, "mixamorig:RightHand");
            var home = rig.WeaponHomeT;
            // Arena45 bot (3.12): arenada Aldric kılıcı sırtında (sakin mod) doğuyor; eller kabzada değilken ölçülen yön
            // rastgeleydi → kılıç bütün maç boyunca yana/aşağı bakıyordu. Kılıç sırttayken ya da bir eylem oynarken ölçülmez,
            // Models'teki Blender ölçümlü kabza ekseni kalır.
            bool canMeasure = !rig.sheathed && rig.action == "" && rig.animSpeed01 < 0.2f;
            if (canMeasure && rHand != null && home != null)
            {
                var g = lH.position - rHand.position;
                float span = g.magnitude, body = Mathf.Max(0.5f, GetComponentInParent<Unit>() != null ? GetComponentInParent<Unit>().hpBarHeight : 3f);
                if (span > 0.02f && span < body * 0.32f)   // eller gerçekten kabzada
                {
                    var blade = (-g).normalized;   // sol el (alt) → sağ el (üst, korumaya yakın) → ağız
                    var edge = Vector3.ProjectOnPlane(transform.forward, blade);
                    if (edge.sqrMagnitude < 1e-4f) edge = Vector3.ProjectOnPlane(transform.up, blade);
                    var worldRot = Quaternion.LookRotation(edge.normalized, blade);
                    // Kabza iki elin arasına ortalanır (silahın çıkış noktası kabza ortası): sol yumruk kabzanın ucunda boşta kalmasın
                    var worldPos = rHand.position - blade * (span * 0.5f);
                    rig.SetWeaponHomeLocal(home.InverseTransformPoint(worldPos), Quaternion.Inverse(home.rotation) * worldRot);
                    gripGap = span * 0.5f;
                }
            }
            ready = true;
        }

        // ---------------------------------------------------------------- İki elli savuruş
        // Elde sadece tek elli vuruş klipleri var; vuruş sırasında kollar koddan sürülür: iki el kabzada,
        // kılıç omuz üstüne kalkar ve çapraz/yatay/dikey iner. Bacaklar ve kalça klipten gelir.
        // Anahtar kareler karakterin göğüs merkezine göre, kol boyu (L) biriminde: (kabza noktası, kılıç ağzı yönü, gövde dönüşü)
        struct Key { public float t; public Vector3 g, b; public float yaw; public Key(float t, Vector3 g, Vector3 b, float yaw) { this.t = t; this.g = g; this.b = b; this.yaw = yaw; } }
        /// <summary>Vuruş anı (eylem ilerlemesi): hasar bu ana göre zamanlanır.</summary>
        public const float ImpactAt = 0.5f;
        static readonly Vector3 Guard = new Vector3(0.12f, -0.5f, 0.6f), GuardB = new Vector3(0.05f, 0.55f, 0.83f);
        static readonly Key[] Diagonal = {   // sağ omuz üstünden sol aşağı çapraz kesik
            new Key(0f, Guard, GuardB, 0f),
            new Key(0.38f, new Vector3(0.42f, 0.3f, 0.02f), new Vector3(0.35f, 0.55f, -0.75f), 28f),
            new Key(ImpactAt, new Vector3(-0.28f, -0.5f, 0.62f), new Vector3(-0.6f, -0.35f, 0.72f), -30f),
            new Key(0.62f, new Vector3(-0.34f, -0.58f, 0.5f), new Vector3(-0.7f, -0.45f, 0.55f), -34f),
            new Key(1f, Guard, GuardB, 0f) };
        static readonly Key[] Sweep = {      // soldan sağa yatay biçme (dönüş vuruşu)
            new Key(0f, Guard, GuardB, 0f),
            new Key(0.38f, new Vector3(-0.45f, -0.05f, 0.15f), new Vector3(-0.75f, 0.25f, -0.6f), -32f),
            new Key(ImpactAt, new Vector3(0.3f, -0.25f, 0.65f), new Vector3(0.82f, 0.05f, 0.57f), 30f),
            new Key(0.62f, new Vector3(0.42f, -0.3f, 0.45f), new Vector3(0.9f, -0.05f, 0.1f), 38f),
            new Key(1f, Guard, GuardB, 0f) };
        static readonly Key[] Overhead = {   // tepeden dikey ezici darbe
            new Key(0f, Guard, GuardB, 0f),
            new Key(0.42f, new Vector3(0.05f, 0.55f, -0.05f), new Vector3(0f, 0.45f, -0.89f), 6f),
            new Key(ImpactAt + 0.08f, new Vector3(0f, -0.62f, 0.7f), new Vector3(0f, -0.6f, 0.8f), 0f),
            new Key(0.72f, new Vector3(0f, -0.66f, 0.68f), new Vector3(0f, -0.65f, 0.76f), 0f),
            new Key(1f, Guard, GuardB, 0f) };

        Transform rU, rF, rH, spine;
        float armLen;

        /// <summary>Aldric Mixamo'ya alındı (2.12): Great Sword klipleri zaten iki elli savuruş; kollar koddan sürülmez.</summary>
        public static bool CodeSwings = false;

        bool SwingPose()
        {
            if (!CodeSwings) return false;
            float at = rig.ActionProgress;
            Key[] keys = rig.action == "attack" ? Diagonal : rig.action == "attack2" ? Sweep : rig.action == "slam" || rig.action == "cleave" ? Overhead : null;
            if (keys == null || at < 0f) return false;
            if (rU == null)
            {
                rU = Models.FindDeep(transform, "mixamorig:RightArm"); rF = Models.FindDeep(transform, "mixamorig:RightForeArm"); rH = Models.FindDeep(transform, "mixamorig:RightHand");
                spine = Models.FindDeep(transform, "mixamorig:Spine1") ?? Models.FindDeep(transform, "mixamorig:Spine");
                if (rU == null || rF == null || rH == null) return false;
                armLen = (rF.position - rU.position).magnitude + (rH.position - rF.position).magnitude;
            }
            int i = 0; while (i < keys.Length - 2 && at > keys[i + 1].t) i++;
            var A = keys[i]; var B = keys[i + 1];
            float k = Mathf.Clamp01((at - A.t) / Mathf.Max(1e-3f, B.t - A.t));
            // Kalkış yumuşak, iniş sert (hız vuruşta), toparlanma yavaş
            k = A.t >= 0.3f && B.t <= ImpactAt + 0.1f ? k * k : KS.EaseInOut(k);
            var g = Vector3.Lerp(A.g, B.g, k); var bl = Vector3.Slerp(A.b.normalized, B.b.normalized, k); float yaw = Mathf.Lerp(A.yaw, B.yaw, k);
            // Klibin kollarıyla yumuşak geçiş (ilk %10 ve son %15)
            float w = Mathf.Clamp01(at / 0.1f) * Mathf.Clamp01((1f - at) / 0.15f);
            var T = transform;
            if (spine != null) spine.rotation = Quaternion.AngleAxis(yaw * w, T.up) * spine.rotation;
            var chest = (rU.position + lU.position) * 0.5f;
            var grip = chest + T.TransformDirection(g) * armLen;
            var blade = T.TransformDirection(bl).normalized;
            // Sağ el kabzanın üstünde (ağza yakın), sol el altında
            var rTarget = Vector3.Lerp(rH.position, grip + blade * (gripGap * 0.5f), w);
            IK.TwoBone(rU, rF, rH, rTarget, T.right - T.up * 0.6f);
            var want = Vector3.Slerp(rig.weapon.up, blade, w);
            rH.rotation = Quaternion.FromToRotation(rig.weapon.up, want) * rH.rotation;
            IK.TwoBone(lU, lF, lH, rig.weapon.position - rig.weapon.up * gripGap, -T.right - T.up * 0.6f);
            return true;
        }

        void LateUpdate()
        {
            if (!ready || rig == null || rig.weapon == null || rig.sheathed || !rig.weapon.gameObject.activeInHierarchy) return;
            if (SwingPose()) return;
            var target = rig.weapon.position - rig.weapon.up * gripGap;
            // Sol el sadece klip zaten iki elliyse (sol el kabzanın yakınında) kabzaya oturtulur; tek elli duruşta kol serbest kalır
            if ((lH.position - target).magnitude > 0.35f) return;
            // Hedef göğse/gövdeye çok yakınsa (bazı vuruş karelerinde) IK uygulanmaz: sol kol gövdeye gömülmesin
            if ((target - lU.position).magnitude > (lF.position - lU.position).magnitude + (lH.position - lF.position).magnitude + 0.25f) return;   // ulaşamıyorsa zorlamasın
            IK.TwoBone(lU, lF, lH, target, -transform.right - transform.up * 0.5f);
        }
    }
}
