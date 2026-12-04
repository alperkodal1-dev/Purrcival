using UnityEngine;
using UnityEngine.EventSystems;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Arenanın WoW kamerası. Hikâye kamerası (CameraRig) arenada kapatılır, bu bileşen aynı kamerayı sürer:
    /// - karakterin arkasında, omuz hizasının üstünde; tekerlek = yakınlaş/uzaklaş
    /// - sol tık sürükle = kamerayı karakterin etrafında döndür (karakter dönmez)
    /// - sağ tık sürükle = kamera ve karakter birlikte döner (WoW yönlendirme)
    /// - karakter ileri yürürken ve elle döndürülmüyorsa kamera yavaşça arkasına geçer
    /// - araya duvar/kule/sütun girerse kamera engelin önüne yaklaşır (karakter hiç saklanmaz)
    /// - inceleme modu: sabit yakın çekim (bekleme odasında karakter görüntüleyici)
    /// </summary>
    public class ArenaCamera : MonoBehaviour
    {
        public static ArenaCamera I;
        public Transform target;
        public float yaw, pitch = 17f, zoom = 8f, zoomMax = 9f;
        public const int CollisionMask = 1 << 2;   // ArenaMaps.AddCameraColliders: "Ignore Raycast" katmanı
        float curDist, dragDist, zoomS;
        Vector3 focus, downPos;
        bool lmb, rmb;
        public bool Dragging { get; private set; }
        public bool IsInspecting => inspect;
        public float CurDist => curDist;
        public bool RightSteer => rmb;

        // İnceleme
        bool inspect; Vector3 insFrom, insTo, insLook; float insT;

        Camera cam;
        CameraRig rig;
        float storyFov, storyNear = 0.3f;
        /// <summary>Arena sınırı (merkez + sur iç yarıçapı): kamera surun dışına asla çıkmaz. ArenaMatch kurar.</summary>
        public static Vector3 ArenaCenter; public static float ArenaLimit = 0f;

        public static ArenaCamera Attach()
        {
            var r = CameraRig.I;
            var c = r.GetComponent<ArenaCamera>() ?? r.gameObject.AddComponent<ArenaCamera>();
            c.rig = r; c.cam = r.cam;
            r.enabled = false;   // hikâye kamerası arenada devre dışı
            c.enabled = true;
            if (c.cam != null) { c.storyFov = c.cam.fieldOfView; c.storyNear = c.cam.nearClipPlane; c.cam.fieldOfView = 55f; c.cam.farClipPlane = 300f; c.cam.nearClipPlane = 0.25f;   /* 5.12: derinlik hassasiyeti (zeminde titreşen çizgiler); kamera artık objelere çarpıyor */ }   // WoW: geniş görüş açısı
            I = c;
            CameraRig.ShakeHook = Shake;
            return c;
        }

        public static void Detach()
        {
            if (I == null) return;
            CameraRig.ShakeHook = null;
            I.enabled = false;
            if (I.cam != null && I.storyFov > 1f) { I.cam.fieldOfView = I.storyFov; I.cam.farClipPlane = 220f; I.cam.nearClipPlane = I.storyNear; }
            if (I.rig != null) { I.rig.enabled = true; I.rig.EndOrbit(); }
            I = null;
        }

        public void Follow(Transform t, bool snap)
        {
            target = t; inspect = false;
            if (t == null) return;
            var f = t.GetComponent<ArenaFighter>();
            bool big = f != null && !f.IsRogue;
            // Kullanıcı 4.12: WoW kamerası kalsın ama uzaklaştıkça yukarı eğilsin (uzakta neredeyse üstten taktik görüş)
            zoom = big ? 12.5f : 11f;
            zoomMax = big ? 21f : 19f;
            pitch = 20f;
            if (snap) { yaw = t.eulerAngles.y; focus = t.position; curDist = zoom; Apply(0f, true); }
        }

        public void Inspect(Vector3 from, Vector3 to, Vector3 look)
        {
            inspect = true; insFrom = from; insTo = to; insLook = look; insT = 0f;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.unscaledDeltaTime;
            if (inspect)
            {
                if (locked) { LookLock(false); Dragging = false; lmb = rmb = false; }
                insT += dt;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(insT / 1.2f));
                var p = Vector3.Lerp(insFrom, insTo, k);
                transform.position = p;
                transform.rotation = Quaternion.LookRotation(insLook - p);
                return;
            }
            ReadInput(dt);
            Apply(dt, false);
        }

        // Mobil (3.12): tek parmak sürükleme = kamera, iki parmak kıstırma = zoom, kısa dokunma = TapPos (hedef seç / yürü)
        int camFinger = -1; Vector2 touchDown; float touchDrag, pinchPrev;
        public bool TapNow { get; private set; }
        public Vector2 TapPos { get; private set; }
        void ReadTouch(float dt)
        {
            TapNow = false;
            var es = EventSystem.current;
            int free = 0; Touch a = default, b = default;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                bool ui = es != null && es.IsPointerOverGameObject(t.fingerId);
                if (t.phase == TouchPhase.Began && !ui && camFinger < 0) { camFinger = t.fingerId; touchDown = t.position; touchDrag = 0f; }
                if (t.fingerId == camFinger)
                {
                    touchDrag = Mathf.Max(touchDrag, (t.position - touchDown).magnitude);
                    if (t.phase == TouchPhase.Moved && touchDrag > 18f)
                    {
                        float k = 1080f / Mathf.Max(400f, Screen.height);
                        yaw += t.deltaPosition.x * 0.22f * k;
                        pitch = Mathf.Clamp(pitch - t.deltaPosition.y * 0.15f * k, -5f, 55f);
                        lastManual = Time.unscaledTime; Dragging = true;
                    }
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        if (t.phase == TouchPhase.Ended && touchDrag <= 18f) { TapNow = true; TapPos = t.position; }
                        camFinger = -1; Dragging = false;
                    }
                }
                if (!ui) { if (free == 0) a = t; else if (free == 1) b = t; free++; }
            }
            if (free >= 2)
            {
                float d = (a.position - b.position).magnitude;
                if (pinchPrev > 0f) zoom = Mathf.Clamp(zoom - (d - pinchPrev) * 0.02f, 2.5f, zoomMax);
                pinchPrev = d; camFinger = -1; TapNow = false;
            }
            else pinchPrev = 0f;
            // Joystick ile yürürken kamera yavaşça arkaya geçer (mobil oyun alışkanlığı)
            if (target != null && camFinger < 0 && Time.unscaledTime - lastManual > 1.2f)
            {
                var u = target.GetComponent<Unit>();
                if (u != null && u.rig != null && u.rig.speed01 > 0.3f && ArenaMobile.StickHeld)
                    yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, 1f - Mathf.Exp(-dt * 1.5f));
            }
        }

        void ReadInput(float dt)
        {
            if (Application.isMobilePlatform) { ReadTouch(dt); return; }
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            // Tekerlek: yakınlaş/uzaklaş
            float sc = Input.mouseScrollDelta.y;
            if (Mathf.Abs(sc) > 0.01f && !overUI) zoom = Mathf.Clamp(zoom - sc * (zoom > 10f ? 1.8f : 1.1f), 2.5f, zoomMax);

            // Sürükleme: tıklama ile sürüklemeyi ayır (tıklama hedef seçer/yürür, sürükleme kamerayı döndürür)
            if (Input.GetMouseButtonDown(0) && !overUI) { if (!lmb && !rmb) { downPos = Input.mousePosition; dragDist = 0f; } lmb = true; }
            if (Input.GetMouseButtonDown(1) && !overUI) { if (!lmb && !rmb) { downPos = Input.mousePosition; dragDist = 0f; } rmb = true; }
            if (!Input.GetMouseButton(0)) lmb = false;
            if (!Input.GetMouseButton(1)) rmb = false;
            if (!Application.isFocused) { lmb = rmb = false; }
            if (lmb || rmb)
            {
                if (!Dragging) dragDist = Mathf.Max(dragDist, ((Vector2)(Input.mousePosition - downPos)).magnitude);
                if (dragDist > 6f)
                {
                    // Kullanıcı (Arena, WoW kamerası): sürüklerken imleç gizlenir ve kilitlenir — pencere kenarına/dışına
                    // takılmadan sınırsız döner; bırakınca imleç bastığın yerde yeniden belirir (WoW mouselook)
                    if (!Dragging) LookLock(true);
                    Dragging = true;
                    yaw += Input.GetAxis("Mouse X") * 3.4f;
                    pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.2f, PitchMin, PitchMax);
                    lastManual = Time.unscaledTime;
                }
            }
            else if (Dragging) { Dragging = false; LookLock(false); }

            // Sağ tık: karakter kamerayla birlikte döner (WoW)
            if (rmb && target != null)
            {
                var f = target.GetComponent<ArenaFighter>();
                if (f != null && f.isPlayer && !f.inspecting && f.lockT <= 0f && f.tempestT <= 0f) target.rotation = Quaternion.Euler(0, yaw, 0);
            }
            // Elle döndürülmediyse ve karakter ileri gidiyorsa kamera yavaşça arkasına geçer
            else if (!lmb && target != null && Time.unscaledTime - lastManual > 1.2f)
            {
                var u = target.GetComponent<Unit>();
                if (u != null && u.rig != null && u.rig.speed01 > 0.3f && u.rig.moveDir > 0f)
                    yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, 1f - Mathf.Exp(-dt * 2.5f));
            }
        }
        float lastManual = -99f;
        // WoW: kamera neredeyse dik aşağıdan yukarı bakabilir (kamera yere değince karaktere yaklaşır), üstten ~80°
        const float PitchMin = -35f, PitchMax = 80f;
        bool locked; Vector2Int savedCursor; bool hasSaved;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct WinPt { public int x, y; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetCursorPos(out WinPt p);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
#endif
        void LookLock(bool on)
        {
            if (on == locked) return;
            locked = on;
            if (on)
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                hasSaved = GetCursorPos(out var wp); savedCursor = new Vector2Int(wp.x, wp.y);
#endif
                Cursor.visible = false; Cursor.lockState = CursorLockMode.Locked;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if (hasSaved) SetCursorPos(savedCursor.x, savedCursor.y);
#endif
                hasSaved = false;
            }
        }
        void OnDisable() { if (locked) LookLock(false); Dragging = false; lmb = rmb = false; }
        void OnApplicationFocus(bool f) { if (!f && locked) { LookLock(false); Dragging = false; lmb = rmb = false; } }

        /// <summary>Bot "fare" kamerası (-arenaPro): sağ tık sürükleyen oyuncu gibi yaw/pitch/zoom verir; otomatik arkaya dönme devre dışı kalır.</summary>
        public void BotLook(float newYaw, float newPitch, float newZoom)
        {
            yaw = newYaw; pitch = Mathf.Clamp(newPitch, PitchMin, PitchMax); zoom = Mathf.Clamp(newZoom, 2.5f, zoomMax);
            lastManual = Time.unscaledTime;
        }

        /// <summary>Tıklama mı (sürükleme değil)? ArenaFighter hedef seçimi/yürüme için bırakma anında sorar.</summary>
        public bool WasClick(int button) => Input.GetMouseButtonUp(button) && dragDist <= 6f;

        void Apply(float dt, bool snap)
        {
            if (target == null) return;
            float h = 1.7f;
            var u = target.GetComponent<Unit>();
            if (u != null) h = Mathf.Clamp(u.hpBarHeight * 0.78f, 1.4f, 2.9f);
            focus = snap ? target.position : Vector3.Lerp(focus, target.position, 1f - Mathf.Exp(-dt * 12f));
            var pivot = focus + Vector3.up * h;
            // Uzaklaştıkça eğim artar: yakında 20° (WoW omuz arkası), en uzakta +24° (taktik görüş)
            zoomS = snap || zoomS <= 0f ? zoom : Mathf.Lerp(zoomS, zoom, 1f - Mathf.Exp(-dt * 8f));
            float zt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, zoomMax, zoomS));
            float effPitch = Mathf.Clamp(pitch + 24f * zt, PitchMin, 84f);
            var rot = Quaternion.Euler(effPitch, yaw, 0);
            var back = -(rot * Vector3.forward);
            // Çarpışma: pivot → kamera doğrusunda duvar/kule/sütun varsa önüne gel
            float want = zoom;
            // 1) Küre atışı: pivot → kamera yönünde ilk engel (duvar/kule/anıt)
            if (Physics.SphereCast(pivot, 0.35f, back, out var hit, zoom, CollisionMask, QueryTriggerInteraction.Collide))
                want = Mathf.Max(1.2f, hit.distance - 0.15f);
            // 2) Pivot bir modelin içine girmişse küre atışı onu görmez: ince ışınla ters yönden de dene (iç yüzeyler)
            if (Physics.Raycast(pivot + back * want, -back, out var hit2, want, CollisionMask, QueryTriggerInteraction.Collide))
                want = Mathf.Max(1.2f, Mathf.Min(want, KS.FlatDist(pivot, hit2.point) / Mathf.Max(0.2f, new Vector2(back.x, back.z).magnitude) - 0.3f));
            // 3) Sur sınırı: kamera arenanın dışına (surun arkasına) taşmaz
            if (ArenaLimit > 0f)
                for (int it = 0; it < 40 && want > 1.2f && KS.FlatDist(pivot + back * want, ArenaCenter) > ArenaLimit; it++) want -= 0.3f;
            // Yere girmesin
            var test = pivot + back * want;
            if (test.y < 0.35f) want = Mathf.Max(1.2f, (pivot.y - 0.35f) / Mathf.Max(0.05f, -back.y));
            // Yaklaşma anında, uzaklaşma yumuşak (WoW)
            curDist = snap || want < curDist ? want : Mathf.Lerp(curDist, want, 1f - Mathf.Exp(-dt * 6f));
            transform.position = pivot + back * curDist + ShakeOffset(dt);
            transform.rotation = rot;
            FadeClose(curDist < 2.2f);
            HideNearOccluders();
        }

        /// <summary>
        /// bot139 (Moonfall): kameranın hemen yanındaki heykel/sütun ekranın üçte birini kapatıyordu (bakış çizgisinde olmadığı için
        /// çarpışma kamerayı öne almıyor). WoW gibi: kameraya 3 m'den yakın, ekranın içindeki sütun/heykel/kule gizlenir (gölgesi kalır).
        /// Sur duvarları (geniş) gizlenmez — arenanın dışı görünmesin.
        /// </summary>
        readonly System.Collections.Generic.Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> occl = new System.Collections.Generic.Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode>();
        readonly System.Collections.Generic.HashSet<Renderer> occlNow = new System.Collections.Generic.HashSet<Renderer>();
        readonly Collider[] occlBuf = new Collider[24];
        float occlT;
        void HideNearOccluders()
        {
            if ((occlT -= Time.unscaledDeltaTime) > 0f) return;
            occlT = 0.1f;
            occlNow.Clear();
            var cam = transform.position; var fwd = transform.forward;
            int n = Physics.OverlapSphereNonAlloc(cam + fwd * 1.6f, 2.4f, occlBuf, CollisionMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var c = occlBuf[i]; if (c == null || c.transform.parent == null) continue;
                var r = c.transform.parent.GetComponent<MeshRenderer>(); if (r == null) continue;
                var b = r.bounds;
                if (Mathf.Max(b.size.x, b.size.z) > 9f) continue;                          // sur/duvar kirişi
                if (target != null && b.Contains(target.position + Vector3.up)) continue;
                var p = b.ClosestPoint(cam);
                if ((p - cam).sqrMagnitude > 3.0f * 3.0f || Vector3.Dot(p - cam, fwd) < -0.3f) continue;
                occlNow.Add(r);
                if (!occl.ContainsKey(r)) { occl[r] = r.shadowCastingMode; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; }
            }
            if (occl.Count == occlNow.Count) return;
            var drop = new System.Collections.Generic.List<Renderer>();
            foreach (var kv in occl) if (!occlNow.Contains(kv.Key)) { if (kv.Key != null) kv.Key.shadowCastingMode = kv.Value; drop.Add(kv.Key); }
            foreach (var r in drop) occl.Remove(r);
        }

        /// <summary>WoW: kamera duvara sıkışıp karakterin dibine gelince model gizlenir (gölgesi kalır). bot113: Aldric'in sırtı ekranı kaplıyordu.</summary>
        Transform fadedFor; readonly System.Collections.Generic.Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> fadeRs = new System.Collections.Generic.Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode>();
        void FadeClose(bool on)
        {
            if (fadedFor != target) { SetFade(false); fadedFor = target; }
            if (on == (fadeRs.Count > 0)) return;
            if (on) SetFade(true); else SetFade(false);
        }
        void SetFade(bool on)
        {
            if (!on)
            {
                foreach (var kv in fadeRs) if (kv.Key != null) kv.Key.shadowCastingMode = kv.Value;
                fadeRs.Clear();
                return;
            }
            if (target == null) return;
            foreach (var r in target.GetComponentsInChildren<Renderer>())
                if (r is MeshRenderer || r is SkinnedMeshRenderer)
                {
                    if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                    fadeRs[r] = r.shadowCastingMode;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                }
        }

        // Sarsıntı: hikâye kamerasının Shake çağrıları burada da hissedilsin
        float shakeT, shakeAmt;
        public static void Shake(float amount, float dur) { if (I == null) return; I.shakeAmt = Mathf.Max(I.shakeAmt, amount); I.shakeT = Mathf.Max(I.shakeT, dur); }
        Vector3 ShakeOffset(float dt)
        {
            if (shakeT <= 0f) return Vector3.zero;
            shakeT -= dt;
            var o = Random.insideUnitSphere * shakeAmt * Mathf.Clamp01(shakeT * 4f);
            if (shakeT <= 0f) shakeAmt = 0f;
            return o;
        }
    }
}
