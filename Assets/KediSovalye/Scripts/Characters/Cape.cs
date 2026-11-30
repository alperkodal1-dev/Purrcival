using UnityEngine;

namespace KediSovalye
{
    /// <summary>Rüzgârda dalgalanan pelerin (vertex animasyonu).</summary>
    [RequireComponent(typeof(MeshFilter))]
    public class Cape : MonoBehaviour
    {
        public Rig rig;
        public float length = 0.7f;
        public float flutter = 1f;
        Mesh mesh;
        Vector3[] basePos, work;
        float seed;
        float smoothSpeed;

        public void Init(Mesh m, Vector3[] baseP)
        {
            mesh = m;
            basePos = baseP;
            work = new Vector3[baseP.Length];
            seed = Random.value * 10f;
        }

        void LateUpdate()
        {
            if (mesh == null) return;
            float sp = rig ? rig.speed01 : 0f;
            smoothSpeed = Mathf.Lerp(smoothSpeed, sp, Time.deltaTime * 4f);
            float t = Time.time * (2.2f + smoothSpeed * 4f) + seed;
            for (int i = 0; i < basePos.Length; i++)
            {
                var p = basePos[i];
                float fy = Mathf.Clamp01(-p.y / length);
                float wave = Mathf.Sin(t + fy * 4f + p.x * 6f) * 0.035f * fy * flutter;
                float back = -(fy * fy) * (0.05f + smoothSpeed * 0.42f) * flutter;
                float lift = (fy * fy) * smoothSpeed * 0.18f * flutter;
                work[i] = new Vector3(p.x + Mathf.Sin(t * 0.7f + fy * 3f) * 0.01f * fy, p.y + lift, p.z + back + wave);
            }
            mesh.vertices = work;
            mesh.RecalculateNormals();
        }
    }
}
