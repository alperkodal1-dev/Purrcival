using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace KediSovalye
{
    /// <summary>
    /// Ana menü sahnesi için Aldric: diz çökmüş ("Kneel" klibi), kızıl parlayan gözlerle kameraya bakar,
    /// kılıcı elinde ucu yere saplı. Sadece giriş ekranında kullanılır.
    /// </summary>
    [DefaultExecutionOrder(100)]   // StoicPose ve TwoHandedGrip'ten sonra: kollar kabzaya en son yerleşir
    public class TitleKnight : MonoBehaviour
    {
        public float height = 3f;   // Models.Arslan ölçüsü (TryCustom yüksekliği)
        public bool kneel;          // true: diz çökmüş poz ("Kneel" klibi); false: ayakta, ciddi duruş
        PlayableGraph graph;

        IEnumerator Start()
        {
            var rig = GetComponent<Rig>();
            if (kneel) PlayKneel(rig);
            else gameObject.AddComponent<StoicPose>();   // ayakta: geniş duruş, göğüs önde, çene hafif yukarı
            // Animasyonun ilk karesi uygulansın
            yield return null; yield return null;

            var head = Models.FindDeep(transform, "mixamorig:Head") ?? Models.FindDeep(transform, "Head");
            if (head != null) AddEyes(head);

            // Diz çökmüşken kılıç elde, ucu yere saplı
            if (kneel && rig != null && rig.weapon != null)
                rig.weapon.rotation = Quaternion.AngleAxis(-8f, transform.right) * Quaternion.LookRotation(transform.forward, Vector3.down);
            // Ayakta: kılıç önünde ucu yere saplı, iki eli kabzanın üstünde
            if (!kneel) PlantSword(rig);
        }

        Transform swordNode, uL, fL, hL, uR, fR, hR;
        float pommelUp = 0.23f;

        void PlantSword(Rig rig)
        {
            var hips = Models.FindDeep(transform, "mixamorig:Hips");
            uL = Models.FindDeep(transform, "mixamorig:LeftArm"); fL = Models.FindDeep(transform, "mixamorig:LeftForeArm"); hL = Models.FindDeep(transform, "mixamorig:LeftHand");
            uR = Models.FindDeep(transform, "mixamorig:RightArm"); fR = Models.FindDeep(transform, "mixamorig:RightForeArm"); hR = Models.FindDeep(transform, "mixamorig:RightHand");
            if (hips == null || hL == null || hR == null) return;
            if (rig != null && rig.weapon != null) rig.weapon.gameObject.SetActive(false);   // eldeki kılıç gizlenir
            // Ağız aşağı, sadece ucu ayak tabanı hizasında yere değer; boyu öyle ki kabza bel hizasında kalır

            float sole = float.MaxValue;
            foreach (var t in GetComponentsInChildren<Transform>())
                if (t.name.Contains("Foot") || t.name.Contains("Toe")) sole = Mathf.Min(sole, t.position.y);
            if (sole == float.MaxValue) sole = transform.position.y;
            sole -= 0.013f * height;   // kemik, taban yüzeyinin biraz üstünde
            var sd = Models.AldricSword;
            sd.glow *= 0.35f;   // menüde gövdeyi örtmesin: hafif parıltı
            float hipH = Mathf.Max(0.5f, hips.position.y - sole);
            float s = hipH * 1.02f / (0.13f + sd.bladeLength + 0.15f);   // uçtan topuza toplam boy ≈ kalça yüksekliği
            float tipLen = (0.13f + sd.bladeLength) * s;   // kabza merkezinden ağız ucuna (BuildSword ölçüleri)
            swordNode = new GameObject("YereSapliKilic").transform;
            swordNode.SetParent(transform, false);
            swordNode.rotation = Quaternion.LookRotation(transform.forward, Vector3.down);   // kılıcın +Y'si (ağız) aşağı
            var basePos = transform.position + transform.forward * (0.16f * height) + transform.right * (0.07f * height);   // hafif sağ önde: gövde görünsün
            swordNode.position = new Vector3(basePos.x, sole + tipLen, basePos.z);
            Models.BuildSword(swordNode, sd, s);
            pommelUp = 0.15f * s;
            // Ayaklar sabit: menüde animasyon ilk karede durur (kalça sallanınca ayaklar kayıyordu)
            var an = rig != null ? rig.animator : GetComponentInChildren<Animator>();
            if (an != null) an.speed = 0f;
            Fx.Loop(swordNode, Vector3.zero, new Color(0.4f, 0.85f, 1f, 0.5f), 4, 0.15f, 0.06f, 1.4f, -0.1f, 0.15f, true);
        }

        /// <summary>Story Mode'a basınca: kılıcı topraktan çeker, ucunu öne-yukarı savurup göğe kaldırır; gözler parlar.</summary>
        public IEnumerator RaiseSword()
        {
            if (swordNode == null || uL == null || uR == null) yield break;
            float tipLen = pommelUp / 0.15f * (0.13f + Models.AldricSword.bladeLength);
            var q0 = swordNode.rotation; var p0 = swordNode.position;
            var tip0 = p0 + swordNode.up * tipLen;
            var p1 = p0 + Vector3.up * (0.12f * height);
            AudioFX.Play("swing", 0.5f, 0);
            Fx.Burst(tip0 + Vector3.up * 0.05f, new Color(0.55f, 0.45f, 0.35f, 0.8f), 22, 1.6f, 0.22f, 0.7f, -0.6f, false, 0.25f);   // toprak
            float t = 0;
            while (t < 0.3f) { t += Time.unscaledDeltaTime; swordNode.position = Vector3.Lerp(p0, p1, KS.EaseInOut(Mathf.Clamp01(t / 0.3f))); yield return null; }
            var shoulders = (uL.position + uR.position) * 0.5f;
            var p2 = shoulders + Vector3.up * (0.16f * height) + transform.forward * (0.1f * height);
            t = 0;
            while (t < 0.55f)
            {
                t += Time.unscaledDeltaTime;
                float k = KS.EaseInOut(Mathf.Clamp01(t / 0.55f));
                swordNode.rotation = Quaternion.AngleAxis(-180f * k, transform.right) * q0;   // uç öne, sonra göğe
                swordNode.position = Vector3.Lerp(p1, p2, k);
                yield return null;
            }
            Fx.Burst(swordNode.position + swordNode.up * tipLen, new Color(0.45f, 0.85f, 1f), 60, 4.5f, 0.2f, 0.8f, 0f, true, 0.3f);
            AudioFX.Play("summon", 0.6f, 0);
            CameraRig.I?.Shake(0.12f, 0.35f);
            foreach (var l in GetComponentsInChildren<Light>()) if (l.name == "GozIsigi") { l.intensity *= 3f; l.range *= 1.8f; }
        }

        void LateUpdate()
        {
            if (swordNode == null) return;
            // Bilekler kabzanın üstünde, sağ el üstte (topuz), sol el hemen altında; avuç kabzaya otursun diye bilek biraz geride
            Vector3 up = Vector3.up, back = -transform.forward * (0.03f * height), side = transform.right * (0.012f * height);
            var axis = -swordNode.up;   // ağızdan topuza (kılıç yere bakarken yukarı, kalkınca aşağı)
            var top = swordNode.position + axis * pommelUp;
            IK.TwoBone(uR, fR, hR, top + axis * (0.02f * height) + back + side, transform.right - transform.up * 0.3f);
            IK.TwoBone(uL, fL, hL, top - axis * (0.03f * height) + back - side, -transform.right - transform.up * 0.3f);
        }

        /// <summary>"Kneel" klibini animatör durumundan bağımsız, doğrudan döngüde oynatır (kontrolcü yenilenmemiş olsa da çalışır).</summary>
        void PlayKneel(Rig rig)
        {
            var anim = rig != null ? rig.animator : GetComponentInChildren<Animator>();
            if (anim == null) return;
            AnimationClip clip = null;
            if (anim.runtimeAnimatorController != null)
                foreach (var c in anim.runtimeAnimatorController.animationClips)
                    if (c.name.ToLowerInvariant().Contains("kneel")) { clip = c; break; }
#if UNITY_EDITOR
            if (clip == null)   // kontrolcüde yoksa FBX'in kendisinden
                foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/KediSovalye/Resources/Models/Aldric.fbx"))
                    if (a is AnimationClip ac && ac.name.ToLowerInvariant().Contains("kneel") && !ac.name.StartsWith("__preview__")) { clip = ac; break; }
#endif
            if (clip == null) return;
            var p = AnimationPlayableUtilities.PlayClip(anim, clip, out graph);
            p.SetDuration(double.MaxValue);
            StartCoroutine(LoopClip(p, clip.length));
        }

        IEnumerator LoopClip(AnimationClipPlayable p, float len)
        {
            while (p.IsValid())
            {
                if (p.GetTime() >= len) p.SetTime(p.GetTime() % len);
                yield return null;
            }
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        void AddEyes(Transform head)
        {
            // Vizör hizası (Blender'da ölçüldü): kafa kemiğinden boyun %4.5'i yukarı, %6.6'sı öne, gözler arası %4.8
            Vector3 up = transform.up, fwd = transform.forward, right = transform.right;
            var center = head.position + up * (0.045f * height) + fwd * (0.067f * height);
            var glow = Mat.Lit(KS.Hex("ff2a1a"), 0, 0.9f, KS.Hex("ff1a0a") * 3.5f);
            foreach (var side in new[] { -1f, 1f })
            {
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(eye.GetComponent<Collider>());
                eye.name = "KizilGoz";
                eye.GetComponent<Renderer>().sharedMaterial = glow;
                eye.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                eye.transform.position = center + right * (side * 0.024f * height);
                eye.transform.localScale = new Vector3(0.05f, 0.028f, 0.03f) * height / 3f;
                eye.transform.rotation = transform.rotation;
                eye.transform.SetParent(head, true);
            }
            // Kırmızı ışık ve vizörden süzülen kıvılcımlar
            var lgo = new GameObject("GozIsigi");
            lgo.transform.position = center + fwd * 0.08f;
            lgo.transform.SetParent(head, true);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = KS.Hex("ff2a1a"); l.range = 0.55f; l.intensity = 0.9f; l.shadows = LightShadows.None;   // sadece vizör çevresi
            lgo.AddComponent<Flicker>();
            Fx.Loop(head, head.InverseTransformPoint(center), new Color(1f, 0.25f, 0.1f, 0.6f), 2, 0.06f, 0.035f, 1.0f, -0.05f, 0.04f, true, false);
        }
    }

    /// <summary>
    /// Ana menü sahnesi için Purrcival'ın pelerini: modelin sırtındaki pelerin köşeleri Unity Cloth ile rüzgârda dalgalanır.
    /// Omuz hizası sabit, eteğe doğru serbest. Seçim kuralı Blender'da bu modelde denendi (Tools/blender: pelerin = sırtta,
    /// gövde ekseninin %10'undan fazla arkada ve Spine2 hizasının altındaki köşeler).
    /// </summary>
    public class TitleCape : MonoBehaviour
    {
        public Vector3 wind = new Vector3(1.6f, 0f, -0.6f);   // yan rüzgâr: pelerin kameradan görünecek şekilde yana savrulur
        Cloth cloth;

        /// <summary>Story Mode'a basınca: animasyon açılır, kılıç savrulur, altın parıltı, rüzgâr sertleşir.</summary>
        public IEnumerator Action()
        {
            var rig = GetComponent<Rig>();
            var an = rig != null ? rig.animator : GetComponentInChildren<Animator>();
            if (an != null) an.speed = 1f;
            if (cloth != null) { cloth.externalAcceleration = wind * 3.2f; cloth.randomAcceleration *= 2.2f; }
            if (rig != null) rig.Play("attack", 0.75f);
            AudioFX.Play("swing", 0.55f, 0);
            yield return new WaitForSecondsRealtime(0.35f);
            var p = rig != null && rig.weapon != null ? rig.weapon.position : transform.position + Vector3.up;
            Fx.Burst(p, new Color(1f, 0.85f, 0.4f), 45, 3.5f, 0.18f, 0.7f, 0f, true, 0.2f);
            AudioFX.Play("magic", 0.5f, 0);
        }

        IEnumerator Start()
        {
            yield return null;
            var smr = GetComponentInChildren<SkinnedMeshRenderer>();
            var hips = Models.FindDeep(transform, "mixamorig:Hips");
            var neck = Models.FindDeep(transform, "mixamorig:Neck");
            var spine2 = Models.FindDeep(transform, "mixamorig:Spine2");
            if (smr == null || hips == null || neck == null || spine2 == null) yield break;

            var cloth = smr.gameObject.AddComponent<Cloth>();
            yield return null;   // Cloth köşe listesini hazırlasın
            var verts = cloth.vertices;
            if (verts == null || verts.Length == 0) { Destroy(cloth); yield break; }

            var b = smr.bounds;
            float H = Mathf.Max(0.1f, b.size.y), floor = b.min.y;
            float top = spine2.position.y + 0.02f * H;
            Vector3 back = -transform.forward;
            var m = smr.transform.localToWorldMatrix;
            var coef = new ClothSkinningCoefficient[verts.Length];
            int free = 0;
            for (int i = 0; i < verts.Length; i++)
            {
                var p = m.MultiplyPoint3x4(verts[i]);
                float t = Mathf.Clamp01((p.y - hips.position.y) / Mathf.Max(0.0001f, neck.position.y - hips.position.y));
                var axis = Vector3.Lerp(hips.position, neck.position, t);
                float behind = Vector3.Dot(p - axis, back) / H;
                float d = 0f;
                if (p.y < top && behind > 0.10f)
                {
                    float k = Mathf.Clamp01((top - p.y) / (0.45f * H));
                    d = k * k * 0.32f * H;   // omuzda sabit, eteğe doğru serbest
                    free++;
                }
                coef[i].maxDistance = d;
                coef[i].collisionSphereDistance = float.MaxValue;
            }
            if (free == 0) { Destroy(cloth); yield break; }
            cloth.coefficients = coef;
            this.cloth = cloth;
            cloth.stretchingStiffness = 0.9f;
            cloth.bendingStiffness = 0.4f;
            cloth.damping = 0.15f;
            cloth.useGravity = true;
            cloth.externalAcceleration = wind;
            cloth.randomAcceleration = new Vector3(2.2f, 0.6f, 1.4f);   // rüzgâr esintisi
            cloth.worldVelocityScale = 0f;

            // Gövde: pelerin içinden geçmesin
            var body = new GameObject("PelerinGovde");
            body.transform.SetParent(hips, false);
            body.transform.position = Vector3.Lerp(hips.position, neck.position, 0.45f);
            body.transform.rotation = Quaternion.identity;
            var cap = body.AddComponent<CapsuleCollider>();
            cap.direction = 1; cap.radius = 0.13f * H; cap.height = 0.55f * H;
            cloth.capsuleColliders = new[] { cap };
            // Ayaklar sabit: menüde animasyon durur, canlılığı pelerin verir
            var an = GetComponentInChildren<Animator>();
            if (an != null) an.speed = 0f;
        }
    }
}
