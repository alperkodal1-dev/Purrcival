using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Kullanıcı (6.12): "Warlock'un asası bu olsun (Meshy Serpentwood Staff), yürüyüşünü de bastonla yürüsün, League of Legends'taki
    /// Swain gibi". Mixamo'da baston/asa yürüyüşü yok → asa koddan yürütülür: asanın ucu karakterin sağ önünde yere basar,
    /// karakter ilerledikçe uç geride kalır; adım boyu dolunca asa kısa bir yayla kalkıp yeniden öne konur. Sağ el (IK) asanın
    /// kavrama noktasına gider, asa elden uca doğru eğilir. Saldırı/büyü/ölüm sırasında IK söner: klibin kolu asayı dik tutar.
    /// </summary>
    [DefaultExecutionOrder(200)]   // WeaponFingerGrip / Rig LateUpdate'lerinden sonra
    public class StaffWalk : MonoBehaviour
    {
        public float length = 2f;        // asa boyu (m)
        public float gripFrac = 0.62f;   // kavrama noktası: uçtan itibaren boyun oranı
        Rig rig; Unit unit;
        Transform rU, rF, rH;
        Vector3 tip, fromTip, toTip; float swingT = 1f; bool planted; float w;
        const float SwingDur = 0.22f;

        /// <summary>Asa modelini (Resources/Props/WarlockStaff) silah soketine kurar. Model yoksa false (eski asa kalır).
        /// model: Props altındaki asa modeli (dik, taban y=0, boy 1.904): WarlockStaff ya da efsanevi StormSpear.</summary>
        public static bool Build(Rig rig, float bodyHeight, string model = "WarlockStaff")
        {
            var prefab = Resources.Load<GameObject>("Props/" + model);
            if (prefab == null || rig == null || rig.weapon == null) return false;
            for (int i = rig.weapon.childCount - 1; i >= 0; i--) Object.Destroy(rig.weapon.GetChild(i).gameObject);
            var sw = rig.GetComponent<StaffWalk>();
            if (sw == null) sw = rig.gameObject.AddComponent<StaffWalk>();
            if (bodyHeight > 0f) sw.length = Mathf.Clamp(bodyHeight * 0.72f, 1.4f, 2.4f);
            var node = KS.Node("asa", rig.weapon, Vector3.zero);
            var go = Object.Instantiate(prefab, node);
            go.name = model;
            Models.ApplyTextures(go, model);
            // Blender'da taban y=0, boy 1.904 birim (dik, yılan başı yukarıda)
            float lossy = Mathf.Max(1e-4f, rig.weapon.lossyScale.y);
            float k = sw.length / 1.904f / lossy;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * k;
            go.transform.localPosition = -Vector3.up * (sw.gripFrac * 1.904f * k);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var fg = rig.GetComponent<WeaponFingerGrip>();
            if (fg != null) { fg.alignRod = false; fg.scepter = false; }
            return true;
        }

        void Start()
        {
            rig = GetComponent<Rig>();
            unit = GetComponentInParent<Unit>();
            rU = Models.FindDeep(transform, "mixamorig:RightArm");
            rF = Models.FindDeep(transform, "mixamorig:RightForeArm");
            rH = Models.FindDeep(transform, "mixamorig:RightHand");
        }

        void LateUpdate()
        {
            if (rig == null || rig.weapon == null || rH == null || rU == null || rF == null) return;
            float dt = Time.deltaTime;
            var T = transform;
            bool walkHold = rig.action == "" && (unit == null || !unit.Dead) && !rig.sheathed && T.position.y < 50f;
            w = Mathf.MoveTowards(w, walkHold ? 1f : 0f, dt * (walkHold ? 3f : 6f));
            var fwd = T.forward; fwd.y = 0f; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, fwd);
            float ground = unit != null ? unit.Pos.y : T.position.y;
            float g = length * gripFrac;                    // uçtan kavramaya
            // Asanın evdeki ucu: sağ ayağın biraz önü ve dışı
            var home = new Vector3(T.position.x, ground, T.position.z) + right * (length * 0.24f) + fwd * (length * 0.16f);
            float spd = rig.MeasuredSpeed;
            if (!planted) { tip = home; fromTip = toTip = home; swingT = 1f; planted = true; }
            // Adım: uç gövdenin gerisinde kaldıysa ya da evden çok uzaksa öne yeniden konur (yürürken), dururken eve döner
            if (swingT >= 1f)
            {
                float behind = Vector3.Dot(tip - home, fwd);
                float far = Vector3.Distance(new Vector3(tip.x, 0, tip.z), new Vector3(home.x, 0, home.z));
                if ((spd > 0.6f && behind < -length * 0.32f) || far > length * 0.75f || (spd < 0.3f && far > length * 0.12f))
                {
                    fromTip = tip;
                    toTip = home + fwd * Mathf.Clamp(spd * 0.2f, 0f, length * 0.35f);
                    swingT = 0f;
                }
            }
            if (swingT < 1f)
            {
                swingT = Mathf.Min(1f, swingT + dt / SwingDur);
                float e = KS.EaseInOut(swingT);
                tip = Vector3.Lerp(fromTip, toTip, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * length * 0.12f;
            }
            else tip.y = ground;

            // El: uçtan omuza doğru g kadar (kol boyunu aşmasın)
            var sh = rU.position;
            float arm = (rF.position - rU.position).magnitude + (rH.position - rF.position).magnitude;
            var toSh = sh - tip; float dSh = toSh.magnitude;
            var handT = tip + toSh / Mathf.Max(1e-4f, dSh) * Mathf.Min(g, dSh);
            if ((handT - sh).magnitude > arm * 0.97f) handT = sh + (handT - sh).normalized * arm * 0.97f;
            if (w > 0.001f)
                IK.TwoBone(rU, rF, rH, Vector3.Lerp(rH.position, handT, w), T.right * 0.8f - T.up * 0.4f + T.forward * -0.2f);

            // Asa yönü: yürürken elden uca (aşağı), saldırı/büyüde dik (yılan başı yukarı, hafif öne)
            var planted01 = (rig.weapon.position - tip); var walkAxis = planted01.sqrMagnitude > 1e-4f ? planted01.normalized : Vector3.up;
            var holdAxis = (Vector3.up + fwd * 0.15f).normalized;
            var axis = Vector3.Slerp(holdAxis, walkAxis, w).normalized;
            var face = Vector3.ProjectOnPlane(fwd, axis);
            if (face.sqrMagnitude < 1e-4f) face = Vector3.ProjectOnPlane(right, axis);
            rig.weapon.rotation = Quaternion.LookRotation(face.normalized, axis);
        }
    }
}
