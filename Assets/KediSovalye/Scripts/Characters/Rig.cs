using System.Collections;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Prosedürel iskelet + animasyon. Modeller koddan kurulur, Rig onları canlandırır:
    /// bekleme (nefes), koşma, saldırı, dönme, büyü, darbe alma, ölüm.
    /// İleride gerçek FBX + Animator kullanılırsa bu sınıf devre dışı bırakılabilir.
    /// </summary>
    public class Rig : MonoBehaviour
    {
        public Transform model, hips, torso, head, armL, armR, legL, legR, weapon, gripTarget;
        public Transform[] tail;
        public Cape cape;
        public bool aimL = true, aimR = true;
        public Animator animator;        // Gerçek model (Mixamo vb.) kullanılırsa
        public bool externalWeapon;
        public Transform backSocket;
        public MeshRenderer crownGem;   // Mühür kazanılınca parlar     // Büyük kılıçlar savaş dışında sırtta taşınır
        public bool sheathed;
        System.Collections.Generic.HashSet<string> animParams;
        public float scale = 1f;
        public float armLength = 0.42f;

        public Vector3 weaponIdlePos = new Vector3(0, 0.3f, 0.3f);
        public Vector3 weaponIdleEuler = Vector3.zero;

        // Durum
        [HideInInspector] public float speed01;
        public string action = "";
        float actionT, actionDur;
        bool dead;
        float deadT;
        float hitT = 1f;
        float phase;
        // Gerçek (animatörlü) modeller için gövde dinamiği: virajda eğilme, hızlanma/durmada öne-arkaya yaslanma
        float lastYaw, yawVel, lastSpeed, accel, bank, pitchLean;
        bool dynInit;
        /// <summary>Koşu klibinin doğal hızına karşılık gelen speed01 (ayak kaymasın diye animasyon hızı buna göre ölçeklenir).</summary>
        public float strideRef = 0.9f;
        /// <summary>Sinematik için gövdeyi aşağı indirme (ör. diz çökmüşten kalkarken 0.55 → 0).</summary>
        public float poseDrop;
        /// <summary>Uçan yaratıklar: modelin yerden yüksekliği (birim yerde kalır) + kanat çırpışı iniş-çıkışı.
        /// Model konumu her kare burada yazıldığı için dışarıdan model.localPosition değiştirmek işe yaramıyordu (ejder hiç havalanmıyordu).</summary>
        public bool airborne;   // Arena163: zıplama klibi kalçayı kendisi kaldırıyor (airY 0) → anlık büyü yine üst gövdede
        public float airY, airBob, airPitch;   // airPitch: uçarken gövde öne yatar (derece)
        float idleSeed;

        Vector3 hipsBase, torsoBase, headBase;

        void Awake()
        {
            idleSeed = Random.value * 10f;
        }

        public void CaptureBase()
        {
            if (hips) hipsBase = hips.localPosition;
            if (torso) torsoBase = torso.localPosition;
            if (head) headBase = head.localPosition;
        }

        public void Play(string act, float dur)
        {
            if (dead) return;
            action = act; actionT = 0; actionDur = dur;
            if (animator)
            {
                // Mixamo "Slam" klibi olan karakterde (Muhafız: Mutant Jump Attack) yere vuruş kendi klibiyle
                if (act == "slam" && animator.HasState(0, Animator.StringToHash("Slam"))) { animator.CrossFadeInFixedTime("Slam", 0.1f); return; }
                if (act == "roll" && HasRoll) { animator.CrossFadeInFixedTime("Roll", 0.08f); return; }
                if (act == "standup" && animator.HasState(0, Animator.StringToHash("StandUp"))) { animator.CrossFadeInFixedTime("StandUp", 0.15f); return; }   // diz çöküşten kalkış   // Mixamo Stand To Roll (kedi + Aldric)
                if (act == "combo" && animator.HasState(0, Animator.StringToHash("Combo"))) { animator.CrossFadeInFixedTime("Combo", 0.12f); return; }
                // Kullanıcı (Arena177): "crit damage'ler için ayrı hareket, her skill için ayrı hareket" — kritik vuruş (Crit),
                // Aimed Shot nişanı (Aimed), Powder Shot (Powder) kendi Mixamo klipleriyle; klip yoksa eski saldırıya düşer.
                // Anlık büyüler (instant → Spell Cast) bu listede değil: o kural aynen kalır.
                if ((act == "crit" || act == "aimed" || act == "powder") && PlaySkill(char.ToUpperInvariant(act[0]) + act.Substring(1))) return;
                // Kullanıcı (4.12): "instant attıklarında spell cast kullan, cast ederken farklı" — anlık büyüler Mixamo "Spell Cast"
                // (Instant durumu); süreli büyüler karakterin kendi Cast klibiyle. Instant klibi olmayan modelde Cast'e düşer.
                if (act == "instant" && (speed01 > 0.3f || airY > 0.05f || airborne) && HasParam("InstantU")) { Trigger("InstantU"); return; }   // koşarken/zıplarken üst gövde
                if (act == "instant" && animator.HasState(0, InstantHash)) { animator.CrossFadeInFixedTime(InstantHash, 0.08f, 0); return; }   // Aldric: Two Hand Sword Combo
                // İkinci vuruş klibi (Aldric: Standing Melee Attack Downward): sırayla değişen saldırı
                // Kedi (dual wield) artık kendi sol el klibine sahip (Mixamo Dual Weapon Combo'dan): aynalama yerine onu oynar.
                // Koşarken tüm gövde klibi bacakları kilitlemesin: o zaman üst gövde vuruşuna (AttackU) düşer.
                // Aldric (6.12): koşarken ikinci vuruş da üst gövdede (bacaklar koşar, kılıç tam savrulur)
                if (act == "attack2" && !dualWield && speed01 > 0.3f && HasParam("Attack2U")) { Trigger("Attack2U"); return; }
                if (act == "attack2" && animator.HasState(0, Animator.StringToHash("Attack2")) && !(dualWield && speed01 > 0.3f && HasParam("AttackU"))) { animator.CrossFadeInFixedTime("Attack2", 0.1f); return; }
                // Aldric büyü yaparken üstüne gökten kutsal ışık iner
                if (act == "cast" && GetComponent<TwoHandedGrip>() != null) ArslanAI.HolyLight(transform, dur);
                string trig = act == "cast" || act == "instant" ? "Cast" : act == "spin" ? "Spin" : act == "dash" ? "Dash" : act == "victory" ? "Victory" : act == "interact" ? "Interact" : "Attack";
                // WoW: hareket ederken saldırı/büyü sadece üst gövdede (bacaklar koşmaya devam eder)
                if (speed01 > 0.3f && (trig == "Attack" || trig == "Cast" || trig == "Interact") && HasParam(trig + "U")) trig += "U";
                Trigger(trig);
            }
        }

        static readonly int InstantHash = Animator.StringToHash("Instant");
        /// <summary>Kombo klibinin oynama hızı (kedinin Shadow Flurry'si 3.7 sn'lik Dual Weapon Combo'yu hızlı oynatır).</summary>
        public float comboSpeed = 1f;
        static readonly int RunHash = Animator.StringToHash("Run"),
            AttackUHash = Animator.StringToHash("AttackU"), Attack2UHash = Animator.StringToHash("Attack2U");
        /// <summary>Kullanıcı (6.12): "Aldric kılıcı savurmuyor". Dururken başlayan vuruş (tam gövde Attack/Attack2) karakter
        /// koşmaya başlayınca 0.18 sn'de Run'a kesiliyordu: kılıç savrulmadan ileri uzanmış kalıyor, dürtme gibi görünüyordu.
        /// Taban katman koşuya dönerken vuruş üst gövde katmanında kaldığı andan devam eder; bacaklar koşar, kollar savurur.</summary>
        public int swingHandoffs;
        void SwingHandoff()
        {
            if (dualWield || dead || (action != "attack" && action != "attack2") || animator.layerCount < 2) return;
            if (actionT > actionDur * 0.8f) return;
            var cur = animator.GetCurrentAnimatorStateInfo(0);
            bool toRun = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0).shortNameHash == RunHash : cur.shortNameHash == RunHash;
            if (!toRun) return;
            int up = action == "attack2" ? Attack2UHash : AttackUHash;
            var u = animator.GetCurrentAnimatorStateInfo(1);
            if (u.shortNameHash == up || (animator.IsInTransition(1) && animator.GetNextAnimatorStateInfo(1).shortNameHash == up)) return;
            if (!animator.HasState(1, up)) return;
            animator.CrossFadeInFixedTime(up, 0.1f, 1, actionT);
            swingHandoffs++;
        }

        void Trigger(string name)
        {
            if (!animator) return;
            if (animParams == null)
            {
                animParams = new System.Collections.Generic.HashSet<string>();
                foreach (var p in animator.parameters) animParams.Add(p.name);
            }
            if (animParams.Contains(name)) animator.SetTrigger(name);
        }

        bool HasParam(string n) { if (animParams == null) Trigger("_"); return animParams != null && animParams.Contains(n); }

        /// <summary>Ara sahne: kontrolcüdeki adlı duruma yumuşak geçiş (Sit, StandUp, Walk, Idle...). Durum yoksa false.</summary>
        /// <summary>
        /// Yeteneğin kendi Mixamo klibi (4.12, kullanıcı: "her skill için farklı hareket"): koşarken/havadayken üst gövde sürümü
        /// (Ad + "U", bacaklar koşmaya devam eder), dururken tam gövde. Klip yoksa false (çağıran eski harekete düşer).
        /// </summary>
        public bool PlaySkill(string state, float fade = 0.08f)
        {
            if (dead || !animator) return false;
            if ((speed01 > 0.3f || airY > 0.05f || airborne) && HasParam(state + "U")) { Trigger(state + "U"); return true; }
            int h = Animator.StringToHash(state);
            if (!animator.HasState(0, h)) return false;
            animator.CrossFadeInFixedTime(h, fade, 0);
            return true;
        }

        /// <summary>Kontrolcüde bu adlı yetenek durumu var mı (Crit, Aimed...).</summary>
        public bool HasSkill(string state) => animator && animator.HasState(0, Animator.StringToHash(state));

        public bool PlayState(string state, float fade = 0.25f)
        {
            if (!animator) return false;
            int h = Animator.StringToHash(state);
            if (!animator.HasState(0, h)) return false;
            animator.CrossFadeInFixedTime(h, fade, 0);
            return true;
        }

        /// <summary>Mixamo uçuş klibi (Fly) olan modeller: havadayken uçuş döngüsü oynar. Klip yoksa false döner.</summary>
        public bool SetFlying(bool on)
        {
            if (!animator || !HasParam("Fly")) return false;
            if (dead) on = false;   // ölüm klibi uçuş döngüsüne ezilmesin
            if (animator.GetBool("Fly") != on) animator.SetBool("Fly", on);
            return true;
        }

        public bool Busy => action != "" && actionT < actionDur;
        /// <summary>Oynayan eylemin ilerlemesi (0..1); eylem yoksa -1.</summary>
        public float ActionProgress => action != "" && actionDur > 0f ? Mathf.Clamp01(actionT / actionDur) : -1f;

        // ---------------------------------------------------------------- İki el: aynalı vuruş
        // Kedi iki hançer taşır ama elde tek (sağ el) saldırı klibi var. "attack2" sırasında poz canlı olarak aynalanır:
        // sol/sağ kemik çiftleri yer değiştirir ve karakter düzlemine göre yansıtılır → sol hançer vurur. Koşarken sadece
        // belden yukarısı aynalanır (bacak adımı bozulmasın). Geçiş yumuşak (ağırlık 0→1→0).
        public bool dualWield;
        float mirrorW;
        (Transform a, Transform b)[] mirrorPairs; Transform[] mirrorCenter; Transform mirrorRoot; bool mirrorInit;
        static readonly System.Collections.Generic.List<Transform> mirrorTmp = new System.Collections.Generic.List<Transform>();

        void InitMirror()
        {
            mirrorInit = true;
            mirrorRoot = model;
            var spine = Models.FindDeep(transform, "mixamorig:Spine") ?? Models.FindDeep(transform, "Spine");
            if (spine == null || mirrorRoot == null) return;
            var pairs = new System.Collections.Generic.List<(Transform, Transform)>();
            var center = new System.Collections.Generic.List<Transform>();
            foreach (var t in spine.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.Contains("Left")) { var r = Models.FindDeep(spine, n.Replace("Left", "Right")); if (r) pairs.Add((t, r)); }
                else if (!n.Contains("Right") && t.GetComponent<Renderer>() == null && n.Contains(":")) center.Add(t);   // omurga, boyun, kafa
            }
            mirrorPairs = pairs.ToArray(); mirrorCenter = center.ToArray();
        }

        static readonly int Attack2Hash = Animator.StringToHash("Attack2");
        static Quaternion Mirror(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);   // karakterin X (sağ-sol) düzlemine göre yansıma

        void ApplyMirror(float dt)
        {
            bool want = dualWield && action == "attack2" && !dead && !(animator && animator.HasState(0, Attack2Hash) && speed01 <= 0.3f);   // kendi sol el klibi oynuyorsa aynalama yok
            mirrorW = Mathf.MoveTowards(mirrorW, want ? 1f : 0f, dt / (want ? 0.06f : 0.14f));
            if (mirrorW <= 0.001f) return;
            if (!mirrorInit) InitMirror();
            if (mirrorPairs == null || mirrorPairs.Length == 0) return;
            var rr = mirrorRoot.rotation; var inv = Quaternion.Inverse(rr);
            // Kök (model) uzayında dönüşleri oku, sonra yaz: önce hepsini oku (yazma sırası sonucu bozmasın)
            int n = mirrorPairs.Length;
            var qa = new Quaternion[n]; var qb = new Quaternion[n];
            for (int i = 0; i < n; i++) { qa[i] = inv * mirrorPairs[i].a.rotation; qb[i] = inv * mirrorPairs[i].b.rotation; }
            var qc = new Quaternion[mirrorCenter.Length];
            for (int i = 0; i < qc.Length; i++) qc[i] = inv * mirrorCenter[i].rotation;
            // Ebeveynden çocuğa (GetComponentsInChildren sırası) dünya dönüşü yazılır
            for (int i = 0; i < qc.Length; i++)
                mirrorCenter[i].rotation = rr * Quaternion.Slerp(qc[i], Mirror(qc[i]), mirrorW);
            for (int i = 0; i < n; i++)
            {
                mirrorPairs[i].a.rotation = rr * Quaternion.Slerp(qa[i], Mirror(qb[i]), mirrorW);
                mirrorPairs[i].b.rotation = rr * Quaternion.Slerp(qb[i], Mirror(qa[i]), mirrorW);
            }
        }

        // ---------------------------------------------------------------- Kas katmanı (animasyonun üstüne)
        /// <summary>Bakılan hedef (saldırılan düşman): gövde ve kafa ona döner, bacaklar hareket yönünde kalır.</summary>
        public Transform lookTarget;
        /// <summary>-1: geri geri yürüme (koşu klibi tersine), 1: ileri.</summary>
        public float moveDir = 1f;
        public float strafeRef;            // yana koşu klibinin doğal yer hızı (m/sn) — adım eşitleme
        Vector3 lastPos; bool posInit; float sideW, turnYaw, turnVel; bool strafing;
        Transform[] spineChain; Transform neckB, headB; bool muscleInit;
        float twistCur, lagYaw, headStab, roguePose;
        Transform armLB, armRB; bool armTried;
        static readonly float[] SpineW = { 0.15f, 0.2f, 0.25f };

        void InitMuscles()
        {
            muscleInit = true;
            Transform F(params string[] ns) { foreach (var n in ns) { var t = Models.FindDeep(transform, n); if (t) return t; } return null; }
            spineChain = new[] { F("mixamorig:Spine", "Spine"), F("mixamorig:Spine1", "Spine1"), F("mixamorig:Spine2", "Spine2") };
            neckB = F("mixamorig:Neck", "Neck"); headB = F("mixamorig:Head", "Head");
            if (spineChain[0] == null) spineChain = null;
        }

        /// <summary>
        /// WoW tarzı gövde: (1) hedefe bakış — göğüs/boyun/kafa saldırılan düşmana döner (en çok 55°), bacaklar koşu yönünde;
        /// (2) dönüşte omuzlar gecikmeli gelir (yaylı); (3) kafa, gövde viraja eğilse de ufka göre dengede kalır.
        /// Kemikler animasyon yazıldıktan sonra dünya uzayında döndürülür.
        /// </summary>
        void ApplyMuscles(float dt)
        {
            if (!muscleInit) InitMuscles();
            if (spineChain == null || dead) return;
            float want = 0f;
            if (lookTarget != null)
            {
                var to = lookTarget.position - transform.position; to.y = 0;
                if (to.sqrMagnitude > 0.04f) want = Mathf.Clamp(Vector3.SignedAngle(transform.forward, to, Vector3.up), -55f, 55f);
            }
            twistCur = Mathf.Lerp(twistCur, want, 1f - Mathf.Exp(-dt * 9f));
            // Dönüş gecikmesi: omuzlar gövdenin dönüşünün biraz gerisinde kalır, sonra yetişir
            lagYaw = Mathf.Lerp(lagYaw, Mathf.Clamp(-yawVel * 0.05f, -14f, 14f), 1f - Mathf.Exp(-dt * 6f));
            float total = twistCur + lagYaw;
            var up = Vector3.up;
            for (int i = 0; i < spineChain.Length; i++)
                if (spineChain[i]) spineChain[i].rotation = Quaternion.AngleAxis(total * SpineW[i], up) * spineChain[i].rotation;
            // Rogue duruşu (iki hançerli kedi): koşarken gövde öne eğik ve sinsi, kollar hançerleri geride tutar, kafa ileri bakar;
            // dururken de hafif öne eğik tetikte bekleyiş. Koşu klibinin üstüne eklenir (kol salınımı korunur).
            if (dualWield) RogueGait(dt);
            if (neckB) neckB.rotation = Quaternion.AngleAxis(twistCur * 0.2f, up) * neckB.rotation;
            if (headB)
            {
                headB.rotation = Quaternion.AngleAxis(twistCur * 0.2f, up) * headB.rotation;
                // Kafa dengesi: viraja eğilme ve öne yaslanmanın yarısı kafada geri alınır (göz hizası sabit)
                headB.rotation = Quaternion.AngleAxis(-bank * 0.6f, transform.forward) * Quaternion.AngleAxis(-pitchLean * 0.5f, transform.right) * headB.rotation;
            }
        }

        // ---------------------------------------------------------------- Rogue yürüyüşü (iki hançerli kedi)
        // Sinsi, küçük ırk rogue'u: dizler bükük ve kalça alçak (çömelik ilerler), gövde öne eğik, kafa ileride ve
        // sağa-sola kolaçan eder, kısa-hızlı adımlar, hançerler aşağıda ve yana açık. Savaşta (hançerler elde) dururken
        // de alçak, tetikte bekleyiş; kınındayken ve ara sahnede dik duruş. Koşu klibinin üstüne eklenir.
        Transform hipsB, upLegL, upLegR, legLB, legRB, footL, footR; bool legTried; float legLen;
        float crouchCur;
        /// <summary>Gizlilik yürüyüşü: çok alçak, ağır ve uzun sinsi adımlar.</summary>
        public bool sneak;
        /// <summary>Yuvarlanma klibi (Mixamo "Stand To Roll", 2.4 sn) oyunda 2 kat hızlı: ~1.2 sn.</summary>
        public const float RollAnimSpeed = 2f;
        public bool HasRoll => animator && animator.HasState(0, Animator.StringToHash("Roll"));
        float calmW = 1f;
        /// <summary>Animatörde "Sneak" durumu var (Mixamo klibi): gizlilik yürüyüşü klipten.</summary>
        public bool HasSneakClip { get { if (animator && animParams == null) Trigger("_"); return animParams != null && animParams.Contains("Sneak"); } }
        public const float RogueStride = 1.18f;   // çömelik adım kısa: koşu klibi bu kadar hızlı oynar
        /// <summary>Rogue duruşunun şiddeti: chibi kedi 1; gerçekçi oranlı yeni Purrcival'da abartılı çömelme/eğilme garip durur → küçük.</summary>
        public float gaitScale = 1f;
        /// <summary>Koşu / geri yürüme / gizli yürüyüş kliplerinin doğal yer hızı (m/sn, Blender'da ölçülür). 0: eski davranış.</summary>
        public float runRef, backRef, sneakRef;
        float measuredSpeed;
        public float MeasuredSpeed => measuredSpeed;
        /// <summary>Hareket teşhisi (ArenaBot DIAG): adım-hız uyumsuzluğu, yürürken bekleme klibi (kayma) süreleri.</summary>
        public float slideSec, idleMoveSec;
        /// <summary>Animatöre giden hız: speed01 ya da kodla taşınırken ölçülen gerçek hız (hangisi büyükse).</summary>
        [HideInInspector] public float animSpeed01;
        static readonly string[] DiagStates = { "Idle", "Run", "RunBack", "StrafeL", "StrafeR", "TurnL", "TurnR", "Sneak", "Attack", "Attack2", "Combo", "Cast", "Channel", "Throw", "Area", "Jump", "Tempest", "Spin", "Hit", "Interact", "Death", "Ambush", "Sinister" };
        public string StateName()
        {
            if (!animator) return "-";
            int h = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
            foreach (var n in DiagStates) if (Animator.StringToHash(n) == h) return n;
            return "?";
        }
        Unit unitRef;
        /// <summary>Koşu klibi hız çarpanı (dualWield). Chibi: RogueStride; yeni Purrcival daha uzun, akıcı adım.</summary>
        public float strideMul = RogueStride;
        // WoW tarzı hançer çekme/takma: kollar kalçaya iner, kavrar, çeker (drawT 0→drawDur)
        float drawT = 99f; const float DrawDur = 0.55f;

        /// <summary>
        /// Kullanıcı (5.12): "kedi yürürken bacaklarını çok ayırıyor". Mixamo koşu/yana koşu/sinsi yürüyüş klipleri kedi
        /// oranlarında ayakları kalçanın çok dışına atıyor. Klip oynadıktan sonra her bacakta ayağın yanal taşması (kalça
        /// genişliğinin dışında kalan kısım) uyluk döndürülerek kısmen geri alınır; adım ritmi ve ileri-geri hareket aynı kalır.
        /// </summary>
        public float legNarrow = 0.6f;
        void NarrowLegs(float run)
        {
            if (legNarrow <= 0f || !upLegL || !upLegR || !footL || !footR || airY > 0.05f) return;
            var right = transform.right;
            float half = Mathf.Abs(Vector3.Dot(upLegR.position - upLegL.position, right)) * 0.5f;
            float k = legNarrow * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(run * 1.5f));
            foreach (var (ul, ft, side) in new[] { (upLegL, footL, -1f), (upLegR, footR, 1f) })
            {
                var v = ft.position - ul.position;
                float lat = Vector3.Dot(v, right);                 // kalçaya göre yanal konum
                float target = side * half * 0.35f;               // ayak kalçanın hemen altında (biraz içeride)
                float excess = lat - target;
                if (excess * side <= 0f) continue;                // içeride ya da çapraz: dokunma
                var vNew = v - right * (excess * k);
                ul.rotation = Quaternion.FromToRotation(v, vNew) * ul.rotation;
            }
        }

        void RogueGait(float dt)
        {
            if (!legTried)
            {
                legTried = true;
                Transform F(string n) => Models.FindDeep(transform, n);
                hipsB = F("mixamorig:Hips"); upLegL = F("mixamorig:LeftUpLeg"); upLegR = F("mixamorig:RightUpLeg");
                legLB = F("mixamorig:LeftLeg"); legRB = F("mixamorig:RightLeg"); footL = F("mixamorig:LeftFoot"); footR = F("mixamorig:RightFoot");
                armLB = F("mixamorig:LeftArm"); armRB = F("mixamorig:RightArm"); armTried = true;
                if (upLegL && legLB && footL) legLen = (legLB.position - upLegL.position).magnitude + (footL.position - legLB.position).magnitude;
            }
            bool cine = GameManager.I != null && GameManager.I.state == GameManager.State.Cutscene;
            float run = Mathf.Clamp01(speed01);
            roguePose = Mathf.Lerp(roguePose, cine ? 0f : run, 1f - Mathf.Exp(-dt * 6f));
            // Çömelme açısı: yürürken 22°, savaşta dururken 14°, kınında dururken 0
            bool codeSneak = sneak && !HasSneakClip;   // Mixamo sinsi yürüyüş klibi varsa koddan çömelme/eğilme yok
            float wantC = cine || airY > 0.05f ? 0f : codeSneak ? 30f + 8f * run : Mathf.Max(22f * run, sheathed ? 0f : 14f) * gaitScale;
            crouchCur = Mathf.Lerp(crouchCur, wantC, 1f - Mathf.Exp(-dt * 7f));
            var right = transform.right; var up = Vector3.up;

            // Gövde: öne eğik (çömelince denge için daha çok)
            float lean = ((cine ? 0f : 3f) + 12f * roguePose) * gaitScale + crouchCur * 0.35f + (codeSneak ? 10f : 0f);
            for (int i = 0; i < spineChain.Length; i++)
                if (spineChain[i]) spineChain[i].rotation = Quaternion.AngleAxis(lean * SpineW[i] / 0.6f, right) * spineChain[i].rotation;

            // Bacaklar: uyluk öne, baldır geri (2x), ayak düz; kalça bükülme kadar alçalır → ayaklar yerde kalır
            if (crouchCur > 0.1f && hipsB && legLen > 0f)
            {
                float c = crouchCur;
                foreach (var (ul, lg, ft) in new[] { (upLegL, legLB, footL), (upLegR, legRB, footR) })
                {
                    if (!ul || !lg) continue;
                    ul.rotation = Quaternion.AngleAxis(-c, right) * ul.rotation;
                    lg.rotation = Quaternion.AngleAxis(2f * c, right) * lg.rotation;
                    if (ft) ft.rotation = Quaternion.AngleAxis(-c, right) * ft.rotation;
                }
                float drop = legLen * (1f - Mathf.Cos(c * Mathf.Deg2Rad));
                // Hafif yaylanma: her adımda kalça biraz iner-kalkar (sinsi, hafif ayak)
                drop += Mathf.Abs(Mathf.Sin(phase)) * 0.025f * legLen * run * gaitScale;
                hipsB.position -= up * drop;
            }

            NarrowLegs(run);

            // Kollar: hançerler aşağıda, biraz geride ve yana açık (vururken saldırı klibi oynar)
            drawT += dt;
            if (action == "")
            {
                float back = codeSneak ? -18f : (22f * roguePose + (sheathed ? 0f : 6f)) * gaitScale;   // sinsice: hançerler önde, hazır
                float outA = codeSneak ? 22f : gaitScale <= 0f ? 0f : ((sheathed ? 4f : 14f) + 6f * roguePose) * Mathf.Lerp(0.6f, 1f, gaitScale);
                // Çekme/takma: kollar kalçadaki kınlara iner (çan eğrisi), hafif geride → kavrama anı ortada
                if (drawT < DrawDur)
                {
                    float w = Mathf.Sin(Mathf.Clamp01(drawT / DrawDur) * Mathf.PI);
                    outA = Mathf.Lerp(outA, -8f, w);   // kollar gövdeye, kalçaya iner
                    back = Mathf.Lerp(back, 18f, w);    // el kalçanın biraz arkasında (kabza)
                }
                var fwd = transform.forward;
                if (armLB) armLB.rotation = Quaternion.AngleAxis(-outA, fwd) * Quaternion.AngleAxis(back, right) * armLB.rotation;
                if (armRB) armRB.rotation = Quaternion.AngleAxis(outA, fwd) * Quaternion.AngleAxis(back, right) * armRB.rotation;
            }

            // Kafa: gözler ileride (eğilmeyi geri alır) ve yürürken ara ara sağa-sola kolaçan eder
            if (headB)
            {
                float scan = cine ? 0f : Mathf.Sin(Time.time * 0.9f + idleSeed) * Mathf.Sin(Time.time * 0.37f + idleSeed * 2f) * 16f * gaitScale * (0.4f + 0.6f * roguePose);
                headB.rotation = Quaternion.AngleAxis(scan, up) * Quaternion.AngleAxis(-lean * 0.8f, right) * headB.rotation;
            }
        }

        /// <summary>
        /// Kılıcı sırta tak (true) ya da ele al (false). Animasyonlu: kılıç omzun üstünden yay çizerek sırta oturur / sırttan çekilir.
        /// instant: anında (bölüm başı, ara sahne).
        /// </summary>
        public void SetSheathed(bool s, bool instant = false)
        {
            if (backSocket == null || weapon == null || sheathed == s) return;
            sheathed = s;
            if (dualWield) { SheathLook(weapon, s); SheathLook(offhand, s); }   // kınında: alev/ışık kapalı, bıçak detayı görünür
            float grab = 0f;
            // Mixamo çekme/takma klibi varsa (üst gövde katmanı, koşarken de): silah, elin kına/sırta değdiği anda yer değiştirir
            bool clipAnim = !instant && animator != null && HasParam(s ? "SheatheU" : "DrawU");
            if (clipAnim) { Trigger(s ? "SheatheU" : "DrawU"); drawT = DrawDur; grab = s ? ClipLength("Sheathe") * 0.72f : 0.1f; }
            else if (dualWield && !instant) { drawT = 0f; grab = DrawDur * 0.42f; }   // WoW: el kına iner, kavrar, sonra hançer ele/kına kayar
            // İkinci el silahı (kedinin sol hançeri): sol kalçaya / sol ele
            if (offhand != null && offhandBack != null)
            {
                var oPos = offhand.position; var oRot = offhand.rotation;
                offhand.SetParent(s ? offhandBack : offhandHome, false);
                offhand.localPosition = s ? Vector3.zero : offhandHomePos; offhand.localRotation = s ? Quaternion.identity : offhandHomeRot;
                KeepWorldScale(offhand, offhandWorldScale);
                if (!instant && gameObject.activeInHierarchy) StartCoroutine(SlideTo(offhand, oPos, oRot, s ? 0.4f : 0.28f, grab));
            }
            if (sheathCo != null) { StopCoroutine(sheathCo); sheathCo = null; }
            var startW = weapon.position; var startR = weapon.rotation;
            var root = transform;
            var localStart = root.InverseTransformPoint(startW); var localStartR = Quaternion.Inverse(root.rotation) * startR;
            weapon.SetParent(s ? backSocket : (weaponHome != null ? weaponHome : torso), false);
            if (s) { weapon.localPosition = Vector3.zero; weapon.localRotation = Quaternion.identity; }
            else if (weaponHome != null) { weapon.localPosition = weaponHomePos; weapon.localRotation = weaponHomeRot; }
            else { weapon.localPosition = weaponIdlePos; weapon.localRotation = Quaternion.Euler(weaponIdleEuler); }
            KeepWorldScale(weapon, weaponWorldScale);
            if (!instant && gameObject.activeInHierarchy)
                sheathCo = StartCoroutine(clipAnim ? SlideTo(weapon, startW, startR, 0.14f, grab)   // klip eli taşır: silah kavrama anında kısa kayar
                                        : offhand != null ? SlideTo(weapon, startW, startR, s ? 0.4f : 0.28f, grab)   // hançer: kalçaya kısa hareket
                                                          : SheathMove(localStart, localStartR, s ? 0.5f : 0.32f));   // kılıç: omuz üstünden sırta
        }

        public float StateClipLength(string name) => ClipLength(name);
        /// <summary>Kontrolcüdeki klibin süresi (adı ...|Ad ya da Ad); yoksa 0.8 sn.</summary>
        float ClipLength(string name)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return 0.8f;
            foreach (var c in animator.runtimeAnimatorController.animationClips)
                if (c != null && (c.name == name || c.name.EndsWith("|" + name))) return c.length;
            return 0.8f;
        }

        Coroutine sheathCo;
        /// <summary>İkinci el silahı (iki hançer): sol el yuvası, savaş dışında sol kalça yuvası.</summary>
        public Transform offhand, offhandBack;
        Transform offhandHome; Vector3 offhandHomePos; Quaternion offhandHomeRot;
        /// <summary>Hançer kınındayken alev parçacığı ve ışık kapanır, parlaklık kısılır: işleme, balçak ve kabza net görünsün.</summary>
        void SheathLook(Transform w, bool s)
        {
            if (w == null) return;
            foreach (var ps in w.GetComponentsInChildren<ParticleSystem>(true)) { var em = ps.emission; em.enabled = !s; if (s) ps.Clear(); }
            foreach (var l in w.GetComponentsInChildren<Light>(true)) l.enabled = !s;
            foreach (var r in w.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_EmissionColor")) continue;
                var mpb = new MaterialPropertyBlock(); r.GetPropertyBlock(mpb);
                if (s) mpb.SetColor("_EmissionColor", r.sharedMaterial.GetColor("_EmissionColor") * 0.12f);
                r.SetPropertyBlock(s ? mpb : null);
            }
        }

        /// <summary>Silah yuva değiştirince dünya boyu aynı kalsın: Meshy iskeletinde kemikler 0.01 ölçekli, el soketinin yerel ölçeği 100;
        /// yerel ölçek olduğu gibi taşınırsa kınındaki hançer 100 kat büyüyordu (yeni Purrcival, 2.12).</summary>
        static void KeepWorldScale(Transform w, float world)
        {
            if (w == null || w.parent == null || world <= 0f) return;
            w.localScale = Vector3.one * (world / Mathf.Max(1e-6f, w.parent.lossyScale.x));
        }
        float weaponWorldScale, offhandWorldScale;

        public void SetOffhand(Transform socket, Transform back)
        {
            offhandWorldScale = socket.lossyScale.x;
            offhand = socket; offhandBack = back; offhandHome = socket.parent;
            offhandHomePos = socket.localPosition; offhandHomeRot = socket.localRotation;
        }

        /// <summary>Silahı eski dünya pozundan yeni yuvasına kısa yayla kaydırır (kalçaya takma / çekme).</summary>
        IEnumerator SlideTo(Transform w, Vector3 fromW, Quaternion fromR, float dur, float delay = 0f)
        {
            var endP = w.localPosition; var endR = w.localRotation;
            var root = transform;
            var lp = root.InverseTransformPoint(fromW); var lr = Quaternion.Inverse(root.rotation) * fromR;
            // Gecikme: el kına inene dek silah eski yerinde (karaktere göre) bekler
            for (float t = 0; t < delay; t += Time.deltaTime)
            {
                if (w == null) yield break;
                w.position = root.TransformPoint(lp); w.rotation = root.rotation * lr;
                yield return null;
            }
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (w == null) yield break;
                float e = t / dur; e = e * e * (3f - 2f * e);
                var par = w.parent;
                w.position = Vector3.Lerp(root.TransformPoint(lp), par.TransformPoint(endP), e) + root.up * Mathf.Sin(e * Mathf.PI) * 0.12f * scale;
                w.rotation = Quaternion.Slerp(root.rotation * lr, par.rotation * endR, e);
                yield return null;
            }
            if (w != null) { w.localPosition = endP; w.localRotation = endR; }
        }

        /// <summary>Kılıcın eski yerinden (karaktere göre) yeni yuvasına, omuz üstünden geçen yayla geçişi.</summary>
        IEnumerator SheathMove(Vector3 localStart, Quaternion localStartR, float dur)
        {
            var root = transform;
            var endLocalPos = weapon.localPosition; var endLocalRot = weapon.localRotation;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (weapon == null) yield break;
                float k = t / dur, e = k * k * (3f - 2f * k);
                var from = root.TransformPoint(localStart); var fromR = root.rotation * localStartR;
                // Hedef: yuvadaki gerçek yer (kemikler oynasa da doğru)
                var par = weapon.parent;
                var to = par.TransformPoint(endLocalPos); var toR = par.rotation * endLocalRot;
                // Omuz üstü kontrol noktası: kabzanın sağ omuzdan geçtiği an kılıç dik durur
                var shoulder = root.position + root.up * (1.25f * scale) + root.right * (0.25f * scale) - root.forward * (0.05f * scale);
                var a = Vector3.Lerp(from, shoulder, e); var b = Vector3.Lerp(shoulder, to, e);
                weapon.position = Vector3.Lerp(a, b, e);
                var upR = Quaternion.LookRotation(-root.forward, root.up);   // kılıç ekseni (+Y) yukarıda: uç gökyüzüne
                weapon.rotation = e < 0.5f ? Quaternion.Slerp(fromR, upR, e * 2f) : Quaternion.Slerp(upR, toR, (e - 0.5f) * 2f);
                yield return null;
            }
            if (weapon != null) { weapon.localPosition = endLocalPos; weapon.localRotation = endLocalRot; }
            sheathCo = null;
        }

        Transform weaponHome;
        Vector3 weaponHomePos;
        Quaternion weaponHomeRot;

        /// <summary>Gerçek modellerde kılıcın ana yuvası (el kemiği) — sırttan çekince oraya döner.</summary>
        public Transform WeaponHomeT => weaponHome;
        /// <summary>Elde tutuş pozunu doğrudan ayarla (yerel konum/dönüş, el soketine göre); silah eldeyse hemen uygulanır.</summary>
        public void SetWeaponHomeLocal(Vector3 pos, Quaternion rot)
        {
            weaponHomePos = pos; weaponHomeRot = rot;
            if (weapon != null && !sheathed && weapon.parent == weaponHome) { weapon.localPosition = pos; weapon.localRotation = rot; }
        }

        public void SetWeaponHome(Transform home)
        {
            weaponHome = home;
            if (weapon != null) { weaponHomePos = weapon.localPosition; weaponHomeRot = weapon.localRotation; if (weaponWorldScale <= 0f) weaponWorldScale = weapon.lossyScale.x; }
        }

        /// <summary>Darbe tepkisi. ranged: ok/mermi/büyü gibi uzaktan isabet (Mixamo "HitRanged" klibi varsa o, yoksa normal).</summary>
        public void Hit(bool ranged = false)
        {
            hitT = 0f;
            if (ranged && animator && (animParams == null || animParams.Contains("HitR")))
            {
                Trigger("HitR");
                if (animParams != null && animParams.Contains("HitR")) return;
            }
            Trigger("Hit");
        }

        public void Die() { dead = true; deadT = 0f; action = ""; Trigger("Die"); }

        /// <summary>Yere düşüp (Die klibi) sonra kalkma: animatörü baştan başlatır.</summary>
        public void GetUp() { Revive(); if (animator) { animator.Rebind(); animator.Update(0f); } }

        public void Revive() { dead = false; model.localRotation = Quaternion.identity; model.localPosition = Vector3.zero; }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            phase += dt * Mathf.Lerp(2f, 11f, speed01);
            hitT += dt;

            if (animator)
            {
                if (animParams == null) Trigger("_");
                if (animParams.Contains("Sneak")) animator.SetBool("Sneak", sneak && !dead);
                // Savaş dışı (hançerler kınında) sakin duruş/koşu, savaşta tetikte (kullanıcı, 2.12 gece)
                if (animParams.Contains("Calm")) { calmW = Mathf.MoveTowards(calmW, sheathed ? 1f : 0f, dt * 2.5f); animator.SetFloat("Calm", calmW); }
                if (animParams.Contains("Dir")) animator.SetFloat("Dir", moveDir < 0f ? -0.8f : 1f);   // geri yürüme biraz daha yavaş adım
                // Yana koşu / yerinde dönüş (Mixamo StrafeL/R, TurnL/R): hareket yönü karakterin baktığı yöne göre ölçülür,
                // oyuncu da yapay zekâ da aynı klibi oynar; ileri koşu klibiyle yana kayma olmaz
                {
                    var pos = transform.position;
                    // Kullanıcı (3.12): "oyun açılır açılmaz Aldric saçma bir şekilde ekrana koşuyor" — lastPos ilk karede (0,0,0)'dı:
                    // sahnedeki konuma "ışınlanma" yüzlerce m/sn hız sayılıp koşu klibi oynuyordu. İlk karede ve ani ışınlanmada ölçme.
                    if (!posInit || (pos - lastPos).sqrMagnitude > 9f) { lastPos = pos; posInit = true; }
                    var vel = (pos - lastPos) / dt; vel.y = 0; lastPos = pos;
                    var local = transform.InverseTransformDirection(vel);
                    float spd = vel.magnitude;
                    measuredSpeed = Mathf.Lerp(measuredSpeed, spd, 1f - Mathf.Exp(-dt * 12f));
                    float wantSide = 0f;
                    if (spd > 0.8f && local.z > -0.35f * spd) { float k = local.x / spd; if (Mathf.Abs(k) > 0.78f) wantSide = Mathf.Sign(k); }
                    sideW = Mathf.MoveTowards(sideW, wantSide, dt * 6f);
                    strafing = Mathf.Abs(sideW) > 0.5f;
                    if (animParams.Contains("Side")) animator.SetFloat("Side", sideW);
                    if (animParams.Contains("Turn"))
                    {
                        float yvNow = Mathf.DeltaAngle(turnYaw, transform.eulerAngles.y) / dt; turnYaw = transform.eulerAngles.y;
                        turnVel = Mathf.Lerp(turnVel, yvNow, dt * 10f);
                        float wantTurn = speed01 < 0.25f && measuredSpeed < 0.8f && action == ""   // 3.12: kodla taşınırken (itilme, Charge sonu) yerinde dönme klibi oynamasın: ayak kayıyordu (bot75: TurnR mv=4,6)
                             && Mathf.Abs(turnVel) > 45f && Mathf.Abs(turnVel) < 900f ? Mathf.Sign(turnVel) : 0f;
                        animator.SetFloat("Turn", wantTurn);
                    }
                }
                // Kodla taşınan anlarda (Charge sonu, Onslaught adımları, itilme) Unit.Move çağrılmıyor, speed01 düşük
                // kalıyor ve Idle klibi kayıyordu (Arena40: Aldric idleMove 2.3 sn) → animasyon ölçülen gerçek hızı da görür
                animSpeed01 = speed01;
                if (!dead && action == "" && measuredSpeed > 1.0f)
                    animSpeed01 = Mathf.Max(speed01, Mathf.Clamp(measuredSpeed / (runRef > 0f ? runRef : 5f), 0.45f, 1f));
                if (animParams.Contains("Speed")) animator.SetFloat("Speed", animSpeed01);
                // Teşhis: belirgin hızla yer değiştirirken taban katmanda bekleme/dönme klibi → ayaklar yürümeden kayıyor
                if (measuredSpeed > 1.0f && action == "" && !dead)
                {
                    int sh = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
                    if (sh == Animator.StringToHash("Idle") || sh == Animator.StringToHash("TurnL") || sh == Animator.StringToHash("TurnR")) idleMoveSec += dt;
                }
                SwingHandoff();
                if (action != "") { actionT += dt; if (actionT >= actionDur) { if (action == "roll" && HasRoll) animator.CrossFadeInFixedTime("Idle", 0.15f); action = ""; } }
                float sp = action == "spin" ? KS.EaseInOut(Mathf.Clamp01(actionT / actionDur)) * 720f : 0f;

                // Ayak kaymasın: koşarken animasyon hızı gerçek hıza bağlı (yavaş yürürken adım da yavaş);
                // vuruş/büyü gibi eylemlerde normal hız
                if (!dead)
                    animator.speed = action == "roll" ? RollAnimSpeed : action == "standup" ? 2f : action == "combo" ? comboSpeed : action == "" && animSpeed01 > 0.3f ? Mathf.Clamp(animSpeed01 / strideRef, 0.7f, 1.25f) * (dualWield ? (sneak && !HasSneakClip ? 0.78f : strideMul) : 1f) : 1f;   // sinsice: ağır, uzun adımlar
                    // Adım eşitleme (ayak kaymasın): klibin ölçülen doğal yer hızı biliniyorsa animasyon hızı = gerçek hız / doğal hız
                    if (runRef > 0f && action == "" && animSpeed01 > 0.3f)
                    {
                        if (unitRef == null) unitRef = GetComponent<Unit>();
                        // Gerçek yer değiştirme de sayılır (5.12): Charge/sıçrama/itilme gibi kodla taşınan hareketlerde
                        // Unit hızı 0 görünüyor, bacaklar yavaş kalıp karakter kayıyordu
                        float v = Mathf.Max(unitRef != null ? unitRef.CurrentSpeed : 0f, measuredSpeed);
                        float rf = sneak && HasSneakClip && sneakRef > 0f ? sneakRef : strafing && strafeRef > 0f ? strafeRef : moveDir < 0f && backRef > 0f ? backRef : runRef;
                        if (v > 0.2f) animator.speed = Mathf.Clamp(v / rf, 0.55f, 3.2f);
                        // Teşhis (bot): klibin adım hızı gerçek hızdan %30'dan fazla saparsa "kayma" sayılır
                        if (v > 0.8f && Mathf.Abs(animator.speed * rf - v) > v * 0.3f) slideSec += dt;
                    }

                // Gövde dinamiği: dönüş hızına göre viraja eğilme, ivmeye göre öne/arkaya yaslanma (yaylı, yumuşak)
                float yaw = transform.eulerAngles.y;
                if (!dynInit) { lastYaw = yaw; lastSpeed = speed01; dynInit = true; }
                float yv = Mathf.DeltaAngle(lastYaw, yaw) / dt; lastYaw = yaw;
                yawVel = Mathf.Lerp(yawVel, yv, dt * 8f);
                float av = (speed01 - lastSpeed) / dt; lastSpeed = speed01;
                accel = Mathf.Lerp(accel, av, dt * 6f);
                // Ara sahnede ya da anlık döndürmede (yv çok büyük) eğilme yok: Aldric/karakterler yamuk kalıyordu
                bool calm = dead || action != "" || Mathf.Abs(yv) > 600f || speed01 < 0.4f || (GameManager.I != null && GameManager.I.state != GameManager.State.Playing);
                if (Mathf.Abs(yv) > 600f) yawVel = 0f;
                float wantBank = calm ? 0f : Mathf.Clamp(-yawVel * 0.02f * speed01, -5f, 5f);
                float wantPitch = calm ? 0f : Mathf.Clamp(accel * 2f, -3f, 4f) + speed01 * 2f;
                bank = Mathf.Lerp(bank, wantBank, dt * 7f);
                pitchLean = Mathf.Lerp(pitchLean, wantPitch, dt * 6f);
                if (model)
                {
                    model.localRotation = Quaternion.Euler(pitchLean + airPitch, sp, bank);
                    // Adım ritminde çok hafif inip kalkma (animasyonun üstüne ağırlık hissi)
                    if (!dead) model.localPosition = new Vector3(0, airY + airBob - Mathf.Abs(Mathf.Sin(phase)) * 0.015f * scale * speed01 - poseDrop, 0);
                }
                if (dead && !animParams.Contains("Die"))
                {
                    deadT += dt;
                    model.localRotation = Quaternion.Euler(0, 0, 85f * KS.EaseInOut(Mathf.Clamp01(deadT / 0.6f)));
                }
                ApplyMirror(dt);
                ApplyMuscles(dt);
                return;
            }

            if (dead)
            {
                deadT += dt;
                float k = KS.EaseInOut(Mathf.Clamp01(deadT / 0.6f));
                model.localRotation = Quaternion.Euler(0, 0, 85f * k);
                model.localPosition = new Vector3(-0.25f * k * scale, -Mathf.Max(0, deadT - 1.6f) * 0.4f, 0);
                return;
            }

            if (action != "")
            {
                actionT += dt;
                if (actionT >= actionDur) action = "";
            }
            float at = action != "" ? Mathf.Clamp01(actionT / actionDur) : 0f;

            // --- Gövde: nefes alma + koşu sallanması ---
            float t = Time.time + idleSeed;
            float breathe = Mathf.Sin(t * 2.2f) * 0.012f * scale;
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.06f * scale * speed01;
            float squash = 1f + Mathf.Sin(t * 2.2f) * 0.012f - Mathf.Abs(Mathf.Sin(phase)) * 0.03f * speed01;
            if (hips)
            {
                hips.localPosition = hipsBase + new Vector3(0, breathe + bob, 0);
                hips.localScale = new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash));
            }
            float lean = 8f * speed01;
            float twist = Mathf.Sin(phase) * 6f * speed01;
            float flinch = hitT < 0.25f ? Mathf.Sin(hitT / 0.25f * Mathf.PI) * -14f : 0f;

            Vector3 torsoEuler = new Vector3(lean + flinch, twist, 0);
            Vector3 wPos = weaponIdlePos;
            Vector3 wEuler = weaponIdleEuler + new Vector3(speed01 * 25f, 0, 0);
            float modelYaw = 0;

            switch (action)
            {
                case "attack":
                case "attack2":
                {
                    bool alt = action == "attack2";
                    float s = alt ? -1f : 1f;
                    // 0-0.4 kaldır, 0.4-0.65 vur, sonrası toparlan
                    if (at < 0.4f)
                    {
                        float k = KS.EaseInOut(at / 0.4f);
                        wPos = Vector3.Lerp(weaponIdlePos, weaponIdlePos + new Vector3(0.18f * s, 0.25f, -0.15f) * scale, k);
                        wEuler = Vector3.Lerp(weaponIdleEuler, new Vector3(-50, 0, 35 * s), k);
                        torsoEuler += new Vector3(-8 * k, -25 * s * k, 0);
                    }
                    else if (at < 0.65f)
                    {
                        float k = KS.EaseInOut((at - 0.4f) / 0.25f);
                        wPos = Vector3.Lerp(weaponIdlePos + new Vector3(0.18f * s, 0.25f, -0.15f) * scale, weaponIdlePos + new Vector3(-0.15f * s, -0.12f, 0.25f) * scale, k);
                        wEuler = Vector3.Lerp(new Vector3(-50, 0, 35 * s), new Vector3(105, 0, -30 * s), k);
                        torsoEuler += new Vector3(Mathf.Lerp(-8, 14, k), Mathf.Lerp(-25, 30, k) * s, 0);
                    }
                    else
                    {
                        float k = KS.EaseInOut((at - 0.65f) / 0.35f);
                        wPos = Vector3.Lerp(weaponIdlePos + new Vector3(-0.15f * s, -0.12f, 0.25f) * scale, weaponIdlePos, k);
                        wEuler = Vector3.Lerp(new Vector3(105, 0, -30 * s), weaponIdleEuler, k);
                        torsoEuler += new Vector3(Mathf.Lerp(14, 0, k), Mathf.Lerp(30, 0, k) * s, 0);
                    }
                    break;
                }
                case "cleave":
                {
                    // Geniş yatay savuruş
                    float k1 = KS.EaseInOut(Mathf.Clamp01(at / 0.35f));
                    float k2 = KS.EaseInOut(KS.Smooth01(0.35f, 0.6f, at));
                    float k3 = KS.EaseInOut(KS.Smooth01(0.6f, 1f, at));
                    float yaw = Mathf.Lerp(Mathf.Lerp(0, -70, k1), 80, k2);
                    yaw = Mathf.Lerp(yaw, 0, k3);
                    float side = Mathf.Lerp(Mathf.Lerp(0, 1, k1), 0.3f, k3);
                    wPos = weaponIdlePos + new Vector3(0, 0.05f, 0.1f) * scale * side;
                    wEuler = Vector3.Lerp(weaponIdleEuler, new Vector3(88, yaw, 0), Mathf.Max(k1 * (1 - k3), 0));
                    torsoEuler += new Vector3(6 * k2 * (1 - k3), yaw * 0.45f, 0);
                    break;
                }
                case "spin":
                {
                    modelYaw = KS.EaseInOut(at) * 720f;
                    wPos = weaponIdlePos + new Vector3(0.25f, 0.0f, 0.15f) * scale;
                    wEuler = new Vector3(90, 70, 0);
                    torsoEuler += new Vector3(10, 0, 0);
                    break;
                }
                case "cast":
                {
                    float up = Mathf.Sin(Mathf.Clamp01(at * 1.4f) * Mathf.PI * 0.5f) * (1 - KS.Smooth01(0.8f, 1f, at));
                    wPos = Vector3.Lerp(weaponIdlePos, weaponIdlePos + new Vector3(0, 0.45f, -0.05f) * scale, up);
                    wEuler = Vector3.Lerp(weaponIdleEuler, new Vector3(-8, 0, 0), up);
                    torsoEuler += new Vector3(-14 * up, 0, 0);
                    break;
                }
                case "slam":
                {
                    float k1 = KS.EaseInOut(Mathf.Clamp01(at / 0.55f));
                    float k2 = KS.EaseInOut(KS.Smooth01(0.55f, 0.7f, at));
                    float k3 = KS.EaseInOut(KS.Smooth01(0.75f, 1f, at));
                    wPos = weaponIdlePos + new Vector3(0, 0.5f * k1 - 0.6f * k2, -0.2f * k1 + 0.45f * k2) * scale * (1 - k3);
                    wEuler = Vector3.Lerp(Vector3.Lerp(weaponIdleEuler, new Vector3(-60, 0, 0), k1), new Vector3(115, 0, 0), k2);
                    wEuler = Vector3.Lerp(wEuler, weaponIdleEuler, k3);
                    torsoEuler += new Vector3(-15 * k1 + 30 * k2, 0, 0) * (1 - k3);
                    break;
                }
            }

            if (torso)
            {
                torso.localPosition = torsoBase;
                torso.localRotation = Quaternion.Euler(torsoEuler);
            }
            if (head)
            {
                float look = Mathf.Sin(t * 0.7f) * 6f * (1 - speed01);
                float tilt = Mathf.Sin(t * 0.45f) * 4f * (1 - speed01);
                head.localPosition = headBase;
                head.localRotation = Quaternion.Euler(-torsoEuler.x * 0.4f + Mathf.Sin(phase * 2) * 2f * speed01, look, tilt);
            }
            if (model) model.localRotation = Quaternion.Euler(0, modelYaw, 0);

            // Bacaklar
            float swing = Mathf.Sin(phase) * 38f * speed01;
            if (legL) legL.localRotation = Quaternion.Euler(swing, 0, 0);
            if (legR) legR.localRotation = Quaternion.Euler(-swing, 0, 0);

            // Silah
            if (weapon && !sheathed)
            {
                weapon.localPosition = wPos;
                weapon.localRotation = Quaternion.Euler(wEuler);
            }

            // Kollar
            float armSwing = Mathf.Sin(phase) * 30f * speed01;
            if (aimL && gripTarget && !sheathed) AimArm(armL, gripTarget.position + gripTarget.up * 0.03f * scale);
            else if (armL) { armL.localRotation = Quaternion.Euler(-armSwing + 10, 0, -14); armL.localScale = Vector3.one; }
            if (aimR && gripTarget && !sheathed) AimArm(armR, gripTarget.position - gripTarget.up * 0.05f * scale);
            else if (armR) { armR.localRotation = Quaternion.Euler(armSwing + 10, 0, 14); armR.localScale = Vector3.one; }

            // Kuyruk
            if (tail != null)
                for (int i = 0; i < tail.Length; i++)
                    if (tail[i])
                        tail[i].localRotation = Quaternion.Euler(-12f - i * 4f, Mathf.Sin(t * 3f - i * 0.6f) * (14f + 16f * speed01), 0);
        }

        void AimArm(Transform arm, Vector3 target)
        {
            if (!arm) return;
            var dir = target - arm.position;
            if (dir.sqrMagnitude < 1e-6f) return;
            var parentRot = arm.parent ? arm.parent.rotation : Quaternion.identity;
            // Kolun yerel "aşağı" ekseni hedefe baksın; omuz yönü gövdeyi takip etsin
            var world = Quaternion.LookRotation(dir.normalized, parentRot * Vector3.right) * Quaternion.Euler(-90, 0, 0);
            arm.rotation = world;
            // Kolu mesafeye göre hafifçe uzat/kısalt (el kabzaya yetişsin)
            float parentScale = arm.parent ? Mathf.Max(0.0001f, arm.parent.lossyScale.y) : 1f;
            float len = dir.magnitude / Mathf.Max(0.01f, armLength * parentScale);
            arm.localScale = new Vector3(1, Mathf.Clamp(len, 0.7f, 1.3f), 1);
        }
    }
}
