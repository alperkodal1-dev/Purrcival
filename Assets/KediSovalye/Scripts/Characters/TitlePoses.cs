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
        /// <summary>Son oynatılan klibin (hızla ölçeklenmiş) süresi.</summary>
        public static float LastLength;
        public static bool Play(Component owner, Animator anim, string key, string fbxPath, out PlayableGraph graph, bool loop = true, float speed = 1f)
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
            if (speed != 1f) p.SetSpeed(speed);
            LastLength = clip.length / Mathf.Max(0.01f, speed);
            if (owner is MonoBehaviour mb) mb.StartCoroutine(loop ? Loop(p, clip.length) : Hold(p, clip.length));
            return true;
        }

        /// <summary>Döngüsüz: son karede durur (poz tutulur).</summary>
        static IEnumerator Hold(AnimationClipPlayable p, float len)
        {
            while (p.IsValid())
            {
                if (len > 0.01f && p.GetTime() >= len - 0.02f) { p.SetTime(len - 0.02f); p.SetSpeed(0); }
                yield return null;
            }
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
            // Diz çökmüş: Kneel klibi. Ayakta (giriş ekranı, köprü): bekleme klibi + nöbet duruşu (kılıç önünde yere saplı, eller topuzda).
            // Kullanıcı (2.12 gece): kılıcı sırta takma klibinde el ters duruyordu → giriş ekranında da topuzdan tutan duruş.
            if (kneel) TitleClip.Play(this, anim, "kneel", "Assets/KediSovalye/Resources/Models/Aldric.fbx", out graph, loop: true);
            // Kullanıcı (3.12, örnek görselle): nöbet duruşu — kılıç önünde ucu yerde, iki el sapta üst üste, eldiven sapı sarar.
            else sentinel = gameObject.AddComponent<SentinelPose>();
            yield return null; yield return null;   // poz otursun

            var head = Models.FindDeep(transform, "mixamorig:Head") ?? Models.FindDeep(transform, "Head");
            if (head != null) AddEyes(head);
            // Diz çökmüş (köprü sahnesi): kılıç iki elin ortasından yere saplı, ucu yere değer (kullanıcı, 2.12 gece:
            // "kılıcı karşıya bakıyor, yere saplansın"). Eldeki kılıç gizlenir; kalkınca (bileşen silinince) geri gelir.
            if (kneel) PlantSword();
            // Kullanıcı (2.12 gece): yayılarak durmasın, ciddi dursun → Mixamo "Great Sword Idle" (dik duruş, kılıç sağ elde aşağıda).
            // Kılıç yere saplanmaz, elde kalır (PlantSword artık kullanılmıyor).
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
            sd.glow *= 0.18f;   // menüde gövdeyi örtmesin: hafif parıltı
            float s = Mathf.Max(0.2f, (grip.y - sole) / (0.13f + sd.bladeLength));   // ucu tam yere değsin
            // Eller topuzda: kılıç, kabzanın ucu (topuz) avuçlara gelecek kadar aşağı iner; boy buna göre yeniden ölçülür
            for (int i = 0; i < 2; i++)
            {
                var g2 = grip - Vector3.up * (sd.modelHiltLength * 0.45f * s);
                s = Mathf.Max(0.2f, (g2.y - sole) / (0.13f + sd.bladeLength));
                if (i == 1) grip = g2;
            }
            planted = new GameObject("YereSapliKilic").transform;
            planted.SetParent(transform, false);
            planted.SetPositionAndRotation(grip, Quaternion.LookRotation(transform.forward, Vector3.down));   // ağız aşağı
            Models.BuildSword(planted, sd, s);
            Fx.Loop(planted, Vector3.zero, new Color(0.4f, 0.85f, 1f, 0.45f), 3, 0.12f, 0.05f, 1.4f, -0.1f, 0.12f, true);
        }

        bool raising; Transform hL, hR;
        SentinelPose sentinel;
        /// <summary>Story Mode hareketi bitti (giriş ekranı kararmayı bunu bekler).</summary>
        public bool actionDone;

        /// <summary>
        /// Diz çökmüşken ayağa kalkış (kullanıcının Mixamo "Standing" klibi, 1.5x): kılıç kalkış boyunca yerde saplı kalır.
        /// toSentinel: kalkınca nöbet duruşu (kılıç önünde yere saplı, eller topuzda); değilse kılıç ele geçer.
        /// </summary>
        public IEnumerator StandUp(bool toSentinel)
        {
            if (!kneel) yield break;
            var anim = rig != null ? rig.animator : GetComponentInChildren<Animator>();
            if (graph.IsValid()) graph.Destroy();
            float len = 1.8f;
            if (TitleClip.Play(this, anim, "standup", "Assets/KediSovalye/Resources/Models/Aldric.fbx", out graph, loop: false, speed: 1.5f)) len = TitleClip.LastLength;
            AudioFX.Play("equip", 0.5f, 0);
            yield return new WaitForSeconds(len);
            kneel = false;
            if (graph.IsValid()) graph.Destroy();   // bekleme klibi devralır (nefes)
            if (planted != null) { Destroy(planted.gameObject); planted = null; }
            if (toSentinel) sentinel = gameObject.AddComponent<SentinelPose>();
            else if (rig != null && rig.weapon != null) rig.weapon.gameObject.SetActive(true);
        }

        /// <summary>
        /// Story Mode'a basınca: animatör kontrolcüsüne dönülmez (geçiş kolları bozuyordu). Blender'da hazırlanan
        /// "TitleRaise" klibi oynar: iki el kabzada, kılıç yerden kalkıp dik doğrulur; kılıç her karede iki elin ortasına oturur.
        /// </summary>
        public IEnumerator Action()
        {
            // Giriş ekranı (kullanıcı, 2.12 gece): diz çökmüşse önce ayağa kalkar, sonra kılıcını çeker
            if (kneel)
            {
                yield return StandUp(false);
                var an = rig != null ? rig.animator : GetComponentInChildren<Animator>();
                TitleClip.Play(this, an, "titleraise", "Assets/KediSovalye/Resources/Models/Aldric.fbx", out graph, loop: false, speed: 1.3f);
                AudioFX.Play("swing", 0.8f, 0);
            }
            // Kullanıcı (2.12 gece): New Game / Story Mode'a basınca saplı kılıcını yerden çeker (Great Sword Power Up), gözleri parlar
            else if (sentinel != null)
            {
                Destroy(sentinel); sentinel = null;   // saplı kılıç kalkar, kılıç yine elde
                yield return null;
                var anim = rig != null ? rig.animator : GetComponentInChildren<Animator>();
                if (graph.IsValid()) graph.Destroy();
                TitleClip.Play(this, anim, "titleraise", "Assets/KediSovalye/Resources/Models/Aldric.fbx", out graph, loop: false);
                AudioFX.Play("swing", 0.8f, 0);
            }
            else
            {
                // Ayakta (3.12): Story Mode'a basınca sırtından büyük kılıcını çeker (Mixamo "Draw A Great Sword 1", ağır çekim)
                var anim = rig != null ? rig.animator : GetComponentInChildren<Animator>();
                if (graph.IsValid()) graph.Destroy();
                TitleClip.Play(this, anim, "titleshow", "Assets/KediSovalye/Resources/Models/Aldric.fbx", out graph, loop: false, speed: 0.45f);
                AudioFX.Play("swing", 0.8f, 0);
            }
            var blade = planted != null ? planted : rig != null ? rig.weapon : null;
            if (blade != null)
            {
                Fx.Burst(new Vector3(blade.position.x, transform.position.y + 0.05f, blade.position.z), new Color(0.45f, 0.85f, 1f), 30, 2.2f, 0.2f, 0.7f, -0.4f, true, 0.3f);
                Fx.Shockwave(new Vector3(blade.position.x, transform.position.y + 0.05f, blade.position.z), new Color(0.45f, 0.85f, 1f), 3f, 0.5f);
            }
            AudioFX.Play("magic", 0.45f, 0);
            foreach (var l in GetComponentsInChildren<Light>()) if (l.name == "GozIsigi") { l.intensity *= 3f; l.range *= 1.8f; }
            yield return new WaitForSecondsRealtime(0.6f);
            if (blade != null) Fx.Burst(blade.position + Vector3.up * 0.8f, new Color(0.45f, 0.85f, 1f), 55, 4f, 0.2f, 0.7f, 0f, true, 0.3f);
            AudioFX.Play("summon", 0.55f, 0);
            CameraRig.I?.Shake(0.12f, 0.35f);
            yield return new WaitForSecondsRealtime(0.5f);
            actionDone = true;
        }

        void LateUpdate()
        {
            if (!raising || planted == null) return;
            // Kabza iki elin ortasında; bıçak önkollar boyunca yukarı (klibin yönüne göre)
            var grip = (hL.position + hR.position) * 0.5f;
            var fL = hL.parent != null ? hL.parent.position : grip - Vector3.up;
            var fR = hR.parent != null ? hR.parent.position : grip - Vector3.up;
            var up = (grip - (fL + fR) * 0.5f).normalized;
            if (Vector3.Dot(up, Vector3.up) < 0.2f) up = Vector3.Slerp(up, Vector3.up, 0.6f).normalized;
            var rot = Quaternion.LookRotation(Vector3.Cross(transform.right, up), up);   // yerel yukarı = bıçak yönü (dikilen kılıçta aşağıydı)
            planted.SetPositionAndRotation(Vector3.Lerp(planted.position, grip, 0.5f), Quaternion.Slerp(planted.rotation, rot, 0.35f));
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
            if (planted != null) Destroy(planted.gameObject);
            if (sentinel != null) Destroy(sentinel);
            if (rig != null && rig.weapon != null) rig.weapon.gameObject.SetActive(true);
        }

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
            l.type = LightType.Point; l.color = KS.Hex("ff2a1a"); l.range = 0.4f; l.intensity = 0.5f; l.shadows = LightShadows.None;   // sadece vizör çevresi
            lgo.AddComponent<Flicker>();
            Fx.Loop(head, head.InverseTransformPoint(center), new Color(1f, 0.25f, 0.1f, 0.6f), 2, 0.06f, 0.035f, 1.0f, -0.05f, 0.04f, true, false);
        }
    }

    /// <summary>
    /// Ana menüde Purrcival: ayakta, kılıç sırtta ("TitleStand" klibi, ayaklar sabit); pelerini rüzgârda dalgalanır
    /// (CapeWind, pelerin kemikleri). Story Mode'a basınca kılıcını çeker ve savurur, rüzgâr sertleşir.
    /// </summary>
    public class TitleCape : MonoBehaviour
    {
        PlayableGraph graph;
        Rig rig;
        CapeWind cape;

        IEnumerator Start()
        {
            rig = GetComponent<Rig>();
            TitleClip.Play(this, rig != null ? rig.animator : GetComponentInChildren<Animator>(), "titlestand", "Assets/KediSovalye/Resources/Models/CatKnight.fbx", out graph);
            yield return null;
            if (rig != null) rig.SetSheathed(true, true);   // kılıç sırtta, eller serbest
            cape = GetComponent<CapeWind>();
            if (cape != null) cape.wind = 1.3f;       // menüde gece rüzgârı
        }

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
            if (cape != null) cape.wind = 2.6f;
            AudioFX.Play("swing", 0.55f, 0);
            yield return new WaitForSecondsRealtime(0.35f);
            var p = rig != null && rig.weapon != null ? rig.weapon.position : transform.position + Vector3.up;
            Fx.Burst(p, new Color(1f, 0.85f, 0.4f), 45, 3.5f, 0.18f, 0.7f, 0f, true, 0.2f);
            AudioFX.Play("magic", 0.5f, 0);
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }

    /// <summary>
    /// Nöbet duruşu (kullanıcı, 2.12 gece: "diyalogtan sonra kılıcı yere doğru, stand konumunda, topuzundan tutsun"):
    /// Aldric ayakta, kılıcı önünde ucu yere saplı, iki eli kabzanın topuzunda (IK). Bacak/gövde bekleme klibiyle nefes alır.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public class SentinelPose : MonoBehaviour
    {
        /// <summary>
        /// Kullanıcı (3.12, örnek: zırhlı şövalye iki elle sapı kavramış, kılıç önünde ucu yerde): eskiden iki bilek topuzda yan yana
        /// IK ile çekiliyordu (kambur, el kabzanın içinde). Artık: kılıç gövdenin önünde dik; sağ el üstte, sol el hemen altında,
        /// boğumlar öne bakar, avuçlar gövdeye dönük, parmaklar (eldiven) sapı sarar. El ekseni iskeletin T-pozundan (BindFrame).
        /// </summary>
        public float height = 3f;
        Rig rig; Transform planted, lU, lF, lH, rU, rF, rH; Vector3 pommel; float hl = 0.1f, gap;
        WeaponFingerGrip.Hand hr, hlft;
        IEnumerator Start()
        {
            rig = GetComponent<Rig>();
            if (rig != null && rig.weapon != null) rig.weapon.gameObject.SetActive(false);
            yield return null; yield return null;
            Transform F(string n) => Models.FindDeep(transform, "mixamorig:" + n);
            lU = F("LeftArm"); lF = F("LeftForeArm"); lH = F("LeftHand"); rU = F("RightArm"); rF = F("RightForeArm"); rH = F("RightHand");
            var fg = GetComponent<WeaponFingerGrip>() ?? gameObject.AddComponent<WeaponFingerGrip>();
            hr = fg.BuildHand("Right"); hlft = fg.BuildHand("Left");
            if (hr != null && WeaponFingerGrip.GripFrame(hr, out _, out _, out _, out var hlen)) hl = hlen;
            float sole = float.MaxValue;
            foreach (var t in GetComponentsInChildren<Transform>()) if (t.name.Contains("Foot") || t.name.Contains("Toe")) sole = Mathf.Min(sole, t.position.y);
            if (sole == float.MaxValue) sole = transform.position.y;
            // Topuz göbek hizasında, gövdenin biraz önünde; kılıç dik, ucu ayak tabanında
            pommel = transform.position + transform.forward * (0.2f * height) + Vector3.up * (0.47f * height);
            var sd = Models.AldricSword; sd.glow *= 0.3f;
            float s = Mathf.Max(0.2f, (pommel.y - sole) / (0.13f + sd.bladeLength + sd.modelHiltLength));
            float hilt = sd.modelHiltLength * s;
            gap = Mathf.Min(hl * 1.05f, hilt * 0.42f);
            var grip = pommel - Vector3.up * (hilt * 0.6f);
            planted = new GameObject("NobetKilici").transform;
            planted.SetParent(transform, false);
            planted.SetPositionAndRotation(grip, Quaternion.LookRotation(transform.forward, Vector3.down));   // ağız aşağı
            Models.BuildSword(planted, sd, s);
            Fx.Burst(new Vector3(grip.x, sole + 0.05f, grip.z), new Color(1f, 0.85f, 0.45f), 18, 2f, 0.2f, 0.5f, -0.3f, true, 0.3f);
        }

        void LateUpdate()
        {
            if (planted == null || lH == null || rH == null) return;
            var up = Vector3.up; var fw = transform.forward; var rt = transform.right;
            var topG = pommel - up * (hl * 0.5f);      // sağ el: topuzun hemen altı
            var lowG = topG - up * gap;                 // sol el: altında
            Place(rU, rF, rH, hr, topG, -rt, rt);
            Place(lU, lF, lH, hlft, lowG, rt, -rt);
        }

        /// <summary>Eli sapa yerleştir: parmaklar karşı yana (sapı önden sarar), işaret parmağı yukarı, avuç gövdeye; bilek IK ile.</summary>
        void Place(Transform u, Transform f, Transform h, WeaponFingerGrip.Hand hand, Vector3 grip, Vector3 fdir, Vector3 elbowOut)
        {
            var fw = transform.forward; var up = Vector3.up;
            var palmN = -fw;   // avuçtan sapa: gövdeye doğru
            fdir = (fdir + fw * -0.15f).normalized;
            var wrist = grip - fdir * (hl * 0.86f) - palmN * (hl * 0.30f);
            IK.TwoBone(u, f, h, wrist, elbowOut - up * 0.6f);
            if (hand != null && hand.hasBind)
            {
                var A = Quaternion.LookRotation(hand.lF, hand.lLat);
                var B = Quaternion.LookRotation(fdir, up);
                h.rotation = B * Quaternion.Inverse(A);
                if (hand.fingers.Length > 0) foreach (var fc in hand.fingers) WeaponFingerGrip.Bend(fc, palmN, 1.15f);
            }
        }

        void OnDestroy()
        {
            if (planted != null) Destroy(planted.gameObject);
            if (rig != null && rig.weapon != null) rig.weapon.gameObject.SetActive(true);
        }
    }

    /// <summary>Pozun en alçak noktası (ayak, parmak, diz) zemine oturur: diz çökme gibi kliplerde karakter havada süzülmez.</summary>
    [DefaultExecutionOrder(200)]
    public class GroundSnap : MonoBehaviour
    {
        Transform model; readonly System.Collections.Generic.List<Transform> low = new System.Collections.Generic.List<Transform>();
        float off;
        void Start()
        {
            var rig = GetComponent<Rig>() ?? GetComponentInChildren<Rig>();
            model = rig != null && rig.model != null ? rig.model : transform.Find("Model");
            foreach (var b in GetComponentsInChildren<Transform>())
                if (b.name.Contains("Foot") || b.name.Contains("Toe") || b.name.Contains("Leg")) low.Add(b);
        }
        void LateUpdate()
        {
            if (model == null || low.Count == 0) return;
            float min = float.MaxValue;
            foreach (var b in low) if (b) min = Mathf.Min(min, b.position.y);
            float ground = transform.position.y + 0.04f;
            // Rig modelin yüksekliğini her kare yeniden yazar: düzeltme o anki yüksekliğe göre tek seferlik hesaplanır.
            // (Eskiden off birikiyordu: ayakta duruşta Aldric her kare biraz daha batıp yerin altında kayboluyordu.)
            float baseY = model.localPosition.y;
            off = Mathf.Clamp(baseY - (min - ground), -1f, 1f);
            model.localPosition = new Vector3(model.localPosition.x, off, model.localPosition.z);
        }
        void OnDestroy() { if (model) model.localPosition = new Vector3(model.localPosition.x, 0, model.localPosition.z); }
    }
}
