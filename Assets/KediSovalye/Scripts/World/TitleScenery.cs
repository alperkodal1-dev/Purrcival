using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Ana menünün gece manzarası: sise doğru solan üç katman dağ silsilesi (karlı zirveler), büyük parlayan ay ve yıldızlar.
    /// Hepsi koddan, konumlar sahne kökünde yerel; kamera +Z'ye bakar, katmanlar kameranın karşısında yatay şeritler olarak durur.
    /// </summary>
    /// <summary>Giriş göğü panosu: her karede kameraya göre yerleşir (alt kenar = uzak zemin çizgisi, üst kenar = ekran tepesi).</summary>
    public class TitleSkyFit : MonoBehaviour
    {
        public Transform root; public float aspect = 2.87f;
        const float Dist = 150f, GroundEdge = 100f;
        void LateUpdate()
        {
            var cam = CameraRig.I != null && CameraRig.I.cam != null ? CameraRig.I.cam : Camera.main;
            if (cam == null || root == null) return;
            var cp = cam.transform.position;
            float zPlane = root.position.z + Dist;
            var top = cam.ViewportPointToRay(new Vector3(0.5f, 1.02f, 0f)).direction;
            if (top.z < 0.05f) return;
            float yTop = cp.y + top.y * (zPlane - cp.z) / top.z;
            var edge = new Vector3(cp.x, root.position.y, root.position.z + GroundEdge);
            if (edge.z - cp.z < 1f) return;
            float yBot = cp.y + (edge.y - cp.y) * (zPlane - cp.z) / (edge.z - cp.z) - 3f;   // biraz aşağı: tepe siluetinin arkasından başlasın
            float h = Mathf.Max(10f, yTop - yBot);
            transform.position = new Vector3(cp.x, yBot, zPlane);
            transform.rotation = Quaternion.identity;
            transform.localScale = new Vector3(h * aspect, h, 1f);
        }
    }

    /// <summary>
    /// Giriş ekranı tablosu (3.12, kullanıcı: "arka plan ChatGPT'de ürettiğimiz gibi görünecek"): ekranı tam kaplayan (aspect-fill)
    /// pano, her karede kameranın önüne, karakterlerin çok arkasına yerleşir. Kamera dönse/yaklaşsa da tablo hep tam görünür.
    /// </summary>
    public class TitlePaintFit : MonoBehaviour
    {
        public float aspect = 16f / 9f, dist = 190f;
        void LateUpdate()
        {
            var cam = CameraRig.I != null && CameraRig.I.cam != null ? CameraRig.I.cam : Camera.main;
            if (cam == null) return;
            float d = Mathf.Min(dist, cam.farClipPlane * 0.9f);
            float h = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), w = h * cam.aspect;
            if (w / h > aspect) h = w / aspect; else w = h * aspect;   // ekranı taşmadan değil, boşluksuz kapla
            transform.SetPositionAndRotation(cam.transform.position + cam.transform.forward * d, cam.transform.rotation);
            transform.localScale = new Vector3(w * 1.01f, h * 1.01f, 1f);
        }

        public static GameObject Create(Transform root, Texture2D art)
        {
            var q = new GameObject("GirisTablosu");
            q.transform.SetParent(root, false);
            q.AddComponent<MeshFilter>().sharedMesh = KS.Quad;
            var mr = q.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(Mat.FxAlpha(Color.white, art)) { renderQueue = 2501 };   // skybox'tan sonra, derinlik testiyle karakterlerin arkasında
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            q.AddComponent<TitlePaintFit>().aspect = art.width / (float)art.height;
            return q;
        }
    }

    public static class TitleScenery
    {
        public static void Build(Transform root)
        {
            // Hazır çizim gökyüzü (Resources/Backdrops/TitleSky): ay, yıldızlar, ufukta ağaç siluetleri.
            // Kameranın tam arkasına dev bir pano olarak konur; sisten etkilenmeyen malzeme.
            var art = Resources.Load<Texture2D>("Backdrops/TitleSky");
            if (art != null)
            {
                // 3.12 (kullanıcı: "giriş ekranı arka planı için ChatGPT'den bir şey oluştur"): ay, sisli dağlar, ışıklı şato.
                // Görsel önceden kırpıldı (üst %62: gök + şato + sis; kenarları ve altı saydama eriyor). Görünen gök bandı çok geniş ve
                // alçak olduğundan sabit boyutlu pano kadraja sığmıyordu → TitleSkyFit her karede kameraya göre yerleştirir:
                // alt kenar uzak zemin çizgisinde (ufuk), üst kenar ekranın tepesinde (gökyüzü gibi; kamera dönünce kayar, kaçmaz).
                var m = new Mesh { name = "CizimGokyuzu" };
                m.vertices = new[] { new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 1f, 0), new Vector3(0.5f, 1f, 0) };
                m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                m.triangles = new[] { 0, 2, 1, 1, 2, 3 };   // kameraya (-Z) bakan yüz
                m.RecalculateBounds();
                var q = new GameObject("CizimGokyuzu");
                q.transform.SetParent(root, false);
                q.transform.localPosition = new Vector3(0, -6f, 150f);
                q.transform.localScale = new Vector3(330f, 330f * art.height / art.width, 1f);
                q.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = q.AddComponent<MeshRenderer>();
                mr.sharedMaterial = new Material(Mat.FxAlpha(Color.white, art)) { renderQueue = 2501 };   // skybox'tan sonra (önce çizilirse skybox üstüne boyar), derinlik testiyle sahnenin arkasında kalır
                var fit = q.AddComponent<TitleSkyFit>(); fit.root = root; fit.aspect = art.width / (float)art.height;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Ridge(root, new Vector3(-6f, 0, 46f), 180f, 4.5f, 0.045f, 39, KS.Hex("26314f"), KS.Hex("8e9ec2"), 0.86f);   // yakın tepe: zeminle görsel arasında geçiş
                return;
            }
            // Uzaktan yakına: açık-mavi (sisli) → koyu lacivert
            Sky(root, new Vector3(0, 0, 140f));
            // Tepeler ufukla logo arasındaki bantta kalsın (kamera ~2 m yükseklikte, dikey görüş 40°)
            Ridge(root, new Vector3(0, 0, 86f), 260f, 12f, 0.02f, 7, KS.Hex("5a6e96"), KS.Hex("b9c8e6"), 0.8f);
            Ridge(root, new Vector3(10f, 0, 64f), 220f, 7.5f, 0.03f, 21, KS.Hex("3c4d74"), KS.Hex("a9b9da"), 0.82f);
            Ridge(root, new Vector3(-6f, 0, 46f), 180f, 4.5f, 0.045f, 39, KS.Hex("26314f"), KS.Hex("8e9ec2"), 0.86f);
            Moon(root, new Vector3(28f, 17f, 96f), 4f);
            Stars(root, new Vector3(0, 0, 110f), 220, 11);
        }

        /// <summary>Gece göğü: ufukta açık mavi, tepede koyu lacivert (köşe renkleriyle gradyan; sisten etkilenmez).</summary>
        static void Sky(Transform root, Vector3 center)
        {
            float w = 520f; float[] ys = { -30f, 8f, 40f, 170f };
            Color[] cs = { KS.Hex("3d5c8c"), KS.Hex("2c4675"), KS.Hex("16244a"), KS.Hex("060a18") };
            var v = new List<Vector3>(); var cols = new List<Color>(); var tris = new List<int>();
            for (int i = 0; i < ys.Length; i++) { v.Add(new Vector3(-w / 2, ys[i], 0)); v.Add(new Vector3(w / 2, ys[i], 0)); cols.Add(cs[i]); cols.Add(cs[i]); }
            for (int i = 0; i < ys.Length - 1; i++) { int a = i * 2; tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            var m = new Mesh { name = "GeceGogu" };
            m.SetVertices(v); m.SetColors(cols); m.SetTriangles(tris, 0); m.RecalculateBounds();
            var go = new GameObject("GeceGogu");
            go.transform.SetParent(root, false);
            go.transform.localPosition = center;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(Mat.FxAlpha(Color.white));   // kendi kopyası (ortak materyalin sırası değişmesin)
            mr.sharedMaterial.renderQueue = 1000;   // en arkada (gökyüzü)
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Dağ şeridi: gürültüyle sivri zirveler; yüksek yerlerde ayrı bir kar şeridi.</summary>
        static void Ridge(Transform root, Vector3 center, float width, float height, float freq, int seed, Color col, Color snow, float snowLine)
        {
            const int N = 140;
            var ridge = new float[N + 1];
            for (int i = 0; i <= N; i++)
            {
                float x = (i / (float)N - 0.5f) * width;
                float n = Tex.Fbm(x * freq + seed, seed * 0.37f, seed, 4);
                float sharp = 1f - Mathf.Abs(Tex.Fbm(x * freq * 2.3f + seed * 1.7f, 0.5f, seed + 3, 3) * 2f - 1f);   // sırt gürültüsü
                ridge[i] = height * (0.35f + 0.65f * Mathf.Pow(Mathf.Clamp01(n * 0.7f + sharp * 0.5f), 1.6f));
            }
            Strip(root, center, width, ridge, i => -12f, col, "Dag");
            // Kar: tepe çizgisinin hemen altı, sadece kar hattının üstündeki zirvelerde
            float line = height * snowLine;
            Strip(root, center + new Vector3(0, 0, -0.05f), width, ridge,
                i => ridge[i] > line ? ridge[i] - (ridge[i] - line) * 0.4f : ridge[i] + 0.01f, snow, "Kar", true);
        }

        static void Strip(Transform root, Vector3 center, float width, float[] top, System.Func<int, float> bottom, Color col, string name, bool skipFlat = false)
        {
            int N = top.Length - 1;
            var v = new List<Vector3>(); var tris = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float x = (i / (float)N - 0.5f) * width;
                v.Add(new Vector3(x, top[i], 0)); v.Add(new Vector3(x, bottom(i), 0));
            }
            for (int i = 0; i < N; i++)
            {
                int a = i * 2;
                if (skipFlat && top[i] - bottom(i) < 0.05f && top[i + 1] - bottom(i + 1) < 0.05f) continue;
                tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = center;   // yerel (root = sahne merkezi)
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.Lit(col, 0, 0.05f, col * (name == "Kar" ? 0.3f : 0.45f));   // hafif kendi ışığı: siluet ve karlı tepeler okunur kalsın
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        static void Moon(Transform root, Vector3 p, float r)
        {
            var moon = KS.Part(root, KS.Sphere, Mat.Lit(KS.Hex("e8f0ff"), 0, 0.2f, KS.Hex("cfe0ff") * 2.4f), p, Vector3.one * r * 2f, shadows: false, name: "Ay");
            // Hale: kameraya bakan yumuşak parıltı
            var halo = KS.Part(root, KS.Quad, Mat.FxAdd(new Color(0.55f, 0.7f, 1f, 0.55f), Tex.SoftDot()), p + Vector3.forward * 1f, Vector3.one * r * 7f, shadows: false, name: "AyHalesi");
            halo.transform.rotation = Quaternion.identity;
        }

        static void Stars(Transform root, Vector3 center, int count, int seed)
        {
            var rng = new KS.Rng(seed);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>(); var cols = new List<Color>();
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(rng.Range(-160f, 160f), rng.Range(22f, 95f), rng.Range(-5f, 5f));
                float s = rng.Range(0.18f, 0.55f);
                int b = v.Count;
                v.Add(p + new Vector3(-s, -s, 0)); v.Add(p + new Vector3(s, -s, 0)); v.Add(p + new Vector3(s, s, 0)); v.Add(p + new Vector3(-s, s, 0));
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                var c = Color.Lerp(new Color(0.75f, 0.85f, 1f), Color.white, rng.Next()) * rng.Range(0.5f, 1f);
                for (int k = 0; k < 4; k++) cols.Add(c);
                tris.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            var m = new Mesh { name = "Yildizlar" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(cols); m.SetTriangles(tris, 0); m.RecalculateBounds();
            var go = new GameObject("Yildizlar");
            go.transform.SetParent(root, false);
            go.transform.localPosition = center;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAdd(Color.white, Tex.SoftDot());
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
