using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Bölüm atmosferi: zemin, ışık, sis, ortam rengi, dağınık süsler.</summary>
    public static class LevelBuilder
    {
        public class Theme
        {
            public string name;   // zemin dokuları: Resources/Ground/{name}_Grass, _Path, _Dirt
            public Color grassA, grassB, dirt, fog, ambientSky, ambientEquator, ambientGround, sun;
            public float sunIntensity = 1.2f, fogStart = 30, fogEnd = 75;
            public Vector3 sunEuler = new Vector3(50, -35, 0);
            public Color tuft;
            public bool flowers = true;
        }

        public static readonly Theme Village = new Theme
        {
            name = "Village",
            grassA = KS.Hex("4f7d34"), grassB = KS.Hex("88a94a"), dirt = KS.Hex("9a7a52"), fog = KS.Hex("e0b98a"),
            ambientSky = KS.Hex("ffd9b0"), ambientEquator = KS.Hex("b88f6e"), ambientGround = KS.Hex("4a3b2f"),
            sun = KS.Hex("ffd7a1"), sunIntensity = 1.35f, sunEuler = new Vector3(38, -40, 0), tuft = KS.Hex("6a9a3a")
        };

        public static readonly Theme Forest = new Theme
        {
            name = "Forest",
            grassA = KS.Hex("2c5a3a"), grassB = KS.Hex("4d7a45"), dirt = KS.Hex("6f6a5a"), fog = KS.Hex("5f8f8c"),
            ambientSky = KS.Hex("9fd6e0"), ambientEquator = KS.Hex("4f7d76"), ambientGround = KS.Hex("1e2e2a"),
            sun = KS.Hex("c9f0ff"), sunIntensity = 1.0f, sunEuler = new Vector3(55, 20, 0), tuft = KS.Hex("3f7a4a"), fogStart = 22, fogEnd = 60
        };

        public static readonly Theme Castle = new Theme
        {
            name = "Castle",
            grassA = KS.Hex("3a3640"), grassB = KS.Hex("5a5560"), dirt = KS.Hex("4a4048"), fog = KS.Hex("2a1f3d"),
            ambientSky = KS.Hex("7e6aa8"), ambientEquator = KS.Hex("3d3150"), ambientGround = KS.Hex("16121c"),
            sun = KS.Hex("b9a6ff"), sunIntensity = 0.75f, sunEuler = new Vector3(60, 140, 0), tuft = KS.Hex("4a4a3a"), flowers = false, fogStart = 25, fogEnd = 65
        };

        public static readonly Theme Mountain = new Theme
        {
            name = "Mountain",
            grassA = KS.Hex("5b5a55"), grassB = KS.Hex("8a8880"), dirt = KS.Hex("6e6250"), fog = KS.Hex("c9b79a"),
            ambientSky = KS.Hex("ffe2b8"), ambientEquator = KS.Hex("9c8a72"), ambientGround = KS.Hex("3a3128"),
            sun = KS.Hex("ffd7a1"), sunIntensity = 1.25f, sunEuler = new Vector3(28, 60, 0), tuft = KS.Hex("7a7a5a"), flowers = false, fogStart = 30, fogEnd = 80
        };

        public static readonly Theme Eclipse = new Theme
        {
            name = "Volcano",
            grassA = KS.Hex("2a1d1a"), grassB = KS.Hex("4a2e22"), dirt = KS.Hex("5a2a14"), fog = KS.Hex("4a1608"),
            ambientSky = KS.Hex("ff8a4a"), ambientEquator = KS.Hex("8a3a1e"), ambientGround = KS.Hex("1a0a06"),
            sun = KS.Hex("ffb070"), sunIntensity = 0.9f, sunEuler = new Vector3(65, -120, 0), tuft = KS.Hex("3a2a20"), flowers = false, fogStart = 28, fogEnd = 75
        };

        public static Light Sun;

        public static void ApplyTheme(Theme th)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = th.fog;
            RenderSettings.fogStartDistance = th.fogStart;
            RenderSettings.fogEndDistance = th.fogEnd;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = th.ambientSky * 0.75f;
            RenderSettings.ambientEquatorColor = th.ambientEquator * 0.7f;
            RenderSettings.ambientGroundColor = th.ambientGround * 0.6f;
            if (Sun == null)
            {
                Sun = new GameObject("Gunes").AddComponent<Light>();
                Sun.type = LightType.Directional;
                Object.DontDestroyOnLoad(Sun.gameObject);
            }
            Sun.color = th.sun;
            Sun.intensity = th.sunIntensity;
            Sun.transform.rotation = Quaternion.Euler(th.sunEuler);
            Sun.shadows = SaveSystem.Data.quality == 0 ? LightShadows.Hard : LightShadows.Soft;
            Sun.shadowStrength = 0.75f;
            Sun.shadowBias = 0.04f;
            Sun.shadowNormalBias = 0.3f;
            RenderSettings.sun = Sun;
            if (CameraRig.I) CameraRig.I.cam.backgroundColor = th.fog;
        }

        public static void Ground(Transform root, Theme th, float size, List<Vector2[]> paths, float pathWidth, int seed)
        {
            last = (root, th, size, paths, pathWidth, seed);
            // Dikişsiz zemin dokuları varsa (Resources/Ground) tekrar eden dokulu Terrain; yoksa eski prosedürel doku
            if (!TiledGround(root, th, size, paths, pathWidth, seed))
            {
                var tex = Tex.Ground(seed, th.grassA, th.grassB, th.dirt, paths, size, pathWidth);
                var m = Mat.Lit(Color.white, 0, 0.12f, default, tex);
                var go = KS.Part(root, MeshGen.Ground(size, size, 8), m, Vector3.zero, Vector3.one, shadows: false, name: "Zemin");
                go.GetComponent<MeshRenderer>().receiveShadows = true;
            }
            // Ufka kadar uzanan koyu dış zemin
            KS.Part(root, MeshGen.Ground(size * 5, size * 5, 2), Mat.Lit(Color.Lerp(th.grassA, th.fog, 0.35f), 0, 0.05f), new Vector3(0, -0.05f, 0), Vector3.one, shadows: false, name: "DisZemin");
            World.Bounds = new Rect(-size / 2 + 1, -size / 2 + 1, size - 2, size - 2);
        }

        static (Transform root, Theme th, float size, List<Vector2[]> paths, float pathWidth, int seed) last;

        /// <summary>Bölüm kurulduktan sonra (tüm engeller yerindeyken) son zemine bölge dekorlarını serpiştirir.</summary>
        public static void DecorateLast(Vector3 heroSpawn)
        {
            if (last.root == null || last.th == null) return;
            Props.Scatter(last.root, last.th.name, last.size, last.paths, last.pathWidth, heroSpawn, last.seed + 404);
            last = default;
        }

        // ------------------------------------------------------------------ Dokulu zemin (Terrain)
        static readonly string[] BaseSuffixes = { "_Grass", "_Floor", "_Rock", "_Ground" };

        static Texture2D GroundTex(string name) => Resources.Load<Texture2D>("Ground/" + name);

        /// <summary>
        /// Bölge dokularıyla zemin: taban (çim/taş), yol ve isteğe bağlı toprak katmanı tekrar eden dokular olarak çizilir,
        /// yollar maskeyle yumuşakça harmanlanır (kenarı gürültüyle doğal). URP Terrain/Lit kullanır, mobilde hızlıdır.
        /// Dokular: Resources/Ground/{bölge}_Grass|_Floor|_Rock|_Ground, {bölge}_Path, {bölge}_Dirt (+ isteğe bağlı _Normal).
        /// </summary>
        static bool TiledGround(Transform root, Theme th, float size, List<Vector2[]> paths, float pathWidth, int seed)
        {
            if (string.IsNullOrEmpty(th.name)) return false;
            string baseName = null;
            Texture2D baseTex = null;
            foreach (var suf in BaseSuffixes)
            {
                baseTex = GroundTex(th.name + suf);
                if (baseTex != null) { baseName = th.name + suf; break; }
            }
            if (baseTex == null) return false;
            var mat = TerrainMaterial();
            if (mat == null) return false;

            var pathTex = GroundTex(th.name + "_Path");
            var dirtTex = GroundTex(th.name + "_Dirt");
            var layers = new List<TerrainLayer> { Layer(baseTex, GroundTex(baseName + "_Normal"), 5f) };
            int pathIdx = -1, dirtIdx = -1;
            if (pathTex != null) { pathIdx = layers.Count; layers.Add(Layer(pathTex, GroundTex(th.name + "_Path_Normal"), 3.5f)); }
            if (dirtTex != null) { dirtIdx = layers.Count; layers.Add(Layer(dirtTex, GroundTex(th.name + "_Dirt_Normal"), 4f)); }

            var td = new TerrainData { heightmapResolution = 33, alphamapResolution = 512 };
            td.size = new Vector3(size, 1f, size);
            td.terrainLayers = layers.ToArray();

            // Karışım haritası: yol mesafesi + gürültülü kenar; toprak katmanı ana alanda lekeler halinde
            int R = td.alphamapResolution, L = layers.Count;
            var map = new float[R, R, L];
            for (int y = 0; y < R; y++)
                for (int x = 0; x < R; x++)
                {
                    float wx = ((x + 0.5f) / R - 0.5f) * size;
                    float wz = ((y + 0.5f) / R - 0.5f) * size;
                    float n = Tex.Fbm(wx * 0.12f, wz * 0.12f, seed, 4);
                    float pathMix = 0;
                    if (pathIdx >= 0 && paths != null)
                    {
                        float pd = 999f;
                        foreach (var p in paths)
                            for (int i = 0; i < p.Length - 1; i++)
                                pd = Mathf.Min(pd, SegDist(new Vector2(wx, wz), p[i], p[i + 1]));
                        float edge = pathWidth + (n - 0.5f) * 1.6f;
                        pathMix = 1 - Mathf.Clamp01((pd - edge) / 1.1f);
                    }
                    float dirtMix = dirtIdx >= 0 ? Mathf.Clamp01((Tex.Fbm(wx * 0.07f, wz * 0.07f, seed + 7, 3) - 0.58f) * 3f) * (1 - pathMix) : 0;
                    // Yol kenarına doğru hafif toprak geçişi (yol çimin içine "batmış" görünür)
                    if (dirtIdx >= 0 && pathIdx >= 0) dirtMix = Mathf.Max(dirtMix, Mathf.Sin(pathMix * Mathf.PI) * 0.35f);
                    float baseW = Mathf.Max(0, 1 - pathMix - dirtMix);
                    map[y, x, 0] = baseW;
                    if (pathIdx >= 0) map[y, x, pathIdx] = pathMix;
                    if (dirtIdx >= 0) map[y, x, dirtIdx] = dirtMix;
                    float sum = baseW + pathMix + dirtMix;
                    if (sum > 0.0001f) for (int l = 0; l < L; l++) map[y, x, l] /= sum;
                    else map[y, x, 0] = 1;
                }
            td.SetAlphamaps(0, 0, map);

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Zemin";
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(-size / 2, 0, -size / 2);
            var col = go.GetComponent<TerrainCollider>();
            if (col) Object.Destroy(col);   // oyun fizik kullanmaz (World), çarpıştırıcıya gerek yok
            var terrain = go.GetComponent<Terrain>();
            terrain.materialTemplate = mat;
            terrain.basemapDistance = 400f;     // uzakta düşük çözünürlüklü taban haritasına geçmesin
            terrain.heightmapPixelError = 8f;
            terrain.drawTreesAndFoliage = false;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return true;
        }

        static TerrainLayer Layer(Texture2D diffuse, Texture2D normal, float tile)
        {
            var l = new TerrainLayer { diffuseTexture = diffuse, tileSize = new Vector2(tile, tile), smoothness = 0.05f, metallic = 0f };
            if (normal != null) { l.normalMapTexture = normal; l.normalScale = 1f; }
            return l;
        }

        static Material terrainMat;
        static Material TerrainMaterial()
        {
            if (terrainMat != null) return terrainMat;
            var m = Resources.Load<Material>("Materials/KS_TerrainLit");
            if (m != null) return terrainMat = m;
            var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            return terrainMat = sh != null ? new Material(sh) : null;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float tt = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * tt);
        }

        /// <summary>Kenarlara orman duvarı: oyuncuya alanın sınırını doğal gösterir.</summary>
        public static void TreeBorder(Transform root, float size, KS.Rng r, bool pine, float density = 1f, List<Vector2> gaps = null)
        {
            float h = size / 2;
            for (float p = -h; p <= h; p += 2.6f / density)
            {
                foreach (var side in new[] { 0, 1, 2, 3 })
                {
                    Vector3 pos = side switch
                    {
                        0 => new Vector3(p, 0, h - 1.5f),
                        1 => new Vector3(p, 0, -h + 1.5f),
                        2 => new Vector3(h - 1.5f, 0, p),
                        _ => new Vector3(-h + 1.5f, 0, p)
                    };
                    pos += new Vector3(r.Range(-1, 1), 0, r.Range(-1, 1));
                    bool inGap = false;
                    if (gaps != null) foreach (var g in gaps) if (Vector2.Distance(new Vector2(pos.x, pos.z), g) < 4f) inGap = true;
                    if (inGap) continue;
                    Props.Tree(root, pos, r, pine || r.Next() < 0.3f);
                    if (r.Next() < 0.5f) Props.Tree(root, pos + new Vector3(r.Range(-2, 2), 0, r.Range(-2, 2)) * 1.2f + (pos.normalized * 2.5f), r, pine);
                }
            }
        }

        public static void Scatter(Transform root, Theme th, float size, KS.Rng r, int count, List<Vector2[]> avoidPaths, float pathWidth)
        {
            float h = size / 2 - 3;
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(r.Range(-h, h), 0, r.Range(-h, h));
                if (NearPath(p, avoidPaths, pathWidth + 0.5f)) continue;
                if (World.Blocked(p, 0.3f)) continue;
                float k = r.Next();
                if (k < 0.6f) Props.GrassTuft(root, p, r, th.tuft);
                else if (k < 0.85f && th.flowers) Props.Flower(root, p, r);
                else Props.Rock(root, p, r, 0.35f, false);
            }
        }

        public static bool NearPath(Vector3 p, List<Vector2[]> paths, float w)
        {
            if (paths == null) return false;
            var q = new Vector2(p.x, p.z);
            foreach (var path in paths)
                for (int i = 0; i < path.Length - 1; i++)
                {
                    var a = path[i]; var b = path[i + 1];
                    var ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                    if (Vector2.Distance(q, a + ab * t) < w) return true;
                }
            return false;
        }

        /// <summary>
        /// Uzak arka plan: Resources/Backdrops/{name} panoramik görseli, haritayı çevreleyen içten görünen silindire sarılır.
        /// Görsel yoksa hiçbir şey yapmaz.
        /// </summary>
        public static void Backdrop(Transform root, string name, float radius, float height, float baseY = -2f)
        {
            var tex = Resources.Load<Texture2D>("Backdrops/" + name);
            if (tex == null) return;
            const int seg = 64;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = (float)i / seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                v.Add(d * radius + Vector3.up * baseY); v.Add(d * radius + Vector3.up * (baseY + height));
                float u = (float)i / seg * 2f;   // panorama iki kez tekrar eder
                uv.Add(new Vector2(u, 0)); uv.Add(new Vector2(u, 1));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2;
                t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a + 1); t.Add(a + 3); t.Add(a + 2);   // içe bakan yüzler
            }
            var m = new Mesh { name = "Backdrop" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            var go = new GameObject("ArkaPlan_" + name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.Unlit(tex);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            tex.wrapMode = TextureWrapMode.Repeat;
            if (CameraRig.I) CameraRig.I.cam.farClipPlane = Mathf.Max(CameraRig.I.cam.farClipPlane, radius * 2.5f);
            RenderSettings.fogEndDistance = Mathf.Max(RenderSettings.fogEndDistance, radius * 1.3f);
        }

        /// <summary>Ateş böcekleri / uçuşan kıvılcımlar (atmosfer).</summary>
        public static void Ambient(Transform root, Color c, float size)
        {
            var ps = Fx.Loop(root, new Vector3(0, 1.5f, 0), c, 25, 0.25f, 0.12f, 6f, -0.02f, size * 0.4f, true);
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(size * 0.8f, 2f, size * 0.8f);
        }
    }
}
