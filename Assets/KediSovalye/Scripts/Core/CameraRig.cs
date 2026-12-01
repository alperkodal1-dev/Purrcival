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
        public void Shot(Vector3 from, Vector3 to, Vector3 look, float dur = 6f)
        { orbitMode = true; showcase = false; shotMode = true; shotFrom = from; shotTo = to; shotLook = look; shotT = 0; shotDur = Mathf.Max(0.1f, dur); }
        public void SnapTo(Vector3 p) { focus = p; orbitMode = false; Apply(0); }

        public void Orbit(Vector3 center, float dist) { orbitMode = true; showcase = false; orbitCenter = center; distance = dist; }
        bool showcase; float showPitch;
        /// <summary>Giriş ekranı: sabit kadraj, çok hafif nefes alan kamera.</summary>
        public void Showcase(Vector3 center, float dist, float pitchDeg) { orbitMode = true; showcase = true; orbitCenter = center; distance = dist; showPitch = pitchDeg; }

        public Vector3 ToWorldDir(Vector3 input)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            var d = q * input; d.y = 0;
            return d;
        }

        public void Shake(float amount, float dur)
        {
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
                Time.timeScale = hitStopT > 0 ? 0.05f : (GameManager.Paused ? 0f : 1f);
            }
            // Yakınlaştırma: fare tekerleği / iki parmak (sadece oyun sırasında; menü kadrajı sabit)
            if (GameManager.I == null || GameManager.I.state == GameManager.State.Title) { pinchStart = -1; return; }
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
                rot = Quaternion.Euler(pitch, yaw, 0);
                center = focus + Vector3.up * 0.8f;
            }
            var pos = center - rot * Vector3.forward * distance;
            if (shotMode)
            {
                shotT += dt;
                float k = Mathf.Clamp01(shotT / shotDur); k = k * k * (3 - 2 * k);
                pos = Vector3.Lerp(shotFrom, shotTo, k);
                rot = Quaternion.LookRotation(shotLook - pos);
            }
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
                for (int i = 0; i < 14 && Solidify.Inside(pos, out _); i++) pos = Vector3.MoveTowards(pos, look, 0.6f);
            }
            transform.SetPositionAndRotation(pos, rot);
            if (hidden.Count > 0) ShowAll();
            if (minimapCam)
            {
                minimapCam.transform.position = (orbitMode ? orbitCenter : focus) + Vector3.up * 40f;
                minimapCam.transform.rotation = Quaternion.Euler(90, yaw, 0);
            }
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
