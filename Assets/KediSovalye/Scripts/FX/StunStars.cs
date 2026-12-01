using UnityEngine;

namespace KediSovalye
{
    /// <summary>Sersemleme efekti: başın üstünde dönen parlak sarı yıldızlar (çizgi film tarzı) + hafif ışık.</summary>
    public class StunStars : MonoBehaviour
    {
        Transform ring;
        float t;

        public static StunStars Attach(Transform target, float height)
        {
            var go = new GameObject("SersemYildizlar");
            go.transform.SetParent(target, false);
            go.transform.localPosition = Vector3.up * height;
            var s = go.AddComponent<StunStars>();
            s.ring = new GameObject("halka").transform; s.ring.SetParent(go.transform, false);
            var mat = Mat.FxAdd(new Color(1f, 0.92f, 0.35f, 1f), Tex.Spark());
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2;
                KS.Part(s.ring, KS.Quad, mat, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.45f, Vector3.one * 0.32f, shadows: false);
            }
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.9f, 0.4f); l.range = 2.5f; l.intensity = 1.2f; l.shadows = LightShadows.None;
            return s;
        }

        void Update()
        {
            t += Time.deltaTime;
            ring.localRotation = Quaternion.Euler(Mathf.Sin(t * 2f) * 12f, t * 220f, 0);
            var cam = CameraRig.I ? CameraRig.I.cam.transform : null;
            foreach (Transform c in ring)
            {
                if (cam) c.rotation = cam.rotation;
                c.localScale = Vector3.one * (0.28f + 0.06f * Mathf.Sin(t * 8f + c.GetSiblingIndex()));
            }
        }
    }
}
