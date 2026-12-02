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

    /// <summary>Modeldeki pelerini gizler: pelerin kemikleri (CapeL1/R1) her kare sıfıra yakın ölçeklenir; köke bağlı köşeler kemik noktasına toplanır.</summary>
    [DefaultExecutionOrder(85)]
    public class CapeHide : MonoBehaviour
    {
        Transform[] bones;
        void Start()
        {
            var l = new System.Collections.Generic.List<Transform>();
            foreach (var n in new[] { "mixamorig:CapeL1", "mixamorig:CapeR1", "mixamorig:CapeL2", "mixamorig:CapeR2" }) { var b = Models.FindDeep(transform, n); if (b) l.Add(b); }
            bones = l.ToArray();
        }
        void LateUpdate() { if (bones != null) foreach (var b in bones) if (b) b.localScale = Vector3.one * 0.0001f; }
    }

    /// <summary>
    /// Kedinin pelerinini siler: pelerin modelle tek parça (aynı doku), köşeleri kısmen pelerin kemiklerine bağlı.
    /// Pelerin kemiklerine ağırlığı eşiği aşan üçgenler bellekteki mesh kopyasından çıkarılır (model dosyası değişmez).
    /// </summary>
    public class CapeStrip : MonoBehaviour
    {
        static Mesh cached;
        void Awake()
        {
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = smr.sharedMesh; if (m == null || !m.isReadable) continue;
                if (cached == null) cached = Strip(m, smr.bones);
                if (cached != null) smr.sharedMesh = cached;
            }
        }
        /// <summary>Kural (Blender'da denendi): gövdenin ARKA yarısında, boyun altı–diz üstü arasında, dokusu doygun mavi (pelerin rengi) olan üçgenler silinir.
        /// Arka yön: pelerin kemiklerine bağlı köşelerin ortalaması − bütün köşelerin ortalaması.</summary>
        static Mesh Strip(Mesh src, Transform[] bones)
        {
            var tex = Resources.Load<Texture2D>("Models/Tex/CatKnight_Base");
            if (tex == null || !tex.isReadable) { Debug.Log("[CapeStrip] doku okunamıyor"); return null; }
            var isCape = new bool[bones.Length]; for (int i = 0; i < bones.Length; i++) isCape[i] = bones[i] != null && bones[i].name.Contains("Cape");
            var vs = src.vertices; var uv = src.uv; var bw = src.boneWeights;
            if (uv == null || uv.Length != vs.Length) return null;
            // Yukarı eksen: mesh'in en uzun kenarı (Blender'dan gelen modellerde mesh z-yukarı kalabiliyor)
            var bsz = src.bounds.size; int ax = bsz.y >= bsz.x && bsz.y >= bsz.z ? 1 : (bsz.z >= bsz.x ? 2 : 0);
            Vector3 upV = ax == 1 ? Vector3.up : ax == 2 ? Vector3.forward : Vector3.right;
            Vector3 all = Vector3.zero, cape = Vector3.zero; int nc = 0; float minY = float.MaxValue, maxY = float.MinValue;
            for (int v = 0; v < vs.Length; v++)
            {
                float hv = vs[v][ax]; all += vs[v]; minY = Mathf.Min(minY, hv); maxY = Mathf.Max(maxY, hv);
                if (bw != null && bw.Length == vs.Length)
                {
                    var b = bw[v]; float w = (isCape[b.boneIndex0] ? b.weight0 : 0) + (isCape[b.boneIndex1] ? b.weight1 : 0) + (isCape[b.boneIndex2] ? b.weight2 : 0) + (isCape[b.boneIndex3] ? b.weight3 : 0);
                    if (w > 0.05f) { cape += vs[v]; nc++; }
                }
            }
            all /= vs.Length; if (nc == 0) return null; cape /= nc;
            var back = cape - all; back -= upV * Vector3.Dot(back, upV); back.Normalize();
            float hgt = Mathf.Max(0.001f, maxY - minY);
            var m = Object.Instantiate(src); m.name = src.name + "_pelerinsiz";
            int removed = 0;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var tri = m.GetTriangles(s); var keep = new System.Collections.Generic.List<int>(tri.Length);
                for (int t = 0; t < tri.Length; t += 3)
                {
                    int a = tri[t], b = tri[t + 1], c = tri[t + 2];
                    var cen = (vs[a] + vs[b] + vs[c]) / 3f; var cu = (uv[a] + uv[b] + uv[c]) / 3f;
                    float hy = (cen[ax] - minY) / hgt;
                    bool behind = Vector3.Dot(cen - all, back) > 0.02f * hgt;
                    if (behind && hy > 0.05f && hy < 0.82f)
                    {
                        Color.RGBToHSV(tex.GetPixelBilinear(cu.x, cu.y), out float h, out float sat, out float val);
                        if (h >= 0.5f && h <= 0.7f && sat > 0.4f) { removed++; continue; }
                    }
                    keep.Add(a); keep.Add(b); keep.Add(c);
                }
                m.SetTriangles(keep, s);
            }
            Debug.Log($"[CapeStrip] {removed} pelerin üçgeni çıkarıldı (yukarı ekseni {ax})");
            return m;
        }
    }
}
