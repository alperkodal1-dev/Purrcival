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
        public float pitch = 48f, yaw = 0f, distance = 11.5f;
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

        /// <summary>Sinematik: kamera konumunu/açısını doğrudan dışarıdan alır (giriş sahnesi). Sarsıntı çalışmaya devam eder.</summary>
        public bool manual;
        public Vector3 manualPos;
        public Quaternion manualRot = Quaternion.identity;

        public void SnapTo(Vector3 p) { focus = p; orbitMode = false; manual = false; Apply(0); }

        /// <summary>Showcase kadrajının şu anki kamera pozu (sinematikten menüye kesintisiz geçiş için).</summary>
        public void ShowcasePose(Vector3 center, float dist, float pitchDeg, out Vector3 pos, out Quaternion rot)
        {
            float tt = Time.unscaledTime;
            rot = Quaternion.Euler(pitchDeg + Mathf.Sin(tt * 0.31f) * 0.6f, Mathf.Sin(tt * 0.17f) * 3f, 0);
            pos = center - rot * Vector3.forward * dist;
        }

        public void Orbit(Vector3 center, float dist) { manual = false; orbitMode = true; showcase = false; orbitCenter = center; distance = dist; }
        bool showcase; float showPitch;
        /// <summary>Giriş ekranı: sabit kadraj, çok hafif nefes alan kamera.</summary>
        public void Showcase(Vector3 center, float dist, float pitchDeg) { manual = false; orbitMode = true; showcase = true; orbitCenter = center; distance = dist; showPitch = pitchDeg; }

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
            // Yakınlaştırma: fare tekerleği / iki parmak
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
            if (manual)
            {
                var mp = manualPos;
                if (shakeT > 0)
                {
                    shakeT -= dt;
                    mp += Random.insideUnitSphere * shakeAmt * Mathf.Clamp01(shakeT * 4f);
                    if (shakeT <= 0) shakeAmt = 0;
                }
                transform.SetPositionAndRotation(mp, manualRot);
                return;
            }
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
                    rot = Quaternion.Euler(18f, orbitAngle, 0);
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
            if (shakeT > 0)
            {
                shakeT -= dt;
                pos += Random.insideUnitSphere * shakeAmt * Mathf.Clamp01(shakeT * 4f);
                if (shakeT <= 0) shakeAmt = 0;
            }
            transform.SetPositionAndRotation(pos, rot);
            if (minimapCam)
            {
                minimapCam.transform.position = (orbitMode ? orbitCenter : focus) + Vector3.up * 40f;
                minimapCam.transform.rotation = Quaternion.Euler(90, yaw, 0);
            }
        }
    }
}
