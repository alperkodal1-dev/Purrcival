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
            // Sallanan çim (Terrain detayı): hücre başına en fazla çim, sağlıklı/kuru renk tonu (0 = çim yok)
            public int grassDensity;
            public Color grassHealthy = Color.white, grassDry = Color.white;
            // Sinematik renk ayarı (PostFX): genel ton, doygunluk, kontrast, pozlama, gölge/ışık renk ayrımı
            public Color grade = Color.white;
            public float saturation = 12f, contrast = 14f, exposure = 0.25f;
            public Color splitShadows = Color.grey, splitHighlights = Color.grey;
            // Karanlık bölgelerde kahramanı takip eden yumuşak ışık (0 = yok)
            public float heroLight;
        }

        public static readonly Theme Village = new Theme
        {
            name = "Village",
            grassDensity = 7, grassHealthy = KS.Hex("8fbf4a"), grassDry = KS.Hex("b9b25a"),
            grade = new Color(1f, 0.98f, 0.95f), saturation = 6f, contrast = 14f, exposure = 0.2f, splitShadows = KS.Hex("5f6b82"), splitHighlights = KS.Hex("b39f86"),
            grassA = KS.Hex("4f7d34"), grassB = KS.Hex("88a94a"), dirt = KS.Hex("9a7a52"), fog = KS.Hex("e0b98a"),
            ambientSky = KS.Hex("ffd9b0"), ambientEquator = KS.Hex("b88f6e"), ambientGround = KS.Hex("4a3b2f"),
            sun = KS.Hex("ffd7a1"), sunIntensity = 1.35f, sunEuler = new Vector3(38, -40, 0), tuft = KS.Hex("6a9a3a")
        };

        public static readonly Theme Forest = new Theme
        {
            name = "Forest",
            grassDensity = 6, grassHealthy = KS.Hex("5f9a55"), grassDry = KS.Hex("7f9a4a"),
            grade = new Color(0.94f, 1f, 0.98f), saturation = 10f, contrast = 18f, exposure = 0.15f, splitShadows = KS.Hex("3f6a72"), splitHighlights = KS.Hex("bfb48a"),
            grassA = KS.Hex("2c5a3a"), grassB = KS.Hex("4d7a45"), dirt = KS.Hex("6f6a5a"), fog = KS.Hex("5f8f8c"),
            ambientSky = KS.Hex("9fd6e0"), ambientEquator = KS.Hex("4f7d76"), ambientGround = KS.Hex("1e2e2a"),
            sun = KS.Hex("c9f0ff"), sunIntensity = 1.0f, sunEuler = new Vector3(55, 20, 0), tuft = KS.Hex("3f7a4a"), fogStart = 22, fogEnd = 60
        };

        public static readonly Theme Castle = new Theme
        {
            name = "Castle",
            // Ay ışığında kale: karanlık havası korunur ama zemin, karakterler ve düşmanlar net görünür
            heroLight = 2.4f, grade = new Color(0.97f, 0.94f, 1f), saturation = 4f, contrast = 12f, exposure = 0.95f, splitShadows = KS.Hex("4e4470"), splitHighlights = KS.Hex("c8c4e0"),
            grassA = KS.Hex("5e5a66"), grassB = KS.Hex("7e7886"), dirt = KS.Hex("6a5e68"), fog = KS.Hex("4a3e68"),
            ambientSky = KS.Hex("b4a6dc"), ambientEquator = KS.Hex("72658e"), ambientGround = KS.Hex("3a3248"),
            sun = KS.Hex("e6deff"), sunIntensity = 1.7f, sunEuler = new Vector3(55, 140, 0), tuft = KS.Hex("5a5a4a"), flowers = false, fogStart = 30, fogEnd = 80
        };

        public static readonly Theme Mountain = new Theme
        {
            name = "Mountain",
            grassDensity = 2, grassHealthy = KS.Hex("a6a05a"), grassDry = KS.Hex("c7b27a"),
            grade = new Color(1f, 0.96f, 0.9f), saturation = 6f, contrast = 15f, exposure = 0.25f, splitShadows = KS.Hex("55658a"), splitHighlights = KS.Hex("caa77f"),
            grassA = KS.Hex("5b5a55"), grassB = KS.Hex("8a8880"), dirt = KS.Hex("6e6250"), fog = KS.Hex("c9b79a"),
            ambientSky = KS.Hex("ffe2b8"), ambientEquator = KS.Hex("9c8a72"), ambientGround = KS.Hex("3a3128"),
            sun = KS.Hex("ffd7a1"), sunIntensity = 1.25f, sunEuler = new Vector3(28, 60, 0), tuft = KS.Hex("7a7a5a"), flowers = false, fogStart = 30, fogEnd = 80
        };

        public static readonly Theme Eclipse = new Theme
        {
            name = "Volcano",
            heroLight = 1.8f, grade = new Color(1f, 0.93f, 0.88f), saturation = 8f, contrast = 13f, exposure = 0.5f, splitShadows = KS.Hex("5a2a3a"), splitHighlights = KS.Hex("e08a4a"),
            grassA = KS.Hex("2a1d1a"), grassB = KS.Hex("4a2e22"), dirt = KS.Hex("5a2a14"), fog = KS.Hex("4a1608"),
            ambientSky = KS.Hex("ff8a4a"), ambientEquator = KS.Hex("8a3a1e"), ambientGround = KS.Hex("1a0a06"),
            sun = KS.Hex("ffc08a"), sunIntensity = 1.35f, sunEuler = new Vector3(78, -120, 0), tuft = KS.Hex("3a2a20"), flowers = false, fogStart = 28, fogEnd = 75
        };

        /// <summary>Ana menü: ay ışıklı gece. Güneş (ay) arkadan vurur, kahramanların kenarını aydınlatır.</summary>
        public static readonly Theme TitleNight = new Theme
        {
            grassA = KS.Hex("2a4a34"), grassB = KS.Hex("3d6a48"), dirt = KS.Hex("4a4a44"), fog = KS.Hex("1c2a44"),
            ambientSky = KS.Hex("5a78b8"), ambientEquator = KS.Hex("34466a"), ambientGround = KS.Hex("141a24"),
            sun = KS.Hex("b9ceff"), sunIntensity = 1.3f, sunEuler = new Vector3(32, 160, 0), tuft = KS.Hex("3f6a4a"), flowers = false,
            fogStart = 25, fogEnd = 140,
            grade = new Color(0.95f, 0.97f, 1.03f), saturation = 10f, contrast = 12f, exposure = 0.55f,
            splitShadows = KS.Hex("3a4f8a"), splitHighlights = KS.Hex("d9a96a")
        };

        public static Light Sun;
        /// <summary>Son uygulanan bölge teması.</summary>
        public static Theme Current;

        /// <summary>
        /// Gökyüzü: paket gökyüzü varsa (day / dusk / night / dark) kamerayı Skybox'a geçirir; yoksa düz sis rengi.
        /// </summary>
        public static void ApplySky(string kind)
        {
            var m = PackLinks.Sky(kind) ?? PackLinks.Sky("day") ?? OwnSky(kind);
            var cam = CameraRig.I != null ? CameraRig.I.cam : null;
            if (m != null)
            {
                RenderSettings.skybox = m;
                if (cam) cam.clearFlags = CameraClearFlags.Skybox;
            }
            else if (cam) cam.clearFlags = CameraClearFlags.SolidColor;
        }

        static Material ownSky;
        /// <summary>Kendi gökyüzümüz: Unity'nin yerleşik Skybox/Procedural shader'ı, bölüme göre renklendirilir.</summary>
        static Material OwnSky(string kind)
        {
            if (ownSky == null)
            {
                var baseMat = Resources.Load<Material>("Materials/KS_Sky");
                if (baseMat == null) return null;
                ownSky = new Material(baseMat);
            }
            // (gökyüzü tonu, yer rengi, parlaklık, atmosfer kalınlığı, güneş boyu)
            var (tint, ground, exposure, thick, sun) = kind switch
            {
                "dusk"  => (KS.Hex("e08a5a"), KS.Hex("4a3328"), 1.05f, 1.9f, 0.08f),
                "night" => (KS.Hex("4a5ea8"), KS.Hex("10131c"), 0.28f, 0.7f, 0.03f),
                "dark"  => (KS.Hex("7a4a8a"), KS.Hex("1c1018"), 0.55f, 2.4f, 0.0f),
                _       => (KS.Hex("8fb8ff"), KS.Hex("5a6a50"), 1.25f, 0.9f, 0.05f),
            };
            ownSky.SetColor("_SkyTint", tint);
            ownSky.SetColor("_GroundColor", ground);
            ownSky.SetFloat("_Exposure", exposure);
            ownSky.SetFloat("_AtmosphereThickness", thick);
            ownSky.SetFloat("_SunSize", sun);
            return ownSky;
        }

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
            Current = th;
            PostFX.I?.SetTheme(th);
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
            Props.Dress(last.root, last.th.name, last.paths, last.pathWidth, heroSpawn, last.seed);
            if (lastTerrain != null) AddGrass(lastTerrain, last.th, last.size, last.paths, last.pathWidth, last.seed + 77);
            last = default;
            lastTerrain = null;
        }

        static Terrain lastTerrain;
        /// <summary>Dokulu Terrain zemin kullanılıyor mu (eski koddan çim külahları ve çiçekler o zaman çizilmez).</summary>
        public static bool TiledGroundActive => lastTerrain != null;

        /// <summary>
        /// Rüzgârda sallanan çim (Terrain detayı): yollara, engellere (ev, kaya, ağaç...) girmez; gürültüyle öbek öbek dağılır.
        /// Köyde çiçekli öbekler de karışır. Grafik kalitesine göre yoğunluk ve görüş mesafesi düşer.
        /// </summary>
        static void AddGrass(Terrain t, Theme th, float size, List<Vector2[]> paths, float pathWidth, int seed, float densityMul = 1f)
        {
            if (th.grassDensity <= 0) return;
            var blades = GroundTex("GrassBlades");
            if (blades == null) return;
            var flowersTex = th.flowers ? GroundTex("GrassFlowers") : null;
            DetailPrototype Proto(Texture2D tex, float minH, float maxH) => new DetailPrototype
            {
                prototypeTexture = tex, renderMode = DetailRenderMode.Grass, usePrototypeMesh = false,
                minWidth = 0.45f, maxWidth = 0.8f, minHeight = minH, maxHeight = maxH, noiseSpread = 0.35f,
                healthyColor = th.grassHealthy, dryColor = th.grassDry
            };
            var protos = new List<DetailPrototype> { Proto(blades, 0.28f, 0.55f) };
            if (flowersTex != null) protos.Add(Proto(flowersTex, 0.3f, 0.5f));
            var td = t.terrainData;
            td.detailPrototypes = protos.ToArray();
            size = td.size.x;   // Terrain oynanış alanından büyük (GroundMargin): çim tüm zemine yayılır
            var c0 = t.transform.position + new Vector3(size / 2, 0, size / 2);   // terrain merkezi (arena uzakta olabilir)
            c0.y = 0;
            const int R = 384;
            td.SetDetailResolution(R, 16);
            td.wavingGrassAmount = 0.35f; td.wavingGrassSpeed = 0.45f; td.wavingGrassStrength = 0.45f;
            td.wavingGrassTint = Color.Lerp(th.grassHealthy, Color.white, 0.5f);

            var grass = new int[R, R];
            var flower = new int[R, R];
            var rng = new KS.Rng(seed);
            for (int y = 0; y < R; y++)
                for (int x = 0; x < R; x++)
                {
                    float wx = ((x + 0.5f) / R - 0.5f) * size, wz = ((y + 0.5f) / R - 0.5f) * size;
                    var p = new Vector3(wx, 0, wz) + c0;
                    if (NearPath(new Vector3(wx, 0, wz), paths, pathWidth + 0.7f)) continue;   // yollar terrain merkezine göre
                    if (World.Blocked(p, 0.25f)) continue;
                    float n = Tex.Fbm(wx * 0.18f, wz * 0.18f, seed, 3);
                    float k = Mathf.Clamp01((n - 0.32f) * 2.2f);   // öbekler ve arada açık çim
                    grass[y, x] = Mathf.RoundToInt(k * th.grassDensity * densityMul * (0.7f + 0.3f * rng.Next()));
                    if (flowersTex != null && n > 0.62f && rng.Next() < 0.35f) flower[y, x] = 1;
                }
            td.SetDetailLayer(0, 0, 0, grass);
            if (flowersTex != null) td.SetDetailLayer(0, 0, 1, flower);
            int q = SaveSystem.Data.quality;
            t.drawTreesAndFoliage = true;
            t.detailObjectDistance = q == 0 ? 30f : q == 1 ? 50f : 80f;   // arkadan kamerada çim ufukta "patlayarak" beliriyordu
            t.detailObjectDensity = q == 0 ? 0.45f : q == 1 ? 0.75f : 1f;
        }

        // ------------------------------------------------------------------ Dokulu zemin (Terrain)
        static readonly string[] BaseSuffixes = { "_Grass", "_Floor", "_Rock", "_Ground" };

        static Texture2D GroundTex(string name) => Resources.Load<Texture2D>("Ground/" + name);

        /// <summary>
        /// Bölge dokularıyla zemin: taban (çim/taş), yol ve isteğe bağlı toprak katmanı tekrar eden dokular olarak çizilir,
        /// yollar maskeyle yumuşakça harmanlanır (kenarı gürültüyle doğal). URP Terrain/Lit kullanır, mobilde hızlıdır.
        /// Dokular: Resources/Ground/{bölge}_Grass|_Floor|_Rock|_Ground, {bölge}_Path, {bölge}_Dirt (+ isteğe bağlı _Normal).
        /// </summary>
        /// <summary>
        /// Boss arenası zemini: büyütülmüş arena modelinin bulanık tabanının üstüne bölgenin dokulu zemini ve rüzgârda çim.
        /// Arena merkezinde, kenar payı olmadan; arenanın duvarları/yapıları üstünde kalır.
        /// </summary>
        /// <summary>
        /// Tripo arenasının dışında kalan zemin: arenanın kendi malzemesiyle (tapınak → mermer döşeme, taht → kale taşı,
        /// dağ → kaya, volkan → parlayan lav, köy → çim). Eskiden düz koyu renkti; kamera arenanın kenarına gelince kara boşluk gibi görünüyordu.
        /// Döndürür: arenanın içini de kaplıyorsa true (Terrain zemine gerek yok).
        /// </summary>
        public static bool ArenaOuter(Transform root, Vector3 center, string prop, float size)
        {
            Texture tex = null; float tile = 8f; Color tint = Color.white, emi = default; float smooth = 0.2f; bool coversInside = true;
            switch (prop)
            {
                case "TempleArena":
                    tex = Tex.Marble(41, KS.Hex("6f7686"), KS.Hex("4e5a72"), KS.Hex("2a2e38")); tile = 7f; smooth = 0.22f; tint = KS.Hex("aab4b0"); emi = KS.Hex("0c1018") * 0.4f; break;   // eski açık mermer gece ormanında bembeyaz ızgara gibi parlıyordu
                case "ThroneArena":
                    tex = Resources.Load<Texture2D>("Ground/Castle_Floor"); tile = 6f; tint = KS.Hex("c9c2d6"); emi = KS.Hex("1a1026") * 0.5f; break;
                case "MountainArena":
                    tex = Resources.Load<Texture2D>("Ground/Mountain_Rock"); tile = 9f; emi = KS.Hex("151a22") * 0.5f; break;
                case "VolcanoArena":
                    tex = Resources.Load<Texture2D>("Ground/Volcano_Ground"); tile = 8f; emi = KS.Hex("ff4a0a") * 0.35f; break;   // lav közü
                case "GnasherArena":
                    tex = Resources.Load<Texture2D>("Ground/Village_Grass"); tile = 9f; emi = KS.Hex("0d1a08") * 0.5f; coversInside = false; break;   // köy: içte çimli Terrain kalır
                default:
                    var th = Current; if (th == null) return false;
                    foreach (var suf in new[] { "_Grass", "_Floor", "_Rock", "_Ground" }) { tex = Resources.Load<Texture2D>("Ground/" + th.name + suf); if (tex != null) break; }
                    coversInside = false; break;
            }
            if (tex == null) return false;
            var mat = Mat.Lit(tint, 0f, smooth, emi, tex, new Vector2(size / tile, size / tile));
            KS.Part(root, MeshGen.Ground(size, size, 1), mat, center, Vector3.one, shadows: false, name: "ArenaDisZemin").GetComponent<MeshRenderer>().receiveShadows = true;
            return coversInside;
        }

        public static void ArenaGround(Transform root, Vector3 center, float size, int seed, float plazaR = 0f)
        {
            var th = Current;
            if (th == null) return;
            var keep = lastTerrain;
            // plazaR > 0: ortada yuvarlak taş döşeli meydan (yol dokusu; tek noktalı "yol" + genişlik = yarıçap)
            List<Vector2[]> plaza = plazaR > 0 ? new List<Vector2[]> { new[] { Vector2.zero, new Vector2(0.01f, 0) } } : null;
            if (!TiledGround(root, th, size, plaza, plazaR, seed, 0f, center + Vector3.up * 0.04f)) { lastTerrain = keep; return; }
            var t = lastTerrain;
            lastTerrain = keep;
            if (center.y > -0.01f) AddGrass(t, th, size, plaza, plazaR, seed + 3, 0.6f);   // model tabanının altındaysa çim tabandan fışkırmasın
        }

        /// <summary>
        /// Bölüm I boss arenası (koddan): Pawhaven'ın taş döşeli köy meydanı. Ortada savaş alanı boş; çevrede evler,
        /// fıçı-sandık yığınları, meşaleler, fare çetesinin mor sancakları, arkada orman. Kuzeyde kapı kemeri.
        /// </summary>
        /// <summary>
        /// Bölüm II boss arenası (koddan): Fısıldayan Orman'daki Ay Tapınağı avlusu. Yosunlu taş zemin, ortada parlayan hilal mühür
        /// (Gnawrath'ın büyüsüyle mora çalan çatlaklar), kırık sütun halkası, yıkık duvarlar, mavi alevli taş mangallar,
        /// bozulmanın kaynağı mor kristal kümeleri, kuzeyde sunak ve iki kedi heykeli, arkada orman.
        /// </summary>
        /// <summary>
        /// Ara Bölüm ejderha arenası: dağ zirvesindeki eski yemin tapınağı. Taş döşeli yuvarlak düzlük (dokulu zemin),
        /// kırık sütun halkası, kuzeyde Ay Taşı sunağı (Aldric ejderhayı buraya mühürler), kar öbekleri, kayalar,
        /// dış halkada sarp kayalıklar ve çam ormanı, rüzgârla savrulan kar.
        /// </summary>
        public static GameObject MountainSummitArena(Transform root, Vector3 c, float ringR, int seed)
        {
            var go = new GameObject("DagZirvesiArena");
            go.transform.SetParent(root, false);
            go.transform.position = c;
            var t = go.transform;
            var r = new KS.Rng(seed);
            Vector3 P(float ang, float rad) => c + new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad)) * rad;
            var moon = KS.Hex("9fdcff");
            var stone = Mat.Lit(Color.white, 0.05f, 0.25f, default, Tex.Stone(11, KS.Hex("6f747c"), KS.Hex("a9afb8"), 4));
            var snow = Mat.Lit(KS.Hex("eef4ff"), 0f, 0.35f);
            // Zeminde eski yemin halkası: soluk mavi rün çemberi + sekiz yönde gömülü taş
            KS.Part(t, MeshGen.Ring(5.6f, 5.8f, 64), Mat.FxAdd(new Color(moon.r, moon.g, moon.b, 0.45f)), c + Vector3.up * 0.06f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            KS.Part(t, MeshGen.Ring(2.8f, 2.95f, 48), Mat.FxAdd(new Color(moon.r, moon.g, moon.b, 0.35f)), c + Vector3.up * 0.06f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            for (int i = 0; i < 8; i++)
                KS.Part(t, KS.Cube, Mat.Lit(moon, 0, 0.5f, moon * 1.2f), P(i * 45f, 5.7f) + Vector3.up * 0.04f, new Vector3(0.4f, 0.05f, 0.4f), new Vector3(0, i * 45f, 0), shadows: false);
            // Kar öbekleri (yassı, kenarlara yakın)
            for (int i = 0; i < 22; i++)
            {
                var p = P(r.Range(0f, 360f), r.Range(ringR * 0.55f, ringR + 6f));
                KS.Part(t, KS.Sphere, snow, p + Vector3.up * 0.02f, new Vector3(r.Range(1.2f, 3f), 0.12f, r.Range(1f, 2.4f)), new Vector3(0, r.Range(0f, 360f), 0), shadows: false);
            }
            // Kırık sütun halkası (kuzey açık: sunak)
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f + 15f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 20f) continue;
                Props.Pillar(t, P(a, ringR + 1.4f), r, r.Range(3.8f, 5.5f), r.Next() < 0.5f);
            }
            // Kuzey: Ay Taşı sunağı (mavi ışık)
            var altar = P(0f, ringR + 3.5f);
            KS.Part(t, KS.Cylinder, stone, altar + Vector3.up * 0.4f, new Vector3(2.2f, 0.4f, 2.2f));
            KS.Part(t, KS.Cylinder, stone, altar + Vector3.up * 1.1f, new Vector3(1.1f, 0.35f, 1.1f));
            KS.Part(t, KS.Sphere, Mat.Lit(moon, 0.4f, 0.95f, moon * 3f), altar + Vector3.up * 1.9f, new Vector3(0.6f, 0.85f, 0.6f));
            var al = new GameObject("sunakIsigi").AddComponent<Light>(); al.transform.SetParent(t, false); al.transform.position = altar + Vector3.up * 2.5f;
            al.type = LightType.Point; al.color = moon; al.range = 14; al.intensity = 2.2f; al.shadows = LightShadows.None;
            Fx.Loop(t, altar + Vector3.up * 1.9f, moon, 14, 0.5f, 0.1f, 1.6f, -0.4f, 0.6f, true);
            World.Add(altar, 1.4f);
            // Kayalar: halka dışında öbek öbek (Tripo kaya modeli varsa o)
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f + r.Range(-6f, 6f);
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 18f) continue;
                Props.Rock(t, P(a, ringR + r.Range(4f, 7f)), r, r.Range(1.2f, 2.2f), false);
            }
            // Dış halka: sarp kayalıklar (büyük koyu kayalar) + karlı çamlar
            for (int i = 0; i < 20; i++)
            {
                float a = i * 18f + r.Range(-5f, 5f);
                Props.Rock(t, P(a, ringR + r.Range(10f, 13f)), r, r.Range(3f, 5f), false);
                Props.Tree(t, P(a + 9f, ringR + r.Range(14f, 19f)), r, true, KS.Hex("2f4f45"));
            }
            // Rüzgârla savrulan kar + soğuk ay ışığı
            Fx.Loop(t, c + Vector3.up * 4f, new Color(1f, 1f, 1f, 0.7f), 50, 0.1f, 0.06f, 5f, 0.4f, ringR + 6f, true);
            var ml = new GameObject("ayIsigi").AddComponent<Light>(); ml.transform.SetParent(t, false); ml.transform.position = c + Vector3.up * 8f;
            ml.type = LightType.Point; ml.color = KS.Hex("cfe0ff"); ml.range = 30; ml.intensity = 1.2f; ml.shadows = LightShadows.None;
            return go;
        }

        public static GameObject MoonTempleArena(Transform root, Vector3 c, float ringR, int seed)
        {
            var go = new GameObject("AyTapinagiArena");
            go.transform.SetParent(root, false);
            go.transform.position = c;
            var t = go.transform;
            var r = new KS.Rng(seed);
            Vector3 P(float ang, float rad) => c + new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad)) * rad;
            var moon = KS.Hex("8fd0ff"); var corrupt = KS.Hex("a04dff");
            var stone = Mat.Lit(Color.white, 0.05f, 0.25f, default, Tex.Stone(7, KS.Hex("7d8794"), KS.Hex("b5bec8"), 4));

            // Ortada hilal mühür: parlayan halkalar + hilal + rün taşları (zemine gömülü, savaşa engel değil)
            KS.Part(t, MeshGen.Ring(3.6f, 3.85f, 64), Mat.FxAdd(new Color(moon.r, moon.g, moon.b, 0.85f)), c + Vector3.up * 0.06f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            KS.Part(t, MeshGen.Ring(5.2f, 5.35f, 64), Mat.FxAdd(new Color(moon.r, moon.g, moon.b, 0.5f)), c + Vector3.up * 0.06f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            KS.Part(t, KS.Quad, Mat.FxAdd(new Color(moon.r, moon.g, moon.b, 0.45f), Tex.SoftDot()), c + Vector3.up * 0.07f, Vector3.one * 9f, new Vector3(90, 0, 0), shadows: false);
            for (int i = 0; i < 18; i++)   // hilal: kalın yay
            {
                float a = -150f + i * (300f / 17f) * 0.62f;
                var p = c + new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0, Mathf.Cos(a * Mathf.Deg2Rad)) * 2.2f + Vector3.left * 0.35f;
                KS.Part(t, KS.Cube, Mat.Lit(moon, 0, 0.6f, moon * 1.4f), p + Vector3.up * 0.04f, new Vector3(0.55f, 0.04f, 0.32f), new Vector3(0, a, 0), shadows: false);
            }
            for (int i = 0; i < 8; i++)
                KS.Part(t, KS.Cube, Mat.Lit(moon, 0, 0.5f, moon * 1.8f), P(i * 45f + 22.5f, 4.5f) + Vector3.up * 0.05f, new Vector3(0.35f, 0.06f, 0.35f), new Vector3(0, i * 45f, 0), shadows: false);
            // Bozulma: mühürden dışarı uzanan mor çatlaklar
            for (int i = 0; i < 7; i++)
            {
                float a = r.Range(0f, 360f), len = r.Range(4f, 9f);
                KS.Part(t, KS.Cube, Mat.Lit(corrupt, 0, 0.5f, corrupt * 2.2f), P(a, 3.8f + len * 0.5f) + Vector3.up * 0.05f, new Vector3(0.12f, 0.03f, len), new Vector3(0, a, 0), shadows: false);
            }
            var ml = new GameObject("muhurIsigi").AddComponent<Light>(); ml.transform.SetParent(t, false); ml.transform.position = c + Vector3.up * 2.5f;
            ml.type = LightType.Point; ml.color = moon; ml.range = 12; ml.intensity = 1.6f; ml.shadows = LightShadows.None;

            // Sütun halkası (bazıları kırık), kuzey açık (sunak)
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f + 15f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 20f) continue;
                Props.Pillar(t, P(a, ringR + 1.6f), r, r.Range(4.5f, 6f), r.Next() < 0.35f);
            }
            // Yıkık duvar parçaları (dış halka)
            foreach (var a in new[] { 60f, 120f, 200f, 250f, 300f })
                Props.Wall(t, P(a - 9f, ringR + 4f), P(a + 9f, ringR + 4f), r.Range(1.6f, 2.8f), stone);
            // Mavi alevli taş mangallar (çapraz köşeler)
            foreach (var a in new[] { 45f, 135f, 225f, 315f })
            {
                var p = P(a, ringR - 0.5f);
                float fy = 1.2f;
                if (Props.Fit("Torch", t, p, a, 3.2f) != null) fy = 3.05f;   // kullanıcının meşale modeli, mavi ay alevi
                else
                {
                    KS.Part(t, KS.Cylinder, stone, p + Vector3.up * 0.5f, new Vector3(0.9f, 0.5f, 0.9f));
                    KS.Part(t, KS.Cylinder, stone, p + Vector3.up * 1.05f, new Vector3(1.3f, 0.08f, 1.3f));
                }
                Fx.Loop(t, p + Vector3.up * fy, moon, 30, 0.6f, 0.35f, 0.9f, -0.6f, 0.35f, true);
                var l = new GameObject("mangalIsigi").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = p + Vector3.up * 1.8f;
                l.type = LightType.Point; l.color = moon; l.range = 9; l.intensity = 1.8f; l.shadows = LightShadows.None;
                World.Add(p, 0.7f);
            }
            // Bozulma kristalleri (mor, parlayan; Muhafız'ı uyandıran büyünün kaynağı)
            foreach (var a in new[] { 25f, 95f, 165f, 230f, 280f, 335f })
            {
                var p = P(a, ringR + r.Range(2.5f, 5f));
                for (int k = 0; k < 4; k++)
                {
                    var off = new Vector3(r.Range(-0.8f, 0.8f), 0, r.Range(-0.8f, 0.8f));
                    float h = r.Range(0.8f, 2.2f);
                    KS.Part(t, MeshGen.Prism(0.45f, 0.45f, h), Mat.Lit(corrupt, 0.2f, 0.9f, corrupt * 1.6f), p + off + Vector3.up * h * 0.4f, Vector3.one, new Vector3(r.Range(-20f, 20f), r.Range(0f, 360f), r.Range(-20f, 20f)), shadows: false);
                }
                var l = new GameObject("kristalIsigi").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = p + Vector3.up * 1.5f;
                l.type = LightType.Point; l.color = corrupt; l.range = 6; l.intensity = 1.4f; l.shadows = LightShadows.None;
                World.Add(p, 1f);
            }
            // Kuzey: sunak + iki kedi heykeli
            Props.Altar(t, c + new Vector3(0, 0, ringR + 4.5f));
            Props.CatStatue(t, c + new Vector3(-3.5f, 0, ringR + 3.5f), 180f, 1.3f);
            Props.CatStatue(t, c + new Vector3(3.5f, 0, ringR + 3.5f), 180f, 1.3f);
            Fx.Loop(t, c + Vector3.up * 2f, new Color(moon.r, moon.g, moon.b, 0.6f), 30, 0.12f, 0.08f, 6f, 0.05f, ringR, true);   // havada süzülen ay tozu
            // Arka plan: orman ve kayalar
            for (int i = 0; i < 28; i++)
            {
                float a = i * (360f / 28) + r.Range(-5f, 5f);
                Props.Tree(t, P(a, ringR + 11f + r.Range(0f, 4f)), r, r.Next() < 0.5f, KS.Hex("3f6d4a"));
                if (i % 3 == 0) Props.Tree(t, P(a + 6f, ringR + 17f + r.Range(0f, 4f)), r, true);
                if (i % 4 == 2) Props.Rock(t, P(a + 4f, ringR + 8f), r, 0.9f, false);
            }
            return go;
        }

        public static GameObject VillageSquareArena(Transform root, Vector3 c, float ringR, int seed)
        {
            var go = new GameObject("KoyMeydaniArena");
            go.transform.SetParent(root, false);
            go.transform.position = c;
            var t = go.transform;
            var r = new KS.Rng(seed);
            Color[] roofs = { KS.Hex("a3402f"), KS.Hex("7a4a2e"), KS.Hex("8f5a2a"), KS.Hex("5d6b8a") };
            Vector3 P(float ang, float rad) => c + new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad)) * rad;
            float Face(float ang) => ang + 180f;   // merkeze dönük
            // Evler: halkanın dışında, kuzey (kapı) ve güney (giriş) açık
            int hi = 0;
            foreach (var a in new[] { 40f, 75f, 110f, 145f, 215f, 250f, 285f, 320f })
                Props.House(t, P(a + r.Range(-6f, 6f), ringR + 6.5f + r.Range(0f, 1.5f)), Face(a) + r.Range(-12f, 12f), r, roofs[hi++ % roofs.Length]);
            // Kuzey kapısı: iki taş kule + kemer (Gnasher'ın tuttuğu geçit)
            var stone = Mat.Lit(Color.white, 0, 0.2f, default, Tex.Stone(5, KS.Hex("6e6b67"), KS.Hex("a09a90"), 4));
            foreach (var sx in new[] { -1f, 1f })
            {
                var tp = c + new Vector3(sx * 4.2f, 0, ringR + 3f);
                KS.Part(t, KS.Cylinder, stone, tp + Vector3.up * 3f, new Vector3(2.4f, 3f, 2.4f));
                KS.Part(t, MeshGen.Cone(8, 1.7f, 2f), Mat.Lit(KS.Hex("7a3a2a"), 0, 0.3f), tp + Vector3.up * 7f, Vector3.one);
                World.Add(tp, 1.4f);
                Props.Torch(t, c + new Vector3(sx * 2.6f, 0, ringR + 1.2f), true);
            }
            KS.Part(t, KS.Cube, stone, c + new Vector3(0, 5.4f, ringR + 3f), new Vector3(8.4f, 1.2f, 1.6f));
            // Meşaleler: savaş halkası boyunca (savaşı aydınlatır, yer karanlık kalmasın)
            for (int i = 0; i < 8; i++) { float a = 22.5f + i * 45f; Props.Torch(t, P(a, ringR + 0.8f), i % 2 == 0); }
            // Fare çetesinin işgali: mor sancaklar, devrilmiş fıçı/sandık yığınları
            Color rat = KS.Hex("4b1d6b");
            foreach (var a in new[] { 60f, 130f, 230f, 300f }) Props.Banner(t, P(a, ringR + 2.2f), Face(a), rat);
            foreach (var a in new[] { 95f, 180f + 30f, 265f, 160f })
            {
                var p = P(a, ringR + 3.2f);
                Props.Barrel(t, p, r); Props.Barrel(t, p + new Vector3(0.9f, 0, 0.3f), r); Props.Crate(t, p + new Vector3(-0.8f, 0, 0.6f), r, 0.9f);
            }
            // Fare çetesinin zehir atölyesi: kaynayan kazanlar, iksir tezgâhları, devrilmiş zehir fıçıları, birikintiler
            var green = KS.Hex("7dff3a");
            foreach (var a in new[] { 70f, 200f, 290f })
            {
                var p = P(a, ringR + 2.6f);
                KS.Part(t, KS.Cylinder, Mat.Lit(KS.Hex("2a2a2e"), 0.7f, 0.5f), p + Vector3.up * 0.55f, new Vector3(1.5f, 0.55f, 1.5f));          // kazan
                KS.Part(t, MeshGen.Torus(0.75f, 0.09f), Mat.Lit(KS.Hex("1c1c20"), 0.8f, 0.5f), p + Vector3.up * 1.1f, Vector3.one);
                KS.Part(t, KS.Cylinder, Mat.Lit(green, 0f, 0.9f, green * 1.6f), p + Vector3.up * 1.06f, new Vector3(1.3f, 0.02f, 1.3f), shadows: false);   // kaynayan zehir
                Fx.Loop(t, p + Vector3.up * 1.1f, new Color(0.6f, 1f, 0.35f, 0.9f), 10, 0.35f, 0.12f, 0.9f, -0.5f, 0.5f, true);
                Fx.Loop(t, p + Vector3.up * 1.4f, new Color(0.4f, 0.7f, 0.25f, 0.35f), 5, 0.5f, 1.1f, 2.5f, -0.25f, 0.4f, false);
                for (int k = 0; k < 5; k++) KS.Part(t, KS.Cylinder, Mat.Lit(KS.Hex("5a3a24"), 0, 0.2f), p + new Vector3(Mathf.Cos(k * 1.25f), 0.06f, Mathf.Sin(k * 1.25f)) * 0.75f, new Vector3(0.12f, 0.06f, 0.5f), new Vector3(90, k * 72f, 0));   // odun
                var gl = new GameObject("kazanIsigi").AddComponent<Light>(); gl.transform.SetParent(t, false); gl.transform.position = p + Vector3.up * 1.8f;
                gl.type = LightType.Point; gl.color = green; gl.range = 7; gl.intensity = 1.8f; gl.shadows = LightShadows.None;
                World.Add(p, 0.9f);
            }
            // İksir tezgâhları: sandıkların üstünde renkli şişeler (zehir yeşili ağırlıkta)
            Color[] potion = { green, green, KS.Hex("b35cff"), KS.Hex("ff5a5a"), KS.Hex("ffd23a") };
            foreach (var a in new[] { 110f, 245f, 335f })
            {
                var p = P(a, ringR + 3.4f);
                Props.Crate(t, p, r, 1.1f);
                Props.Crate(t, p + new Vector3(1.1f, 0, 0.2f), r, 0.9f);
                for (int k = 0; k < 6; k++)
                {
                    var bp = p + new Vector3(r.Range(-0.35f, 1.4f), 1.12f, r.Range(-0.35f, 0.45f));
                    var pc = potion[k % potion.Length];
                    float s = r.Range(0.7f, 1.15f);
                    KS.Part(t, KS.Sphere, Mat.Lit(pc, 0.1f, 0.95f, pc * 1.1f), bp + Vector3.up * 0.13f * s, Vector3.one * 0.26f * s, shadows: false);
                    KS.Part(t, KS.Cylinder, Mat.Lit(KS.Hex("cfe0d0"), 0.1f, 0.9f), bp + Vector3.up * 0.3f * s, new Vector3(0.08f, 0.07f, 0.08f) * s, shadows: false);
                    KS.Part(t, KS.Cylinder, Mat.Lit(KS.Hex("8a6a44"), 0, 0.3f), bp + Vector3.up * 0.38f * s, new Vector3(0.07f, 0.03f, 0.07f) * s, shadows: false);
                }
            }
            // Devrilmiş zehir fıçıları ve sızıntı birikintileri (dekor, hasar vermez)
            foreach (var a in new[] { 35f, 155f, 225f, 315f })
            {
                var p = P(a, ringR + 1.2f + r.Range(0f, 1.5f));
                Props.Barrel(t, p, r);
                KS.Part(t, KS.Cylinder, Mat.Lit(KS.Hex("2f4a14"), 0.2f, 0.95f, KS.Hex("5bd11a") * 0.55f), p + Vector3.up * 0.03f + new Vector3(0.8f, 0, 0.3f), new Vector3(1.8f, 0.02f, 1.3f), new Vector3(0, r.Range(0f, 180f), 0), shadows: false);
                Fx.Loop(t, p + new Vector3(0.8f, 0.05f, 0.3f), new Color(0.6f, 0.95f, 0.35f, 0.8f), 3, 0.3f, 0.08f, 0.8f, -0.4f, 0.5f, true);
            }
            // Meydanın üstünde hafif zehir sisi
            Fx.Loop(t, c + Vector3.up * 0.6f, new Color(0.45f, 0.7f, 0.3f, 0.18f), 14, 0.3f, 2.5f, 6f, -0.05f, ringR + 4f, false);

            // Güneydeki giriş: kuyu ve kedi heykeli (Pawhaven'ın simgesi)
            Props.Well(t, P(200f, ringR + 4f));
            Props.CatStatue(t, P(160f, ringR + 4.5f), Face(160f), 1.4f);
            // Arka plan: iki sıra ağaç ve kaya
            for (int i = 0; i < 26; i++)
            {
                float a = i * (360f / 26) + r.Range(-5f, 5f);
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 16f) continue;   // kapının arkası açık (yol)
                Props.Tree(t, P(a, ringR + 13f + r.Range(0f, 4f)), r, r.Next() < 0.4f);
                if (i % 3 == 0) Props.Tree(t, P(a + 7f, ringR + 19f + r.Range(0f, 4f)), r, true);
                if (i % 4 == 1) Props.Rock(t, P(a + 4f, ringR + 10f), r, 0.8f, false);
            }
            return go;
        }

        static bool TiledGround(Transform root, Theme th, float size, List<Vector2[]> paths, float pathWidth, int seed, float margin = GroundMargin, Vector3? center = null)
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

            // Zemin oynanış alanının ötesine de uzanır: kenara gelince düz boş zemin değil, devam eden çim/toprak görünür
            float play = size; size += 2f * margin;
            var td = new TerrainData { heightmapResolution = 33, alphamapResolution = 768 };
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
                    // Oynanış alanı dışında yol izi sönümlenir (yollar sınırda bitiyormuş gibi görünmesin diye hafifçe devam eder)
                    float outside = Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)) - play / 2f;
                    if (outside > 0) pathMix *= Mathf.Clamp01(1f - outside / 10f);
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
            if (center.HasValue) go.transform.position = center.Value + new Vector3(-size / 2, 0, -size / 2);
            else go.transform.localPosition = new Vector3(-size / 2, 0, -size / 2);
            // Oyun fizik kullanmaz (World), çarpıştırıcıya gerek yok. TerrainCollider tipi ayrı bir modülde
            // (terrainphysics) olduğu için doğrudan adıyla değil, temel Collider olarak kaldırılır.
            foreach (var col in go.GetComponents<Collider>()) Object.Destroy(col);
            var terrain = go.GetComponent<Terrain>();
            terrain.materialTemplate = mat;
            terrain.basemapDistance = 400f;     // uzakta düşük çözünürlüklü taban haritasına geçmesin
            terrain.heightmapPixelError = 8f;
            terrain.drawTreesAndFoliage = false;   // çim eklenince açılır (AddGrass)
            lastTerrain = terrain;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return true;
        }

        /// <summary>Terrain'in oynanış alanının her kenarından taşan payı (m): arka plan silindirine kadar zemin dolu görünür.</summary>
        public const float GroundMargin = 26f;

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
            // Dış sıralar: sınırın arkası boş kalmasın, orman derinleşsin (çıkış yollarının hizası açık kalır)
            for (int row = 0; row < 2; row++)
            {
                float dist = h + 3.5f + row * 5f;
                float step = (row == 0 ? 3.4f : 4.6f) / density;
                for (float p = -dist; p <= dist; p += step)
                    foreach (var side in new[] { 0, 1, 2, 3 })
                    {
                        Vector3 pos = side switch
                        {
                            0 => new Vector3(p, 0, dist),
                            1 => new Vector3(p, 0, -dist),
                            2 => new Vector3(dist, 0, p),
                            _ => new Vector3(-dist, 0, p)
                        };
                        pos += new Vector3(r.Range(-1.4f, 1.4f), 0, r.Range(-1.4f, 1.4f));
                        var edge = new Vector2(Mathf.Clamp(pos.x, -h + 1.5f, h - 1.5f), Mathf.Clamp(pos.z, -h + 1.5f, h - 1.5f));
                        bool inGap = false;
                        if (gaps != null) foreach (var g in gaps) if (Vector2.Distance(edge, g) < 5f) inGap = true;
                        if (inGap) continue;
                        Props.Tree(root, pos, r, pine || r.Next() < 0.35f);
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
                // Dokulu zeminde gerçek (sallanan) çim var; koddan çim külahı ve çiçek çizme
                if (TiledGroundActive && k < 0.85f) continue;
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
            // Havada süzülen yumuşak toz/polen katmanı (ışıkta parlar) + bölgeye özgü düşen parçacıklar
            var dust = Fx.Loop(root, new Vector3(0, 3f, 0), new Color(1f, 0.96f, 0.85f, 0.35f), 40, 0.15f, 0.07f, 9f, 0.005f, size * 0.4f, false);
            var ds = dust.shape; ds.shapeType = ParticleSystemShapeType.Box; ds.scale = new Vector3(size * 0.9f, 5f, size * 0.9f);
            string region = last.th != null ? last.th.name : "";
            Color fall = region switch
            {
                "Village" => new Color(1f, 0.85f, 0.95f, 0.8f),   // çiçek yaprakları
                "Forest" => new Color(0.95f, 0.65f, 0.25f, 0.85f), // sonbahar yaprakları
                "Mountain" => new Color(1f, 1f, 1f, 0.9f),         // kar
                "Volcano" => new Color(1f, 0.5f, 0.15f, 0.9f),     // kor kıvılcımları (yükselir)
                _ => new Color(0.75f, 0.7f, 0.9f, 0.5f)            // kale: toz
            };
            bool up = region == "Volcano";
            var leaves = Fx.Loop(root, new Vector3(0, up ? 0.5f : 9f, 0), fall, region == "Mountain" ? 70 : 30, 0.6f, region == "Mountain" ? 0.08f : 0.14f, up ? 4f : 8f, up ? -0.25f : 0.12f, size * 0.4f, up);
            var ls = leaves.shape; ls.shapeType = ParticleSystemShapeType.Box; ls.scale = new Vector3(size * 0.9f, 1f, size * 0.9f);
            var noise = leaves.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.4f;
            // Unity Particle Pack ortam katmanı (varsa): ormanda ateş böcekleri, kale/dağda havada süzülen toz, volkanda lav buharı
            string key = region == "Forest" ? "fireflies" : region == "Volcano" ? "steam" : region == "Castle" || region == "Mountain" ? "dust_motes" : null;
            if (key != null)
            {
                var rr = new KS.Rng(region.GetHashCode());
                int n = key == "steam" ? 5 : 6;
                for (int i = 0; i < n; i++)
                {
                    var lp = new Vector3(rr.Range(-size * 0.35f, size * 0.35f), key == "fireflies" ? 0.6f : 0.1f, rr.Range(-size * 0.35f, size * 0.35f));
                    PackFx.Ambient(key, root, lp, key == "steam" ? 0.8f : 1f);
                }
            }
        }
    }
}
