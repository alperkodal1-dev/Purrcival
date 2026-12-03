using UnityEngine;

namespace KediSovalye
{
    /// <summary>Warcraft 3 tarzı eğik takip kamerası + sarsıntı + yakınlaştırma + minimap kamerası.</summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I;
        public Camera cam, minimapCam;
        public RenderTexture minimapRT;
        public Transform target;
        public const float DefaultDistance = 11.5f;
        public float pitch = 48f, yaw = 0f, distance = DefaultDistance;
        public float minDist = 9f, maxDist = 20f;
        Vector3 focus;
        float shakeAmt, shakeT;
        bool orbitMode;
        Vector3 orbitCenter;
        float orbitAngle;
        float pinchStart = -1, distStart;
        float hitStopT;

        public static void Create()
        {
            if (I != null) return;
            var go = new GameObject("CameraRig");
            DontDestroyOnLoad(go);
            I = go.AddComponent<CameraRig>();
            I.cam = go.AddComponent<Camera>();
            go.tag = "MainCamera";
            I.cam.fieldOfView = 40f;
            I.cam.nearClipPlane = 0.3f;
            I.cam.farClipPlane = 220f;
            I.cam.clearFlags = CameraClearFlags.SolidColor;
            I.cam.cullingMask = ~((1 << KS.LayerPortrait) | (1 << KS.LayerMinimap));
            go.AddComponent<AudioListener>();

            var mm = new GameObject("MinimapCam");
            mm.transform.SetParent(go.transform, false);
            I.minimapCam = mm.AddComponent<Camera>();
            I.minimapCam.orthographic = true;
            I.minimapCam.orthographicSize = 26f;
            I.minimapCam.clearFlags = CameraClearFlags.SolidColor;
            I.minimapCam.backgroundColor = new Color(0.05f, 0.05f, 0.07f);
            I.minimapCam.cullingMask = (1 << 0) | (1 << KS.LayerMinimap);
            I.minimapCam.nearClipPlane = 1f; I.minimapCam.farClipPlane = 80f;
            I.minimapRT = new RenderTexture(256, 256, 16) { name = "MinimapRT" };
            I.minimapCam.targetTexture = I.minimapRT;
            I.minimapCam.depth = -5;
            PostFX.Create(I.cam);
        }

        public bool InOrbit => orbitMode && GameManager.I != null && GameManager.I.state != GameManager.State.Title;
        public void EndOrbit() { orbitMode = false; showcase = false; shotMode = false; distance = DefaultDistance; }

        bool shotMode; Vector3 shotFrom, shotTo, shotLook; float shotT, shotDur;
        /// <summary>Sinematik sabit çekim: kamera 'from'dan 'to'ya yavaşça kayar (dolly), hep 'look'a bakar. Nesneler gizlenmez.</summary>
        /// <param name="closeUp">Bilerek yakın çekim (yüz, omuz üstü): kadraj koruması kamerayı geri çekmez.</param>
        /// <summary>WC3 tarzı ara sahne: kamera hep yüksekten ve uzaktan bakar (iki konuşan + çevrede olan biten görünsün).</summary>
        public const float CineMinDist = 8f, CineMinPitch = 20f, CineMinDistClose = 3.5f;   // kullanıcı (2.12 gece): karakterler ara sahnede önden görünsün (eskiden 13 m / 38°)
        static Vector3 Widen(Vector3 p, Vector3 look, float minDist, bool close = false)
        {
            var d = p - look; var flat = new Vector3(d.x, 0, d.z);
            if (flat.sqrMagnitude < 0.01f) flat = Vector3.back;
            float dist = Mathf.Max(minDist, d.magnitude);
            float cur = Mathf.Atan2(d.y, flat.magnitude) * Mathf.Rad2Deg;
            if (cur < -5f) return look + d.normalized * dist;   // bilerek alttan (yukarı bakan) çekim: sadece uzaklık
            float pitch = (close ? cur : Mathf.Max(CineMinPitch, cur)) * Mathf.Deg2Rad;   // yakın (konuşma) çekiminde göz hizası serbest
            return look + flat.normalized * Mathf.Cos(pitch) * dist + Vector3.up * Mathf.Sin(pitch) * dist;
        }
        static Vector3 FreeSpot(Vector3 p, Vector3 look)
        {
            if (!Solidify.Inside(p, out _)) return p;
            var rel = p - look;
            for (float shrink = 1f; shrink >= 0.45f; shrink -= 0.15f)
                for (int i = 1; i < 12; i++)
                {
                    float yaw = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 30f;
                    var c = look + Quaternion.Euler(0, yaw, 0) * rel * shrink;
                    if (!Solidify.Inside(c, out _)) return c;
                }
            return p;
        }
        /// <summary>Sadece test karesi: geniş açı/kadraj kuralları uygulanmaz.</summary>
        public bool ShotRaw;
        public void Shot(Vector3 from, Vector3 to, Vector3 look, float dur = 6f, bool closeUp = false)
        {
            if (ShotRaw) { orbitMode = true; showcase = false; shotMode = true; shotFrom = from; shotTo = to; shotLook = look; shotT = 0; shotDur = Mathf.Max(0.1f, dur); shotCloseUp = true; framePull = 0; losOffset = losWant = Vector3.zero; return; }
            float md = closeUp ? CineMinDistClose : CineMinDist;
            from = Widen(from, look, md, closeUp); to = Widen(to, look, md * 0.92f, closeUp);
            // Geniş açı duvar/kaya içine düşerse (mağara, kale) bakış noktası etrafında boş açı ara; yoksa yaklaş
            from = FreeSpot(from, look); to = FreeSpot(to, look);
            orbitMode = true; showcase = false; shotMode = true; shotFrom = from; shotTo = to; shotLook = look; shotT = 0; shotDur = Mathf.Max(0.1f, dur); shotCloseUp = closeUp; framePull = 0; losRaise = 0; losScanT = 0; losEvalT = 0; losOffset = losWant = Vector3.zero; }
        bool shotCloseUp;
        public void SnapTo(Vector3 p) { focus = p; orbitMode = false; showcase = false; shotMode = false; Apply(0); }   // çekim modu da kapanmalı: önceki bölümün son çekiminde (Ara Bölüm mağarası) asılı kalıyordu → Bölüm III ilk 10 sn siyah

        public void Orbit(Vector3 center, float dist) { orbitMode = true; showcase = false; orbitCenter = center; distance = Mathf.Max(dist, CineMinDist); losScanT = 0; }
        bool showcase; float showPitch;
        /// <summary>Giriş ekranı: sabit kadraj, çok hafif nefes alan kamera.</summary>
        public void Showcase(Vector3 center, float dist, float pitchDeg) { orbitMode = true; showcase = true; orbitCenter = center; distance = dist; showPitch = pitchDeg; }

        public Vector3 ToWorldDir(Vector3 input)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            var d = q * input; d.y = 0;
            return d;
        }

        /// <summary>Başka bir mod kamerayı kendisi sürüyorsa (Arena) sarsıntılar ona da iletilir.</summary>
        public static System.Action<float, float> ShakeHook;
        public void Shake(float amount, float dur)
        {
            ShakeHook?.Invoke(amount, dur);
            if (amount > shakeAmt) shakeAmt = amount;
            shakeT = Mathf.Max(shakeT, dur);
        }

        /// <summary>Vuruş anında kısa donma (hit-stop): darbeye ağırlık verir.</summary>
        public void HitStop(float dur = 0.05f) { hitStopT = Mathf.Max(hitStopT, dur); }

        void Update()
        {
            if (hitStopT > 0)
            {
                hitStopT -= Time.unscaledDeltaTime;
                Time.timeScale = hitStopT > 0 ? 0.05f : (GameManager.Paused ? 0f : GameManager.Speed);
            }
            // Yakınlaştırma: fare tekerleği / iki parmak (sadece oyun sırasında; menü kadrajı sabit)
            if (GameManager.I == null || GameManager.I.state == GameManager.State.Title) { pinchStart = -1; return; }
            if (BossCamActive) { pinchStart = -1; return; }   // arena kamerası kendi yakınlaştırmasını yapar
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f) distance = Mathf.Clamp(distance - scroll * 1.2f, minDist, maxDist);
            if (Input.touchCount == 2)
            {
                float d = (Input.GetTouch(0).position - Input.GetTouch(1).position).magnitude;
                if (pinchStart < 0) { pinchStart = d; distStart = distance; }
                else distance = Mathf.Clamp(distStart * pinchStart / Mathf.Max(1f, d), minDist, maxDist);
            }
            else pinchStart = -1;
        }

        void LateUpdate() => Apply(Time.unscaledDeltaTime);

        // ---------------------------------------------------------------- Arkadan takip (WoW) kamerası
        /// <summary>Ayarlar: true = kamera kahramanın arkasında (WoW), false = klasik yukarıdan (WC3).</summary>
        public static bool Chase
        {
            // Kullanıcı (2.12 gece): "kontrol etmekte zorlanıyorum" → varsayılan klasik kamera, hareket kameraya göre (Android joystick'iyle aynı).
            // Yeni anahtar: eski "arkadan" tercihi bu varsayılanı ezmesin. Ayarlar'dan yine arkadan kameraya geçilebilir.
            get => !ForceClassic && !BossCamActive && (ForceChase || PlayerPrefs.GetInt("cam_chase2", 0) == 1);
            set { PlayerPrefs.SetInt("cam_chase2", value ? 1 : 0); PlayerPrefs.Save(); if (I != null && !value) { I.yaw = 0f; I.distance = DefaultDistance; } }
        }
        public static bool ForceChase, ForceClassic;   // bot testleri: oyuncunun ayarını değiştirmeden   // bot testi (-chase): oyuncunun ayarını değiştirmeden
        // ---------------------------------------------------------------- Boss arenası: geniş açı serbest kamera
        /// <summary>Boss dövüşü sürerken dövüşülen boss (Story.BossFight atar). Kamera arenayı geniş açıdan gösterir.</summary>
        public static Unit BossFocus;
        public static bool BossCamActive => BossFocus != null && !BossFocus.Dead && BossFocus.isActiveAndEnabled
            && GameManager.I != null && GameManager.I.state != GameManager.State.Cutscene && GameManager.I.state != GameManager.State.Title;
        float bossZoom = -1f, bossPitch = 52f, bossPinch = -1f, bossPinchZoom, bossTwist;
        const float BossZoomMin = 12f, BossZoomMax = 38f;
        float BossBaseDist => Mathf.Clamp(12f + BossFocus.hpBarHeight * 1.0f, 15f, 30f);   // dev ejderler (WoW boyu, 9-16 m) de kadraja sığsın   // iri bossta daha geniş (20-26 m'de karakterler minicik kalıyordu)

        /// <summary>Serbest kamera girdisi: sağ tık sürükle = döndür/eğ, tekerlek = yakınlaş; dokunmatik: iki parmak sıkıştır/çevir/kaydır.</summary>
        void BossCamInput()
        {
            if (bossZoom < 0f) { bossZoom = BossBaseDist; bossPitch = 50f; }
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f) bossZoom = Mathf.Clamp(bossZoom - scroll * 2f, BossZoomMin, BossZoomMax);
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * 3.2f;
                bossPitch = Mathf.Clamp(bossPitch - Input.GetAxis("Mouse Y") * 2f, 25f, 80f);
            }
            if (Input.touchCount == 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                float d = (a.position - b.position).magnitude;
                float ang = Mathf.Atan2(b.position.y - a.position.y, b.position.x - a.position.x) * Mathf.Rad2Deg;
                if (bossPinch < 0f) { bossPinch = d; bossPinchZoom = bossZoom; bossTwist = ang; }
                else
                {
                    bossZoom = Mathf.Clamp(bossPinchZoom * bossPinch / Mathf.Max(1f, d), BossZoomMin, BossZoomMax);
                    yaw -= Mathf.DeltaAngle(bossTwist, ang); bossTwist = ang;                          // iki parmakla çevir
                    bossPitch = Mathf.Clamp(bossPitch - (a.deltaPosition.y + b.deltaPosition.y) * 0.06f, 25f, 80f);   // iki parmak yukarı/aşağı = eğim
                }
            }
            else bossPinch = -1f;
        }

        const float ChaseDist = 6.8f;
        float chasePitch = 22f, manualT, dragStartX;
        int camFinger = -1;

        /// <summary>
        /// Sağ fare tuşu basılıyken sürükleme ya da ekranın sağ yarısında (arayüz dışında) parmak kaydırma: kamerayı döndürür.
        /// Elle döndürülmediyse kahraman ileri giderken kamera yavaşça arkasına geçer.
        /// </summary>
        void ChaseInput(float dt)
        {
            Vector2 d = Vector2.zero;
            if (Input.GetMouseButton(1)) d = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3.2f;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && camFinger < 0 && t.position.x > Screen.width * 0.45f &&
                    (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(t.fingerId)))
                { camFinger = t.fingerId; dragStartX = t.position.x; }
                if (t.fingerId == camFinger)
                {
                    if (t.phase == TouchPhase.Moved) d = t.deltaPosition * 0.18f;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) camFinger = -1;
                }
            }
            if (d.sqrMagnitude > 0.0001f)
            {
                yaw += d.x;
                chasePitch = Mathf.Clamp(chasePitch - d.y * 0.6f, 6f, 50f);
                manualT = 1.8f;
                return;
            }
            manualT -= dt;
            var h = Hero.I;
            // WoW: klavyeyle sürerken (A/D dönüş dahil) kamera kahramanın arkasına sıkı bağlı
            if (manualT <= 0 && Hero.KeyboardDriving && target) { yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, 1f - Mathf.Exp(-dt * 8f)); return; }
            if (manualT > 0 || h == null || h.unit.rig == null || h.unit.rig.speed01 < 0.3f) return;
            // Sadece ileri giderken arkasına geç (yana basınca kamera dönerek sonsuz daire çizdirmesin)
            if (h.joystick.sqrMagnitude > 0.05f && (h.joystick.y < 0.55f || Mathf.Abs(h.joystick.x) > 0.6f)) return;
            yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, 1f - Mathf.Exp(-dt * 2.2f));
        }

        void Apply(float dt)
        {
            Vector3 center;
            Quaternion rot;
            if (orbitMode)
            {
                if (showcase)
                {
                    float tt = Time.unscaledTime;
                    rot = Quaternion.Euler(showPitch + Mathf.Sin(tt * 0.31f) * 0.6f, Mathf.Sin(tt * 0.17f) * 3f, 0);
                }
                else
                {
                    orbitAngle += dt * 8f;
                    rot = Quaternion.Euler(32f, orbitAngle, 0);   // yüksek açı: alçakta ağaç/ev içine giriyordu
                }
                center = orbitCenter;
            }
            else
            {
                if (target) focus = Vector3.Lerp(focus, target.position, dt <= 0 ? 1 : 1 - Mathf.Exp(-dt * 7f));
                bool cineFollow = GameManager.I != null && GameManager.I.state == GameManager.State.Cutscene && target != null && (Hero.I == null || target != Hero.I.transform);   // ara sahnede bir karakteri izlerken: geniş, yüksek açı
                if (BossCamActive && !cineFollow && target)
                {
                    BossCamInput();
                    // Kahraman ile boss'un arası (kahramana yakın): ikisi ve çevredeki alan ekranda
                    var bp = BossFocus.Pos; var mid = Vector3.Lerp(focus, bp, 0.4f);
                    if (World.ArenaCenter.HasValue)   // arenanın dışına bakmasın
                    {
                        var ac = World.ArenaCenter.Value; var off = (mid - ac); off.y = 0;
                        if (off.magnitude > World.ArenaRadius * 0.6f) mid = ac + off.normalized * World.ArenaRadius * 0.6f + Vector3.up * mid.y;
                    }
                    bossCenter = bossCenter == Vector3.zero ? mid : Vector3.Lerp(bossCenter, mid, 1f - Mathf.Exp(-dt * 4f));
                    center = bossCenter + Vector3.up * 1f;
                    distance = Mathf.Lerp(distance, bossZoom, 1f - Mathf.Exp(-dt * 5f));
                    rot = Quaternion.Euler(bossPitch, yaw, 0);
                }
                else if (Chase && !cineFollow && target && GameManager.I != null && GameManager.I.state != GameManager.State.Title)
                {
                    if (bossZoom > 0f && BossFocus == null) { bossZoom = -1f; bossCenter = Vector3.zero; chasePitch = 22f; }   // boss bitti: arkadan kameraya dön
                    ChaseInput(dt);
                    // Kahramanın boyuna göre: iri Aldric (~2.3 m) kedinin mesafesinde ekranı kaplıyordu
                    float hs = Hero.I != null && Hero.I.unit != null ? Mathf.Clamp(Hero.I.unit.hpBarHeight / 2.0f, 1f, 1.6f) : 1f;
                    distance = Mathf.Lerp(distance, ChaseDist * hs, 1f - Mathf.Exp(-dt * 4f));
                    center = focus + Vector3.up * 1.5f * hs;   // omuz hizasının biraz üstü
                    rot = Quaternion.Euler(chasePitch + ChaseLift(center, dt), yaw, 0);   // araya engel girerse önce yükselir
                    camDist = ChaseClip(center, rot, dt);   // yetmezse WoW gibi engelin önüne yaklaşır
                }
                else
                {
                    if (bossZoom > 0f && BossFocus == null) { bossZoom = -1f; bossCenter = Vector3.zero; distance = DefaultDistance; }
                    center = focus + Vector3.up * 0.8f;
                    if (cineFollow) { camDist = Mathf.Max(distance, CineMinDist + 1f); rot = Quaternion.Euler(Mathf.Max(pitch, 45f) + PitchLift(center, dt), yaw, 0); }
                    else rot = Quaternion.Euler(pitch + PitchLift(center, dt), yaw, 0);
                }
            }
            var pos = center - rot * Vector3.forward * (camDist > 0f ? camDist : distance);
            camDist = -1f;
            if (shotMode)
            {
                shotT += dt;
                float k = Mathf.Clamp01(shotT / shotDur); k = k * k * (3 - 2 * k);
                pos = Vector3.Lerp(shotFrom, shotTo, k);
                rot = Quaternion.LookRotation(shotLook - pos);
            }
            // Sinematik: karakterler kadrajda kalsın, araya duvar/kaya girmesin
            if (orbitMode && !showcase && !ShotRaw && GameManager.I != null && GameManager.I.state != GameManager.State.Title)
            {
                var look = shotMode ? shotLook : center;
                bool close = false;   // yakın çekim yok: kadraj koruması herkesi sığdırır
                pos = FrameSubjects(pos, rot, look, dt, close);   // yakın çekim: sadece kahraman, en fazla 4 m geri
                pos = KeepLineOfSight(pos, look, dt);   // yakın çekimde de: önüne çit/kaya/sütun girmesin
                if (!shotMode) rot = Quaternion.LookRotation(look - pos);
                else rot = Quaternion.LookRotation(shotLook - pos);
            }
            else { framePull = 0; losRaise = 0; losOffset = losWant = Vector3.zero; }
            if (shakeT > 0)
            {
                shakeT -= dt;
                pos += Random.insideUnitSphere * shakeAmt * Mathf.Clamp01(shakeT * 4f);
                if (shakeT <= 0) shakeAmt = 0;
            }
            // Objeler asla gizlenmez; kamera katı bir objenin içine düşerse bakış noktasına doğru öne alınır
            if (Hero.I != null)
            {
                var look = pos + rot * Vector3.forward * (shotMode ? Vector3.Distance(pos, shotLook) : distance);
                // Önce yukarı (kaba kutular çoğu zaman alçakta), sonra en fazla bakış noktasına 3.5 m kalana dek öne
                var p0 = pos;
                for (int i = 0; i < 10 && Solidify.Inside(pos, out _); i++) pos += Vector3.up * 0.8f;
                if (Solidify.Inside(pos, out _))
                {
                    pos = p0;
                    for (int i = 0; i < 14 && Solidify.Inside(pos, out _) && Vector3.Distance(pos, look) > 3.5f; i++) pos = Vector3.MoveTowards(pos, look, 0.6f);
                }
                if (pos != p0) rot = Quaternion.LookRotation(look - pos);
            }
            // Son güvence (oynanış): kahramanı hiçbir şey gizlemesin. Kamera → kahraman doğrusunu kesen bir yüzey varsa
            // kamera o yüzeyin önüne gelir (ev/duvar/kaya arkasında kalan kahraman görünmüyordu).
            if (!orbitMode && Hero.I != null && Hero.I.unit != null && GameManager.I != null && GameManager.I.state != GameManager.State.Title)
            {
                var hp = Hero.I.unit.Pos + Vector3.up * Mathf.Clamp(Hero.I.unit.hpBarHeight * 0.55f, 0.8f, 2f);
                var dir = pos - hp; float dl = dir.magnitude;
                const int mask = 1 << Solidify.CamLayer;
                RaycastHit hh = default;
                bool blocked = dl > 1.3f && Physics.SphereCast(hp, 0.2f, dir / dl, out hh, dl - 0.2f, mask, QueryTriggerInteraction.Ignore);
                if (!blocked && dl > 1.3f && SolidBetween(hp, pos, out float sd)) { blocked = true; hh.distance = sd; }   // çalı/çit gibi kaba kutulu objeler
                if (blocked)
                {
                    // Önce yüksel (üstten bak): ancak yükselmek yetmezse yaklaş, o zaman da kahramana en fazla 3.5 m sokul
                    Vector3 safe = pos; bool found = false;
                    for (float up = 2f; up <= 12f; up += 2f)
                    {
                        var c = pos + Vector3.up * up; var cd = c - hp;
                        if (!Physics.SphereCast(hp, 0.2f, cd.normalized, out _, cd.magnitude - 0.2f, mask, QueryTriggerInteraction.Ignore) && !SolidBetween(hp, c, out _)) { safe = c; found = true; break; }
                    }
                    if (!found) safe = hp + dir / dl * Mathf.Max(3.5f, hh.distance - 0.25f) + Vector3.up * 2f;
                    losSafe = Vector3.Lerp(losSafe == Vector3.zero ? pos : losSafe, safe, 1f - Mathf.Exp(-(dt <= 0 ? 60f : dt * 6f)));
                    pos = losSafe;
                    rot = Quaternion.LookRotation(hp - pos);
                }
                else losSafe = Vector3.zero;
            }
            transform.SetPositionAndRotation(pos, rot);
            if (hidden.Count > 0) ShowAll();
            if (minimapCam)
            {
                minimapCam.transform.position = (orbitMode ? orbitCenter : focus) + Vector3.up * 40f;
                minimapCam.transform.rotation = Quaternion.Euler(90, yaw, 0);
            }
        }

        // ---------------------------------------------------------------- Sinematik kadraj koruması
        // Elle yerleştirilmiş çekimlerde karakterler (kahraman, Aldric, boss, konuşan köylüler) ekrandan taşabiliyor ya da
        // sinema bantları / diyalog kutusunun altında kalabiliyordu. Kamera, hepsi güvenli alana sığana dek bakış
        // doğrultusunda geri çekilir (yumuşak: açılırken hızlı, toparlanırken yavaş).
        float framePull, losRaise;
        static readonly Vector3[] corner = new Vector3[5];

        Vector3 FrameSubjects(Vector3 pos, Quaternion rot, Vector3 look, float dt, bool heroOnly = false)
        {
            var fwd = rot * Vector3.forward;
            bool dialogue = GameManager.I.state == GameManager.State.Dialogue;
            float yMin = dialogue ? 0.32f : 0.14f, yMax = 0.87f, xMin = 0.06f, xMax = 0.94f;
            float need = 0f;
            float maxPull = heroOnly ? 4f : 12f, step = heroOnly ? 0.4f : 0.75f;
            for (float pull = 0f; pull <= maxPull; pull += step)
            {
                transform.SetPositionAndRotation(pos - fwd * pull, rot);
                if (AllInFrame(look, xMin, xMax, yMin, yMax, heroOnly)) { need = pull; break; }
                need = pull;
            }
            float k = 1f - Mathf.Exp(-dt * (need > framePull ? 6f : 1.2f));
            framePull = Mathf.Lerp(framePull, need, dt <= 0 ? 1f : k);
            return pos - fwd * framePull;
        }

        bool AllInFrame(Vector3 look, float xMin, float xMax, float yMin, float yMax, bool heroOnly = false)
        {
            foreach (var u in Unit.All)
            {
                if (u == null || !u.isActiveAndEnabled) continue;
                if (heroOnly) { if (Hero.I == null || u != Hero.I.unit) continue; }
                else if (u.Dead) continue;
                if (u.team == Team.Enemy && !u.isBoss) continue;                 // sıradan düşmanlar kadrajı zorlamaz
                if (KS.FlatDist(u.Pos, look) > (u.isBoss ? 26f : 16f)) continue;  // sahnenin uzağındakiler değil
                float h = Mathf.Max(1f, u.hpBarHeight * 0.92f), r = u.radius;
                var p = u.Pos; var right = transform.right * r;
                corner[0] = p; corner[1] = p + Vector3.up * h; corner[2] = p + Vector3.up * h * 0.5f + right; corner[3] = p + Vector3.up * h * 0.5f - right; corner[4] = p + Vector3.up * h * 0.75f;
                foreach (var c in corner)
                {
                    var v = cam.WorldToViewportPoint(c);
                    if (v.z < cam.nearClipPlane + 0.5f || v.x < xMin || v.x > xMax || v.y < yMin || v.y > yMax) return false;
                    if (yMin > 0.2f && (v.x < 0.27f || v.x > 0.73f) && v.y < 0.43f) return false;   // diyalog portreleri (sol: dostlar, sağ: düşmanlar)
                }
            }
            return true;
        }

        /// <summary>
        /// Kamera ile bakış noktası / sahnedeki karakterler arasına obje (ağaç tacı, duvar, ev, kaya) girerse kamera yükselir;
        /// yetmezse en yakın engelin önüne alınır. Engel testi sahnedeki gerçek objelerin döndürülmüş kutularıyla yapılır.
        /// </summary>
        Vector3 KeepLineOfSight(Vector3 pos, Vector3 look, float dt)
        {
            losScanT -= dt;
            if (losScanT <= 0f) { losScanT = 1.5f; ScanLosBlockers(look); }
            // Sadece bakış noktası ve kahraman (uzaktaki herkesi görünür kılmaya çalışmak kamerayı tuhaf yerlere atıyordu)
            losTargets.Clear(); losTargets.Add(look);
            foreach (var u in Unit.All)
            {
                if (u == null || u.Dead || !u.isActiveAndEnabled || (u.team == Team.Enemy && !u.isBoss)) continue;
                if (KS.FlatDist(u.Pos, look) > 12f) continue;   // sahnedekiler: kahraman, Aldric, boss, konuşan köylüler
                losTargets.Add(u.Pos + Vector3.up * Mathf.Clamp(u.hpBarHeight * 0.5f, 0.6f, 3f));
            }
            // Saniyede 5 kez açık bir açı ara: önce olduğu yerde yüksel, olmazsa bakış noktası etrafında dön (+ yüksel)
            losEvalT -= dt;
            if (losEvalT <= 0f)
            {
                losEvalT = 0.2f;
                var rel = pos - look;
                Vector3 best = losWant;   // bulunamazsa eski hedefte kal (titremesin)
                bool found = false;
                foreach (float yawOff in LosYaws)
                {
                    var r = Quaternion.Euler(0, yawOff, 0) * rel;
                    foreach (float up in LosUps)
                    {
                        var cand = look + r + Vector3.up * up;
                        if (!AnyBlocked(cand, out _)) { best = cand - pos; found = true; break; }
                    }
                    if (found) break;
                }
                losWant = found ? best : Vector3.zero;
            }
            float k = 1f - Mathf.Exp(-dt * 3f);
            losOffset = Vector3.Lerp(losOffset, losWant, dt <= 0 ? 1f : k);
            return pos + losOffset;
        }
        /// <summary>
        /// Oynanış kamerası: kahramanla kamera arasına ev çatısı / büyük kaya / ağaç girerse obje gizlenmez,
        /// kamera yumuşakça dikleşip üstünden bakar (en fazla +26°); engel kalkınca yavaşça eski açıya döner.
        /// </summary>
        float PitchLift(Vector3 center, float dt)
        {
            if (Hero.I == null || target == null || GameManager.I == null || GameManager.I.state == GameManager.State.Title) { liftCur = 0; return 0; }
            liftScanT -= dt;
            if (liftScanT <= 0f) { liftScanT = 2.5f; ScanLosBlockers(center); }
            liftEvalT -= dt;
            if (liftEvalT <= 0f)
            {
                liftEvalT = 0.15f;
                losTargets.Clear();
                var hp = Hero.I.unit.Pos;
                losTargets.Add(hp + Vector3.up * 0.4f); losTargets.Add(hp + Vector3.up * 1.2f);
                liftWant = LiftSteps[LiftSteps.Length - 1];
                foreach (float l in LiftSteps)
                {
                    var cp = center - Quaternion.Euler(Mathf.Min(pitch + l, 86f), yaw, 0) * Vector3.forward * distance;
                    if (!AnyBlocked(cp, out _)) { liftWant = l; break; }
                }
            }
            float k = 1f - Mathf.Exp(-dt * (liftWant > liftCur ? 5f : 1.5f));
            liftCur = Mathf.Lerp(liftCur, liftWant, dt <= 0 ? 1f : k);
            return liftCur;
        }
        /// <summary>Arkadan kamera: kahraman (omuz) → kamera doğrusunu kesen en yakın objenin 0.4 m önüne gelir; engel kalkınca yavaşça geri açılır.</summary>
        float ChaseClip(Vector3 center, Quaternion rot, float dt)
        {
            liftScanT -= dt;
            if (liftScanT <= 0f) { liftScanT = 2.5f; ScanLosBlockers(center); }
            var want = center - rot * Vector3.forward * distance;
            float allowed = distance;
            if (BlockHit(center, want, out float hit)) allowed = Mathf.Clamp(hit - 0.4f, distance * 0.45f, distance);
            // Gerçek yüzey (Solidify kamera katmanı): omuzdan geriye küre at, ilk yüzeyin önünde dur
            var back = want - center; float bl = back.magnitude;
            if (!hugging && bl > 0.1f && Physics.SphereCast(center, 0.25f, back / bl, out var rh, bl, 1 << Solidify.CamLayer, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Min(allowed, Mathf.Max(rh.distance - 0.15f, distance * 0.55f));   // kahramanın kafasına yapışmasın (mağara duvarı)
            if (clipCur <= 0f) clipCur = distance;
            float k = 1f - Mathf.Exp(-dt * (allowed < clipCur ? 14f : 2f));   // yaklaşırken hızlı (objenin içinden görünmesin), açılırken yumuşak
            clipCur = Mathf.Lerp(clipCur, allowed, dt <= 0 ? 1f : k);
            return clipCur;
        }
        float camDist = -1f, clipCur; Vector3 losSafe, bossCenter;

        /// <summary>Kahraman → kamera doğrusu Solidify kutularından birini (kahramanın içinde olmadığı) kesiyor mu.</summary>
        static bool SolidBetween(Vector3 from, Vector3 to, out float dist)
        {
            dist = 0f; var d = to - from; float len = d.magnitude; if (len < 0.01f) return false;
            var ray = new Ray(from, d / len);
            foreach (var b in Solidify.Solids)
            {
                if (b.Contains(from)) continue;
                var s = b; s.extents *= 0.85f;
                if (s.IntersectRay(ray, out float t) && t > 0.3f && t < len - 0.3f) { dist = t; return true; }
            }
            return false;
        }

        /// <summary>Arkadan kamera: omuz → kamera doğrusu kapalıysa kamera 0–30° yükselerek açık bir açı arar.</summary>
        float ChaseLift(Vector3 center, float dt)
        {
            liftScanT -= dt;
            if (liftScanT <= 0f) { liftScanT = 2.5f; ScanLosBlockers(center); }
            liftEvalT -= dt;
            if (liftEvalT <= 0f)
            {
                liftEvalT = 0.15f;
                chaseLiftWant = 0f;
                // Kahraman büyük bir objenin (ev, çadır) kaba çarpışma kutusunun içindeyse engel aranamaz: kamera doğrudan
                // yükselip çatının üstünden bakar (yoksa duvarın içine girip arkasındaki çimeni gösteriyordu)
                hugging = Physics.CheckSphere(center, 0.35f, 1 << Solidify.CamLayer, QueryTriggerInteraction.Ignore);
                if (hugging) chaseLiftWant = 42f;
                else
                foreach (float l in ChaseLifts)
                {
                    var cp = center - Quaternion.Euler(Mathf.Min(chasePitch + l, 80f), yaw, 0) * Vector3.forward * distance;
                    if (!BlockHit(center, cp, out _)) { chaseLiftWant = l; break; }
                }
            }
            float k = 1f - Mathf.Exp(-dt * (chaseLiftWant > chaseLiftCur ? 5f : 1.5f));
            chaseLiftCur = Mathf.Lerp(chaseLiftCur, chaseLiftWant, dt <= 0 ? 1f : k);
            return chaseLiftCur;
        }
        static readonly float[] ChaseLifts = { 0f, 8f, 16f, 24f, 32f };
        float chaseLiftCur, chaseLiftWant; bool hugging;

        static readonly float[] LiftSteps = { 0f, 6f, 12f, 18f, 26f };
        float liftCur, liftWant, liftScanT, liftEvalT;

        static readonly float[] LosYaws = { 0f, 25f, -25f, 50f, -50f, 75f, -75f };
        static readonly float[] LosUps = { 0f, 2f, 4f, 6f };
        Vector3 losOffset, losWant; float losEvalT;

        readonly System.Collections.Generic.List<Renderer> losCands = new System.Collections.Generic.List<Renderer>();
        readonly System.Collections.Generic.List<Vector3> losTargets = new System.Collections.Generic.List<Vector3>();
        float losScanT;

        void ScanLosBlockers(Vector3 look)
        {
            losCands.Clear();
            foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy || mr.forceRenderingOff) continue;
                if (mr.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                var b = mr.bounds;
                if (b.size.y < 1.3f || b.max.y < 1.4f) continue;                                  // alçak süs görüşü kapatmaz
                if (b.extents.x > 14f || b.extents.z > 14f) continue;                              // zemin / arena kabuğu
                if (KS.FlatDist(b.center, look) > 45f) continue;
                if (mr.GetComponentInParent<Unit>() != null) continue;                             // karakterler
                var mat = mr.sharedMaterial; if (mat != null && mat.renderQueue >= 3000) continue;  // saydam efekt / ışık hüzmesi
                losCands.Add(mr);
            }
        }

        bool AnyBlocked(Vector3 camPos, out float dist)
        {
            dist = float.MaxValue; bool any = false;
            foreach (var t in losTargets) if (BlockHit(t, camPos, out float d)) { any = true; dist = Mathf.Min(dist, d); }
            return any;
        }

        /// <summary>from→to doğrusu (from'dan ölçülür) bir objenin döndürülmüş kutusunu kesiyor mu?</summary>
        bool BlockHit(Vector3 from, Vector3 to, out float dist)
        {
            dist = float.MaxValue;
            var d = to - from; float len = d.magnitude; if (len < 0.01f) return false;
            var ray = new Ray(from, d / len);
            bool any = false;
            foreach (var r in losCands)
            {
                if (r == null) continue;
                if (!r.bounds.IntersectRay(ray, out float wt) || wt > len) continue;              // ucuz ön eleme
                var tr = r.transform;
                Vector3 a = tr.InverseTransformPoint(from), b = tr.InverseTransformPoint(to);
                var lb = r.localBounds; lb.Expand(-lb.size * 0.1f);                                // kenara sürtünme sayılmaz
                if (lb.Contains(a)) continue;                                                       // karakter objenin içinde/altında
                var ld = b - a; float llen = ld.magnitude; if (llen < 1e-4f) continue;
                if (lb.IntersectRay(new Ray(a, ld / llen), out float lt) && lt < llen)
                {
                    float wd = lt / llen * len;                                                     // dünya mesafesine çevir
                    if (wd < 0.6f || wd > len - 0.3f) continue;
                    any = true; if (wd < dist) dist = wd;
                }
            }
            return any;
        }

        // ---------------------------------------------------------------- Görüşü kapatan objeler
        // Kamera ile kahraman arasına giren uzun objeler (ağaç tepesi, çatı, büyük kaya) gizlenir; gölgeleri kalır.
        readonly System.Collections.Generic.List<MeshRenderer> occCands = new System.Collections.Generic.List<MeshRenderer>();
        readonly System.Collections.Generic.Dictionary<MeshRenderer, UnityEngine.Rendering.ShadowCastingMode> hidden = new System.Collections.Generic.Dictionary<MeshRenderer, UnityEngine.Rendering.ShadowCastingMode>();
        readonly System.Collections.Generic.List<MeshRenderer> gone = new System.Collections.Generic.List<MeshRenderer>();
        readonly System.Collections.Generic.List<MeshRenderer> tmp = new System.Collections.Generic.List<MeshRenderer>();
        float occScanT, occCheckT;

        void UpdateOccluders(Vector3 camPos, float dt)
        {
            occScanT -= dt; occCheckT -= dt;
            if (occScanT <= 0f)
            {
                occScanT = 3f;
                occCands.Clear();
                foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!mr.enabled || mr.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly && !hidden.ContainsKey(mr)) continue;
                    var b = mr.bounds;
                    if (b.max.y < 2.2f || b.extents.x > 12f || b.extents.z > 12f) continue;      // alçak süs / zemin değil
                    if (mr.GetComponentInParent<Unit>() != null) continue;                      // karakterler hariç
                    if (mr.GetComponentInParent<Props.Foliage>() == null) continue;            // sadece ağaçlar (evler kaybolup duruyordu)
                    occCands.Add(mr);
                }
            }
            if (occCheckT > 0f) return;
            occCheckT = 0.1f;
            var fp = orbitMode ? new Vector3(orbitCenter.x, 0, orbitCenter.z) : target.position;
            var head = fp + Vector3.up * 1.1f;
            var feet = fp + Vector3.up * 0.3f;
            tmp.Clear();
            foreach (var mr in occCands)
            {
                if (mr == null) continue;
                if (Blocks(mr, camPos, head) || Blocks(mr, camPos, feet)) tmp.Add(mr);
            }
            foreach (var mr in tmp)
            {
                if (hidden.ContainsKey(mr)) continue;
                hidden[mr] = mr.shadowCastingMode;
                if (mr.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) mr.forceRenderingOff = true;
                else mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            gone.Clear();
            foreach (var kv in hidden) if (kv.Key == null || !tmp.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var mr in gone) Restore(mr);
        }

        /// <summary>Kamera→kahraman doğrusu objenin kendi (döndürülmüş) kutusundan geçiyor mu? Dünya eksenli kutu
        /// döndürülmüş evlerde çok geniş kalıp kahramanın arkasındakileri de gizliyordu.</summary>
        static bool Blocks(MeshRenderer mr, Vector3 from, Vector3 to)
        {
            if (!mr.bounds.IntersectRay(new Ray(from, to - from), out float wHit) || wHit > (to - from).magnitude) return false;   // ucuz ön eleme
            var t = mr.transform;
            Vector3 a = t.InverseTransformPoint(from), b = t.InverseTransformPoint(to);
            var lb = mr.localBounds;
            lb.Expand(-lb.size * 0.08f);   // kenar payı: köşeye sürtünce gizlenmesin
            var d = b - a; float len = d.magnitude;
            if (len < 1e-4f) return false;
            float margin = 0.6f * len / Mathf.Max(0.01f, (to - from).magnitude);   // kahramana 0.6 m kalana kadar
            return lb.IntersectRay(new Ray(a, d / len), out float hit) && hit < len - margin;   // kahraman ağacın altında olsa da tepe gizlenir
        }

        void ShowAll()
        {
            gone.Clear(); gone.AddRange(hidden.Keys);
            foreach (var mr in gone) Restore(mr);
        }

        void Restore(MeshRenderer mr)
        {
            if (mr != null && hidden.TryGetValue(mr, out var mode)) { mr.shadowCastingMode = mode; mr.forceRenderingOff = false; }
            hidden.Remove(mr);
        }
    }
}
