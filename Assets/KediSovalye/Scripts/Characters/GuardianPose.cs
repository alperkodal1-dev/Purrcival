using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Muhafız (taş dev) için klipsiz, koddan poz: eski auto_rig klipleri bozuk olduğu için animatör kapalı.
    /// Yürümez; sadece kollar (ve ezmede tek ayak) oynar. Kemik eksenlerinden bağımsız: her kemiğin
    /// bağ pozundaki yönü karakter uzayında istenen yöne döndürülür (FromToRotation).
    /// Rig.action: "attack" = iki elle tepeden ezme, "slam" = sağ ayakla yere vurma, "cast" = kollar öne (taş fırlatma).
    /// </summary>
    [DefaultExecutionOrder(300)]   // Rig'in LateUpdate'inden sonra
    public class GuardianPose : MonoBehaviour
    {
        Rig rig;
        Transform[] bones;
        Quaternion[] bindRot; Vector3[] bindPos;
        Transform armL, foreL, handL, armR, foreR, handR, upLegR, legR, footR, spine, head;
        float breathe;

        public static void Attach(GameObject go, Rig rig)
        {
            if (rig == null || rig.model == null) return;
            var p = go.AddComponent<GuardianPose>();
            p.rig = rig;
            if (rig.animator) rig.animator.enabled = false;   // bozuk klipler oynamasın
            Transform F(string n) => Models.FindDeep(rig.model, "mixamorig:" + n) ?? Models.FindDeep(rig.model, n);
            p.armL = F("LeftArm"); p.foreL = F("LeftForeArm"); p.handL = F("LeftHand");
            p.armR = F("RightArm"); p.foreR = F("RightForeArm"); p.handR = F("RightHand");
            p.upLegR = F("RightUpLeg"); p.legR = F("RightLeg"); p.footR = F("RightFoot");
            p.spine = F("Spine2") ?? F("Spine1") ?? F("Spine"); p.head = F("Head");
            var hips = F("Hips");
            p.bones = (hips != null ? hips : rig.model).GetComponentsInChildren<Transform>();
            p.bindRot = new Quaternion[p.bones.Length]; p.bindPos = new Vector3[p.bones.Length];
            for (int i = 0; i < p.bones.Length; i++) { p.bindRot[i] = p.bones[i].localRotation; p.bindPos[i] = p.bones[i].localPosition; }
        }

        // Her kare önce bağ pozuna dön (animatör yok: Rig'in kas katmanı birikmesin)
        Unit unit;
        void Update()
        {
            if (bones == null) return;
            if (unit == null) unit = GetComponent<Unit>();
            if (unit != null && unit.Dead)
            {
                // Ölüm: koddan poz biter, Mixamo "Mutant Dying" klibi oynar
                if (rig.animator) { rig.animator.enabled = true; rig.animator.SetTrigger("Die"); }
                enabled = false;
                return;
            }
            // Yürümez, ama hedefine ağır ağır döner (eylem sırasında dönmez: vuruş yönü belli olsun)
            if (Hero.I != null && !Hero.I.unit.Dead && rig.action == "")
            {
                var d = (Hero.I.unit.Pos - transform.position); d.y = 0;
                if (d.sqrMagnitude > 0.5f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 45f * Time.deltaTime);
            }
            for (int i = 0; i < bones.Length; i++) if (bones[i]) { bones[i].localRotation = bindRot[i]; bones[i].localPosition = bindPos[i]; }
        }

        /// <summary>Kemiği, çocuğuna giden yönü karakter uzayındaki 'dirLocal' olacak şekilde döndürür (ağırlıklı).</summary>
        void Aim(Transform b, Transform child, Vector3 dirLocal, float w = 1f)
        {
            if (b == null || child == null || w <= 0f) return;
            var cur = child.position - b.position;
            if (cur.sqrMagnitude < 1e-8f) return;
            var want = transform.TransformDirection(dirLocal.normalized);
            var q = Quaternion.FromToRotation(cur.normalized, want);
            b.rotation = Quaternion.Slerp(Quaternion.identity, q, w) * b.rotation;
        }

        static Vector3 L(Vector3 a, Vector3 b, float t) => Vector3.Lerp(a, b, t);

        void LateUpdate()
        {
            if (rig == null || bones == null || !enabled) return;
            breathe += Time.deltaTime;
            float br = Mathf.Sin(breathe * 1.3f) * 0.04f;
            string act = rig.action;
            float t = rig.ActionProgress;   // -1: eylem yok

            // Duruş: kollar aşağıda, hafif yana ve öne; dirsek bükük (ağır, tehditkâr)
            Vector3 upL = new Vector3(-0.32f, -1f, 0.12f + br), upR = new Vector3(0.32f, -1f, 0.12f + br);
            Vector3 loL = new Vector3(-0.15f, -0.75f, 0.65f), loR = new Vector3(0.15f, -0.75f, 0.65f);
            float spineBow = 0f;

            if (act == "attack" && t >= 0f)
            {
                // İki elle tepeden ezme: 0-0.45 kaldır (başın üstü, geride), 0.45-0.6 indir (öne-aşağı), sonra toparlan
                Vector3 hiL = new Vector3(-0.2f, 1f, -0.25f), hiR = new Vector3(0.2f, 1f, -0.25f);
                Vector3 hiLo = new Vector3(0f, 0.8f, -0.6f);
                Vector3 dnL = new Vector3(-0.15f, -0.45f, 1f), dnR = new Vector3(0.15f, -0.45f, 1f);
                Vector3 dnLo = new Vector3(0f, -0.85f, 0.5f);
                if (t < 0.45f) { float k = KS.EaseInOut(t / 0.45f); upL = L(upL, hiL, k); upR = L(upR, hiR, k); loL = L(loL, hiLo, k); loR = L(loR, hiLo, k); spineBow = -8f * k; }
                else if (t < 0.6f) { float k = (t - 0.45f) / 0.15f; k *= k; upL = L(hiL, dnL, k); upR = L(hiR, dnR, k); loL = L(hiLo, dnLo, k); loR = L(hiLo, dnLo, k); spineBow = Mathf.Lerp(-8f, 22f, k); }
                else { float k = KS.EaseInOut((t - 0.6f) / 0.4f); upL = L(dnL, upL, k); upR = L(dnR, upR, k); loL = L(dnLo, loL, k); loR = L(dnLo, loR, k); spineBow = Mathf.Lerp(22f, 0f, k); }
            }
            else if (act == "cast" && t >= 0f)
            {
                // Kollar öne uzanır (taş fırlatma / büyü)
                float k = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                upL = L(upL, new Vector3(-0.25f, 0.1f, 1f), k); upR = L(upR, new Vector3(0.25f, 0.1f, 1f), k);
                loL = L(loL, new Vector3(-0.05f, 0.15f, 1f), k); loR = L(loR, new Vector3(0.05f, 0.15f, 1f), k);
            }

            if (spine && spineBow != 0f) spine.rotation = Quaternion.AngleAxis(spineBow, transform.right) * spine.rotation;
            Aim(armL, foreL, upL); Aim(foreL, handL, loL);
            Aim(armR, foreR, upR); Aim(foreR, handR, loR);

            // Tek ayakla yere vurma: 0-0.5 diz kalkar (uyluk öne-yukarı, baldır aşağı), 0.5-0.62 sert iner
            if (act == "slam" && t >= 0f && upLegR && legR && footR)
            {
                float lift = t < 0.5f ? KS.EaseInOut(t / 0.5f) : t < 0.62f ? 1f - ((t - 0.5f) / 0.12f) * ((t - 0.5f) / 0.12f) : 0f;
                Aim(upLegR, legR, L(new Vector3(0.12f, -1f, 0f), new Vector3(0.15f, -0.15f, 1f), lift));
                Aim(legR, footR, L(new Vector3(0.05f, -1f, 0f), new Vector3(0.05f, -1f, 0.15f), lift));
                // Kollar dengede: biraz yana açılır
                Aim(armL, foreL, L(upL, new Vector3(-0.8f, -0.5f, 0.1f), lift * 0.6f));
                Aim(armR, foreR, L(upR, new Vector3(0.8f, -0.5f, 0.1f), lift * 0.6f));
            }
        }
    }
}
