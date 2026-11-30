using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace KediSovalye
{
    /// <summary>
    /// Ana menü pozları: Blender'da hazırlanan "TitleStand" (veya "Kneel") klibi animatör durumundan bağımsız döngüde oynar.
    /// Kalça klipte sabittir → ayaklar zeminde kaymaz. Klibi bırakınca animatör kontrolcüsü (Idle/Attack) kaldığı yerden sürer.
    /// </summary>
    public static class TitleClip
    {
        public static bool Play(Component owner, Animator anim, string key, string fbxPath, out PlayableGraph graph)
        {
            graph = default;
            if (anim == null) return false;
            AnimationClip clip = null;
            if (anim.runtimeAnimatorController != null)
                foreach (var c in anim.runtimeAnimatorController.animationClips)
                    if (c.name.ToLowerInvariant().Contains(key)) { clip = c; break; }
#if UNITY_EDITOR
            if (clip == null)   // kontrolcü henüz yenilenmediyse FBX'in kendisinden
                foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                    if (a is AnimationClip ac && ac.name.ToLowerInvariant().Contains(key) && !ac.name.StartsWith("__preview__")) { clip = ac; break; }
#endif
            if (clip == null) return false;
            var p = AnimationPlayableUtilities.PlayClip(anim, clip, out graph);
            p.SetDuration(double.MaxValue);
            if (owner is MonoBehaviour mb) mb.StartCoroutine(Loop(p, clip.length));
            return true;
        }

        static IEnumerator Loop(AnimationClipPlayable p, float len)
        {
            while (p.IsValid())
            {
                if (len > 0.01f && p.GetTime() >= len) p.SetTime(p.GetTime() % len);
                yield return null;
            }
        }
    }

    /// <summary>
    /// Ana menüde Aldric: ayakta, iki eli önünde kılıcın kabzasında, kılıcın ucu yere değer; kızıl gözleri kameraya bakar.
    /// Kılıç pozdaki iki elin tam ortasına konur ve ucu ayak tabanına değecek şekilde ölçeklenir (IK yok, el-kabza teması kesin).
    /// Story Mode'a basınca: kılıcı yerden alır, gözleri parlar, iki elle saldırı savuruşu yapar.
    /// </summary>
    public class TitleKnight : MonoBehaviour
    {
        public float height = 3f;   // Models.Arslan ölçüsü (TryCustom yüksekliği)
        public bool kneel;          // true: diz çökmüş ("Kneel" klibi, kılıç elde ucu yerde)
        PlayableGraph graph;
        Transform planted;
        Rig rig;

        IEnumerator Start()
        {
            rig = GetComponent<Rig>();
            var anim = rig != null ? rig.animator : GetComponentInChildren<Animator>();
            TitleClip.Play(this, anim, kneel ? "kneel" : "titlestand", "Assets/KediSovalye/Resources/Models/Aldric.fbx", out graph);
            yield return null; yield return null;   // poz otursun

            var head = Models.FindDeep(transform, "mixamorig:Head") ?? Models.FindDeep(transform, "Head");
            if (head != null) AddEyes(head);
            if (kneel)
            {
                if (rig != null && rig.weapon != null)
                    rig.weapon.rotation = Quaternion.AngleAxis(-8f, transform.right) * Quaternion.LookRotation(transform.forward, Vector3.down);
            }
            else PlantSword();
        }

        void PlantSword()
        {
            var hL = Models.FindDeep(transform, "mixamorig:LeftHand");
            var hR = Models.FindDeep(transform, "mixamorig:RightHand");
            if (hL == null || hR == null) return;
            if (rig != null && rig.weapon != null) rig.weapon.gameObject.SetActive(false);   // eldeki kılıç gizli (yerdeki kullanılır)
            float sole = float.MaxValue;
            foreach (var t in GetComponentsInChildren<Transform>())
                if (t.name.Contains("Foot") || t.name.Contains("Toe")) sole = Mathf.Min(sole, t.position.y);
            if (sole == float.MaxValue) sole = transform.position.y;
            sole -= 0.013f * height;   // kemik, taban yüzeyinin biraz üstünde
            // Kabza: iki bileğin ortası, avuç içine doğru biraz aşağı ve öne
            var grip = (hL.position + hR.position) * 0.5f - Vector3.up * (0.025f * height) + transform.forward * (0.012f * height);
            var sd = Models.AldricSword;
            sd.glow *= 0.35f;   // menüde gövdeyi örtmesin: hafif parıltı
            float s = Mathf.Max(0.2f, (grip.y - sole) / (0.13f + sd.bladeLength));   // ucu tam yere değsin
            planted = new GameObject("YereSapliKilic").transform;
            planted.SetParent(transform, false);
            planted.SetPositionAndRotation(grip, Quaternion.LookRotation(transform.forward, Vector3.down));   // ağız aşağı
            Models.BuildSword(planted, sd, s);
            Fx.Loop(planted, Vector3.zero, new Color(0.4f, 0.85f, 1f, 0.45f), 3, 0.12f, 0.05f, 1.4f, -0.1f, 0.12f, true);
        }

        /// <summary>Story Mode'a basınca: kılıcı yerden alır (toprak + mavi parıltı), gözler parlar, iki elle savuruş.</summary>
        public IEnumerator Action()
        {
            if (planted != null)
            {
                Fx.Burst(new Vector3(planted.position.x, transform.position.y + 0.05f, planted.position.z), new Color(0.55f, 0.45f, 0.35f, 0.8f), 24, 1.8f, 0.22f, 0.7f, -0.6f, false, 0.3f);
                Fx.Burst(planted.position, new Color(0.45f, 0.85f, 1f), 40, 3f, 0.18f, 0.6f, 0f, true, 0.25f);
                Destroy(planted.gameObject);
            }
            if (graph.IsValid()) graph.Destroy();   // poz biter, animatör kontrolcüsü sürer
            if (rig != null)
            {
                if (rig.weapon != null) rig.weapon.gameObject.SetActive(true);
                if (rig.animator != null) rig.animator.speed = 1f;
                rig.Play("attack", 0.9f);
            }
            AudioFX.Play("swing", 0.55f, 0);
            foreach (var l in GetComponentsInChildren<Light>()) if (l.name == "GozIsigi") { l.intensity *= 3f; l.range *= 1.8f; }
            yield return new WaitForSecondsRealtime(0.45f);
            if (rig != null && rig.weapon != null) Fx.Burst(rig.weapon.position, new Color(0.45f, 0.85f, 1f), 55, 4f, 0.2f, 0.7f, 0f, true, 0.3f);
            AudioFX.Play("summon", 0.55f, 0);
            CameraRig.I?.Shake(0.12f, 0.35f);
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        void AddEyes(Transform head)
        {
            // Vizör hizası (Blender'da ölçüldü): kafa kemiğinden boyun %4.5'i yukarı, %6.7'si öne, gözler arası %4.8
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
    /// Ana menüde Purrcival: ayakta, sol yumruk belde, kılıç sırtta ("TitleStand" klibi, ayaklar sabit); pelerini Unity Cloth ile
    /// rüzgârda dalgalanır (omuzda sabit, eteğe doğru serbest). Story Mode'a basınca kılıcını çeker ve savurur, rüzgâr sertleşir.
    /// </summary>
    public class TitleCape : MonoBehaviour
    {
        public Vector3 wind = new Vector3(1.6f, 0f, -0.6f);   // yan rüzgâr: pelerin kameradan görünecek şekilde yana savrulur
        Cloth cloth;
        PlayableGraph graph;
        Rig rig;

        /// <summary>Story Mode'a basınca: kılıç sırttan ele, saldırı savuruşu, altın parıltı, sert rüzgâr.</summary>
        public IEnumerator Action()
        {
            if (graph.IsValid()) graph.Destroy();
            if (rig != null)
            {
                rig.SetSheathed(false);
                if (rig.animator != null) rig.animator.speed = 1f;
                rig.Play("attack", 0.75f);
            }
            if (cloth != null) { cloth.externalAcceleration = wind * 3.2f; cloth.randomAcceleration *= 2.2f; }
            AudioFX.Play("swing", 0.55f, 0);
            yield return new WaitForSecondsRealtime(0.35f);
            var p = rig != null && rig.weapon != null ? rig.weapon.position : transform.position + Vector3.up;
            Fx.Burst(p, new Color(1f, 0.85f, 0.4f), 45, 3.5f, 0.18f, 0.7f, 0f, true, 0.2f);
            AudioFX.Play("magic", 0.5f, 0);
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        IEnumerator Start()
        {
            rig = GetComponent<Rig>();
            TitleClip.Play(this, rig != null ? rig.animator : GetComponentInChildren<Animator>(), "titlestand", "Assets/KediSovalye/Resources/Models/CatKnight.fbx", out graph);
            yield return null;
            if (rig != null) rig.SetSheathed(true);   // kılıç sırtta, eller serbest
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
            float H = Mathf.Max(0.1f, b.size.y);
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
        }
    }
}
