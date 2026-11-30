using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Pelerin rüzgârı: modeldeki pelerin kemiklerini (mixamorig:CapeL1/L2, CapeR1/R2; Tools/blender/cape_bones.py) animasyondan
    /// sonra döndürür. Durunca hafif esinti, koşarken hıza göre geriye savrulma, iki yarı farklı ritimde dalgalanır.
    /// Fizik yok (Unity Cloth ölçeklenmiş modelde mesh'i bozuyordu); mobilde ucuz.
    /// </summary>
    [DefaultExecutionOrder(80)]
    public class CapeWind : MonoBehaviour
    {
        public float wind = 0.35f;     // esinti gücü (menüde daha sert)
        readonly Transform[] up = new Transform[2], lo = new Transform[2];
        readonly Quaternion[] upRest = new Quaternion[2], loRest = new Quaternion[2];
        Vector3 lastPos;
        float speedSm, seed, windSm;
        bool ok;

        void Start()
        {
            string[] s = { "L", "R" };
            for (int i = 0; i < 2; i++)
            {
                up[i] = Models.FindDeep(transform, "mixamorig:Cape" + s[i] + "1");
                lo[i] = Models.FindDeep(transform, "mixamorig:Cape" + s[i] + "2");
                if (up[i] == null || lo[i] == null) { enabled = false; return; }
                upRest[i] = up[i].localRotation; loRest[i] = lo[i].localRotation;
            }
            lastPos = transform.position;
            seed = Random.value * 10f;
            windSm = wind;
            ok = true;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!ok || dt <= 0f) return;
            var vel = (transform.position - lastPos) / dt; lastPos = transform.position;
            float sp = Mathf.Min(12f, Vector3.ProjectOnPlane(vel, Vector3.up).magnitude);
            speedSm = Mathf.Lerp(speedSm, sp, 1f - Mathf.Exp(-dt * 4f));
            windSm = Mathf.Lerp(windSm, wind, 1f - Mathf.Exp(-dt * 3f));
            float t = Time.time;
            Vector3 right = transform.right, fwd = transform.forward;
            for (int i = 0; i < 2; i++)
            {
                float n = Mathf.Sin(t * 2.1f + seed + i * 1.7f) * 0.6f + Mathf.Sin(t * 3.7f + seed * 2f + i) * 0.4f;
                float lift = Mathf.Clamp(speedSm * 7f, 0f, 48f) + windSm * (10f + 9f * n);   // derece, geriye
                float side = windSm * 7f * Mathf.Sin(t * 1.3f + i * 2f + seed) * (i == 0 ? 1f : -1f);
                up[i].localRotation = upRest[i];
                up[i].rotation = Quaternion.AngleAxis(lift, right) * Quaternion.AngleAxis(side, fwd) * up[i].rotation;
                lo[i].localRotation = loRest[i];
                float n2 = Mathf.Sin(t * 4.3f + seed + i * 2.3f);
                lo[i].rotation = Quaternion.AngleAxis(lift * 0.55f + windSm * 6f * n2, right) * lo[i].rotation;
            }
        }
    }
}
