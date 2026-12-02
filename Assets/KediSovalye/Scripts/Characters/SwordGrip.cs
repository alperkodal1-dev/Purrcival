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
            // Nöbet duruşu: kılıç önde, yukarı doğru eğik (ilk kare göre el kemiğine bağlanır, animasyonla birlikte hareket eder)
            if (!rig.sheathed)
            {
                var up = transform.TransformDirection(new Vector3(0.05f, 0.22f, 0.97f)).normalized;   // ucu ileri (yukarı kalkık değil)
                rig.weapon.rotation = Quaternion.LookRotation(Vector3.Cross(transform.right, up), up);   // kılıcın +Y ekseni = ağız yönü
                rig.SetWeaponHome(rig.weapon.parent);   // kınından çekince bu açıya dönsün
            }
            ready = true;
        }

        void LateUpdate()
        {
            if (!ready || rig == null || rig.weapon == null || rig.sheathed || !rig.weapon.gameObject.activeInHierarchy) return;
            var target = rig.weapon.position - rig.weapon.up * gripGap;
            // Hedef göğse/gövdeye çok yakınsa (bazı vuruş karelerinde) IK uygulanmaz: sol kol gövdeye gömülmesin
            if ((target - lU.position).magnitude > (lF.position - lU.position).magnitude + (lH.position - lF.position).magnitude + 0.25f) return;   // ulaşamıyorsa zorlamasın
            IK.TwoBone(lU, lF, lH, target, -transform.right - transform.up * 0.5f);
        }
    }
}
