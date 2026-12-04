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
        public static AnimationClip Find(Animator anim, string key, string fbxPath)
        {
            if (anim == null) return null;
            if (anim.runtimeAnimatorController != null)
                foreach (var c in anim.runtimeAnimatorController.animationClips)
                    if (c.name.ToLowerInvariant().Contains(key)) return c;
#if UNITY_EDITOR
            // kontrolcü henüz yenilenmediyse FBX'in kendisinden
            foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                if (a is AnimationClip ac && ac.name.ToLowerInvariant().Contains(key) && !ac.name.StartsWith("__preview__")) return ac;
#endif
            return null;
        }

        public static bool Play(Component owner, Animator anim, string key, string fbxPath, out PlayableGraph graph, bool loop = true, float speed = 1f)
        {
            graph = default;
            var clip = Find(anim, key, fbxPath);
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
        /// <summary>Giriş ekranı / şampiyon vitrini (kullanıcı, Arena178: "kılıcıyla diz çökmüş, görüntü bozukluğu olmadan; sonra ayağa
        /// kalkıp öylece dursun"): Mixamo "Praying" (TitlePray) — iki diz yerde, kılıç önünde ucu toprağa saplı, iki el kabzanın topuzunda.
        /// Rise(): Mixamo "Kneeling In Prayer To Standing Up" (TitleRise) — eller topuzdan ayrılır, ayağa kalkar, kılıç saplı kalır;
        /// son karede durur, gövde hafifçe nefes alır. Hikâye (Chapter1 köprü sahnesi) eski "kneel" yolunu kullanır, etkilenmez.</summary>
        public bool oath;
        public bool ready, standing;
        /// <summary>Lobi: doğrudan ayakta başlar (kalkışın son karesi). eyes: giriş ekranındaki kızıl gözler.</summary>
        public bool startStanding, eyes = true;
        /// <summary>Önizlemeler (karakter seçme, lobi, mağaza): düz ayakta, kılıç sırtta, kollar yanda.</summary>
        public bool plainStand;
        bool idleClip; string idleKey = "plainidle";
        /// <summary>Giriş ekranı ve şampiyon vitrini: kılıç elde bekleme (TitleIdle).</summary>
        public bool swordIdle;
        PlayableGraph graph;
        Transform planted;
        Rig rig;
        const string AldricFbx = "Assets/KediSovalye/Resources/Models/Aldric.fbx";

        IEnumerator Start()
        {
            rig = GetComponentInChildren<Rig>();
            var anim = rig != null ? rig.animator : GetComponentInChildren<Animator>();
            // Diz çökmüş: Kneel klibi. Ayakta (giriş ekranı, köprü): bekleme klibi + nöbet duruşu (kılıç önünde yere saplı, eller topuzda).
            // Kullanıcı (2.12 gece): kılıcı sırta takma klibinde el ters duruyordu → giriş ekranında da topuzdan tutan duruş.
            // Kullanıcı (4.12 gece): "diz çökme olayı tam oturmadı, ciddi duruşlu bir şey bul, Mixamo'dan sen seç" — Mixamo
            // "Standing Idle" (TitleIdle): dik, omuzlar geride, kollar iki yanda yumruk; kılıç sırtta. IK/kemik oyunu yok → bozulmaz.
            // Kullanıcı (4.12 gece) giriş ekranı için kendisi seçti: Mixamo "Great Sword Look Around Idle" (TitleIdle) — kılıç sağ elde,
            // etrafı kolaçan eder. Kılıç elin soketinde (WeaponFingerGrip parmakları sarar), elle birlikte hareket eder.
            if (swordIdle && TitleClip.Play(this, anim, "titleidle", AldricFbx, out graph, loop: true))
            {
                idleClip = true; idleKey = "titleidle";
                if (rig != null) { rig.SetSheathed(false, true); if (rig.weapon != null) rig.weapon.gameObject.SetActive(true); WeaponFingerGrip.EnableAlign(rig); }   // kılıç yumruğun eksenine oturur (arenadaki gibi)
            }
            // Karakter seçme / lobi / mağaza önizlemeleri: Mixamo "Standing Idle" (PlainIdle) — düz, kılıç sırtta
            else if (plainStand && TitleClip.Play(this, anim, "plainidle", AldricFbx, out graph, loop: true))
            {
                idleClip = true; idleKey = "plainidle";
                if (rig != null) rig.SetSheathed(true, true);
            }
            else if (plainStand)
            {
                // Kullanıcı (Arena178): "karakter seçme alanında da stand modunda olsun, düz" — dik duruş (kalkış klibinin son karesi),
                // kollar iki yanda, kılıç sırtında; göğüs hafifçe nefes alır
                if (TitleClip.Play(this, anim, "titlerise", AldricFbx, out graph, loop: false))
                {
                    var cl = TitleClip.Find(anim, "titlerise", AldricFbx);
                    if (cl != null) graph.GetOutput(0).GetSourcePlayable().SetTime(cl.length);
                    standing = true; armsDown = true; armsW = 1f;
                }
                if (rig != null) rig.SetSheathed(true, true);
            }
            else if (oath)
            {
                if (rig != null && rig.weapon != null) rig.weapon.gameObject.SetActive(false);   // kılıç yere saplanacak (ilk karede elde görünmesin)
                // Lobi (kullanıcı, Arena178: "burada da stand konumunda olsun"): ayakta, kılıç iki elde önünde dik (kalkıp aldıktan sonraki duruş)
                if (startStanding && TitleClip.Find(anim, "titleraise", AldricFbx) != null) { standing = true; StartCoroutine(PickUp(true)); }
                else if (!TitleClip.Play(this, anim, "titlepray", AldricFbx, out graph, loop: true)) TitleClip.Play(this, anim, "kneel", AldricFbx, out graph, loop: true);
            }
            else if (kneel) TitleClip.Play(this, anim, "kneel", AldricFbx, out graph, loop: true);
            // Kullanıcı (3.12, örnek görselle): nöbet duruşu — kılıç önünde ucu yerde, iki el sapta üst üste, eldiven sapı sarar.
            else sentinel = gameObject.AddComponent<SentinelPose>();
            yield return null; yield return null;   // poz otursun

            var head = Models.FindDeep(transform, "mixamorig:Head") ?? Models.FindDeep(transform, "Head");
            if (head != null && eyes) AddEyes(head);
            // Diz çökmüş (köprü sahnesi): kılıç iki elin ortasından yere saplı, ucu yere değer (kullanıcı, 2.12 gece:
            // "kılıcı karşıya bakıyor, yere saplansın"). Eldeki kılıç gizlenir; kalkınca (bileşen silinince) geri gelir.
            if (oath && !plainStand) PlantOath();
            else if (kneel) PlantSword();
            // Kullanıcı (2.12 gece): yayılarak durmasın, ciddi dursun → Mixamo "Great Sword Idle" (dik duruş, kılıç sağ elde aşağıda).
            // Kılıç yere saplanmaz, elde kalır (PlantSword artık kullanılmıyor).
            hips = Models.FindDeep(transform, "mixamorig:Hips");
            spine = Models.FindDeep(transform, "mixamorig:Spine1"); chest = Models.FindDeep(transform, "mixamorig:Spine2");
            ready = true;
        }

        /// <summary>Yemin duruşu kılıcı: kuşanılı silahın kopyası (efsanevi görünümü dahil) ağzı aşağı, topuzu iki avucun
        /// arasında, ucu toprağa biraz gömülü olacak boyda. Boy, kopyanın kendi ölçüsünden (renderer sınırları) ölçülür.</summary>
        void PlantOath()
        {
            var hp = Models.FindDeep(transform, "mixamorig:Hips");
            var sp2 = Models.FindDeep(transform, "mixamorig:Spine2");
            if (hp == null || sp2 == null) return;
            float ground = float.MaxValue;
            foreach (var t in GetComponentsInChildren<Transform>())
                if (t.name.Contains("Toe") || t.name.Contains("Foot")) ground = Mathf.Min(ground, t.position.y);
            if (ground == float.MaxValue) ground = transform.position.y;
            ground -= 0.013f * height;
            // Arena178 ilk deneme: dua klibinde Aldric'in iri miğferi yüzünden eller birleşemiyor, yüzün iki yanında açık kalıyordu
            // (kılıç da iki elin ortasına, miğferin içine giriyordu). Artık topuz göğsün altı hizasında, dizlerin önünde;
            // eller SentinelPose IK'sıyla kabzaya oturur (sağ el üstte, sol altında), klipten yalnız gövde/bacak gelir.
            var flat = Vector3.ProjectOnPlane(hp.position - transform.position, Vector3.up);
            var top = transform.position + flat + transform.forward * ((standing ? 0.21f : 0.17f) * height);
            // ayakta başlarken: diz çökmüş göğüs hizası (≈ boyun %50'si) — kalkınca kılıç aynı boyda kalıyordu
            top.y = standing ? ground + 0.013f * height + 0.50f * height : sp2.position.y - 0.05f * height;
            planted = new GameObject("YeminKilici").transform;
            planted.SetParent(transform, false);
            planted.SetPositionAndRotation(top, Quaternion.LookRotation(transform.forward, Vector3.down));   // ağız aşağı (kılıç modelinde bıçak +Y)
            var src = rig != null ? rig.weapon : null;
            Transform blade;
            if (src != null && src.childCount > 0)
            {
                blade = Instantiate(src.gameObject).transform;
                blade.gameObject.SetActive(true);
                blade.SetParent(planted, false);
                blade.localPosition = Vector3.zero; blade.localRotation = Quaternion.identity;
                blade.localScale = Vector3.one * (src.lossyScale.x / Mathf.Max(1e-4f, planted.lossyScale.x));
            }
            else
            {
                blade = new GameObject("kilic").transform; blade.SetParent(planted, false);
                var sd = Models.AldricSword; sd.glow *= 0.18f;
                Models.BuildSword(blade, sd, Models.AldricSwordScale);
            }
            // Boy: topuz avuçlarda, uç toprağın biraz içinde
            Bounds B() { var rs = blade.GetComponentsInChildren<MeshRenderer>(); var b = new Bounds(top, Vector3.zero); bool any = false;
                foreach (var r in rs) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); } return b; }
            var b0 = B();
            float want = top.y - (ground - 0.02f * height);
            if (b0.size.y > 0.05f) blade.localScale *= Mathf.Clamp(want / b0.size.y, 0.5f, 2.4f);
            var b1 = B();
            planted.position += Vector3.up * (top.y - b1.max.y);
            if (standing) return;   // ayakta: eller yanda, kabzada değil
            sentinel = gameObject.AddComponent<SentinelPose>();
            sentinel.height = height; sentinel.useSword = planted; sentinel.usePommel = top;
        }

        Transform hips, spine, chest; float hipsZ0, breathT; bool rising;
        bool armsDown; float armsW; Transform[] armB; Quaternion[] armQ;
        const float RaiseHold = 1.6f;   // TitleRaise'te eller kabzada, kılıç önde dik (kare ~49)
        /// <summary>Kalkışın son karesinden TitleRaise'e (iki el kabzada, önde) karışarak geçer; eller kabzaya varınca kılıç yerden
        /// çekilip ellerin arasına oturur (raising), klip RaiseHold'da durur. instant: lobi — doğrudan son duruş.</summary>
        IEnumerator PickUp(bool instant)
        {
            var anim = rig != null ? rig.animator : GetComponentInChildren<Animator>();
            var raise = TitleClip.Find(anim, "titleraise", AldricFbx);
            var rise = TitleClip.Find(anim, "titlerise", AldricFbx);
            if (raise == null || anim == null) { armsDown = true; yield break; }
            if (graph.IsValid()) graph.Destroy();
            graph = PlayableGraph.Create("AldricKilicAl");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "kilicAl", anim);
            var mix = AnimationMixerPlayable.Create(graph, 2);
            var b = AnimationClipPlayable.Create(graph, raise); b.SetSpeed(0); b.SetTime(instant ? RaiseHold : 0);
            graph.Connect(b, 0, mix, 1);
            if (rise != null) { var a = AnimationClipPlayable.Create(graph, rise); a.SetSpeed(0); a.SetTime(rise.length - 0.02f); graph.Connect(a, 0, mix, 0); }
            mix.SetInputWeight(0, instant || rise == null ? 0f : 1f); mix.SetInputWeight(1, instant || rise == null ? 1f : 0f);
            output.SetSourcePlayable(mix);
            graph.Play();
            hL = Models.FindDeep(transform, "mixamorig:LeftHand"); hR = Models.FindDeep(transform, "mixamorig:RightHand");
            if (hL == null || hR == null) yield break;
            if (follower == null) follower = gameObject.AddComponent<OathBladeFollow>();
            follower.knight = this;
            if (instant) { while (!ready) yield return null; followOff = Vector3.zero; followK = 1f; raising = true; yield break; }
            // Kullanıcı (Arena178): "yerden kalkarken silahı almıyor, silahla arasında fark kalıyordu" — artık eller kılıca gider:
            // 1) gövde tutuş pozuna geçerken eller IK ile saplı kılıcın kabzasına uzanıp kavrar
            float up0 = 0.6f;
            for (float t = 0f; t < up0 && graph.IsValid(); t += Time.deltaTime)
            {
                float w = Mathf.SmoothStep(0f, 1f, t / up0);
                mix.SetInputWeight(0, 1f - w); mix.SetInputWeight(1, w);
                if (sentinel != null) sentinel.weight = w;
                yield return null;
            }
            if (!graph.IsValid()) yield break;
            mix.SetInputWeight(0, 0f); mix.SetInputWeight(1, 1f);
            if (sentinel != null) sentinel.weight = 1f;
            // 2) kılıcı topraktan yukarı çeker (eller kabzada kalır)
            AudioFX.Play("swing", 0.5f, 0);
            if (planted != null) Fx.Burst(new Vector3(planted.position.x, transform.position.y + 0.05f, planted.position.z), new Color(0.45f, 0.85f, 1f), 22, 1.8f, 0.15f, 0.55f, -0.3f, true, 0.25f);
            float pull = 0.2f * height, pulled = 0f;
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.45f) * pull, dd = k - pulled; pulled = k;
                if (planted != null) planted.position += Vector3.up * dd;
                if (sentinel != null) sentinel.usePommel += Vector3.up * dd;
                yield return null;
            }
            // 3) kılıç ellere bağlanır; IK bırakılırken eller kılıçla birlikte tutuş pozuna geçer (kılıç hep ellerde)
            followRot0 = planted != null ? planted.rotation : transform.rotation;
            followOff = planted != null && hL != null ? planted.position - (hL.position + hR.position) * 0.5f : Vector3.zero;
            followK = 0f; raising = true;
            b.SetSpeed(0.8f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float w = Mathf.SmoothStep(0f, 1f, t / 0.6f);
                if (sentinel != null) sentinel.weight = 1f - w;
                followK = w;
                yield return null;
            }
            if (sentinel != null) sentinel.weight = 0f;
            followK = 1f;
            // 4) kılıç yüzün önünde dik, iki el kabzada
            b.SetSpeed(1);
            while (graph.IsValid() && b.GetTime() < RaiseHold) yield return null;
            if (graph.IsValid()) { b.SetSpeed(0); b.SetTime(RaiseHold); }
        }

        OathBladeFollow follower;
        Vector3 followOff; Quaternion followRot0; float followK = 1f;
        /// <summary>IK'dan sonra (OathBladeFollow, sıra 170): kılıç iki elin ortasında, bıçak dik; followK ile tutuş anındaki
        /// göreli konumdan (fark kapanır) tam tutuşa yumuşak geçer.</summary>
        public void FollowBlade()
        {
            if (!oath || !raising || planted == null || hL == null || hR == null) return;
            var grip = (hL.position + hR.position) * 0.5f;
            var fL = hL.parent != null ? hL.parent.position : grip - Vector3.up;
            var fR = hR.parent != null ? hR.parent.position : grip - Vector3.up;
            var up = (grip - (fL + fR) * 0.5f).normalized;
            up = Vector3.Slerp(up, Vector3.up, 0.8f).normalized;   // önkol yönü kameraya bakıyordu (bıçak kısalıp yok oluyordu) → yüzün önünde dik
            var rot = Quaternion.LookRotation(Vector3.Cross(transform.right, up), up);
            planted.SetPositionAndRotation(grip + followOff * (1f - followK), Quaternion.Slerp(followRot0, rot, followK));
        }
        public Transform Blade => planted;
        /// <summary>Ayakta: kollar iki yanda aşağı, eller kalçanın biraz dışında ve önünde (IK, klibin pozundan yumuşak geçiş).</summary>
        void ArmsAtSides()
        {
            if (armB == null)
            {
                Transform F(string n) => Models.FindDeep(transform, "mixamorig:" + n);
                armB = new[] { F("LeftArm"), F("LeftForeArm"), F("LeftHand"), F("RightArm"), F("RightForeArm"), F("RightHand") };
                foreach (var b in armB) if (b == null) { armsDown = false; return; }
                armQ = new Quaternion[armB.Length];
            }
            armsW = Mathf.MoveTowards(armsW, 1f, Time.deltaTime / 0.6f);
            float w = Mathf.SmoothStep(0f, 1f, armsW);
            for (int i = 0; i < armB.Length; i++) armQ[i] = armB[i].localRotation;
            var fw = transform.forward; var rt = transform.right;
            for (int s = 0; s < 2; s++)
            {
                Transform u = armB[s * 3], f = armB[s * 3 + 1], h = armB[s * 3 + 2];
                float side = s == 0 ? -1f : 1f;   // sol kol: -right
                float len = Vector3.Distance(u.position, f.position) + Vector3.Distance(f.position, h.position);
                var target = u.position + Vector3.down * (len * 0.9f) + rt * (side * 0.075f * height) + fw * (0.03f * height);
                IK.TwoBone(u, f, h, target, rt * side - fw * 0.4f);
                // Bilek düz: el önkolun devamı (birleşik/bükük durmasın)
                var fd = (h.position - f.position).normalized;
                h.rotation = Quaternion.FromToRotation(h.rotation * Vector3.up, fd) * h.rotation;   // Mixamo el kemiğinde +Y parmak yönü
            }
            if (w < 0.999f) for (int i = 0; i < armB.Length; i++) armB[i].localRotation = Quaternion.Slerp(armQ[i], armB[i].localRotation, w);
        }
        /// <summary>Diz çökmüş yemin duruşundan ayağa kalkış (giriş ekranı / şampiyon vitrini). Kılıç saplı kalır; kalça klipte
        /// öne yürüdüğü kadar geri tutulur (gövde kılıcın içine girmesin), son karede öylece durur.</summary>
        public IEnumerator Rise(float speed = 1.35f)
        {
            while (!ready) yield return null;
            if (!oath || standing || rising) yield break;
            var anim = rig != null ? rig.animator : GetComponentInChildren<Animator>();
            if (graph.IsValid()) graph.Destroy();
            float len = 2.5f;
            if (TitleClip.Play(this, anim, "titlerise", AldricFbx, out graph, loop: false, speed: speed)) len = TitleClip.LastLength;
            if (hips != null) hipsZ0 = Vector3.Dot(hips.position - transform.position, transform.forward);
            rising = true;
            AudioFX.Play("equip", 0.45f, 0);
            // Klipte eller ~0.3-0.6 sn'de aşağı iner: IK aynı aralıkta bırakılır (eller kabzadan yumuşakça ayrılır)
            float k135 = 1.35f / Mathf.Max(0.5f, speed), rel = 0.55f * k135, t0 = 0.35f * k135;
            for (float t = 0f; t < t0 + rel; t += Time.deltaTime)
            {
                if (sentinel != null) sentinel.weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - t0) / rel));
                yield return null;
            }
            if (sentinel != null) sentinel.weight = 0f;
            // Klibin sonunda eller karnın önünde birleşiyordu (kullanıcı: "elleri birleşik, elleri yok gibi duruyor"):
            // son yarım saniyede kollar yanlara, gövdeden biraz açık iner — iki el ayrı ayrı görünür
            yield return new WaitForSeconds(Mathf.Max(0f, len - t0 - rel));
            standing = true; kneel = false;
            // Kullanıcı (Arena178): "kılıcını yerden almıyor" → ayağa kalkınca iki eliyle kılıcı yerden çekip önünde dik tutar
            StartCoroutine(PickUp(false));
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
        /// <summary>Menüden dönünce (nesne kapanıp açılınca döngü eşyordamı durur): bekleme klibi yeniden başlar.</summary>
        void OnEnable()
        {
            if (!idleClip || !ready) return;
            if (graph.IsValid()) graph.Destroy();
            var anim = rig != null ? rig.animator : GetComponentInChildren<Animator>();
            TitleClip.Play(this, anim, idleKey, AldricFbx, out graph, loop: true);
        }

        /// <summary>Bekleme klibini bırakır, animatörün kendi çekme klibiyle (DrawU) kılıcı sırtından alır.</summary>
        public IEnumerator DrawBlade()
        {
            if (graph.IsValid()) graph.Destroy();
            idleClip = false; standing = false; armsDown = false;
            yield return null;
            if (rig != null) { if (rig.animator != null) rig.animator.speed = 1f; rig.SetSheathed(false); }
            AudioFX.Play("swing", 0.6f, 0);
            yield return new WaitForSeconds(1.1f);
        }

        public IEnumerator Action()
        {
            // Yemin duruşu (Arena178): ayağa kalkar, kılıç önünde saplı kalır (ele alma/çekme yok → görüntü bozulmaz)
            // Giriş ekranı (4.12 gece): dik bekleme duruşundan kılıcını sırtından çeker (oyunun kendi Mixamo çekme klibi, kılıç elin
            // sırta değdiği anda ele geçer), Great Sword Idle'da önünde tutar; gözleri parlar
            if (idleClip && swordIdle)
            {
                // Kılıç zaten elde: Story Mode'da kılıcını kaldırıp güç toplar (TitleRaise), gözler parlar
                var an = rig != null ? rig.animator : GetComponentInChildren<Animator>();
                if (graph.IsValid()) graph.Destroy();
                idleClip = false;
                TitleClip.Play(this, an, "titleraise", AldricFbx, out graph, loop: false, speed: 1.2f);
                AudioFX.Play("swing", 0.8f, 0);
            }
            else if (idleClip) yield return DrawBlade();
            else if (oath) { if (!standing) yield return Rise(1.7f); }
            // Giriş ekranı (kullanıcı, 2.12 gece): diz çökmüşse önce ayağa kalkar, sonra kılıcını çeker
            else if (kneel)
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
            if (idleClip) return;   // Mixamo bekleme klibi kendi nefesiyle oynar
            if (oath || plainStand)
            {
                // Kalkış klibinde kalça ~%9 boy öne yürür → kılıç gövdeye girerdi: öne gidilen yol (biraz fazlasıyla) geri alınır
                if (rising && hips != null)
                {
                    float d = Vector3.Dot(hips.position - transform.position, transform.forward) - hipsZ0;
                    if (d > 0f) hips.position -= transform.forward * (d * 1.45f);
                }
                // Ayakta öylece dururken: göğüs hafifçe nefes alır (klip son karede donuk kalmasın)
                if (standing)
                {
                    breathT += Time.deltaTime;
                    float br = Mathf.Sin(breathT * 1.7f);
                    if (spine != null) spine.localRotation *= Quaternion.Euler(br * 0.9f, 0f, 0f);
                    if (chest != null) chest.localRotation *= Quaternion.Euler(br * 0.7f, 0f, 0f);
                }
                if (armsDown) ArmsAtSides();
                return;   // kılıç takibi IK'dan sonra: OathBladeFollow
            }
            if (!raising || planted == null || hL == null || hR == null) return;
            // Kabza iki elin ortasında; bıçak önkollar boyunca yukarı (klibin yönüne göre)
            var grip = (hL.position + hR.position) * 0.5f;
            var fL = hL.parent != null ? hL.parent.position : grip - Vector3.up;
            var fR = hR.parent != null ? hR.parent.position : grip - Vector3.up;
            var up = (grip - (fL + fR) * 0.5f).normalized;
            if (oath) up = Vector3.Slerp(up, Vector3.up, 0.8f).normalized;   // Arena178: önkol yönü kameraya bakıyordu (bıçak kısalıp yok oluyordu) → kılıç yüzün önünde dik
            else if (Vector3.Dot(up, Vector3.up) < 0.2f) up = Vector3.Slerp(up, Vector3.up, 0.6f).normalized;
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
        /// <summary>Arena178 (diz çökmüş yemin duruşu): kılıcı TitleKnight kurar; eller bu kılıcın topuzuna IK ile oturur.
        /// weight 1→0: eller kabzadan klibin pozuna yumuşakça bırakılır (ayağa kalkarken).</summary>
        public Transform useSword; public Vector3 usePommel; public float weight = 1f;
        Rig rig; Transform planted, lU, lF, lH, rU, rF, rH; Vector3 pommel; float hl = 0.1f, gap;
        WeaponFingerGrip.Hand hr, hlft;
        Transform[] armBones; Quaternion[] armAnim;
        IEnumerator Start()
        {
            rig = GetComponent<Rig>() ?? GetComponentInChildren<Rig>();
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
            if (useSword != null)
            {
                planted = useSword; pommel = usePommel; gap = hl * 1.05f;
                var list = new System.Collections.Generic.List<Transform>();
                foreach (var b in new[] { lU, lF, rU, rF }) if (b != null) list.Add(b);
                foreach (var hb in new[] { lH, rH }) if (hb != null) list.AddRange(hb.GetComponentsInChildren<Transform>());
                armBones = list.ToArray(); armAnim = new Quaternion[armBones.Length];
                yield break;
            }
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
            if (useSword != null) pommel = usePommel;   // kılıç yerden çekilirken topuz yükselir
            if (planted == null || lH == null || rH == null || weight <= 0.001f) return;
            bool blend = armBones != null && weight < 0.999f;
            if (blend) for (int i = 0; i < armBones.Length; i++) armAnim[i] = armBones[i].localRotation;
            var up = Vector3.up; var fw = transform.forward; var rt = transform.right;
            var topG = pommel - up * (hl * 0.5f);      // sağ el: topuzun hemen altı
            var lowG = topG - up * gap;                 // sol el: altında
            Place(rU, rF, rH, hr, topG, -rt, rt);
            Place(lU, lF, lH, hlft, lowG, rt, -rt);
            if (blend) for (int i = 0; i < armBones.Length; i++) armBones[i].localRotation = Quaternion.Slerp(armAnim[i], armBones[i].localRotation, weight);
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
            if (useSword != null) return;   // kılıç ve silah TitleKnight'ın
            if (planted != null) Destroy(planted.gameObject);
            if (rig != null && rig.weapon != null) rig.weapon.gameObject.SetActive(true);
        }
    }

    /// <summary>Yemin duruşu kılıcını IK'dan sonra ellere oturtur (SentinelPose 150'den sonra).</summary>
    [DefaultExecutionOrder(170)]
    public class OathBladeFollow : MonoBehaviour
    {
        public TitleKnight knight;
        void LateUpdate() { if (knight != null) knight.FollowBlade(); }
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
