using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>Bir arena haritası: hikâyedeki 3D boss arenası modeli + WoW arena düzeni (yükleme görseli: Resources/Arena/Loading_{id}.jpg).</summary>
    public class ArenaMapDef
    {
        public string id, name, subtitle, tip, sky, ambience;
        public string prop;            // Resources/Props/{prop}.glb (hikâyedeki boss arenası)
        public float scale, ringR, yaw;
        public string backdrop, wallModel;
        public LevelBuilder.Theme theme;
        public Color accent, light;
        public float lightIntensity = 1.8f;
        /// <summary>Oynanış düzeni (kullanıcı 3.12: "arenaları çeşitlendir"): "" düz, "bridge" köprü, "dais" taht kürsüsü,
        /// "courtyard" açık şapel avlusu. coverQuota: her yarıda {duvar, anıt, küçük yıkıntı} sayısı.</summary>
        public string layout = "";
        public int[] coverQuota = { 1, 2, 3 };
    }

    /// <summary>Kurulan arena: bekleme odaları, kapılar, sütunlar, orta bariyer, minyon noktaları.</summary>
    public class ArenaLayout
    {
        public Transform root;
        public float ringR;
        public Vector3 center;
        public Vector3 spawnSouth, spawnNorth;
        public ArenaGate gateSouth, gateNorth;
        public ArenaBarrier barrier;
        public readonly List<Vector3> pillars = new List<Vector3>();
        public float pillarR;
        public readonly List<float> pillarRadii = new List<float>();
        public bool bridge;                     // köprülü harita: Guardian'lar köprü rampasının yanında
        public Rect roomSouth, roomNorth;   // bekleme odalarının yürünebilir dikdörtgeni (x, z) — bot kaçış testi
        public Vector3 packSouth, packNorth;          // minyon grubunun toplandığı yer (her yarıda)
        public Vector3[] entrySouth, entryNorth;      // minyonların toplu girdiği yan kapılar

        /// <summary>a ile b arasındaki görüşü bir sütun kesiyor mu? (rogue sütun arkasında yeniden gizlenebilir)</summary>
        public bool LineBlocked(Vector3 a, Vector3 b)
        {
            if (World.DeckBlocks(a, b)) return true;   // köprü güvertesi üst ile alt arasındaki görüşü keser
            a.y = 0; b.y = 0;
            var ab = b - a; float len2 = ab.sqrMagnitude;
            if (len2 < 0.01f) return false;
            for (int i = 0; i < pillars.Count; i++)
            {
                var p = pillars[i];
                float pr = i < pillarRadii.Count ? pillarRadii[i] : pillarR;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
                if (KS.FlatDist(a + ab * t, p) < pr * 0.95f) return true;
            }
            if (barrier != null && !barrier.IsOpen && (a.z - center.z) * (b.z - center.z) < 0f) return true;   // kapalı bariyer görüşü de keser
            // Bekleme odaları: duvarlar görüşü keser; içeri/dışarı görüş yalnız kapı aralığından (eskiden Hunter duvarın içinden ateş ediyordu)
            foreach (var (room, side) in new[] { (roomSouth, -1), (roomNorth, 1) })
            {
                bool ia = InRoom(room, a), ib = InRoom(room, b);
                if (ia == ib) continue;
                float zFront = side < 0 ? room.yMax : room.yMin;
                if (Mathf.Abs(b.z - a.z) < 0.001f) return true;
                float t = (zFront - a.z) / (b.z - a.z);
                if (t < 0f || t > 1f) return true;
                float x = a.x + (b.x - a.x) * t;
                if (Mathf.Abs(x - center.x) > ArenaMaps.DoorHalfW) return true;
            }
            return false;
        }

        public static bool InRoom(Rect r, Vector3 p) => r.width > 0f && p.x > r.xMin && p.x < r.xMax && p.z > r.yMin && p.z < r.yMax;
        /// <summary>p bir bekleme odasındaysa o odanın kapısının hemen dışı (arena tarafı), değilse null.</summary>
        public Vector3? RoomExit(Vector3 p)
        {
            // Kapı aralığında kalmasın (5.12: warlock eşikte durup büyü atıyordu): oda + kapı önündeki 3 m de "oda" sayılır
            if (InRoom(roomSouth, p) || (Mathf.Abs(p.x - center.x) < 4f && p.z > roomSouth.yMax - 0.5f && p.z < roomSouth.yMax + 2.6f)) return new Vector3(center.x, 0, roomSouth.yMax + 4f);
            if (InRoom(roomNorth, p) || (Mathf.Abs(p.x - center.x) < 4f && p.z < roomNorth.yMin + 0.5f && p.z > roomNorth.yMin - 2.6f)) return new Vector3(center.x, 0, roomNorth.yMin - 4f);
            return null;
        }
        /// <summary>Kapıdan geçerek gitmek için ara nokta: biri odada diğeri dışarıdaysa kapı önü/arkası.</summary>
        public Vector3 Waypoint(Vector3 from, Vector3 to)
        {
            foreach (var (room, side) in new[] { (roomSouth, -1), (roomNorth, 1) })
            {
                bool ifr = InRoom(room, from), ito = InRoom(room, to);
                if (ifr == ito) continue;
                float zFront = side < 0 ? room.yMax : room.yMin;
                var inside = new Vector3(center.x, 0, zFront - side * -1f * 0f + (side < 0 ? -1.5f : 1.5f));
                var outside = new Vector3(center.x, 0, zFront + (side < 0 ? 2.2f : -2.2f));
                if (ifr)   // odadan çıkış: önce kapı içine, sonra kapı dışına
                    return Mathf.Abs(from.x - center.x) > ArenaMaps.DoorHalfW - 0.6f || Mathf.Abs(from.z - zFront) > 2.5f ? inside : outside;
                // odaya giriş: önce kapı önü
                return Mathf.Abs(from.x - center.x) > ArenaMaps.DoorHalfW - 0.6f || Mathf.Abs(from.z - zFront) > 3f ? outside : inside;
            }
            return to;
        }

        /// <summary>Oyuncunun yarısı güney (z &lt; 0), rakibinki kuzey.</summary>
        public int HalfOf(Vector3 p) => p.z - center.z < 0f ? -1 : 1;
    }

    /// <summary>
    /// 4 arena: hikâyedeki 3D boss arenası modelleri iyice büyütülüp WoW arenası düzenine çevrildi (Ruins of Lordaeron /
    /// Dalaran gibi): iki uçta parmaklıklı başlangıç odası, eşit aralıklı 4 saklanma sütunu, ortada ay bariyeri
    /// (iki yarının minyonları ölünce açılır).
    /// </summary>
    public static class ArenaMaps
    {
        public const float PillarRadius = 1.7f;
        const float RoomDepth = 10.5f, RoomHalfW = 5.6f;
        public const float DoorHalfW = 2.1f;   // DoorHalfW: PawhavenGate kemerinin iç yarı genişliği (9.5 m boyda)

        static LevelBuilder.Theme MoonNight => new LevelBuilder.Theme
        {
            name = "Forest",
            grassDensity = 2, grassHealthy = KS.Hex("3e5866"), grassDry = KS.Hex("4c5a6c"),
            grassA = KS.Hex("1f2c3a"), grassB = KS.Hex("2c3c4e"), dirt = KS.Hex("4a5062"), fog = KS.Hex("24305a"),
            ambientSky = KS.Hex("a8c0ff"), ambientEquator = KS.Hex("5a6aa0"), ambientGround = KS.Hex("252a3a"),
            sun = KS.Hex("d6e2ff"), sunIntensity = 1.5f, sunEuler = new Vector3(52, 150, 0), tuft = KS.Hex("2e4252"), flowers = false,
            fogStart = 50, fogEnd = 160,
            grade = new Color(0.96f, 0.98f, 1.04f), saturation = 10f, contrast = 13f, exposure = 0.8f,
            splitShadows = KS.Hex("3a4f8a"), splitHighlights = KS.Hex("d9c9a0")
        };

        static LevelBuilder.Theme Sunset => new LevelBuilder.Theme
        {
            name = "Village",
            grassDensity = 5, grassHealthy = KS.Hex("8fbf4a"), grassDry = KS.Hex("c9a25a"),
            grade = new Color(1f, 0.95f, 0.9f), saturation = 12f, contrast = 15f, exposure = 0.3f, splitShadows = KS.Hex("5f4b82"), splitHighlights = KS.Hex("e0a060"),
            grassA = KS.Hex("4f7d34"), grassB = KS.Hex("88a94a"), dirt = KS.Hex("9a7a52"), fog = KS.Hex("e08a5a"),
            ambientSky = KS.Hex("ffc9a0"), ambientEquator = KS.Hex("b8806e"), ambientGround = KS.Hex("4a3b2f"),
            sun = KS.Hex("ffb070"), sunIntensity = 1.45f, sunEuler = new Vector3(22, -60, 0), tuft = KS.Hex("6a9a3a"), fogStart = 50, fogEnd = 160
        };

        // Kullanıcı (6.12): "frost arenada tüm zemin karlı olsun" → kendi kar teması (Ground/Snow_Ground + Snow_Path), çimsiz, soğuk ışık
        static LevelBuilder.Theme FrostSnow => new LevelBuilder.Theme
        {
            name = "Snow",
            grassDensity = 0, flowers = false,
            grade = new Color(0.97f, 0.99f, 1.03f), saturation = 4f, contrast = 16f, exposure = 0.05f, splitShadows = KS.Hex("4a5f94"), splitHighlights = KS.Hex("e6d6bc"),
            grassA = KS.Hex("c9d4e4"), grassB = KS.Hex("e6edf6"), dirt = KS.Hex("9aa6b8"), fog = KS.Hex("cfdcec"),
            ambientSky = KS.Hex("dce8ff"), ambientEquator = KS.Hex("98a8c4"), ambientGround = KS.Hex("5a6478"),
            sun = KS.Hex("fff0dc"), sunIntensity = 1.2f, sunEuler = new Vector3(32, 60, 0), tuft = KS.Hex("dfe7f2"), fogStart = 50, fogEnd = 160
        };

        public static readonly ArenaMapDef[] All =
        {
            new ArenaMapDef { id = "moonfall", name = "Moonfall Sanctum", subtitle = "The Celestial Dragon Sanctum beneath the moon temple",
                tip = "Break line of sight behind a pillar to vanish again.", sky = "night", ambience = "night",
                prop = "DragonSanctum", scale = 66f, ringR = 34f, backdrop = "Temple", wallModel = "TempleWall",
                theme = MoonNight, accent = KS.Hex("8fd0ff"), light = new Color(0.6f, 0.75f, 1f),
                coverQuota = new[] { 0, 4, 2 } },   // heykel ormanı: çok sayıda orta boy anıt, sık saklanma
            new ArenaMapDef { id = "pawhaven", name = "Pawhaven Square", subtitle = "Gnasher's poisoned square, rebuilt as a fighting pit",
                tip = "Slay your Brute first: +10% damage for 20 seconds.", sky = "dusk", ambience = "village",
                prop = "GnasherArena", scale = 76f, ringR = 34f, backdrop = "Pawhaven", wallModel = "VillageWall",
                theme = Sunset, accent = KS.Hex("ffcf6b"), light = new Color(1f, 0.8f, 0.55f) ,
                coverQuota = new[] { 2, 1, 3 } },
            new ArenaMapDef { id = "frostpeak", name = "Frostpeak Summit", subtitle = "A stone bridge spans the dragon's old lair", layout = "bridge", coverQuota = new[] { 1, 1, 0 },   // 6.12 kullanıcı: "çok fazla engel olmasın" (8 → 4 siper)
               
                tip = "Hold the bridge to shoot over the fight — or drop off its edge to escape a chaser.", sky = "day", ambience = "wind",
                prop = "MountainArena", scale = 76f, yaw = 180f, ringR = 34f, backdrop = "Mountain", wallModel = "WallSegment",
                theme = FrostSnow, accent = KS.Hex("cfe8ff"), light = new Color(0.85f, 0.92f, 1f) },
            new ArenaMapDef { id = "gnawrath", name = "Throne of Gnawrath", subtitle = "The rat king's hall, now a gladiator ring", layout = "dais", coverQuota = new[] { 1, 2, 2 },
                tip = "The throne dais sees the whole hall: take it, and jump down when they come for you.", sky = "dark", ambience = "castle",
                prop = "ThroneArena", scale = 76f, ringR = 34f, backdrop = "Castle", wallModel = "WallSegment",
                theme = GnawrathTheme, accent = KS.Hex("b77bff"), light = new Color(1f, 0.78f, 0.55f), lightIntensity = 1.2f },
            // Kullanıcı (3.12, örnek görsel: kemik/yeşil nekropol arenası) — özgün: alçak altıgen platform, çaprazlarda yeşil rünlü dört
            // dikilitaş, sur dibinde dev kemik kaburgalar, yeşil ateşli mangallar. Boyut diğerleri gibi (R 34).
            new ArenaMapDef { id = "ossuary", name = "Gravecall Ossuary", subtitle = "A necropolis pit ringed with the bones of ancient beasts", layout = "hexdais",
                tip = "The rune obelisks around the central dais break line of sight — the dais itself is open ground.", sky = "dark", ambience = "castle",
                prop = "TempleArena", scale = 66f, ringR = 34f, backdrop = "Castle", wallModel = "WallSegment",
                theme = OssuaryTheme, accent = KS.Hex("7dffa0"), light = new Color(0.62f, 1f, 0.78f), lightIntensity = 1.7f, coverQuota = new[] { 1, 0, 3 } },
            // Kullanıcı (3.12): "Ruins of Lordaeron tarzı olabilir" — özgün tasarım: yıkık şapel avlusu, ortada üstü açık mezar yapısı,
            // etrafında yas heykelleri, devrik sütunlar, kırık duvarlar (siper planlayıcısı yerleştirir). Kasvetli, alacakaranlık.
            new ArenaMapDef { id = "ruins", name = "Greywhisker Ruins", subtitle = "A fallen chapel courtyard under a burning sky", layout = "courtyard",
                tip = "The courtyard's heart is open ground — fight around the mourner statues and broken walls to break line of sight.", sky = "dusk", ambience = "wind",
                prop = "TempleArena", scale = 66f, ringR = 34f, backdrop = "Castle", wallModel = "TempleWall",
                theme = RuinsTheme, accent = KS.Hex("9fe0c0"), light = new Color(1f, 0.88f, 0.74f), lightIntensity = 2.8f, coverQuota = new[] { 1, 2, 3 } },   // kullanıcı (5.12, "görüntü komple bozulmuş"): mor ana ışık bütün zemini boyuyordu → sıcak meşale ışığı; mor yalnız vurgu (kristal, bariyer)
        };

        /// <summary>
        /// Gnawrath arenası (kullanıcı 5.12/3.12: "görüntü komple bozulmuş"): hikâyedeki Castle teması mor ortam ışığı, mor sis
        /// ve mor gölge tonu kullanıyordu → bütün zemin ve karakterler morarıyordu. Aynı kale, sıcak meşale ışığında; mor yalnız
        /// vurgu (kristal, bariyer).
        /// </summary>
        /// <summary>Gravecall Ossuary: koyu deniz yeşili gölgeler, soluk yeşil ay ışığı, yeşil ateş vurguları.</summary>
        static LevelBuilder.Theme ossuaryTheme;
        public static LevelBuilder.Theme OssuaryTheme => ossuaryTheme ??= new LevelBuilder.Theme
        {
            name = "Castle",
            heroLight = 2.6f, grade = new Color(0.95f, 1.02f, 0.98f), saturation = 4f, contrast = 13f, exposure = 1.0f, splitShadows = KS.Hex("23413c"), splitHighlights = KS.Hex("cfe8c8"),
            grassA = KS.Hex("3e4a44"), grassB = KS.Hex("56625a"), dirt = KS.Hex("4a524a"), fog = KS.Hex("2a3a36"),
            ambientSky = KS.Hex("a8c8bc"), ambientEquator = KS.Hex("5e7068"), ambientGround = KS.Hex("2c3430"),
            sun = KS.Hex("d6f0dc"), sunIntensity = 1.4f, sunEuler = new Vector3(50, 70, 0), tuft = KS.Hex("3e5040"), flowers = false, fogStart = 30, fogEnd = 88   // 4.12: uzaktaki düz taş avlu sise karışsın
        };

        /// <summary>Greywhisker Ruins: bulutlu alacakaranlık, gri-yeşil yosunlu taş, soğuk gölgeler, sıcak meşale vurguları.</summary>
        static LevelBuilder.Theme ruinsTheme;
        public static LevelBuilder.Theme RuinsTheme => ruinsTheme ??= new LevelBuilder.Theme
        {
            name = "Castle",
            heroLight = 2.6f, grade = new Color(1f, 0.97f, 0.92f), saturation = 2f, contrast = 12f, exposure = 1.35f, splitShadows = KS.Hex("3c4a52"), splitHighlights = KS.Hex("e2d6b8"),
            grassA = KS.Hex("4a5444"), grassB = KS.Hex("66705a"), dirt = KS.Hex("5e5a4e"), fog = KS.Hex("5a6366"),
            ambientSky = KS.Hex("e0d4c4"), ambientEquator = KS.Hex("9a8e7e"), ambientGround = KS.Hex("504840"),
            sun = KS.Hex("ffd8a8"), sunIntensity = 1.55f, sunEuler = new Vector3(38, 120, 0), tuft = KS.Hex("4c5a40"), flowers = false, fogStart = 35, fogEnd = 110
        };

        /// (Özellik: harita listesi bu alandan önce başlatılıyor; düz static alan o anda null'dı → Arena46'da harita kurulurken çöktü.)
        static LevelBuilder.Theme gnawrathTheme;
        public static LevelBuilder.Theme GnawrathTheme => gnawrathTheme ??= new LevelBuilder.Theme
        {
            name = "Castle",
            heroLight = 2.4f, grade = new Color(1f, 0.96f, 0.9f), saturation = 4f, contrast = 12f, exposure = 0.95f, splitShadows = KS.Hex("463c3c"), splitHighlights = KS.Hex("e6d2b0"),
            grassA = KS.Hex("5e5a56"), grassB = KS.Hex("7e7870"), dirt = KS.Hex("6a5e54"), fog = KS.Hex("3a3029"),
            ambientSky = KS.Hex("c9b9a6"), ambientEquator = KS.Hex("7a6a5e"), ambientGround = KS.Hex("3a322c"),
            sun = KS.Hex("ffe2c0"), sunIntensity = 1.6f, sunEuler = new Vector3(55, 140, 0), tuft = KS.Hex("5a5a4a"), flowers = false, fogStart = 30, fogEnd = 80
        };

        public static Texture2D LoadingArt(ArenaMapDef m) => Resources.Load<Texture2D>("Arena/Loading_" + m.id);

        // ------------------------------------------------------------------ Kurulum
        public static ArenaLayout Build(Transform parent, ArenaMapDef m, Vector3 c)
        {
            var root = KS.Node("Arena_" + m.id, parent, Vector3.zero);
            root.position = c;
            LevelBuilder.ApplyTheme(m.theme);
            World.Clear();
            float R = m.ringR;

            // 1) Tasarlanmış kale-arena (kullanıcı 3.12: hikâye arenalarının Tripo kabukları büyütülünce bozuk/düzensiz duruyordu).
            //    Düz döşeme + sur halkası + kuleler + sur içinde meşale/sancak + temaya uygun dış manzara + ortada merkez parçası.
            LevelBuilder.ArenaGround(root, c, (R + 45f) * 2f, 515, R + 1.5f);
            var th0 = m.theme;
            KS.Part(root, MeshGen.Ground(320, 320, 2), Mat.Lit(m.id == "moonfall" ? KS.Hex("232838") : Color.Lerp(th0.grassA, Color.black, 0.4f), 0, 0.05f), c + new Vector3(0, -0.6f, 0), Vector3.one, shadows: false, name: "DisZemin");
            FlatFloor(root, c, R + 1.6f, m.id);
            // Sur dışı zemin: gece tapınağı ve kale haritalarında çimen yerine taş avlu (yeşil leke görünmesin)
            if (m.id == "moonfall" || m.id == "gnawrath" || m.id == "ruins" || m.id == "ossuary")
            {
                var outerTex = m.id == "ossuary" ? Tex.Stone(46, KS.Hex("2e3a36"), KS.Hex("3e4a44"), 4) : m.id == "ruins" ? Tex.Stone(45, KS.Hex("4a5048"), KS.Hex("5e6458"), 4) : m.id == "moonfall" ? Tex.Marble(43, KS.Hex("4a5268"), KS.Hex("343a4c"), KS.Hex("1e2230")) : Tex.Stone(44, KS.Hex("3a3440"), KS.Hex("4c4552"), 4);
                var om = Mat.Lit(Color.white, 0.04f, 0.2f, default, outerTex);
                KS.Part(root, WorldRing(c, R + 1.2f, R + 70f, 5f), om, c - Vector3.up * 0.01f, Vector3.one, shadows: false, name: "DisAvluZemini");
            }
            float centerR = Fortress(root, c, R, m);

            var L = new ArenaLayout { root = root, center = c, ringR = R, pillarR = PillarRadius };
            World.Bounds = new Rect(c.x - R - 3f, c.z - R - 3f, (R + 3f) * 2f, (R + 3f) * 2f);
            for (int i = 0; i < 72; i++) { float a = i / 72f * Mathf.PI * 2; World.Add(c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (R + 0.9f), 1.2f); }
            if (centerR > 0f) { L.pillars.Add(c); L.pillarRadii.Add(centerR); }
            var keepOut = new List<Rect>();   // planlayıcı için yerel (güney yarı) yasak dikdörtgenler
            if (m.layout == "bridge") { bool ice = IceBridge(root, c, m, L); if (!ice) StoneBridge(root, c, m); L.bridge = true; keepOut.Add(ice ? Rect.MinMaxRect(-10.5f, -24f, 10.5f, 0f) : Rect.MinMaxRect(-5.8f, -22.5f, 5.8f, 0f)); keepOut.Add(Rect.MinMaxRect(3.5f, -15f, 13.5f, -4f)); }
            if (m.layout == "dais") { ThroneDais(root, c, m); keepOut.Add(Rect.MinMaxRect(-12f, -6f, 12f, 0f)); }
            if (m.layout == "hexdais") { HexDais(root, c, m, L); keepOut.Add(Rect.MinMaxRect(-12.5f, -12.5f, 12.5f, 0f)); }
            if (m.layout == "courtyard") keepOut.Add(Rect.MinMaxRect(-6.5f, -6.5f, 6.5f, 0f));   // oyma madalyonun göbeği açık kalsın

            // Işıklar (karanlık sahne olmasın)
            foreach (var p0 in new[] { new Vector3(-1, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1), new Vector3(0.7f, 0, 0.7f), new Vector3(-0.7f, 0, -0.7f) })
            {
                var l = new GameObject("arenaIsigi").AddComponent<Light>(); l.transform.SetParent(root, false);
                l.transform.position = c + p0 * (R * 0.6f) + Vector3.up * 4f;
                l.type = LightType.Point; l.color = m.light; l.range = R * 0.95f; l.intensity = m.lightIntensity; l.shadows = LightShadows.None;
            }
            var top = new GameObject("arenaTepeIsigi").AddComponent<Light>();
            top.transform.SetParent(root, false); top.transform.position = c + Vector3.up * 16f;
            top.type = LightType.Point; top.color = Color.Lerp(Color.white, m.accent, 0.25f); top.range = R * 1.6f; top.intensity = 1.1f; top.shadows = LightShadows.None;
            // Arenaya özel panorama (kullanıcı 3.12: ChatGPT'de üretilecek, Resources/Backdrops/Arena_{id}.jpg, 4:1, kenarları dikişsiz);
            // yoksa temanın genel manzarası
            string bd = Resources.Load<Texture2D>("Backdrops/Arena_" + m.id) != null ? "Arena_" + m.id : m.backdrop;
            LevelBuilder.Backdrop(KS.Node("ArkaPlan", root, Vector3.zero), bd, R * 3.6f, 55f);

            var stone = StoneMat(m.id);
            // 2) Saklanma siperleri: sabit 4 köşegen yerine planlayıcı (kullanıcı 3.12: "her şeyi güzel bir algoritmayla yaz,
            //    arenada savaş ortamında saklanma için"). Yarım arenada Poisson-disk adaylar → açıkta kalan alanı en çok kapatan
            //    siper açgözlü seçilir → 180° döndürülüp öbür yarıya kopyalanır (iki takım aynı haritayı görür).
            foreach (var spot in PlanCover(c, R, centerR, m.id, m.coverQuota, keepOut))
                BuildCover(root, c, spot, m, stone, L);
            ArenaDressing(root, c, R, m);
            // 3) Başlangıç odaları (arenanın iki ucunda, içeride; parmaklık merkeze bakar)
            L.gateSouth = Room(root, c, R, -1, stone, KS.Hex("ffcf6b"), m, out L.spawnSouth);
            L.gateNorth = Room(root, c, R, 1, stone, KS.Hex("b77bff"), m, out L.spawnNorth);
            L.roomSouth = Rect.MinMaxRect(c.x - RoomHalfW, c.z - R, c.x + RoomHalfW, c.z - (R - RoomDepth));
            L.roomNorth = Rect.MinMaxRect(c.x - RoomHalfW, c.z + (R - RoomDepth), c.x + RoomHalfW, c.z + R);
            // 4) Orta çizgi + ay bariyeri
            L.barrier = ArenaBarrier.Build(root, c, R, m.accent);
            // 5) Minyon noktaları: her yarıda grup, iki yandan toplu giriş
            L.packSouth = c + new Vector3(0, 0, -R * 0.36f);
            L.packNorth = c + new Vector3(0, 0, R * 0.36f);
            L.entrySouth = new[] { c + new Vector3(-(R - 3f), 0, -R * 0.3f), c + new Vector3(R - 3f, 0, -R * 0.3f) };
            L.entryNorth = new[] { c + new Vector3(-(R - 3f), 0, R * 0.3f), c + new Vector3(R - 3f, 0, R * 0.3f) };
            foreach (var e in new[] { L.entrySouth[0], L.entrySouth[1], L.entryNorth[0], L.entryNorth[1] })
            {
                // (Fareler kaldırıldı: yanlardaki mor "minyon kapısı" halkaları boşa duruyordu → çizilmiyor)
            }
            L.ringR = R;
            if (m.id == "ossuary") OssuaryDarken(root);
            AddPropObstacles(root, c, R, L);   // kullanıcı (5.12): karakterler hiçbir objenin içine giremesin
            DoubleSided(root);                 // kullanıcı (5.12): hiçbir obje kaybolmasın (tek yüzlü modeller arkadan/içeriden görünmezdi)
            AddCameraColliders(root);   // WoW kamerası duvar/kule/sütun arkasına düşmesin
            return L;
        }

        /// <summary>
        /// Kale-arena: savaş alanını çevreleyen sur halkası (kullanıcının duvar modeli, 16 kiriş — orta noktası dövüş alanına girmez),
        /// 45°'de bir kule (odaların arkasında kule yok), sur içinde meşale + sancak, surun dışında temaya uygun manzara,
        /// ortada küçük merkez parçası (WoW arenalarındaki orta LoS objesi gibi). Döndürür: merkez engel yarıçapı (0 = yok).
        /// </summary>
        static float Fortress(Transform root, Vector3 c, float R, ArenaMapDef m)
        {
            var t = KS.Node("Surlar", root, Vector3.zero);
            float WR = R + 2.6f, wallH = m.id == "pawhaven" ? 5.2f : 6.2f;
            const int N = 16;
            Vector3 P(float deg, float rad) => c + Quaternion.Euler(0, deg, 0) * Vector3.forward * rad;
            for (int i = 0; i < N; i++)
            {
                Vector3 a = P(i * 360f / N, WR), b = P((i + 1) * 360f / N, WR);
                if (!Props.Segmented(m.wallModel, t, a, b, wallH)) CastleKit.Wall(t, a, b, wallH, true);
            }
            // Kuleler (köşegen + yanlar; N/S odalarının arkası boş kalır, kapı binası orada)
            var (towerModel, towerH) = m.id switch
            {
                "moonfall" => ("Pillar", 12f),
                "gnawrath" => ("RatWatchtower", 12f),
                "ruins" => ("PillarBroken", 10f),   // yıkık kule yerine devrik sütun öbekleri
                "frostpeak" => ("SnowTower", 12.5f),   // 6.12: karlı ahşap gözcü kulesi (Meshy)
                _ => ("Tower", 12.5f),
            };
            Color roof = m.id switch { "pawhaven" => KS.Hex("8a3b2a"), "frostpeak" => KS.Hex("41586e"), "gnawrath" => KS.Hex("3b2a4a"), _ => KS.Hex("2e3e66") };
            for (int k = 0; k < 8; k++)
            {
                float deg = 22.5f + k * 45f;
                var p = P(deg, WR);
                float yaw = Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg;
                if (m.id == "ruins") { CarvedPillar(t, p, yaw, 11.5f, StoneMat(m.id)); continue; }   // yükleme ekranındaki dev oymalı kare sütunlar
                var go = Props.Fit(towerModel, t, p, yaw, towerH);
                if (go != null)
                {
                    var bb = Props.BoundsOf(go);
                    float w = Mathf.Max(bb.size.x, bb.size.z);
                    if (w < 3.6f && w > 0.01f) { var s = go.transform.localScale; float kk = 3.6f / w; go.transform.localScale = new Vector3(s.x * kk, s.y, s.z * kk); }
                    if (m.id == "moonfall")
                    {
                        var crown = KS.Node("kuleTasi", t, Vector3.zero); crown.position = p + Vector3.up * (towerH + 1.4f);
                        if (Props.Moonstone(crown, 2.2f, 1.6f))
                        {
                            var l = new GameObject("kuleIsigi").AddComponent<Light>(); l.transform.SetParent(crown, false);
                            l.type = LightType.Point; l.color = m.accent; l.range = 14f; l.intensity = 1.6f; l.shadows = LightShadows.None;
                        }
                    }
                }
                else CastleKit.Tower(t, p, towerH, roof);
            }
            // Sur içi: meşaleler (11.25° kaydırılmış, odaların önü hariç) + sancaklar
            for (int k = 0; k < N; k++)
            {
                float deg = 11.25f + k * 22.5f;
                float fromAxis = Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(deg, 0f)), Mathf.Abs(Mathf.DeltaAngle(deg, 180f)));
                if (fromAxis < 16f) continue;
                Props.Torch(t, P(deg, R + 1.35f), k % 2 == 0);
            }
            for (int k = 0; k < 8; k++)
            {
                float deg = 45f * k;
                if (k == 0 || k == 4) continue;   // odaların arkası
                var p = P(deg, WR - 0.9f);
                float yaw = Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg;
                Props.Banner(t, p, yaw, m.id == "ruins" ? KS.Hex("2c3a78") : k < 4 ? KS.Hex("b77bff") : KS.Hex("ffcf6b"));
            }
            // Sur dışı: temaya uygun manzara (yalnız görsel; sur aşılmaz)
            var rnd = new System.Random(m.id.GetHashCode());
            float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            string[] outer; float[] outerH;
            switch (m.id)
            {
                case "pawhaven": outer = new[] { "House", "House", "Tree", "MarketStall", "Tree" }; outerH = new[] { 9f, 8f, 10f, 4f, 9f }; break;
                case "frostpeak": outer = new[] { "SnowFir", "DragonSkull", "SnowFir", "Ribcage", "FrostObelisk", "IceCrags", "SnowFir" }; outerH = new[] { 13f, 7f, 11f, 6f, 11f, 5f, 15f }; break;   // 6.12: kullanıcının Meshy karlı zirve seti (ejder kafatası/kaburga: ejderin eski ini)
                case "gnawrath": outer = new[] { "RatTent", "RatPalisade", "RatTotem", "RatTent", "RatWatchtower" }; outerH = new[] { 5f, 5f, 7f, 4.5f, 11f }; break;
                case "ossuary": outer = new[] { "OssuaryDeadTree", "OssuaryMausoleumOuter", "HoodedStatue", "OssuaryDeadTree", "TempleArch", "OssuaryTombstone" }; outerH = new[] { 12f, 10f, 9f, 10f, 10f, 5f }; break;   // 4.12: ölü ağaç + yosunlu türbe (Meshy CC0)
                case "ruins": outer = new[] { "TempleArch", "HoodedStatue", "PillarBroken", "Tree", "TempleWall", "Pillar" }; outerH = new[] { 10f, 8f, 7f, 11f, 7f, 12f }; break;
                default: outer = new[] { "TempleArch", "HoodedStatue", "PillarBroken", "Pillar", "PillarBroken" }; outerH = new[] { 11f, 12f, 7f, 13f, 5f }; break;
            }
            for (int k = 0; k < 22; k++)
            {
                float deg = k * (360f / 22f) + Rf(-5f, 5f);
                var p = P(deg, WR + Rf(6f, 15f));
                int pick = rnd.Next(outer.Length);
                if (m.id == "ruins" && Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(deg, 90f)), Mathf.Abs(Mathf.DeltaAngle(deg, 270f))) < 24f) continue;   // şapel cepheleri
                float yaw = Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg + Rf(-25f, 25f);
                if (Props.Fit(outer[pick], t, p, yaw, outerH[pick] * Rf(0.85f, 1.15f)) == null && m.id == "ossuary") Props.Fit("PillarBroken", t, p, yaw, Rf(5f, 8f));
            }
            // Merkez parçası (küçük; kaide + parıltı halkası)
            var (centerModel, centerH) = m.id switch
            {
                "moonfall" => ("MoonPedestal", 2.4f),
                "pawhaven" => ("Well", 2.6f),
                "frostpeak" => ("DragonEgg", 2.6f),
                _ => ("TreasureHoard", 1.9f),
            };
            if (m.id == "ruins") return RuinsCourtyard(root, c, m);
            if (m.layout == "bridge" || m.layout == "hexdais") return 0f;   // köprü / altıgen platform: ayrı kurulur
            if (m.layout == "")
            {
                // Bariyer şeridi kaldırıldı (kullanıcı 3.12) → ortayı zemine oyulmuş madalyon süsler (haritanın taş tonunda)
                var md = KS.Node("Madalyon", root, Vector3.zero); md.position = c;
                if (m.id == "pawhaven") FloorMedallion(md, KS.Hex("5a4a38"), KS.Hex("c8b08a"));
                else FloorMedallion(md, KS.Hex("2a3042"), KS.Hex("a8b4cc"));
            }
            var ct = KS.Node("MerkezParcasi", root, Vector3.zero); ct.position = c;
            GameObject cgo;
            if (centerModel == "Moonstone")
            {
                var holder = KS.Node("ayTasi", ct, Vector3.zero); holder.position = c + Vector3.up * (0.9f + centerH * 0.5f);
                cgo = Props.Moonstone(holder, centerH, 1.5f) ? holder.gameObject : null;
            }
            else cgo = Props.Fit(centerModel, ct, c + Vector3.up * 0.5f, 0f, centerH);
            if (cgo == null) return 0f;
            float cr = 1.5f;
            var stone = StoneMat(m.id);
            KS.Part(ct, KS.Cylinder, stone, new Vector3(0, 0.25f, 0), new Vector3((cr + 0.5f) * 2f, 0.25f, (cr + 0.5f) * 2f), name: "merkezKaide");
            KS.Part(ct, MeshGen.Torus(cr + 0.52f, 0.06f, 64, 6), Mat.Lit(m.accent, 0, 0.6f, m.accent * 0.8f), new Vector3(0, 0.52f, 0), Vector3.one, shadows: false);
            World.Add(c, cr + 0.3f);
            return cr + 0.3f;
        }

        /// <summary>Yatay halka/disk mesh'i (yerel, merkez c'de), UV'ler dünya koordinatında (doku 'tile' metrede bir tekrar).</summary>
        static Mesh WorldRing(Vector3 c, float r1, float r2, float tile, int n = 128)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                v.Add(d * r1); v.Add(d * r2);
                uv.Add(new Vector2(c.x + d.x * r1, c.z + d.z * r1) / tile); uv.Add(new Vector2(c.x + d.x * r2, c.z + d.z * r2) / tile);
                if (i < n) { int k = i * 2; tri.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 }); }
            }
            var mesh = new Mesh { name = "DunyaHalka", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (mesh.normals.Length > 0 && mesh.normals[0].y < 0) { tri.Reverse(); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); }
            return mesh;
        }

        /// <summary>
        /// Savaş alanı zemini: modelin bozuk/çukurlu tabanı yerine düz, dokulu yuvarlak döşeme (dünya koordinatında döşenen doku,
        /// 3.5 m'de bir tekrar), kenarında koyu taş + altın kakma halka. Kabartmalar bu zeminin altında kalır.
        /// </summary>
        static void FlatFloor(Transform root, Vector3 c, float radius, string id)
        {
            Texture tex; Color tint = Color.white; float tile = 4f;
            switch (id)
            {
                case "pawhaven": tex = Resources.Load<Texture2D>("Ground/Village_Path"); tint = KS.Hex("e6dccb"); break;
                case "frostpeak": tex = Resources.Load<Texture2D>("Ground/Snow_Path") ?? Resources.Load<Texture2D>("Ground/Mountain_Path"); tint = Color.white; tile = 6f; break;
                case "gnawrath": tex = Resources.Load<Texture2D>("Ground/Castle_Floor"); tint = KS.Hex("cdc4ba"); tile = 5f; break;
                case "ruins": tex = Resources.Load<Texture2D>("Ground/Forest_Path"); tint = KS.Hex("d6d0c2"); tile = 5.5f; break;   // Arena53: Castle_Floor mor taştı → yükleme ekranındaki gibi yosun derzli gri taş
                case "ossuary": tex = Resources.Load<Texture2D>("Ground/Castle_Floor"); tint = KS.Hex("b8cac2"); tile = 5f; break;
                default: tex = Tex.Marble(41, KS.Hex("8a93a6"), KS.Hex("6a7690"), KS.Hex("3a4050")); tint = KS.Hex("d4dbe8"); tile = 6f; break;
            }
            if (tex == null) tex = Tex.Stone(81, KS.Hex("7d828c"), KS.Hex("aeb3bc"), 4);
            const int N = 128;
            var v = new Vector3[N + 1]; var uv = new Vector2[N + 1]; var tri = new int[N * 3];
            v[0] = Vector3.zero; uv[0] = new Vector2(c.x, c.z) / tile;
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N * Mathf.PI * 2f;
                v[i + 1] = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius;
                uv[i + 1] = new Vector2(c.x + v[i + 1].x, c.z + v[i + 1].z) / tile;
                tri[i * 3] = 0; tri[i * 3 + 1] = i + 1; tri[i * 3 + 2] = i == N - 1 ? 1 : i + 2;
            }
            var mesh = new Mesh { name = "ArenaZemini", vertices = v, uv = uv, triangles = tri };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var floor = KS.Part(root, mesh, Mat.Lit(tint, 0.02f, 0.28f, default, tex), c + Vector3.up * 0.015f, Vector3.one, shadows: false, name: "ArenaZemini");
            floor.GetComponent<MeshRenderer>().receiveShadows = true;
            // Kenar: koyu taş şerit + altın kakma (zeminle duvar arasındaki dikiş görünmesin)
            // Frostpeak (kullanıcı 6.12 "tüm zemin karlı olsun, farklılık olmasın"): taş şerit/altın kakma yok, kenar da kar
            if (id == "frostpeak" && tex != null && tex.name == "Snow_Path") return;
            var dark = Mat.Lit(KS.Hex("3a3d46"), 0.1f, 0.35f);
            var gold = Mat.Lit(KS.Hex("e2bd6a"), 0.9f, 0.75f, KS.Hex("402800"));
            KS.Part(root, MeshGen.Ring(radius - 0.9f, radius + 0.6f, 128), dark, c + Vector3.up * 0.085f, Vector3.one, Vector3.zero, shadows: false, name: "zeminKenar");
            KS.Part(root, MeshGen.Ring(radius - 1.05f, radius - 0.9f, 128), gold, c + Vector3.up * 0.105f, Vector3.one, Vector3.zero, shadows: false, name: "zeminKakma");
        }

        /// <summary>
        /// WoW kamerası için çarpışma yüzeyleri: arena modeli, duvarlar, kapı binası, sütunlar ("Ignore Raycast" katmanında
        /// görünmez kopya; oyunun diğer ışın testlerini etkilemez). Yassı zemin parçaları ve efektler atlanır.
        /// </summary>
        /// <summary>Arena objelerinin malzemeleri çift yüzlü çizilir (URP Lit/Simple Lit "_Cull" = 0). Kamera duvar/süs içine
        /// yaklaştığında ya da modelin arka yüzü göründüğünde obje "kaybolmasın". Efekt malzemelerine dokunulmaz.</summary>
        static void DoubleSided(Transform root)
        {
            var done = new System.Collections.Generic.HashSet<Material>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var mt in r.sharedMaterials)
                {
                    if (mt == null || !done.Add(mt)) continue;
                    if (mt.name.Contains("Fx") || mt.renderQueue >= 3000) continue;
                    if (mt.HasProperty("_Cull")) mt.SetFloat("_Cull", 0f);
                    mt.doubleSidedGI = true;
                }
        }

        static bool IsFxOrFlat(MeshRenderer r, Bounds b)
        {
            if (b.size.y < 0.45f) return true;   // zemin, halı, halka, gölge diski
            var mt = r.sharedMaterial;
            if (mt != null)
            {
                string mn = mt.name, sn = mt.shader != null ? mt.shader.name : "";
                if (mn.Contains("Fx") || sn.Contains("Particles") || sn.Contains("Sprites")) return true;   // ışık, perde, rün parıltısı
            }
            string n = r.name.ToLowerInvariant();
            return n.Contains("zemin") || n.Contains("perde") || n.Contains("isima") || n.Contains("halka") || n.Contains("golge") || n.Contains("isik") || n.Contains("minyon");
        }

        /// <summary>
        /// Kullanıcı (5.12): "objelerin içine hiçbir şekilde giremesin". Eskiden yalnız sütun/siper/duvarın engeli vardı; mangal,
        /// moloz, fıçı, heykel, sancak direği gibi süslerin içinden geçiliyordu. Arena içindeki her yere basan objeye (yerde duran,
        /// diz boyunu aşan, ≤ 6 m geniş) kendi taban genişliğinde daire engel eklenir; zaten bir engelin içindekiler atlanır.
        /// Bariyer/kapı (kendi açılır-kapanır engelleri var) ve ışık/efekt parçaları hariç.
        /// </summary>
        static void AddPropObstacles(Transform root, Vector3 c, float R, ArenaLayout L)
        {
            var skip = new System.Collections.Generic.List<Transform>();
            if (L.barrier != null) skip.Add(L.barrier.transform);
            if (L.gateNorth != null) skip.Add(L.gateNorth.transform);
            if (L.gateSouth != null) skip.Add(L.gateSouth.transform);
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                bool sk = false; foreach (var t in skip) if (r.transform.IsChildOf(t)) { sk = true; break; }
                if (sk) continue;
                var b = r.bounds;
                if (IsFxOrFlat(r, b)) continue;
                if (b.min.y > 0.9f) continue;                        // duvara asılı sancak/meşale: yere basmıyor
                float ext = Mathf.Max(b.extents.x, b.extents.z);
                if (ext > 3f) continue;                              // sur, oda duvarı, zemin parçası: kendi çizgi engelleri var
                var p = new Vector3(b.center.x, 0, b.center.z);
                if (KS.FlatDist(p, c) > R + 1f) continue;            // sur dışı manzara
                float rad = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z) * 0.5f + ext * 0.45f, 0.3f, 2.6f);
                bool covered = false;
                foreach (var o in World.Obstacles) if (o.active && KS.FlatDist(o.p, p) + rad * 0.6f <= o.r) { covered = true; break; }
                if (covered) continue;
                // Engel objenin tepesine kadar: üstündeki güverteden geçen engellenmesin (bot 66, frostpeak: köprü ayağı sütununun
                // r≈2 m engeli güverte–rampa birleşimini kapatıyor, köprüdeki herkes takılıp raunt süreden bitiyordu)
                World.Add(p, rad).yMax = b.max.y - 0.3f;
                n++;
            }
            Debug.Log($"[PvP] obje engelleri: {n}");
        }

        public static void AddCameraColliders(Transform root)
        {
            int meshN = 0, boxN = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled) continue;
                var b = r.bounds;
                if (b.size.y < 1.2f || b.max.y < 1.5f) continue;   // zemin, halı, yassı süs
                // WoW gibi: küçük süsler (meşale, sancak, fıçı, oda heykeli) kamerayı itmez; yalnız duvar/kule/anıt/siper
                // Kullanıcı (5.12): kamera hiçbir objenin içine girmesin (içeriden bakınca obje görünmez/saydam oluyordu):
                // eskiden yalnız 2.6 m üstü büyük objeler; şimdi 1.2 m üstü her katı obje (ışık/efekt parçaları hariç)
                if (IsFxOrFlat(r, b) || Mathf.Max(b.size.x, b.size.z) < 0.5f) continue;
                string n = mf.name.ToLowerInvariant();
                if (n.Contains("zemin") || n.Contains("perde") || n.Contains("isima")) continue;
                var go = new GameObject("kameraCarpisma");
                go.layer = 2;
                go.transform.SetParent(mf.transform, false);
                // Okunabilir mesh: birebir şekil; değilse (içe aktarıcı mesh verisini GPU'ya bırakmış) mesh sınırlarında kutu.
                // Eskiden okunamayan modellerde çarpıştırıcı sessizce boş kalıyor, kamera anıtın arkasına düşebiliyordu.
                if (mf.sharedMesh.isReadable) { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; meshN++; }
                else
                {
                    // bot113 (Gnawrath): yuvarlak kulenin kutusunun köşesi modelin dışına taşıyor, kuleye yaslanan Aldric'in bakış noktası
                    // kutunun içinde kalınca küre atışı kuleyi görmüyor, kamera kulenin arkasına düşüyordu → yuvarlak tabanlı modele kapsül
                    var mb = mf.sharedMesh.bounds;
                    if (Mathf.Abs(mb.size.x - mb.size.z) < 0.25f * Mathf.Max(mb.size.x, mb.size.z) && mb.size.y > Mathf.Max(mb.size.x, mb.size.z))
                    {
                        var cc = go.AddComponent<CapsuleCollider>(); cc.direction = 1; cc.center = mb.center;
                        cc.radius = (mb.size.x + mb.size.z) * 0.25f * 0.9f; cc.height = mb.size.y;
                    }
                    else { var bc = go.AddComponent<BoxCollider>(); bc.center = mb.center; bc.size = mb.size * 0.92f; }
                    boxN++;
                }
            }
            Debug.Log($"[PvP] kamera carpismalari: mesh {meshN}, kutu {boxN}");
        }

        /// <summary>
        /// Frostpeak köprüsü (kullanıcı 3.12: "Blade's Edge gibi köprülü", özgün): kuzey-güney ekseninde, iki yarıyı birleştiren
        /// 4.6 m yüksekliğinde taş güverte + iki ucunda kapılara doğru inen rampalar. Güvertenin altından geçilir (doğu-batı),
        /// üstünden nişan alınır, kenarından aşağı atlanır. Rampa yanlarında korkuluk; güverte uçlarında kalın ayaklar
        /// (alttan rampanın altına girilmez). Bariyer kapalıyken güvertede de geçilemez (çizgi engeli her yüksekliktedir).
        /// </summary>
        public const float BridgeH = 4.6f, BridgeHalfLen = 7f, BridgeHalfW = 2.6f, BridgeRamp = 13f;

        /// <summary>
        /// Kullanıcı (6.12): "köprü bu olsun (Meshy Frozen Azure Arch), biraz genişlet ve büyüt, burada da savaş ve saklanma olsun".
        /// Doğal buz kemeri: 44 m boy, 15 m en, tepesi ~5.5 m. Üstü ~8 m genişliğinde yürünür (yay biçimli yüzey: Blender'da
        /// modelin orta çizgisinden ölçülen profil), ortasında altından geçilen tünel (≈3.4 m tavan, görüşü keser), iki yanı dolu
        /// gövde (yerdeki birim içine giremez, etrafından ya da tünelden geçer). Güvertede iki buz kristali siper.
        /// </summary>
        public const float IceLen = 44f, IceWide = 12.5f, IceH = 5.75f, IceWalkHalfW = 3.6f, IceTunnelHalf = 3.4f;
        static readonly float[] IceProfile = { 0.96f, 0.945f, 0.935f, 0.925f, 0.89f, 0.85f, 0.815f, 0.78f, 0.75f, 0.73f, 0.705f, 0.665f,
            // 6.12 (kullanıcı: "köprüye çıkış rampası sorunlu"): modelin ucunda 1-1.9 m dik dudak vardı, karakter buzun içinden geçiyordu →
            // Blender'da uçlar (uzun eksenin %60'ından sonrası) düz rampaya indirildi (~23°); profil aynı rampa: 0.65·(1-a)/0.4
            0.609f, 0.528f, 0.447f, 0.366f, 0.284f, 0.203f, 0.122f, 0.041f };
        static bool IceBridge(Transform root, Vector3 c, ArenaMapDef m, ArenaLayout L)
        {
            if (Resources.Load<GameObject>("Props/IceBridge") == null) return false;
            var t = KS.Node("BuzKopru", root, Vector3.zero); t.position = c;
            var go = Props.Fit("IceBridge", t, c, 90f, IceH);
            if (go == null) return false;
            var b = Props.BoundsOf(go);
            var sc = go.transform.localScale;
            // yaw 90: modelin uzun ekseni (yerel x) dünya z'sine döner
            go.transform.localScale = new Vector3(sc.x * IceLen / Mathf.Max(0.01f, b.size.z), sc.y, sc.z * IceWide / Mathf.Max(0.01f, b.size.x));
            b = Props.BoundsOf(go);
            go.transform.position += new Vector3(c.x - b.center.x, c.y - b.min.y, c.z - b.center.z);
            b = Props.BoundsOf(go);
            Debug.Log($"[PvP] buz köprü boyut={b.size}");
            float peak = IceH * IceProfile[0];
            var prof = new float[IceProfile.Length];
            for (int i = 0; i < prof.Length; i++) prof[i] = IceProfile[i] / IceProfile[0];
            var pf = new World.Platform { c = c, yaw = 0f, halfLen = IceTunnelHalf, halfW = IceWalkHalfW, height = peak, rampLen = IceLen * 0.5f - IceTunnelHalf, profile = prof, bodyHalfW = IceWide * 0.5f };
            World.Platforms.Add(pf);
            float half = IceLen * 0.5f;
            foreach (var sz in new[] { -1f, 1f })
            {
                // 6.12 (kullanıcı: "köprüyü geçilebilir yap, üstünde savaşılabilir ve kenarından atlanabilir"): gövde engelleri ve yan
                // korkuluk kaldırıldı — gövdeyi World.Platform.bodyHalfW yönetir (yerdeki giremez, kenardan atlayan dışa kayıp düşer)
                // Güvertede siper: buz kristali (iki yarıda nokta simetrik)
                var cp = c + new Vector3(sz * 1.7f, 0, sz * 9.5f);
                float ch = pf.SurfaceAt(cp);
                var cg = Props.Fit("IceCrystal", t, cp + Vector3.up * (ch - 0.25f), sz * 40f, 2.6f);
                if (cg != null)
                {
                    Props.Glow(cg, new Color(0.35f, 0.75f, 1f) * 0.9f, false);
                    var o = World.Add(cp, 1.05f); o.yMin = ch - 1.2f;
                    L.pillars.Add(cp); L.pillarRadii.Add(1.1f);
                }
                // Köprü ayaklarında buz fener (ışık)
                foreach (var sx in new[] { -1f, 1f })
                {
                    // bot110: x=7.6'daki fener gövde ile arasındaki koridoru tıkıyordu (ucu dolanan Rogue fenerden kaçarken gövdeye itilip takıldı) → dışarı
                    var lp = c + new Vector3(sx * (IceWide * 0.5f + 3.3f), 0, sz * (half - 3f));
                    if (Props.Fit("FrostLantern", t, lp, sz > 0 ? 180f : 0f, 2.4f) != null) World.Add(lp, 0.8f);
                }
                var lt = KS.Node("kopruIsik", t, Vector3.zero); lt.position = c + new Vector3(0, 2.2f, sz * (half - 0.5f));
                var li = lt.gameObject.AddComponent<Light>(); li.type = LightType.Point; li.range = 9f; li.intensity = 1.6f; li.color = new Color(0.55f, 0.8f, 1f); li.shadows = LightShadows.None;
            }
            return true;
        }
        static void StoneBridge(Transform root, Vector3 c, ArenaMapDef m)
        {
            var t = KS.Node("Kopru", root, Vector3.zero); t.position = c;
            var pf = new World.Platform { c = c, yaw = 0f, halfLen = BridgeHalfLen, halfW = BridgeHalfW, height = BridgeH, rampLen = BridgeRamp };
            World.Platforms.Add(pf);
            var stone = StoneMat(m.id);
            var dark = Mat.Lit(KS.Hex("4a5058"), 0.05f, 0.25f);
            const float Th = 0.7f;
            // Güverte
            KS.Part(t, KS.Cube, stone, new Vector3(0, BridgeH - Th * 0.5f, 0), new Vector3(BridgeHalfW * 2f, Th, BridgeHalfLen * 2f), name: "kopruGuverte");
            // Güverte kenar taşları (alçak, yürümeyi kesmez; görsel)
            foreach (var sx in new[] { -1f, 1f })
                KS.Part(t, KS.Cube, dark, new Vector3(sx * (BridgeHalfW - 0.12f), BridgeH + 0.08f, 0), new Vector3(0.24f, 0.16f, BridgeHalfLen * 2f), name: "kopruKenar");
            // Rampalar (eğik levha) + korkuluklar
            float rl = Mathf.Sqrt(BridgeRamp * BridgeRamp + BridgeH * BridgeH), ang = Mathf.Atan2(BridgeH, BridgeRamp) * Mathf.Rad2Deg;
            foreach (var sz in new[] { -1f, 1f })
            {
                float zc = sz * (BridgeHalfLen + BridgeRamp * 0.5f);
                KS.Part(t, KS.Cube, stone, new Vector3(0, BridgeH * 0.5f - Th * 0.5f, zc), new Vector3(BridgeHalfW * 2f, Th, rl), new Vector3(sz * ang, 0, 0), name: "kopruRampa");
                foreach (var sx in new[] { -1f, 1f })
                {
                    KS.Part(t, KS.Cube, dark, new Vector3(sx * (BridgeHalfW + 0.18f), BridgeH * 0.5f + 0.45f, zc), new Vector3(0.36f, 0.9f, rl), new Vector3(sz * ang, 0, 0), name: "kopruKorkuluk");
                    // Korkuluk engeli (her yükseklikte): rampaya yandan girilmez, rampadan yana düşülmez
                    for (float z = BridgeHalfLen; z <= BridgeHalfLen + BridgeRamp * 0.82f; z += 0.9f)
                        World.Add(c + new Vector3(sx * (BridgeHalfW + 0.4f), 0, sz * z), 0.45f);
                }
                // Güverte ucundaki kalın ayak: alttan rampanın altına girilmesin (yalnız yerdekileri engeller)
                var pier = c + new Vector3(0, 0, sz * (BridgeHalfLen - 0.6f));
                var pg = Props.Fit("Pillar", t, pier, 0f, BridgeH);
                if (pg != null) { var b = Props.BoundsOf(pg); float w = Mathf.Max(b.size.x, b.size.z); if (w > 0.01f) { var sc = pg.transform.localScale; float k = (BridgeHalfW * 1.6f) / w; pg.transform.localScale = new Vector3(sc.x * k, sc.y, sc.z * k); } }
                else KS.Part(t, KS.Cube, stone, new Vector3(0, BridgeH * 0.5f, sz * (BridgeHalfLen - 0.6f)), new Vector3(BridgeHalfW * 1.6f, BridgeH, 1.4f));
                foreach (var sx in new[] { -1.2f, 0f, 1.2f })
                {
                    var o = World.Add(pier + new Vector3(sx, 0, sz * 1.2f), 1.25f); o.yMax = BridgeH - 1f;
                }
                // Rampanın ortasında taş destek (görsel)
                KS.Part(t, KS.Cube, dark, new Vector3(0, BridgeH * 0.25f, sz * (BridgeHalfLen + BridgeRamp * 0.35f)), new Vector3(BridgeHalfW * 1.4f, BridgeH * 0.5f, 1.1f), name: "rampaDestek");
                // Güverte köşelerinde fener
                foreach (var sx in new[] { -1f, 1f })
                    Props.Torch(t, c + new Vector3(sx * (BridgeHalfW - 0.3f), BridgeH, sz * (BridgeHalfLen - 0.4f)), sx > 0);
            }
            Debug.Log("[PvP] köprü kuruldu");
        }

        /// <summary>
        /// Gnawrath taht kürsüsü: ortada 1.8 m yüksek, 9×9 m taş kürsü, doğu-batı rampaları; üstünde hazine yığını (merkez parça
        /// kürsüye çıkar). Kürsü dolu bir blok: yandan altına girilmez (yalnız yerdekileri engelleyen kenar daireleri), üstten
        /// kenardan aşağı atlanır. Tepeyi tutan uzağı görür; bariyer kürsünün üstünde de geçilmez.
        /// </summary>
        public const float DaisH = 1.8f, DaisHalf = 4.5f, DaisRamp = 6f;
        static void ThroneDais(Transform root, Vector3 c, ArenaMapDef m)
        {
            var t = KS.Node("Kursu", root, Vector3.zero); t.position = c;
            var pf = new World.Platform { c = c, yaw = 90f, halfLen = DaisHalf, halfW = DaisHalf, height = DaisH, rampLen = DaisRamp, solid = true };
            World.Platforms.Add(pf);
            // Arena51: açık bej levha gibi duruyordu → koyu, sık dokulu taş + üstte kızıl halı yolu (salonun rengine uysun)
            var stone = Mat.Lit(Color.white, 0.05f, 0.2f, default, Tex.Stone(76, KS.Hex("2e2a33"), KS.Hex("4a4450"), 6), new Vector2(3, 3));
            var trim = Mat.Lit(KS.Hex("b08a4a"), 0.6f, 0.5f);
            var rug = Mat.Lit(KS.Hex("5a1a1e"), 0f, 0.15f);
            KS.Part(t, KS.Cube, stone, new Vector3(0, DaisH * 0.5f, 0), new Vector3(DaisHalf * 2f, DaisH, DaisHalf * 2f), name: "kursuBlok");
            KS.Part(t, KS.Cube, rug, new Vector3(0, DaisH + 0.05f, 0), new Vector3(DaisHalf * 2f - 0.3f, 0.04f, 2.6f), shadows: false, name: "kursuHali");
            // Arena101: kenar şeridi tüm üstü kaplayan levhaydı (kürsü düz bej görünüyordu) → yalnız dört kenarda ince altın bant
            foreach (var s in new[] { -1f, 1f })
            {
                KS.Part(t, KS.Cube, trim, new Vector3(0, DaisH + 0.03f, s * (DaisHalf - 0.05f)), new Vector3(DaisHalf * 2f + 0.2f, 0.08f, 0.3f), name: "kursuKenar");
                KS.Part(t, KS.Cube, trim, new Vector3(s * (DaisHalf - 0.05f), DaisH + 0.03f, 0), new Vector3(0.3f, 0.08f, DaisHalf * 2f + 0.2f), name: "kursuKenar");
            }
            float rl = Mathf.Sqrt(DaisRamp * DaisRamp + DaisH * DaisH), ang = Mathf.Atan2(DaisH, DaisRamp) * Mathf.Rad2Deg;
            foreach (var sx in new[] { -1f, 1f })
            {
                // 3.12: Meshy CC0 taş merdiven (yan duvarlı) rampanın yerine; model yerel -z'ye doğru yükselir → yaw 90·sx merkeze çıkar
                if (Props.FitBox("GnawStairs", t, c + new Vector3(sx * (DaisHalf + DaisRamp * 0.5f), 0f, 0f), 90f * sx, new Vector3(DaisHalf * 2f + 0.4f, DaisH, DaisRamp)) != null) continue;
                // yaw 90: platformun yerel z'si dünya x'i → rampalar doğu/batı
                var rot = new Vector3(sx * ang, 90f, 0f);
                KS.Part(t, KS.Cube, stone, new Vector3(sx * (DaisHalf + DaisRamp * 0.5f), DaisH * 0.5f - 0.3f, 0), new Vector3(DaisHalf * 2f, 0.6f, rl), rot, name: "kursuRampa");
            }
            // 3.12: fare kralının boş tahtı (Meshy CC0 boynuzlu taht) kürsünün kuzey ucunda, güneye bakar
            // bot106: Warlock taht ile hazine yığını arasındaki 0.5 m'lik cebe girip takıldı → taht kenara, arası tek engelle kapalı
            var tp = c + new Vector3(0f, DaisH, DaisHalf - 0.8f);
            if (Props.Fit("GnawThrone", t, tp, 180f, 3.6f) != null) { World.Add(tp, 0.95f); World.Add(c + new Vector3(0f, DaisH, 2.6f), 0.85f); }
            // Yandan altına girilmesin: kuzey/güney kenarları + rampa yanlarının yüksek kısmı (yalnız yerdekileri engeller)
            foreach (var sz in new[] { -1f, 1f })
            {
                for (float x = -DaisHalf; x <= DaisHalf + 0.01f; x += 1f) { var o = World.Add(c + new Vector3(x, 0, sz * (DaisHalf + 0.3f)), 0.6f); o.yMax = DaisH - 0.9f; }
                foreach (var sx in new[] { -1f, 1f })
                    for (float x = DaisHalf; x <= DaisHalf + DaisRamp * 0.5f; x += 1f) { var o = World.Add(c + new Vector3(sx * x, 0, sz * (DaisHalf + 0.3f)), 0.6f); o.yMax = DaisH - 0.9f; }
            }
            // Merkez parça (hazine yığını + kaide) kürsünün üstüne çıkar
            var ct = root.Find("Surlar/MerkezParcasi") ?? root.Find("MerkezParcasi");
            if (ct == null) foreach (Transform ch in root.GetComponentsInChildren<Transform>()) if (ch.name == "MerkezParcasi") { ct = ch; break; }
            if (ct != null) ct.position += Vector3.up * DaisH;
            Debug.Log("[PvP] kürsü kuruldu");
        }

        /// <summary>
        /// Gravecall Ossuary'nin ortası: alçak altıgen taş platform (30 cm, her yandan adımla çıkılır; World.Platform),
        /// üstünde bronz kakma ve soluk yeşil rün dairesi; çaprazlarda yeşil rünlü dört dikilitaş (görüşü keser);
        /// sur dibinde dev kemik kaburgalar ve sivri kemik öbekleri (dövüş alanının dışında), sekiz yeşil ateşli mangal.
        /// </summary>
        static void HexDais(Transform root, Vector3 c, ArenaMapDef m, ArenaLayout L)
        {
            var t = KS.Node("Ossuary", root, Vector3.zero); t.position = c;
            const float H = 0.3f, RHex = 6.2f;
            World.Platforms.Add(new World.Platform { c = c, yaw = 0f, halfLen = 4.6f, halfW = 4.6f, height = H, rampLen = 0.01f });
            var stone = Mat.Lit(Color.white, 0.05f, 0.25f, default, Tex.Stone(78, KS.Hex("5e6c66"), KS.Hex("8a9a92"), 5), new Vector2(2, 2));
            var bronze = Mat.Lit(KS.Hex("9a7a42"), 0.7f, 0.5f, KS.Hex("2a1a00"));
            var green = KS.Hex("7dffa0");
            // Altıgen prizma (yan yüzler + üst)
            var hex = new Mesh { name = "altigen" };
            var v = new List<Vector3>(); var tri = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                float a0 = i * 60f * Mathf.Deg2Rad, a1 = (i + 1) * 60f * Mathf.Deg2Rad;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * RHex, p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * RHex;
                int b = v.Count; v.Add(p0); v.Add(p1); v.Add(p1 + Vector3.up * H); v.Add(p0 + Vector3.up * H);
                tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                int tb = v.Count; v.Add(Vector3.up * H); v.Add(p1 + Vector3.up * H); v.Add(p0 + Vector3.up * H);
                tri.AddRange(new[] { tb, tb + 1, tb + 2 });
            }
            hex.SetVertices(v); hex.SetTriangles(tri, 0);
            var uv = new List<Vector2>(); foreach (var q in v) uv.Add(new Vector2(q.x, q.z) / 3f); hex.SetUVs(0, uv);
            hex.RecalculateNormals(); hex.RecalculateBounds();
            KS.Part(t, hex, stone, Vector3.zero, Vector3.one, shadows: false, name: "altigenPlatform");
            // Bronz kenar şeridi + içte ikinci altıgen çizgi
            for (int i = 0; i < 6; i++)
            {
                float a0 = i * 60f, am = a0 + 30f;
                foreach (var (rr, w) in new[] { (RHex * 0.866f - 0.15f, 0.18f), (RHex * 0.55f, 0.1f) })
                {
                    var mid = Quaternion.Euler(0, -am, 0) * Vector3.right * rr;
                    float len = 2f * rr * Mathf.Tan(30f * Mathf.Deg2Rad);
                    KS.Part(t, KS.Cube, bronze, mid + Vector3.up * (H + 0.01f), new Vector3(w, 0.02f, len), new Vector3(0, -am + 90f, 0), shadows: false, name: "bronzKakma");
                }
            }
            // Arena52: platform koyu zeminde seçilmiyordu → ortada iki rün dairesi + kenar boyunca soluk yeşil parıltı
            KS.Part(t, MeshGen.Ring(1.2f, 1.45f, 48), Mat.FxAdd(new Color(green.r, green.g, green.b, 0.55f)), Vector3.up * (H + 0.02f), Vector3.one, Vector3.zero, shadows: false, name: "runDairesi");
            KS.Part(t, MeshGen.Ring(3.1f, 3.3f, 64), Mat.FxAdd(new Color(green.r, green.g, green.b, 0.35f)), Vector3.up * (H + 0.02f), Vector3.one, Vector3.zero, shadows: false, name: "runDairesi2");
            KS.Part(t, MeshGen.Ring(RHex * 0.87f, RHex + 0.6f, 6), Mat.FxAdd(new Color(green.r, green.g, green.b, 0.16f)), Vector3.up * 0.04f, Vector3.one, Vector3.zero, shadows: false, name: "kenarIsima");   // 6 dilimli halka = altıgen, köşeleri platformla aynı açıda
            // Dört dikilitaş (çaprazlarda, platformun köşe hizasında)
            var dark = Mat.Lit(KS.Hex("2c3532"), 0.1f, 0.3f);
            var rune = Mat.Lit(green, 0f, 0.6f, green * 2.2f);
            foreach (var deg in new[] { 45f, 135f, 225f, 315f })
            {
                var p = c + Quaternion.Euler(0, deg, 0) * Vector3.forward * 9f;
                var o = KS.Node("dikilitas", t, Vector3.zero); o.position = p; o.rotation = Quaternion.Euler(0, deg, 0);
                // 3.12: Meshy CC0 rünlü dikilitaş, basamakları merkeze bakan yuvarlak taş kaidenin üstünde
                var ob = Props.Fit("OssuaryObelisk", o, p + Vector3.up * 0.5f, deg + 45f, 7.4f);
                if (ob != null)
                {
                    Props.Fit("OssuaryDais", o, p, deg + 180f, 0.6f);
                    Props.Glow(ob, green * 0.22f);
                }
                else
                {
                KS.Part(o, KS.Cube, stone, new Vector3(0, 0.35f, 0), new Vector3(2.2f, 0.7f, 2.2f), name: "dikilitasKaide");
                KS.Part(o, KS.Cube, dark, new Vector3(0, 3.6f, 0), new Vector3(1.3f, 5.8f, 1.3f), name: "dikilitasGovde");
                KS.Part(o, MeshGen.Cone(4, 0.95f, 1.4f), dark, new Vector3(0, 7.2f, 0), Vector3.one, new Vector3(0, 45f, 0), name: "dikilitasUc");
                for (int f = 0; f < 4; f++)
                {
                    var face = Quaternion.Euler(0, f * 90f, 0) * Vector3.forward;
                    for (int k = 0; k < 3; k++)
                        KS.Part(o, KS.Cube, rune, face * 0.66f + Vector3.up * (2.2f + k * 1.5f), new Vector3(0.36f, 0.85f, 0.04f), new Vector3(0, f * 90f, 0), shadows: false, name: "run");
                }
                }
                var l = new GameObject("dikilitasIsigi").AddComponent<Light>(); l.transform.SetParent(o, false); l.transform.localPosition = new Vector3(0, 3.5f, 0);
                l.type = LightType.Point; l.color = green; l.range = 9f; l.intensity = 1.6f; l.shadows = LightShadows.None;
                World.Add(p, 1.2f); L.pillars.Add(p); L.pillarRadii.Add(1.25f);
            }
            // Sur dibinde dev kemik kaburgalar ve sivri kemikler (alanın dışı: R + 1..3)
            var bone = Mat.Lit(KS.Hex("d6cfae"), 0.05f, 0.45f);
            float R = m.ringR;
            var rnd = new System.Random(9137);
            float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < 30; i++)
            {
                float deg = i * 12f + Rf(-3f, 3f);
                float fromAxis = Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(deg, 0f)), Mathf.Abs(Mathf.DeltaAngle(deg, 180f)));
                if (fromAxis < 16f) continue;   // oda kapılarının önü açık
                var dir = Quaternion.Euler(0, deg, 0) * Vector3.forward;
                var p = c + dir * (R + Rf(1.0f, 2.2f));
                bool rib = i % 3 == 0;
                float len = rib ? Rf(6f, 8.5f) : Rf(2.2f, 3.8f);
                // 3.12: Meshy CC0 modeller — kaburga yerine dev kaburga kafesi, her üç kemikten birinin yerine boynuzlu kafatası yığını
                float yawIn = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
                // Arena101: kaburga 4 m boyda 13 m uzun çıkıyor, sur içine (mangalların üstüne) taşıyordu → 2.8 m, surun 7 m dışında, uzun ekseni sura paralel
                if (rib && Props.Fit("Ribcage", t, c + dir * (R + 9f), yawIn + Rf(-12f, 12f), Rf(2.6f, 3.0f)) != null) continue;
                if (i % 3 == 1 && Props.Fit("BoneCairn", t, p, yawIn + Rf(-35f, 35f), Rf(1.7f, 2.4f)) != null) continue;
                // İçe doğru eğik sivri kemik / kavisli kaburga
                var rot = Quaternion.LookRotation(-dir) * Quaternion.Euler(rib ? -55f : -70f + Rf(-10f, 10f), Rf(-15f, 15f), 0f);
                KS.Part(t, MeshGen.Cone(7, rib ? 0.42f : 0.3f, len), bone, p - c, Vector3.one, rot.eulerAngles, name: "kemik");
            }
            // Sekiz yeşil ateşli mangal (sur dibinde)
            for (int k = 0; k < 8; k++)
            {
                float deg = 22.5f + k * 45f;
                var pp = c + Quaternion.Euler(0, deg, 0) * Vector3.forward * (R - 0.6f);
                var bz = KS.Node("yesilMangal", t, Vector3.zero); bz.position = pp;
                // 3.12: Meshy CC0 kafatası işlemeli sivri demir mangal (yoksa silindir + koni)
                if (Props.Fit("SkullBrazier", bz, pp, deg + 180f, 1.2f) == null)
                {
                    KS.Part(bz, KS.Cylinder, dark, new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.45f, 0.9f));
                    KS.Part(bz, MeshGen.Cone(8, 0.7f, 0.45f), bronze, new Vector3(0, 0.95f, 0), Vector3.one, new Vector3(180, 0, 0));
                }
                if (PackFx.SpawnTinted("ground_fire", pp + Vector3.up * 0.95f, 0.45f, 99999f, green, bz) == null)
                    Fx.Loop(bz, new Vector3(0, 1.1f, 0), new Color(green.r, green.g, green.b, 0.8f), 18, 0.35f, 0.18f, 0.7f, 0.9f, 0.25f, true);
                var bl = new GameObject("mangalIsigi").AddComponent<Light>(); bl.transform.SetParent(bz, false); bl.transform.localPosition = Vector3.up * 1.6f;
                bl.type = LightType.Point; bl.color = green; bl.range = 9f; bl.intensity = 1.8f; bl.shadows = LightShadows.None;
                World.Add(pp, 0.8f);
            }
            // 4.12: sur dışında mezarlık — eğri büğrü mezar taşları ve sur dibinde yatan lahitler (Meshy CC0; model yoksa atlanır).
            // Sur dışı yürünemez, engel kaydı gerekmez. Oda kapılarının (kuzey/güney) arkası boş kalır.
            if (Resources.Load<GameObject>("Props/OssuaryTombstone") != null)
                for (int i = 0; i < 34; i++)
                {
                    float deg = Rf(0f, 360f);
                    float fromAxis = Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(deg, 0f)), Mathf.Abs(Mathf.DeltaAngle(deg, 180f)));
                    if (fromAxis < 20f) continue;
                    var gp = c + Quaternion.Euler(0, deg, 0) * Vector3.forward * (R + Rf(4f, 16f));
                    var g = Props.Fit("OssuaryTombstone", t, gp, deg + 180f + Rf(-20f, 20f), Rf(1.5f, 2.6f));
                    if (g != null) g.transform.rotation *= Quaternion.Euler(Rf(-9f, 9f), 0f, Rf(-7f, 7f));   // çökmüş, eğik
                }
            Debug.Log("[PvP] ossuary kuruldu");
        }

        /// <summary>
        /// Greywhisker Ruins (kullanıcı 3.12: "Ruins yükleme ekranını referans alarak oluştur"): açık, yuvarlak taş avlu; ortada
        /// zemine oyulmuş iç içe halkalar + pusula yıldızı (yükseltisiz, kimseyi engellemez), surların ardında doğu ve batıda
        /// gül pencereli yıkık şapel cephesi (yalnız görsel, alacakaranlık gökyüzüne siluet). Görüş kesme: kaideli yas heykelleri,
        /// kırık duvar ve devrik sütunlar (siper planlayıcısı). Döndürür 0: merkez açık.
        /// </summary>
        static float RuinsCourtyard(Transform root, Vector3 c, ArenaMapDef m)
        {
            var t = KS.Node("Avlu", root, Vector3.zero); t.position = c;
            FloorMedallion(t, KS.Hex("2e322c"), KS.Hex("8a8e7e"));

            // Şapel cepheleri: surun ardında doğu ve batıda, merkeze bakar
            var stone = StoneMat(m.id);
            float WR = m.ringR + 2.6f;
            foreach (var deg in new[] { 90f, 270f })
                ChapelFacade(root, c, c + Quaternion.Euler(0, deg, 0) * Vector3.forward * (WR + 9f), stone);
            return 0f;
        }

        /// <summary>
        /// Ortaya zemine oyulmuş madalyon (iç içe halkalar + 8 kollu pusula yıldızı + dış halkada 4 ok ucu). Düz renk (doku yok,
        /// gerilme/yelpaze bozukluğu olmaz), ışık yaymaz, zeminden 2.5–5 cm yukarıda (titreşme olmaz). t: merkezdeki düğüm.
        /// </summary>
        static void FloorMedallion(Transform t, Color grooveCol, Color inlayCol)
        {
            // Oyuk çizgiler: koyu, mat, ışık yaymaz; zeminden 6 cm yukarıda: arena zemini (Terrain) +4 cm'de, eskiden aynı yükseklikteydi → titreşip parçalı görünüyordu (Arena89)
            var groove = Mat.Lit(grooveCol, 0f, 0.12f);
            var inlay = Mat.Lit(inlayCol, 0f, 0.18f);
            foreach (var (r1, r2, y) in new[] { (5.5f, 5.75f, 0.10f), (6.2f, 6.35f, 0.10f), (11.3f, 11.6f, 0.10f), (12.15f, 12.3f, 0.10f) })
                KS.Part(t, MeshGen.Ring(r1, r2, 128), groove, new Vector3(0, y, 0), Vector3.one, Vector3.zero, shadows: false, name: "oymaHalka");
            // Pusula yıldızı: 4 uzun + 4 kısa kol (koyu dış çizgi, açık iç dolgu = oyma kabartma görüntüsü)
            for (int k = 0; k < 8; k++)
            {
                bool main = k % 2 == 0;
                float L = main ? 5.3f : 3.1f, w = main ? 0.85f : 0.5f;
                KS.Part(t, Kite(L, w), groove, new Vector3(0, 0.102f, 0), Vector3.one, new Vector3(0, k * 45f, 0), shadows: false, name: "yildizKolu");
                KS.Part(t, Kite(L - 0.45f, w - 0.22f), inlay, new Vector3(0, 0.108f, 0), Vector3.one, new Vector3(0, k * 45f, 0), shadows: false, name: "yildizIci");
            }
            KS.Part(t, MeshGen.Ring(0f, 0.7f, 48, true), groove, new Vector3(0, 0.112f, 0), Vector3.one, Vector3.zero, shadows: false, name: "yildizGobek");
            // Dış halkada 4 ok ucu (yükleme ekranındaki gibi)
            for (int k = 0; k < 4; k++)
                KS.Part(t, Kite(1.5f, 0.55f), groove, Quaternion.Euler(0, k * 90f + 45f, 0) * Vector3.forward * 10.9f + Vector3.up * 0.104f, Vector3.one, new Vector3(0, k * 90f + 45f, 0), shadows: false, name: "halkaOku");

        }

        /// <summary>Uçurtma/elmas biçimli düz zemin şekli (yerel +z boyunca uzun, merkezden başlar).</summary>
        static Mesh Kite(float L, float w)
        {
            var mesh = new Mesh { name = "Kite" };
            mesh.vertices = new[] { Vector3.zero, new Vector3(w, 0, L * 0.28f), new Vector3(0, 0, L), new Vector3(-w, 0, L * 0.28f) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (mesh.normals[0].y < 0) { mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateNormals(); }
            return mesh;
        }

        /// <summary>
        /// Yıkık gotik şapel cephesi (yükleme ekranındaki arka plan yapısı): merdivenli kaide, iki yanında kare kuleler, sivri
        /// kemerli kapı (TempleArch modeli), üstte gül pencere (taş halka + dört yaprak), iki sivri pencere; pencerelerden
        /// gün batımı turuncusu sızar. Üst kenar kırık (farklı boyda taş dişler). Yalnız görsel (sur dışında).
        /// </summary>
        static void ChapelFacade(Transform root, Vector3 c, Vector3 p, Material stone)
        {
            var t = KS.Node("SapelCephesi", root, Vector3.zero); t.position = p;
            t.rotation = Quaternion.Euler(0, Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg, 0);   // yerel +z merkeze bakar
            var glow = Mat.Lit(KS.Hex("ff9a50"), 0f, 0.2f, KS.Hex("ff7a2e") * 2.6f);   // Arena53: pencereler kapkara görünüyordu → gün batımı ışığı belirgin
            const float W = 12f, H = 13f, T = 1.4f;
            // Kaide + merdiven (merkeze doğru)
            KS.Part(t, KS.Cube, stone, new Vector3(0, 0.6f, -1f), new Vector3(W + 6f, 1.2f, 7f), name: "kaide");
            for (int s = 0; s < 4; s++)
                KS.Part(t, KS.Cube, stone, new Vector3(0, 0.15f + s * 0.3f, 2.5f + (3 - s) * 0.55f), new Vector3(6f - s * 0.4f, 0.3f, 0.6f), name: "basamak");
            // Ana duvar + ardında turuncu ışık paneli (pencerelerden görünür)
            float y0 = 1.2f;
            KS.Part(t, KS.Cube, glow, new Vector3(0, y0 + H * 0.5f, -T * 0.5f - 0.3f), new Vector3(W - 1f, H - 1f, 0.2f), shadows: false, name: "pencereIsigi");
            // Duvar delikli: pencere bölgelerinin çevresinden kutularla örülür (rose: y0+9.2, r 2.1; sivri pencereler x ±3.1)
            void Block(float x0, float x1, float ya, float yb) => KS.Part(t, KS.Cube, stone, new Vector3((x0 + x1) * 0.5f, y0 + (ya + yb) * 0.5f, 0), new Vector3(x1 - x0, yb - ya, T), name: "cepheTasi");
            Block(-W * 0.5f, W * 0.5f, 0f, 1.2f);                 // alt bant
            Block(-W * 0.5f, -3.9f, 1.2f, 7.2f); Block(-2.3f, -1.9f, 1.2f, 7.2f);   // sol pencere sağ-sol
            Block(1.9f, 2.3f, 1.2f, 7.2f); Block(3.9f, W * 0.5f, 1.2f, 7.2f);
            Block(-1.9f, 1.9f, 6.4f, 7.2f);                        // kapının üstü
            Block(-W * 0.5f, W * 0.5f, 7.2f, 7.8f);               // kemer bandı
            Block(-W * 0.5f, -2.3f, 7.8f, 11.5f); Block(2.3f, W * 0.5f, 7.8f, 11.5f);   // gül pencerenin iki yanı
            // Sivri pencere tepeleri (sivri kemer = 45° dönük küp)
            foreach (var sx in new[] { -3.1f, 3.1f })
                KS.Part(t, KS.Cube, stone, new Vector3(sx, y0 + 7.2f, 0.05f), new Vector3(1.15f, 1.15f, T * 0.9f), new Vector3(0, 0, 45f), name: "sivriKemer");
            // Gül pencere: dış taş halka + 4 yaprak + göbek (dikey)
            var rc = new Vector3(0, y0 + 9.6f, T * 0.5f + 0.02f);
            KS.Part(t, MeshGen.Torus(2.05f, 0.28f, 48, 8), stone, rc, Vector3.one, new Vector3(90, 0, 0), name: "gulPencere");
            for (int k = 0; k < 4; k++)
            {
                var o = Quaternion.Euler(0, 0, k * 90f + 45f) * Vector3.up * 0.95f;
                KS.Part(t, MeshGen.Torus(0.78f, 0.13f, 32, 6), stone, rc + o, Vector3.one, new Vector3(90, 0, 0), name: "gulYaprak");
            }
            KS.Part(t, KS.Cylinder, stone, rc, new Vector3(0.6f, 0.15f, 0.6f), new Vector3(90, 0, 0), name: "gulGobek");
            // Sivri üçgen alın (gable) + kırık üst dişler
            Block(-W * 0.5f, W * 0.5f, 11.95f, 12.6f);           // gül pencerenin üstü
            KS.Part(t, MeshGen.Cone(4, 4.4f, 3.4f), stone, new Vector3(0, y0 + 12.6f, 0), new Vector3(1f, 1f, T / 8.8f * 1.6f), name: "alin");   // üçgen alın (yassı piramit)
            var rnd = new System.Random(911);
            for (int i = 0; i < 9; i++)
            {
                float x = -W * 0.5f + 0.7f + i * (W - 1.4f) / 8f;
                if (Mathf.Abs(x) < 3.6f) continue;
                float hh = 0.6f + (float)rnd.NextDouble() * 2.4f;
                KS.Part(t, KS.Cube, stone, new Vector3(x, y0 + 12.6f + hh * 0.5f, 0), new Vector3(0.9f, hh, T * 0.9f), new Vector3(0, 0, (float)rnd.NextDouble() * 6f - 3f), name: "kirikDis");
            }
            // Kapı: sivri kemer modeli, yoksa koyu kapı boşluğu
            KS.Part(t, KS.Cube, Mat.Lit(KS.Hex("120f0e"), 0f, 0.1f), new Vector3(0, y0 + 2.6f, T * 0.5f + 0.01f), new Vector3(3.6f, 5.2f, 0.05f), shadows: false, name: "kapiBoslugu");
            Props.Fit("TempleArch", t, p + t.forward * (T * 0.5f + 0.4f) + Vector3.up * y0, t.eulerAngles.y, 6.6f);
            // Yan kuleler (kare, kademeli, kırık tepe)
            foreach (var sx in new[] { -1f, 1f })
            {
                float x = sx * (W * 0.5f + 1.1f);
                KS.Part(t, KS.Cube, stone, new Vector3(x, y0 + 8f, 0), new Vector3(2.6f, 16f, 2.6f), name: "yanKule");
                KS.Part(t, KS.Cube, stone, new Vector3(x, y0 + 0.6f, 0), new Vector3(3.2f, 1.2f, 3.2f), name: "kuleTaban");
                KS.Part(t, KS.Cube, stone, new Vector3(x, y0 + 16.3f, 0), new Vector3(3.0f, 0.6f, 3.0f), name: "kuleBasi");
                KS.Part(t, MeshGen.Cone(4, 1.4f, 3.2f), stone, new Vector3(x, y0 + 16.6f, 0), Vector3.one, new Vector3(0, 45f, 0), name: "kuleSivri");
                KS.Part(t, KS.Cube, glow, new Vector3(x, y0 + 11f, 1.32f), new Vector3(0.5f, 1.6f, 0.04f), shadows: false, name: "kulePenceresi");
            }
            // Cephenin önünde iki mangal (sıcak ışık; yükleme ekranındaki kapı ateşleri)
            foreach (var sx in new[] { -2.6f, 2.6f })
                PedestalBrazier(t, p + t.right * sx + t.forward * 2.2f + Vector3.up * 1.2f, stone, 0.75f, false);
        }

        /// <summary>Taş kaide üstünde demir mangal (Ruins): kaide + başlık + kâse + alev + sıcak ışık. collide: savaş alanında engel olsun.</summary>
        static void PedestalBrazier(Transform parent, Vector3 p, Material stone, float scale = 1f, bool collide = true)
        {
            var bz = KS.Node("kaideliMangal", parent, Vector3.zero); bz.position = p; bz.localScale = Vector3.one * scale;
            var iron = Mat.Lit(KS.Hex("2a2622"), 0.7f, 0.45f);
            // 3.12: Meshy CC0 düğüm işlemeli taş kaide + demir kâse (kömürlü); yoksa koddan kurulan kaide
            if (Props.Fit("PedestalBrazier", bz, p, 0f, 2.0f * scale) == null)
            {
            KS.Part(bz, KS.Cube, stone, new Vector3(0, 0.08f, 0), new Vector3(1.25f, 0.16f, 1.25f), name: "mangalTaban");
            KS.Part(bz, KS.Cube, stone, new Vector3(0, 0.66f, 0), new Vector3(0.95f, 1.0f, 0.95f), name: "mangalKaide");
            KS.Part(bz, KS.Cube, stone, new Vector3(0, 1.22f, 0), new Vector3(1.15f, 0.14f, 1.15f), name: "mangalBaslik");
            KS.Part(bz, MeshGen.Cone(12, 0.55f, 0.42f), iron, new Vector3(0, 1.72f, 0), Vector3.one, new Vector3(180, 0, 0), name: "mangalKase");
            KS.Part(bz, MeshGen.Torus(0.55f, 0.05f, 24, 6), iron, new Vector3(0, 1.72f, 0), Vector3.one, name: "mangalAgiz");
            for (int i = 0; i < 3; i++)
                KS.Part(bz, KS.Cube, iron, Quaternion.Euler(0, i * 120f, 0) * Vector3.forward * 0.32f + Vector3.up * 1.42f, new Vector3(0.06f, 0.42f, 0.06f), new Vector3(0, i * 120f, 0), name: "mangalAyak");
            }
            if (PackFx.Ambient("campfire", bz, new Vector3(0, 1.7f, 0), 0.6f) == null)
                KS.Part(bz, KS.Sphere, Mat.Lit(KS.Hex("ffb347"), 0, 0.5f, KS.Hex("ff7a1a") * 3f), new Vector3(0, 1.85f, 0), Vector3.one * 0.45f, shadows: false);
            var l = new GameObject("mangalIsigi").AddComponent<Light>(); l.transform.SetParent(bz, false); l.transform.localPosition = Vector3.up * 2.3f;
            l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.28f); l.range = 9f * scale; l.intensity = 2.0f; l.shadows = LightShadows.None;
            if (collide) World.Add(p, 0.8f * scale);
        }

        /// <summary>Oymalı kare taş sütun (Ruins kuleleri yerine; yükleme ekranındaki dev köşe sütunları): kademeli taban, gövdede
        /// içe gömük panel, korniş başlık, kırık tepe taşları.</summary>
        static void CarvedPillar(Transform parent, Vector3 p, float yaw, float h, Material stone)
        {
            var t = KS.Node("oymaliSutun", parent, Vector3.zero); t.position = p; t.rotation = Quaternion.Euler(0, yaw, 0);
            // 3.12: Meshy CC0 aşınmış armalı taş sütun (yoksa koddan kurulan oymalı sütun)
            if (Props.Fit("HeraldicPillar", t, p, yaw, h) != null) return;
            var dark = Mat.Lit(KS.Hex("3e423a"), 0f, 0.15f);
            KS.Part(t, KS.Cube, stone, new Vector3(0, 0.5f, 0), new Vector3(4.2f, 1f, 4.2f), name: "sutunTaban");
            KS.Part(t, KS.Cube, stone, new Vector3(0, 1.3f, 0), new Vector3(3.7f, 0.6f, 3.7f), name: "sutunTaban2");
            KS.Part(t, KS.Cube, stone, new Vector3(0, 1.6f + (h - 3f) * 0.5f, 0), new Vector3(3.1f, h - 3f, 3.1f), name: "sutunGovde");
            foreach (var f in new[] { 0f, 90f, 180f, 270f })   // her yüzde gömük panel (oyma)
            {
                var o = Quaternion.Euler(0, f, 0);
                KS.Part(t, KS.Cube, dark, o * new Vector3(0, 1.6f + (h - 3f) * 0.5f, 1.56f), new Vector3(2.0f, (h - 3f) * 0.62f, 0.04f), new Vector3(0, f, 0), shadows: false, name: "sutunPanel");
                KS.Part(t, KS.Cube, stone, o * new Vector3(0, 1.6f + (h - 3f) * 0.5f, 1.6f), new Vector3(0.6f, 0.6f, 0.08f), new Vector3(0, f, 45f), name: "sutunArma");
            }
            KS.Part(t, KS.Cube, stone, new Vector3(0, h - 1.1f, 0), new Vector3(3.8f, 0.5f, 3.8f), name: "sutunKorniş");
            KS.Part(t, KS.Cube, stone, new Vector3(0, h - 0.55f, 0), new Vector3(3.3f, 0.6f, 3.3f), name: "sutunBasi");
            KS.Part(t, KS.Cube, stone, new Vector3(0.6f, h + 0.25f, -0.4f), new Vector3(1.6f, 1.0f, 1.8f), new Vector3(0, 12f, 4f), name: "kirikTas");
            KS.Part(t, KS.Cube, stone, new Vector3(-0.8f, h + 0.05f, 0.7f), new Vector3(1.2f, 0.6f, 1.2f), new Vector3(0, -20f, -6f), name: "kirikTas");
        }

        /// <summary>Ruins yas heykeli: yüksek, kademeli kare kaide (önünde oyma arma) üstünde kılıcına dayanmış cüppeli heykel.
        /// Kaidenin kendisi görüş keser. Döndürür: engel yarıçapı.</summary>
        static float RuinsMourner(Transform root, Vector3 c, Vector3 p, Material stone)
        {
            var t = KS.Node("YasHeykeli", root, Vector3.zero); t.position = p;
            float yaw = Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg;
            t.rotation = Quaternion.Euler(0, yaw, 0);
            var dark = Mat.Lit(KS.Hex("3e423a"), 0f, 0.15f);
            KS.Part(t, KS.Cube, stone, new Vector3(0, 0.3f, 0), new Vector3(4.0f, 0.6f, 4.0f), name: "heykelTaban");
            KS.Part(t, KS.Cube, stone, new Vector3(0, 0.75f, 0), new Vector3(3.6f, 0.3f, 3.6f), name: "heykelBasamak");
            KS.Part(t, KS.Cube, stone, new Vector3(0, 1.85f, 0), new Vector3(3.0f, 1.9f, 3.0f), name: "heykelKaide");
            KS.Part(t, KS.Cube, dark, new Vector3(0, 1.85f, 1.51f), new Vector3(1.9f, 1.3f, 0.03f), shadows: false, name: "kaidePanel");
            KS.Part(t, KS.Cube, stone, new Vector3(0, 1.85f, 1.55f), new Vector3(0.75f, 0.75f, 0.1f), new Vector3(0, 0, 45f), name: "kaideArma");
            KS.Part(t, KS.Cube, stone, new Vector3(0, 2.95f, 0), new Vector3(3.3f, 0.3f, 3.3f), name: "kaideBasligi");
            var go = Props.Fit("HoodedStatue", t, p + Vector3.up * 3.1f, yaw, 6.2f);
            if (go == null) KS.Part(t, KS.Cylinder, stone, new Vector3(0, 5.6f, 0), new Vector3(1.4f, 2.5f, 1.4f), name: "heykelYedek");
            return 2.2f;
        }

        // ================================================================== Saklanma planlayıcısı
        public struct CoverSpot { public Vector3 p; public int kind; public float r; public float yaw; }
        public const int CoverBig = 0, CoverMid = 1, CoverSmall = 2;
        static readonly float[] CoverR = { 3.0f, 2.3f, 1.5f };      // planlamada etkin görüş-kesme yarıçapı
        static readonly int[] CoverQuota = { 1, 2, 3 };             // her yarıda: 1 duvar, 2 anıt, 3 küçük yıkıntı

        /// <summary>
        /// WoW arena siper yerleşimi (Ruins of Lordaeron / Nagrand tarzı oynanış, özgün düzen):
        /// 1) Yasak bölgeler: kapı/oda koridoru, Guardian alanı, bariyer bandı, merkez parça, sur kenarı.
        /// 2) Güney yarıda Poisson-disk adaylar (en az 6.5 m arayla, sabit tohum → harita her açılışta aynı).
        /// 3) 2 m ızgarada her noktanın "en yakın sipere uzaklığı" (açıklık); amaç Σ min(açıklık, 11)². Açgözlü: her adımda
        ///    toplamı en çok düşüren (aday, tür) seçilir — kare, en açık bölgeleri öncelikli kapatır. Türler kotalı.
        /// 4) Siperler arası ≥ 3 m yürüme koridoru, surla ≥ 2.6 m (kimse sıkışmaz, kaçış yolu kalır).
        /// 5) Kuzey yarı = güneyin 180° dönmüşü (nokta simetrisi: adil).
        /// </summary>
        public static List<CoverSpot> PlanCover(Vector3 c, float R, float centerR, string seedKey, int[] quotaIn = null, List<Rect> keepOut = null)
        {
            int seed = 17; foreach (char ch in seedKey) seed = seed * 31 + ch;   // sabit tohum (GetHashCode bazı çalışma ortamlarında açılıştan açılışa değişir)
            var rnd = new System.Random(seed ^ 0x2c0fe7);
            float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            float gateZ = R - RoomDepth;                    // oda önü (yerel z, güney negatif)
            float guardZ = gateZ - Mathf.Min(14f, gateZ * 0.6f);
            bool Allowed(Vector2 q, float r)
            {
                float d = q.magnitude;
                if (d < centerR + r + 2.8f) return false;                         // merkez parça
                if (d > R - r - 2.6f) return false;                               // sur
                if (q.y > -2.2f - r) return false;                                // bariyer bandı + kuzey yarı
                if (Mathf.Abs(q.x) < RoomHalfW + 2.5f + r && q.y < -(gateZ - 7f)) return false;   // kapı/oda koridoru
                if ((q - new Vector2(0f, -guardZ)).magnitude < 4.6f + r) return false;          // Guardian alanı
                if (keepOut != null) foreach (var ko in keepOut) if (q.x > ko.xMin - r && q.x < ko.xMax + r && q.y > ko.yMin - r && q.y < ko.yMax + r) return false;   // köprü/kürsü
                return true;
            }
            // Adaylar (Poisson-disk, dart atma)
            var cand = new List<Vector2>();
            for (int tries = 0; tries < 4000 && cand.Count < 60; tries++)
            {
                float a = Rf(Mathf.PI, 2f * Mathf.PI), rr = Mathf.Sqrt(Rf(0f, 1f)) * R;
                var q = new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr);
                if (!Allowed(q, 1.2f)) continue;
                bool ok = true; foreach (var o in cand) if ((o - q).magnitude < 6.5f) { ok = false; break; }
                if (ok) cand.Add(q);
            }
            // Örnek ızgara (güney yarının oynanabilir alanı)
            var samples = new List<Vector2>();
            for (float x = -R; x <= R; x += 2f)
                for (float z = -R; z <= -1.5f; z += 2f)
                {
                    var q = new Vector2(x, z);
                    if (q.magnitude > R - 1.5f || q.magnitude < centerR + 1f) continue;
                    if (Mathf.Abs(q.x) < RoomHalfW && q.y < -gateZ) continue;   // odanın içi
                    samples.Add(q);
                }
            var best = new float[samples.Count];
            for (int i = 0; i < samples.Count; i++) best[i] = Mathf.Max(0f, samples[i].magnitude - centerR);   // merkez parça da siper
            float Score(float[] b) { float s = 0f; foreach (var v in b) { float e = Mathf.Min(v, 11f); s += e * e; } return s; }
            var chosen = new List<CoverSpot>();
            var quota = (int[])(quotaIn ?? CoverQuota).Clone();
            int steps = 0; foreach (var qn in quota) steps += qn;
            float cur = Score(best);
            for (int step = 0; step < steps; step++)
            {
                int bi = -1, bk = -1; float bs = cur;
                for (int ci = 0; ci < cand.Count; ci++)
                    for (int k = 0; k < 3; k++)
                    {
                        if (quota[k] <= 0) continue;
                        float r = CoverR[k];
                        if (!Allowed(cand[ci], r)) continue;
                        bool clear = true;
                        foreach (var o in chosen) if ((new Vector2(o.p.x, o.p.z) - cand[ci]).magnitude < o.r + r + 3f) { clear = false; break; }
                        if (!clear) continue;
                        float s2 = 0f;
                        for (int i = 0; i < samples.Count; i++)
                        {
                            float e = Mathf.Min(best[i], Mathf.Max(0f, (samples[i] - cand[ci]).magnitude - r));
                            e = Mathf.Min(e, 11f); s2 += e * e;
                        }
                        // Büyük siper kotası önce dolsun (duvarlar oynanışı tanımlar); eşitlikte küçük tür kazanmasın
                        s2 *= 1f - 0.03f * (2 - k);
                        if (s2 < bs) { bs = s2; bi = ci; bk = k; }
                    }
                if (bi < 0) break;
                var q = cand[bi];
                for (int i = 0; i < samples.Count; i++) best[i] = Mathf.Min(best[i], Mathf.Max(0f, (samples[i] - q).magnitude - CoverR[bk]));
                cur = Score(best); quota[bk]--;
                // Duvar yönü: merkeze teğet (iki yarı arasındaki uzun görüş hatlarını keser); diğerleri merkeze bakar
                float radialYaw = Mathf.Atan2(-q.x, -q.y) * Mathf.Rad2Deg;
                chosen.Add(new CoverSpot { p = new Vector3(q.x, 0f, q.y), kind = bk, r = CoverR[bk], yaw = bk == CoverBig ? radialYaw + 90f + Rf(-15f, 15f) : radialYaw });
            }
            // 180° döndürülmüş kopya (kuzey yarı) + dünya konumu
            var all = new List<CoverSpot>();
            foreach (var sp in chosen)
            {
                all.Add(new CoverSpot { p = c + sp.p, kind = sp.kind, r = sp.r, yaw = sp.yaw });
                all.Add(new CoverSpot { p = c - sp.p, kind = sp.kind, r = sp.r, yaw = sp.yaw + 180f });
            }
            Debug.Log($"[PvP] siper planı {seedKey}: {chosen.Count}/yarı, aday {cand.Count}, açıklık skoru {cur:0}");
            return all;
        }

        /// <summary>Planlanan siperi haritanın paletine göre kurar; engel (yürüme) ve görüş (LoS) dairelerini kaydeder.</summary>
        static void BuildCover(Transform root, Vector3 c, CoverSpot sp, ArenaMapDef m, Material stone, ArenaLayout L)
        {
            if (sp.kind == CoverMid)
            {
                float pr = LosObject(root, c, sp.p, stone, m.accent, m.id);
                World.Add(sp.p, pr);
                L.pillars.Add(sp.p); L.pillarRadii.Add(pr);
                return;
            }
            var (model, h) = sp.kind == CoverBig
                ? m.id switch { "pawhaven" => ("MarketStall", 4.2f), "frostpeak" => ("SnowWall", 3.6f), "gnawrath" => ("RatPalisade", 3.6f), _ => ("TempleWall", 5.4f) }
                : m.id switch { "pawhaven" => ("Cart", 2.8f), "frostpeak" => ("IceCrags", 2.8f), "gnawrath" => ("RatTent", 3.8f), _ => ("PillarBroken", 4.6f) };
            var t = KS.Node(sp.kind == CoverBig ? "SiperDuvar" : "SiperYikinti", root, Vector3.zero); t.position = sp.p;
            // 4.12 (kullanıcı: "Ossuary'yi güzelleştir"): soluk nane yeşili tapınak duvarı/devrik sütun yerine Meshy CC0 nekropol
            // siperleri — yıkık kripta duvarı / kafatası duvarı ve yosunlu gotik mezar taşı (yoksa eski model, koyulaştırılmış)
            GameObject go = null;
            if (m.id == "ossuary")
                go = sp.kind == CoverBig
                    ? FitAny(t, sp.p, sp.yaw, (Mathf.Abs(sp.p.x - c.x) > Mathf.Abs(sp.p.z - c.z) ? "OssuarySkullWall" : "OssuaryCryptWall", 5f), ("OssuaryCryptWall", 5f), ("TempleWall", 5.4f))
                    : FitAny(t, sp.p, sp.yaw + 180f, ("OssuaryTombstone", 4.2f), ("BoneCairn", 3.4f));
            else go = Props.Fit(model, t, sp.p, sp.yaw, h);
            if (go == null) { BigPillar(root, sp.p, stone, m.accent, m.id); World.Add(sp.p, PillarRadius); L.pillars.Add(sp.p); L.pillarRadii.Add(PillarRadius); return; }
            var b = Props.BoundsOf(go);
            float len = Mathf.Max(b.size.x, b.size.z), thick = Mathf.Min(b.size.x, b.size.z);
            var along = Quaternion.Euler(0f, sp.yaw, 0f) * Vector3.right;
            if (Mathf.Abs(Vector3.Dot(along, Vector3.right)) < 0.5f == (b.size.x > b.size.z)) along = Quaternion.Euler(0f, sp.yaw + 90f, 0f) * Vector3.right;
            // Uzun parça: boyunca birkaç daire (duvarın arkasına geçilmez, kenarından dolaşılır); kısa parça tek daire
            float cr = Mathf.Clamp(thick * 0.55f + 0.35f, 0.8f, 1.7f);
            int n = Mathf.Max(1, Mathf.CeilToInt((len - cr) / (cr * 1.4f)));
            for (int i = 0; i < n; i++)
            {
                float u = n == 1 ? 0f : Mathf.Lerp(-0.5f, 0.5f, i / (float)(n - 1)) * (len - cr * 1.2f);
                var q = sp.p + along * u;
                World.Add(q, cr);
                L.pillars.Add(q); L.pillarRadii.Add(cr);
            }
            // Dibine moloz: yerle birleşsin
            for (int i = 0; i < (sp.kind == CoverBig ? 4 : 2); i++)
            {
                var rp = sp.p + along * Random.Range(-len * 0.5f, len * 0.5f) + Vector3.Cross(Vector3.up, along) * Random.Range(-1f, 1f) * (thick * 0.5f + 0.6f);
                Props.Fit("Rock", t, rp, Random.Range(0f, 360f), Random.Range(0.35f, 0.75f));
            }
        }

        /// <summary>Sıradaki ilk mevcut modeli koyar (Resources/Props); hiçbiri yoksa null.</summary>
        static GameObject FitAny(Transform t, Vector3 p, float yaw, params (string name, float h)[] opts)
        {
            foreach (var (n, h) in opts) { var go = Props.Fit(n, t, p, yaw, h); if (go != null) return go; }
            return null;
        }

        /// <summary>Modeli paylaşılan malzemeye dokunmadan renklendirir (MaterialPropertyBlock): başka haritada aynı model etkilenmez.</summary>
        static void TintProp(GameObject go, Color c)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", c); mpb.SetColor("_Color", c); r.SetPropertyBlock(mpb);
            }
        }

        /// <summary>
        /// Ossuary (4.12): tapınak duvarı/sütun/kaya/kemer modelleri açık bej dokulu; yeşil ay ışığında nane yeşili, plastik gibi
        /// parlıyordu → nekropol taşı tonuna koyulaştır. Meshy nekropol modelleri kendi dokusuyla kalır.
        /// </summary>
        static void OssuaryDarken(Transform root)
        {
            var dim = new Color(0.5f, 0.56f, 0.54f);
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                if (tr.name == "TempleWall" || tr.name == "PillarBroken" || tr.name == "Rock" || tr.name == "TempleArch" || tr.name == "HoodedStatue" || tr.name == "Pillar")
                    TintProp(tr.gameObject, dim);
                else if (tr.name == "BoneCairn") TintProp(tr.gameObject, new Color(0.72f, 0.74f, 0.68f));   // bot147: kemik yığınları yukarıdan beyaz leke gibi
        }

        static Material StoneMat(string id)
        {
            var (a, b, seed) = id switch
            {
                "moonfall" => (KS.Hex("8f9aa8"), KS.Hex("c7ced8"), 71),
                "pawhaven" => (KS.Hex("8a7a66"), KS.Hex("bfae94"), 72),
                "frostpeak" => (KS.Hex("7a7f88"), KS.Hex("b8bec8"), 73),
                "ruins" => (KS.Hex("6c7268"), KS.Hex("a2a898"), 75),
                "ossuary" => (KS.Hex("4e5a56"), KS.Hex("7c8a84"), 77),
                _ => (KS.Hex("4a4552"), KS.Hex("7c7584"), 74),
            };
            return Mat.Lit(Color.white, 0.05f, 0.22f, default, Tex.Stone(seed, a, b, 4), new Vector2(1, 2));
        }

        /// <summary>
        /// Saklanma objesi (WoW arena LoS): haritanın temasına uygun büyük 3D model, düzgün (orantılı) ölçekte, arena merkezine
        /// bakar, sekizgen taş kaide üstünde, kaide kenarında parlayan halka + alttan ışık. Döndürür: engel/görüş yarıçapı.
        /// Moonfall: cüppeli heykel · Pawhaven: dev kedi heykeli · Frostpeak: sarmaşıklı sütun · Gnawrath: fare totemi.
        /// </summary>
        static float LosObject(Transform root, Vector3 c, Vector3 p, Material stone, Color accent, string id)
        {
            var (model, h) = id switch
            {
                "moonfall" => ("HoodedStatue", 10.5f),
                "pawhaven" => ("CatStatue", 8.5f),
                "frostpeak" => ("FrostObelisk", 10f),
                "ruins" => ("HoodedStatue", 9f),   // yas heykeli (mezar)
                _ => ("RatTotem", 9f),
            };
            if (id == "ruins") return RuinsMourner(root, c, p, stone);
            const float Plinth = 0.7f;
            var t = KS.Node("SaklanmaObjesi", root, Vector3.zero); t.position = p;
            float yaw = Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg;   // arenanın ortasına bakar
            // 4.12: Ossuary'de Gnawrath'ın fare totemi çıkıyordu → kafatası kemerli türbe (yoksa cüppeli yas heykeli)
            var go = id == "ossuary" ? FitAny(t, p, yaw, ("OssuaryMausoleum", 7.5f), ("HoodedStatue", 9f)) : Props.Fit(model, t, p, yaw, h);
            float r;
            if (go != null)
            {
                go.transform.position += Vector3.up * Plinth;
                var b = Props.BoundsOf(go);
                r = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 0.85f, 1.4f, 3.2f);
            }
            else { BigPillar(root, p, stone, accent, id); return PillarRadius; }
            // Sekizgen kaide + parlayan halka
            KS.Part(t, KS.Cylinder, stone, new Vector3(0, Plinth * 0.5f, 0), new Vector3((r + 0.7f) * 2f, Plinth * 0.5f, (r + 0.7f) * 2f), name: "kaide2");
            var glow = Mat.Lit(accent, 0, 0.6f, accent * 1.8f);
            KS.Part(t, MeshGen.Torus(r + 0.72f, 0.07f, 64, 6), glow, new Vector3(0, Plinth + 0.02f, 0), Vector3.one, shadows: false);
            var l = new GameObject("objeIsigi").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 1.4f, 0);
            l.type = LightType.Point; l.color = accent; l.range = r * 3.2f; l.intensity = 1.3f; l.shadows = LightShadows.None;
            return r + 0.5f;
        }

        /// <summary>Anıtın iki yanına (teğet yönde) kanat parçaları: haritaya göre kırık sütun / pazar tezgâhı / kaya / fare çadırı.</summary>
        static void CoverWings(Transform root, Vector3 c, Vector3 p, float pr, ArenaMapDef m, ArenaLayout L)
        {
            var radial = (p - c).Flat().normalized;
            var tan = Vector3.Cross(Vector3.up, radial);
            var (model, h, widen) = m.id switch
            {
                "moonfall" => ("PillarBroken", 5.2f, 2.3f),
                "pawhaven" => ("MarketStall", 3.8f, 0f),
                "frostpeak" => ("Rock", 4.2f, 0f),
                _ => ("RatTent", 4.4f, 0f),
            };
            var t = KS.Node("SiperKanadi", root, Vector3.zero);
            foreach (var sgn in new[] { -1f, 1f })
            {
                // Anıta yaslı (daireler üst üste): arada dar yarık kalmasın — dövüşçüler oraya sıkışıyordu
                var q = p + tan * sgn * (pr + 1.25f) + radial * 0.5f;
                float yaw = Mathf.Atan2(tan.x, tan.z) * Mathf.Rad2Deg + (sgn < 0 ? 180f : 0f) + Random.Range(-12f, 12f);
                var go = Props.Fit(model, t, q, yaw, h * Random.Range(0.92f, 1.08f));
                if (go == null) continue;
                var b = Props.BoundsOf(go);
                float w = Mathf.Max(b.size.x, b.size.z);
                if (widen > 0f && w > 0.01f && w < widen) { var sc = go.transform.localScale; float k = widen / w; go.transform.localScale = new Vector3(sc.x * k, sc.y, sc.z * k); b = Props.BoundsOf(go); }
                float r = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 0.8f, 1.4f, 2.3f);
                World.Add(q, r);
                World.Add(Vector3.Lerp(p, q, 0.5f), Mathf.Max(1.2f, r * 0.8f));   // köprü daire: anıt ile kanat arası kapalı
                L.pillars.Add(q); L.pillarRadii.Add(r);
                // Kanadın dibine moloz (yer ile birleşsin, havada durmasın)
                for (int i = 0; i < 3; i++)
                {
                    var rp = q + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * (r + Random.Range(0.2f, 0.8f));
                    Props.Fit("Rock", t, rp, Random.Range(0f, 360f), Random.Range(0.35f, 0.7f));
                }
            }
        }

        /// <summary>Yan siper (doğu/batı): alçak, geniş; haritaya göre fıçı-sandık yığını, kaya, kırık kemer.</summary>
        static float SideCover(Transform root, Vector3 c, Vector3 p, ArenaMapDef m)
        {
            var t = KS.Node("YanSiper", root, Vector3.zero);
            float yaw = Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg + 90f;
            GameObject go = m.id switch
            {
                "moonfall" => Props.Fit("TempleArch", t, p, yaw, 6.5f),
                "pawhaven" => Props.Fit("Cart", t, p, yaw, 2.6f),
                "frostpeak" => Props.Fit("Rock", t, p, yaw, 3.4f),
                _ => Props.Fit("RatPalisade", t, p, yaw, 3.2f),
            };
            if (go == null) return 0f;
            var b = Props.BoundsOf(go);
            float r = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z) * 1.1f, 1.0f, 2.0f);
            // Uzun parça: iki daire (kemer/çit boyunca)
            var along = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            float len = Mathf.Max(b.extents.x, b.extents.z);
            if (m.id == "moonfall")
            {
                // Kemerin iki ayağı engel, altından geçilir
                World.Add(p + along * (len * 0.75f), 0.9f); World.Add(p - along * (len * 0.75f), 0.9f);
                return 0f;   // kemer görüşü kesmez (altı açık)
            }
            World.Add(p + along * (len * 0.45f), r); World.Add(p - along * (len * 0.45f), r); World.Add(p, r);
            if (m.id == "pawhaven") { Props.Fit("Barrel", t, p + along * (len + 0.7f), 0f, 1.2f); Props.Fit("Crate", t, p - along * (len + 0.7f), 30f, 1.1f); World.Add(p + along * (len + 0.7f), 0.6f); World.Add(p - along * (len + 0.7f), 0.65f); }
            return r + len * 0.3f;
        }

        /// <summary>
        /// Arena "doluluğu": zemin süsleri (merkez madalyon, iç halka, aşınma lekeleri), sur dibinde moloz/fıçı/sandık,
        /// duvar diplerinde sancak ve mangal. Hepsi dövüş alanının kenarında; ortayı kapatmaz.
        /// </summary>
        static void ArenaDressing(Transform root, Vector3 c, float R, ArenaMapDef m)
        {
            var t = KS.Node("Doluluk", root, Vector3.zero);
            var rnd = new System.Random(m.id.GetHashCode() ^ 0x5151);
            float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var gold = Mat.Lit(KS.Hex("e2bd6a"), 0.9f, 0.7f, KS.Hex("402800"));
            var dark = Mat.Lit(KS.Hex("2c2e36"), 0.1f, 0.3f);
            // Merkez madalyonu + iç halkalar (zemin yüksekliğinde gömülü)
            // Gnawrath: açık mor madalyon mor ışıkta beyaza patlıyordu (kullanıcı 5.12) → koyu, sıcak taş; diğer haritalar aynı
            // Arena48: açık renkli madalyon + 8 altın ışın ortada "güneş patlaması" gibi bozuk görünüyordu → soluk taş, ışın yok
            // Arena50: madalyonun dokusu merkezden dışa gerilmiş ışınlar gibi görünüyordu (ortadaki "yelpaze" bozukluğu) → çizilmiyor; zemin dokusu yeterli
            // (Kullanıcı 4.12: ortadaki halkalar kaldırıldı)
            // Madalyonda 8 köşeli ay yıldızı (ince altın şeritler)
            // Kullanıcı (5.12): "ortadan yanlara uzanan çizgiler sürekli parlasın, kaybolmasın, göz yormasın": eskiden zeminden 8 mm
            // yukarıda parlak metaldi → uzaktan derinlik çakışması + kamera dönerken parıltı sıçraması (yanıp sönme). Şimdi zeminden
            // belirgin yüksek, mat altın + sabit, yumuşak kendi ışığı (titreşim/nabız yok).
            // Aşınma/kir lekeleri: düz zemin tekdüze görünmesin
            var stain = Mat.FxAlpha(new Color(0.08f, 0.06f, 0.05f, 0.35f), Tex.SoftDot());
            for (int i = 0; i < 26; i++)
            {
                var pp = c + Quaternion.Euler(0, Rf(0, 360), 0) * Vector3.forward * Rf(9f, R - 2f);
                float sz = Rf(2.5f, 6.5f);
                KS.Part(t, KS.Quad, stain, pp + Vector3.up * 0.09f, new Vector3(sz, sz * Rf(0.6f, 1f), 1f), new Vector3(90, Rf(0, 360), 0), shadows: false, name: "zeminLeke");
            }
            // Sur dibi: moloz + haritaya göre yığınlar (odaların önü ve minyon kapıları hariç)
            string[] heap = m.id switch
            {
                "pawhaven" => new[] { "Barrel", "Crate", "Rock" },
                "gnawrath" => new[] { "Crate", "Barrel", "Rock" },
                "frostpeak" => new[] { "IceCrags", "IceCrags", "SnowFir", "IceCrystal" },
                "ossuary" => new[] { "OssuarySarcophagus", "Rock", "BoneCairn" },   // 4.12: sur dibinde yosunlu lahitler
                _ => new[] { "PillarBroken", "Rock", "Rock" },
            };
            for (int i = 0; i < 40; i++)
            {
                float deg = i * 9f + Rf(-3f, 3f);
                float fromAxis = Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(deg, 0f)), Mathf.Abs(Mathf.DeltaAngle(deg, 180f)));
                float fromSide = Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(deg, 90f)), Mathf.Abs(Mathf.DeltaAngle(deg, 270f)));
                if (fromAxis < 18f || fromSide < 12f) continue;
                var pp = c + Quaternion.Euler(0, deg, 0) * Vector3.forward * (R + Rf(1.0f, 1.9f));
                string nm = heap[rnd.Next(heap.Length)];
                float hh = nm == "Pine" || nm == "SnowFir" ? Rf(4f, 6f) : nm == "IceCrags" ? Rf(0.8f, 1.8f) : nm == "PillarBroken" ? Rf(1.4f, 2.6f) : nm == "Rock" ? Rf(0.6f, 1.5f) : nm == "OssuarySarcophagus" ? Rf(1.1f, 1.4f) : nm == "BoneCairn" ? Rf(1.2f, 1.8f) : Rf(0.9f, 1.3f);
                // Lahit sura paralel yatar (rastgele açı duvara gömülüyordu)
                float hy = nm == "OssuarySarcophagus" ? deg + 90f + Rf(-8f, 8f) : Rf(0, 360);
                if (Props.Fit(nm, t, pp, hy, hh) == null && nm.StartsWith("Ossuary")) Props.Fit("Rock", t, pp, Rf(0, 360), Rf(0.6f, 1.3f));
            }
            // Mangallar: 4 çapraz noktada sur dibinde (ışık + alev) — gece haritalarında doluluk ve okunurluk
            if (m.id == "ruins")
            {
                // Yükleme ekranı: taş kaideler üstünde demir mangallar, avluyu çepeçevre (odaların önü ve yan girişler hariç)
                var rs = StoneMat(m.id);
                foreach (var deg in new[] { 33.75f, 56.25f, 123.75f, 146.25f, 213.75f, 236.25f, 303.75f, 326.25f })
                    PedestalBrazier(t, c + Quaternion.Euler(0, deg, 0) * Vector3.forward * (R + 0.4f), rs);
                // Devrik taş blokları: sur dibinde öbek öbek (düz kesimli, eğik)
                for (int i = 0; i < 34; i++)
                {
                    float deg = Rf(0f, 360f);
                    float fromAxis = Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(deg, 0f)), Mathf.Abs(Mathf.DeltaAngle(deg, 180f)));
                    if (fromAxis < 16f) continue;
                    var bp = c + Quaternion.Euler(0, deg, 0) * Vector3.forward * (R + Rf(0.3f, 1.8f));
                    float sx = Rf(0.6f, 1.5f), sy = Rf(0.4f, 0.9f), sz = Rf(0.6f, 1.3f);
                    KS.Part(t, KS.Cube, rs, bp + Vector3.up * (sy * 0.4f), new Vector3(sx, sy, sz), new Vector3(Rf(-8f, 8f), Rf(0f, 360f), Rf(-10f, 10f)), name: "tasBlok");
                }
                return;
            }
            foreach (var deg in m.id == "ossuary" ? new float[0] : new[] { 67.5f, 112.5f, 247.5f, 292.5f })   // Ossuary kendi yeşil mangallarını koyar
            {
                var pp = c + Quaternion.Euler(0, deg, 0) * Vector3.forward * (R + 0.6f);
                var bz = KS.Node("mangal", t, Vector3.zero); bz.position = pp;
                KS.Part(bz, KS.Cylinder, dark, new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.45f, 0.9f));
                KS.Part(bz, MeshGen.Cone(10, 0.75f, 0.5f), Mat.Lit(KS.Hex("3a3030"), 0.6f, 0.4f), new Vector3(0, 0.95f, 0), Vector3.one, new Vector3(180, 0, 0));
                if (PackFx.Ambient("campfire", bz, new Vector3(0, 0.95f, 0), 0.7f) == null)
                    KS.Part(bz, KS.Sphere, Mat.Lit(KS.Hex("ffb347"), 0, 0.5f, KS.Hex("ff7a1a") * 3f), new Vector3(0, 1.1f, 0), Vector3.one * 0.5f, shadows: false);
                var l = new GameObject("mangalIsigi").AddComponent<Light>(); l.transform.SetParent(bz, false); l.transform.localPosition = Vector3.up * 1.6f;
                l.type = LightType.Point; l.color = new Color(1f, 0.65f, 0.3f); l.range = 9f; l.intensity = 2.2f; l.shadows = LightShadows.None;
                World.Add(pp, 0.8f);
            }
        }

        /// <summary>Yedek saklanma sütunu (model yoksa): geniş kaide, kalın gövde, parlayan rün bantları.</summary>
        static void BigPillar(Transform root, Vector3 p, Material stone, Color accent, string id)
        {
            var t = KS.Node("ArenaSutunu", root, Vector3.zero); t.position = p;
            float h = 8f;
            var model = Props.Fit("Pillar", t, p, 0f, h + 1f);
            if (model != null)
            {
                // Tripo sütun modeli ince: saklanmaya yetecek kalınlığa genişlet (boy aynı)
                var b = Props.BoundsOf(model);
                float w = Mathf.Max(b.size.x, b.size.z);
                if (w > 0.01f) { var s = model.transform.localScale; float k = 3.3f / w; model.transform.localScale = new Vector3(s.x * k, s.y, s.z * k); }
            }
            else
            {
                KS.Part(t, KS.Cylinder, stone, new Vector3(0, h / 2f + 0.6f, 0), new Vector3(3.2f, h / 2f, 3.2f));
                KS.Part(t, KS.Cylinder, stone, new Vector3(0, h + 0.8f, 0), new Vector3(3.8f, 0.35f, 3.8f));
            }
            KS.Part(t, KS.Cube, stone, new Vector3(0, 0.35f, 0), new Vector3(4.3f, 0.7f, 4.3f), new Vector3(0, 45, 0));
            KS.Part(t, KS.Cylinder, stone, new Vector3(0, 0.85f, 0), new Vector3(3.9f, 0.25f, 3.9f));
            var glow = Mat.Lit(accent, 0, 0.6f, accent * 1.6f);
            KS.Part(t, MeshGen.Torus(1.72f, 0.06f, 48, 6), glow, new Vector3(0, 2.4f, 0), Vector3.one, shadows: false);
            KS.Part(t, MeshGen.Torus(1.72f, 0.06f, 48, 6), glow, new Vector3(0, 6.2f, 0), Vector3.one, shadows: false);
            var l = new GameObject("sutunIsigi").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 2.6f, 0);
            l.type = LightType.Point; l.color = accent; l.range = 5f; l.intensity = 1.1f; l.shadows = LightShadows.None;
        }

        /// <summary>Başlangıç odası (arenanın içinde, ucunda): iki yan duvar + ön duvar, ortasında parmaklıklı kapı.</summary>
        static ArenaGate Room(Transform root, Vector3 c, float R, int side, Material stone, Color teamColor, ArenaMapDef m, out Vector3 spawn)
        {
            string wallModel = m.wallModel;
            float zBack = c.z + side * (R - 0.3f), zFront = c.z + side * (R - RoomDepth);
            float x0 = c.x - RoomHalfW, x1 = c.x + RoomHalfW;
            float inward = side;   // ön duvardan odanın içine (arkaya) doğru z yönü
            var t = KS.Node(side < 0 ? "GuneyOdasi" : "KuzeyOdasi", root, Vector3.zero);
            void WallSeg(Vector3 a, Vector3 b, float h)
            {
                World.AddLine(a, b, 0.65f);
                if (!Props.Segmented(wallModel, t, a, b, h)) CastleKit.Wall(t, a, b, h, true);
            }
            // Yan ve arka duvarlar (kullanıcının duvar modeli)
            WallSeg(new Vector3(x0, 0, zBack), new Vector3(x0, 0, zFront + inward * 1.2f), 4.4f);
            WallSeg(new Vector3(x1, 0, zBack), new Vector3(x1, 0, zFront + inward * 1.2f), 4.4f);
            WallSeg(new Vector3(x0, 0, zBack), new Vector3(x1, 0, zBack), 4.4f);

            // Kapı binası: kullanıcının 3D kapısı (PawhavenGate: iki kule + kemer), arenaya bakar; yoksa koddan kemer
            var gatePos = new Vector3(c.x, 0, zFront);
            float gateYaw = side < 0 ? 0f : 180f;
            // Kullanıcı (6.12): Frostpeak'te bekleme alanının kapısı buz kemeri (Meshy ruined ice archway)
            var shell = m.id == "frostpeak" ? Props.Fit("IceArch", t, gatePos, gateYaw, 9.5f) : null;
            if (shell != null) { var sb = Props.BoundsOf(shell); var ss = shell.transform.localScale; float kw = (DoorHalfW * 2f + 5.6f) / Mathf.Max(0.01f, sb.size.x); shell.transform.localScale = new Vector3(ss.x * kw, ss.y, ss.z); sb = Props.BoundsOf(shell); shell.transform.position += new Vector3(gatePos.x - sb.center.x, 0, gatePos.z - sb.center.z); Props.Glow(shell, new Color(0.3f, 0.6f, 1f) * 0.35f); }
            // Kullanıcı (4.12): "her arenaya özgü bekleme alanı ve kapıları" → Moonfall/Gnawrath/Ruins/Ossuary kendi kapı binası
            if (shell == null && m.id is "moonfall" or "gnawrath" or "ruins" or "ossuary") shell = ThemedGatehouse(t, m, gatePos, gateYaw, stone);
            if (shell == null) shell = Props.Fit("PawhavenGate", t, gatePos, gateYaw, 9.5f);
            {
                // Kapının arena tarafında iki yanında tema feneri (Frostpeak buz feneri, Pawhaven meşale)
                var gq = Quaternion.Euler(0, gateYaw, 0);
                foreach (var sx in new[] { -1f, 1f })
                {
                    var lp = gatePos + gq * new Vector3(sx * (DoorHalfW + 1.9f), 0, 2.1f);
                    if (m.id == "frostpeak")
                    {
                        var fl = Props.Fit("FrostLantern", t, lp, gateYaw, 2.3f);
                        if (fl != null) { Props.Glow(fl, new Color(0.45f, 0.8f, 1f) * 0.9f); PointLight(t, lp + Vector3.up * 2.0f, new Color(0.55f, 0.85f, 1f), 7f, 1.6f); }
                    }
                    else if (m.id == "pawhaven") Props.Torch(t, lp);
                }
            }
            if (shell != null)
            {
                foreach (var sx in new[] { -1f, 1f }) World.Add(gatePos + new Vector3(sx * (DoorHalfW + 1.6f), 0, 0), 1.5f);
                World.AddLine(new Vector3(x0, 0, zFront), new Vector3(c.x - DoorHalfW - 2.8f, 0, zFront), 0.65f);
                World.AddLine(new Vector3(c.x + DoorHalfW + 2.8f, 0, zFront), new Vector3(x1, 0, zFront), 0.65f);
            }
            else
            {
                WallSeg(new Vector3(x0, 0, zFront), new Vector3(c.x - DoorHalfW - 0.35f, 0, zFront), 4.4f);
                WallSeg(new Vector3(c.x + DoorHalfW + 0.35f, 0, zFront), new Vector3(x1, 0, zFront), 4.4f);
                foreach (var sx in new[] { -1f, 1f })
                    KS.Part(t, KS.Cube, stone, new Vector3(c.x + sx * (DoorHalfW + 0.35f), 2.9f, zFront), new Vector3(1f, 5.8f, 1.5f));
                KS.Part(t, KS.Cube, stone, new Vector3(c.x, 6f, zFront), new Vector3(DoorHalfW * 2f + 1.8f, 0.9f, 1.6f));
            }

            // Zemin: taş döşeme + altın kenarlı takım rengi halı (kapıdan doğuş halkasına)
            float zm = (zBack + zFront) * 0.5f;
            // Frostpeak: oda zemini arenanın kar zeminiyle aynı (kullanıcı 6.12 "bekleme alanının zemini de karlı, farklılık olmasın") →
            // taş döşeme ve halı çizilmez, alttaki kar zemini görünür
            bool snowRoom = m.id == "frostpeak" && Resources.Load<Texture2D>("Ground/Snow_Path") != null;
            if (!snowRoom) KS.Part(t, KS.Cube, stone, new Vector3(c.x, 0.03f, zm), new Vector3(RoomHalfW * 2f, 0.06f, RoomDepth), shadows: false, name: "OdaZemini");
            var rug = Mat.Lit(Color.Lerp(teamColor, Color.black, 0.55f), 0f, 0.15f);
            var gold = Mat.Lit(KS.Hex("e2bd6a"), 0.9f, 0.7f, KS.Hex("402800"));
            if (!snowRoom)
            {
                KS.Part(t, KS.Cube, gold, new Vector3(c.x, 0.07f, zm), new Vector3(2.6f, 0.02f, RoomDepth - 1.2f), shadows: false, name: "haliKenar");
                KS.Part(t, KS.Cube, rug, new Vector3(c.x, 0.08f, zm), new Vector3(2.3f, 0.02f, RoomDepth - 1.5f), shadows: false, name: "hali");
            }
            spawn = new Vector3(c.x, 0, c.z + side * (R - RoomDepth * 0.6f));   // kapıya yakın: arkada kameraya yer kalsın
            KS.Part(t, MeshGen.Ring(1.5f, 1.75f, 48), Mat.FxAdd(new Color(teamColor.r, teamColor.g, teamColor.b, 0.7f)), spawn + Vector3.up * 0.1f, Vector3.one, Vector3.zero, shadows: false);

            // Işık: sıcak oda ışığı + takım rengi dolgu
            var l = new GameObject("odaIsigi").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = spawn + Vector3.up * 4.5f;
            l.type = LightType.Point; l.color = new Color(1f, 0.87f, 0.7f); l.range = 18; l.intensity = 4.2f; l.shadows = LightShadows.None;
            // Kapının iç yüzü ve kamera tarafı için ikinci sıcak dolgu (oda karanlık kalmasın; kullanıcı görsele çok önem veriyor)
            var l2 = new GameObject("odaDolgu").AddComponent<Light>(); l2.transform.SetParent(t, false); l2.transform.position = new Vector3(c.x, 3.2f, zFront + inward * 2.2f);
            l2.type = LightType.Point; l2.color = new Color(1f, 0.8f, 0.6f); l2.range = 11; l2.intensity = 2.6f; l2.shadows = LightShadows.None;
            var lt = new GameObject("takimIsigi").AddComponent<Light>(); lt.transform.SetParent(t, false); lt.transform.position = new Vector3(c.x, 3f, zBack - inward * 1.5f);
            lt.type = LightType.Point; lt.color = teamColor; lt.range = 10; lt.intensity = 2.4f; lt.shadows = LightShadows.None;

            // Meşaleler (kullanıcının Torch modeli, gerçek alev): dört köşe + kapının iki yanı (içeride)
            foreach (var sx in new[] { -1f, 1f })
            {
                Props.Torch(t, new Vector3(c.x + sx * (RoomHalfW - 0.8f), 0, zBack - inward * 0.9f));
                Props.Torch(t, new Vector3(c.x + sx * (RoomHalfW - 0.8f), 0, zFront + inward * 1.8f));
            }
            // Odanın içi her arenaya özel (kullanıcı 3.12: "bekleme alanları her arenada farklı olsun"). Duvarlar, kapı ve yürünebilir
            // alan aynı kalır (bot kaçış testi, kapı ölçüsü); heykel, köşe yığınları, sancak ve ışık temaya göre değişir.
            RoomDressing(t, c, m, side, inward, zBack, zFront, zm, teamColor);

            // Parmaklıklı kapı
            var gateRoot = KS.Node("Kapi", t, Vector3.zero);
            gateRoot.position = new Vector3(c.x, 0, zFront);
            var iron = Mat.Lit(KS.Hex("2b2a30"), 0.8f, 0.45f);
            // Parmaklık da temaya göre (4.12): Ossuary kemik, Gnawrath sivri kazık, Moonfall gümüş + altın, Frostpeak buz, Ruins pas
            Material bars = iron, bands = iron; float barR = 0.12f, step = 0.42f;
            switch (m.id)
            {
                case "ossuary": bars = Mat.Lit(KS.Hex("d3c8aa"), 0f, 0.35f); bands = Mat.Lit(KS.Hex("1e201f"), 0.7f, 0.4f); barR = 0.14f; break;
                case "gnawrath": bars = Mat.Lit(KS.Hex("5c3b22"), 0f, 0.2f); barR = 0.22f; step = 0.52f; break;
                case "moonfall": bars = Mat.Lit(KS.Hex("cfd8ec"), 0.9f, 0.75f); bands = Mat.Lit(KS.Hex("e2bd6a"), 0.9f, 0.7f, KS.Hex("402800")); break;
                case "frostpeak": bars = Mat.Lit(KS.Hex("a8dcff"), 0.1f, 0.9f, KS.Hex("2a6a9a")); bands = Mat.Lit(KS.Hex("cfeeff"), 0.2f, 0.9f, KS.Hex("3a7aaa")); break;
                case "ruins": bars = Mat.Lit(KS.Hex("4a3326"), 0.6f, 0.35f); bands = bars; break;
            }
            for (float x = -DoorHalfW; x <= DoorHalfW + 0.01f; x += step)
            {
                KS.Part(gateRoot, KS.Cylinder, bars, new Vector3(x, 2.75f, 0), new Vector3(barR, 2.75f, barR));
                KS.Part(gateRoot, MeshGen.Cone(m.id == "gnawrath" ? 6 : 4, barR, 0.35f), bars, new Vector3(x, 0.0f, 0), Vector3.one, new Vector3(180, 0, 0));
                if (m.id == "gnawrath") KS.Part(gateRoot, MeshGen.Cone(6, barR, 0.5f), bars, new Vector3(x, 5.5f, 0), Vector3.one, name: "kazikUcu");
                else if (m.id == "ossuary") KS.Part(gateRoot, KS.Sphere, bars, new Vector3(x, 5.55f, 0), Vector3.one * 0.3f, name: "kemikTopuz");
            }
            foreach (var y in new[] { 1.2f, 3.2f, 5.1f })
                KS.Part(gateRoot, KS.Cube, bands, new Vector3(0, y, 0), new Vector3(DoorHalfW * 2f + 0.2f, 0.16f, 0.16f));
            var veil = KS.Part(gateRoot, KS.Cube, Mat.FxAdd(new Color(teamColor.r, teamColor.g, teamColor.b, 0.22f)), new Vector3(0, 2.75f, 0), new Vector3(DoorHalfW * 2f, 5.5f, 0.05f), shadows: false, name: "perde");
            var gate = gateRoot.gameObject.AddComponent<ArenaGate>();
            gate.veil = veil;
            gate.obstacles = World.AddLine(new Vector3(c.x - DoorHalfW, 0, zFront), new Vector3(c.x + DoorHalfW, 0, zFront), 0.6f, gate);
            return gate;
        }

        static Light PointLight(Transform parent, Vector3 worldPos, Color c, float range, float intensity)
        {
            var l = new GameObject("temaIsigi").AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.position = worldPos;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>
        /// Her arenaya özel kapı binası (kullanıcı 4.12): iki yan ayak + üst kiriş + tema süsü. Ayaklar PawhavenGate kulelerinin yerinde
        /// (yerel x = ±(DoorHalfW+1.6), 3 m genişlik) → Room'daki engeller ve 4.2 m kapı aralığı aynen geçerli. Yerel +z arenaya bakar.
        /// Ayak modeli yoksa null (çağıran PawhavenGate'e düşer).
        /// </summary>
        static GameObject ThemedGatehouse(Transform parent, ArenaMapDef m, Vector3 pos, float yaw, Material stone)
        {
            var g = KS.Node("KapiBinasi_" + m.id, parent, Vector3.zero);
            g.position = pos; g.rotation = Quaternion.Euler(0, yaw, 0);
            float fx = DoorHalfW + 1.6f, span = fx * 2f + 3f;
            Vector3 W(float x, float y, float z) => g.TransformPoint(new Vector3(x, y, z));
            // twoFaced: tek yüzlü duvar modelleri (arka yüzü ışık almaz, odadan simsiyah görünüyordu) sırt sırta iki kopya → iki yüz de ön yüz
            bool Flank(string model, Vector3 size, Color? tint = null, bool twoFaced = false)
            {
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var face in twoFaced ? new[] { 1f, -1f } : new[] { 1f })
                    {
                        var sz = twoFaced ? new Vector3(size.x, size.y, size.z * 0.5f) : size;
                        var box = Props.FitBox(model, g, W(sx * fx, 0, twoFaced ? face * size.z * 0.25f : 0f), face > 0 ? yaw : yaw + 180f, sz);
                        if (box == null) return false;
                        if (tint.HasValue) TintProp(box.gameObject, tint.Value);
                    }
                return true;
            }
            var dark = Mat.Lit(KS.Hex("2a2d2c"), 0f, 0.15f);
            var gold = Mat.Lit(KS.Hex("e2bd6a"), 0.9f, 0.7f, KS.Hex("402800"));
            bool ok = true;
            switch (m.id)
            {
                case "ossuary":
                {
                    // Nekropol kapısı: yıkık mahzen duvarı ayaklar, kafatası dişli kara kiriş, tepede ejder kafatası, önünde yeşil ateşli kafatası mangalları
                    ok = Flank("OssuaryCryptWall", new Vector3(3f, 6.4f, 2.0f), new Color(1.05f, 1.12f, 1.08f), twoFaced: true);   // 0.62 içeriden simsiyah görünüyordu
                    if (!ok) break;
                    var bone = Mat.Lit(KS.Hex("cfc4a6"), 0f, 0.3f);
                    var green = new Color(0.45f, 1f, 0.55f);
                    KS.Part(g, KS.Cube, dark, new Vector3(0, 6.55f, 0), new Vector3(span, 1.0f, 1.9f), name: "kapiKirisi");
                    KS.Part(g, KS.Cube, dark, new Vector3(0, 7.2f, 0), new Vector3(span - 1.2f, 0.3f, 1.5f), name: "kapiKirisiUst");
                    for (float x = -DoorHalfW + 0.15f; x <= DoorHalfW - 0.1f; x += 0.42f)   // kirişten sarkan kemik dişler (iki yüzde)
                        foreach (var z in new[] { 0.9f, -0.9f })
                            KS.Part(g, MeshGen.Cone(6, 0.11f, 0.55f), bone, new Vector3(x, 6.05f, z), Vector3.one, new Vector3(180, 0, 0), name: "kemikDis");
                    foreach (var sx in new[] { -1f, 1f })   // kiriş uçlarında yukarı kıvrık kemik boynuzlar
                        KS.Part(g, MeshGen.Cone(7, 0.3f, 1.6f), bone, new Vector3(sx * (span * 0.5f - 0.5f), 7.3f, 0), Vector3.one, new Vector3(0, 0, -sx * 18f), name: "kemikBoynuz");
                    var sk = Props.Fit("DragonSkull", g, W(0, 7.35f, 0.2f), yaw, 1.7f);
                    if (sk != null) TintProp(sk, new Color(0.85f, 0.85f, 0.78f));
                    else KS.Part(g, KS.Sphere, bone, new Vector3(0, 7.9f, 0.3f), new Vector3(1.1f, 1.0f, 1.1f), name: "kafatasi");
                    PointLight(g, W(0, 6.0f, 2.2f), green, 8f, 1.4f);
                    // Oda tarafı dolgu (4.12: ayaklar içeriden simsiyahtı): soluk yeşil-beyaz, kapının iç yüzüne ve ayakların arkasına
                    PointLight(g, W(0, 4.4f, -2.8f), new Color(0.72f, 1f, 0.82f), 9f, 2.2f);
                    foreach (var sx in new[] { -1f, 1f }) PointLight(g, W(sx * fx, 3.0f, -2.2f), new Color(0.6f, 0.95f, 0.7f), 5f, 1.4f);
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        var bp = W(sx * fx, 0, 2.0f);
                        var bz = KS.Node("yesilKapiMangali", g, Vector3.zero); bz.position = bp;
                        if (Props.Fit("SkullBrazier", bz, bp, yaw, 1.25f) == null)
                            KS.Part(bz, KS.Cylinder, dark, new Vector3(0, 0.5f, 0), new Vector3(0.8f, 0.5f, 0.8f));
                        if (PackFx.SpawnTinted("ground_fire", bp + Vector3.up * 1.0f, 0.42f, 99999f, green, bz) == null)
                            Fx.Loop(bz, new Vector3(0, 1.15f, 0), new Color(green.r, green.g, green.b, 0.8f), 18, 0.35f, 0.18f, 0.7f, 0.9f, 0.25f, true);
                        PointLight(bz, bp + Vector3.up * 1.7f, green, 8f, 1.8f);
                        var bc = W(sx * (fx + 1.9f), 0, 0.9f);
                        Props.Fit("BoneCairn", g, bc, yaw + sx * 40f, 1.3f);
                    }
                    break;
                }
                case "gnawrath":
                {
                    // Fare kralının ordugâh kapısı: sivri kazıklı çit ayaklar, iki kalın kütük kiriş, kızıl sancak, önde totem + meşale
                    ok = Flank("RatPalisade", new Vector3(3f, 5.9f, 2.0f));
                    if (!ok) break;
                    var wood = Mat.Lit(KS.Hex("5a3a22"), 0f, 0.2f);
                    var rope = Mat.Lit(KS.Hex("9a7a48"), 0f, 0.2f);
                    var red = Mat.Lit(KS.Hex("8e1c16"), 0f, 0.25f);
                    KS.Part(g, KS.Cylinder, wood, new Vector3(0, 5.95f, 0.35f), new Vector3(0.6f, span * 0.5f + 0.3f, 0.6f), new Vector3(0, 0, 90), name: "kutukKiris");
                    KS.Part(g, KS.Cylinder, wood, new Vector3(0, 6.6f, -0.35f), new Vector3(0.55f, span * 0.5f, 0.55f), new Vector3(0, 0, 90), name: "kutukKiris2");
                    foreach (var sx in new[] { -1f, 1f })   // kütükleri ayaklara bağlayan halat sargıları
                        foreach (var z in new[] { 0.35f, -0.35f })
                            KS.Part(g, MeshGen.Torus(0.36f, 0.06f, 16, 6), rope, new Vector3(sx * fx, z > 0 ? 5.95f : 6.6f, z), Vector3.one, new Vector3(0, 0, 90), name: "halat");
                    for (int i = -4; i <= 4; i++)   // kiriş üstünde sivri kazık sırası
                        KS.Part(g, MeshGen.Cone(6, 0.22f, 1.1f + (i % 2 == 0 ? 0.4f : 0f)), wood, new Vector3(i * 1.15f, 6.85f, 0), Vector3.one, name: "kazik");
                    KS.Part(g, KS.Cube, red, new Vector3(0, 5.05f, 0.75f), new Vector3(1.9f, 1.5f, 0.05f), name: "kiziSancak");
                    KS.Part(g, KS.Cube, red, new Vector3(0, 5.05f, -0.75f), new Vector3(1.9f, 1.5f, 0.05f), name: "kiziSancakIc");
                    KS.Part(g, KS.Cube, gold, new Vector3(0, 5.1f, 0.79f), new Vector3(0.6f, 0.6f, 0.02f), new Vector3(0, 0, 45), name: "sancakAmblem");
                    KS.Part(g, KS.Cube, gold, new Vector3(0, 5.1f, -0.79f), new Vector3(0.6f, 0.6f, 0.02f), new Vector3(0, 0, 45), name: "sancakAmblemIc");
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        Props.Torch(g, W(sx * fx, 0, 2.0f));
                        if (Props.Fit("RatTotem", g, W(sx * (fx + 1.9f), 0, 1.3f), yaw, 3.0f) != null) World.Add(W(sx * (fx + 1.9f), 0, 1.3f), 0.6f);
                    }
                    PointLight(g, W(0, 5.0f, 2.4f), KS.Hex("ff6a4a"), 9f, 1.5f);
                    break;
                }
                case "moonfall":
                {
                    // Ay tapınağı kapısı: soluk mermer oymalı sütunlar, tepelerinde ay taşı, altın şeritli kiriş, üstte hilal hâlesi
                    ok = Flank("HeraldicPillar", new Vector3(2.4f, 7.4f, 2.4f), new Color(1.3f, 1.38f, 1.6f));   // doku koyu gri-kahve: >1 renk açar
                    if (!ok) break;
                    var marble = Mat.Lit(KS.Hex("d9dfeb"), 0.05f, 0.6f);
                    var blue = new Color(0.55f, 0.82f, 1f);
                    KS.Part(g, KS.Cube, marble, new Vector3(0, 6.55f, 0), new Vector3(span - 0.4f, 0.85f, 1.7f), name: "kapiKirisi");
                    KS.Part(g, KS.Cube, gold, new Vector3(0, 6.1f, 0), new Vector3(span - 0.3f, 0.08f, 1.74f), name: "altinSerit");
                    KS.Part(g, KS.Cube, gold, new Vector3(0, 7.0f, 0), new Vector3(span - 0.3f, 0.08f, 1.74f), name: "altinSerit2");
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        var h = KS.Node("ayTasiKapi", g, Vector3.zero); h.position = W(sx * fx, 8.2f, 0);
                        if (!Props.Moonstone(h, 1.2f, 1.5f)) KS.Part(h, KS.Sphere, Mat.FxAdd(new Color(blue.r, blue.g, blue.b, 0.8f)), Vector3.zero, Vector3.one * 0.7f, shadows: false);
                        PointLight(g, W(sx * fx, 8.4f, 0.6f), blue, 8f, 1.6f);
                    }
                    var halo = KS.Node("hilalHalesi", g, new Vector3(0, 8.25f, 0));
                    KS.Part(halo, MeshGen.Ring(0.95f, 1.18f, 48), Mat.FxAdd(new Color(blue.r, blue.g, blue.b, 0.75f)), Vector3.zero, Vector3.one, new Vector3(90, 0, 0), shadows: false, name: "halka");
                    var mc = KS.Node("ayTasiOrta", g, Vector3.zero); mc.position = W(0, 8.25f, 0);
                    Props.Moonstone(mc, 1.3f, 1.6f);
                    PointLight(g, W(0, 7.5f, 1.8f), blue, 9f, 1.4f);
                    break;
                }
                case "ruins":
                {
                    // Yıkık şapel kapısı: tapınak duvarı ayaklar, sivri gotik kemer, ortada közlü gül pencere, önde kaideli mangallar
                    ok = Flank("TempleWall", new Vector3(3f, 6.3f, 1.8f));
                    if (!ok) break;
                    KS.Part(g, KS.Cube, stone, new Vector3(0, 6.05f, 0), new Vector3(span, 0.7f, 1.6f), name: "kapiKirisi");
                    foreach (var sx in new[] { -1f, 1f })   // sivri kemerin iki kolu
                        KS.Part(g, KS.Cube, stone, new Vector3(sx * span * 0.25f, 7.25f, 0), new Vector3(span * 0.55f, 0.75f, 1.5f), new Vector3(0, 0, -sx * 24.5f), name: "kemerKolu");
                    var glass = Mat.Lit(KS.Hex("ff9a3a"), 0f, 0.6f, KS.Hex("ff6a10") * 1.6f);
                    var iron = Mat.Lit(KS.Hex("2a2622"), 0.7f, 0.45f);
                    foreach (var z in new[] { 0.8f, -0.8f })
                    {
                        KS.Part(g, MeshGen.Torus(0.62f, 0.1f, 28, 6), stone, new Vector3(0, 7.15f, z), Vector3.one, new Vector3(90, 0, 0), name: "gulPencere");
                        KS.Part(g, KS.Cylinder, glass, new Vector3(0, 7.15f, z * 0.97f), new Vector3(1.15f, 0.03f, 1.15f), new Vector3(90, 0, 0), shadows: false, name: "gulCam");
                        for (int k = 0; k < 4; k++)
                            KS.Part(g, KS.Cube, iron, new Vector3(0, 7.15f, z * 1.02f), new Vector3(1.2f, 0.07f, 0.04f), new Vector3(0, 0, k * 45f), name: "gulKafes");
                    }
                    PointLight(g, W(0, 7.1f, 1.6f), new Color(1f, 0.6f, 0.3f), 7f, 1.3f);
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        PedestalBrazier(g, W(sx * fx, 0, 2.2f), stone, 0.8f, true);
                        Props.Fit("Rock", g, W(sx * (fx + 1.9f), 0, 0.9f), yaw + sx * 50f, 0.8f);
                    }
                    break;
                }
                default: ok = false; break;
            }
            if (!ok) { Object.Destroy(g.gameObject); return null; }
            return g.gameObject;
        }

        /// <summary>Bekleme odası süsleri, temaya göre: takım heykeli (arka duvar önü), iki arka köşede yığın, yan duvarlarda sancak, tema ışığı.</summary>
        static void RoomDressing(Transform t, Vector3 c, ArenaMapDef m, int side, float inward, float zBack, float zFront, float zm, Color teamColor)
        {
            float faceYaw = side < 0 ? 0f : 180f;
            var statuePos = new Vector3(c.x, 0, zBack - inward * 1.3f);
            void Corner(System.Func<Vector3, float, bool> build)
            {
                foreach (var sx in new[] { -1f, 1f }) build(new Vector3(c.x + sx * (RoomHalfW - 1.6f), 0, zBack - inward * 1.0f), sx);
            }
            Color mood = Color.white; float moodI = 0f;
            switch (m.id)
            {
                case "moonfall":
                    // Ay tapınağı: cüppeli heykel, iki yanında parlayan ay taşı, köşelerde sütun
                    Props.Fit("HoodedStatue", t, statuePos, faceYaw, 3.4f); World.Add(statuePos, 0.7f);
                    Corner((p, sx) => { Props.Fit("Pillar", t, p, 0f, 4.2f); World.Add(p, 0.6f); var h = KS.Node("ayTasi", t, Vector3.zero); h.position = p + new Vector3(-sx * 1.2f, 1.1f, -inward * 0.2f); Props.Moonstone(h, 1.1f, 1.2f); return true; });
                    mood = KS.Hex("9fc8ff"); moodI = 1.6f;
                    break;
                case "frostpeak":
                    // Dağ geçidi: kaya yığınları, genç çamlar, ortada mangal ateşi, soğuk ışık
                    // 6.12: buz rün dikilitaşı, köşelerde karlı çam + buz kayası, kapı yanında buz fener
                    if (Props.Fit("FrostObelisk", t, statuePos, faceYaw, 3.6f) != null) { var ob = t.Find("FrostObelisk"); if (ob != null) Props.Glow(ob.gameObject, new Color(0.4f, 0.75f, 1f) * 0.8f); }
                    else Props.Fit("Rock", t, statuePos, 30f, 1.6f);
                    World.Add(statuePos, 0.9f);
                    Corner((p, sx) => { Props.Fit("SnowFir", t, p, 0f, 3.8f); Props.Fit("IceCrags", t, p + new Vector3(-sx * 1.1f, 0, 0), 60f * sx, 0.9f); World.Add(p, 0.7f); return true; });
                    mood = KS.Hex("bfe6ff"); moodI = 1.4f;
                    break;
                case "gnawrath":
                    // Fare kralının salonu: totem, çadır, küçük hazine yığını, kızıl ışık
                    Props.Fit("RatTotem", t, statuePos, faceYaw, 3.2f); World.Add(statuePos, 0.7f);
                    Corner((p, sx) => { Props.Fit(sx < 0 ? "RatTent" : "TreasureHoard", t, p, 40f * sx, sx < 0 ? 2.6f : 1.2f); World.Add(p, 0.9f); if (Props.Fit("Crate", t, p + new Vector3(-sx * 1.1f, 0, -inward * 0.4f), 25f, 0.9f) != null) World.Add(p + new Vector3(-sx * 1.1f, 0, -inward * 0.4f), 0.5f); return true; });
                    mood = KS.Hex("ff7a5a"); moodI = 1.5f;
                    break;
                case "ossuary" when Resources.Load<GameObject>("Props/OssuarySarcophagus") != null:
                {
                    // 4.12 Nekropol mahzeni: arka duvar önünde lahit (sunak gibi), iki yanında yeşil ateşli kafatası mangalı,
                    // köşelerde gotik mezar taşı + kemik yığını, yeşil loş ışık (eskiden Ruins'in şapel odasıyla aynıydı)
                    var sp = statuePos - new Vector3(0, 0, inward * 0.2f);
                    Props.Fit("OssuarySarcophagus", t, sp, faceYaw + 90f, 1.35f); World.Add(sp, 1.1f);
                    var green = new Color(0.45f, 1f, 0.55f);
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        var bp = statuePos + new Vector3(sx * 2.1f, 0, 0);
                        var bz = KS.Node("odaYesilMangal", t, Vector3.zero); bz.position = bp;
                        if (Props.Fit("SkullBrazier", bz, bp, faceYaw, 1.1f) != null)
                        {
                            if (PackFx.SpawnTinted("ground_fire", bp + Vector3.up * 0.9f, 0.36f, 99999f, green, bz) == null)
                                Fx.Loop(bz, new Vector3(0, 1.0f, 0), new Color(green.r, green.g, green.b, 0.8f), 14, 0.3f, 0.16f, 0.6f, 0.8f, 0.22f, true);
                            World.Add(bp, 0.55f);
                        }
                    }
                    Corner((p, sx) =>
                    {
                        if (Props.Fit("OssuaryTombstone", t, p, faceYaw + sx * 15f, 2.1f) != null) World.Add(p, 0.7f);
                        Props.Fit("BoneCairn", t, p + new Vector3(-sx * 1.2f, 0, -inward * 0.6f), 20f * sx, 0.8f);
                        return true;
                    });
                    mood = KS.Hex("8dffb0"); moodI = 1.6f;
                    break;
                }
                case "ruins":
                case "ossuary":
                    // Yıkık şapel / nekropol: yas heykeli, devrik sütunlar, moloz, loş yeşil kandil
                    Props.Fit("HoodedStatue", t, statuePos, faceYaw, 3.0f); World.Add(statuePos, 0.7f);
                    Corner((p, sx) => { Props.Fit("PillarBroken", t, p, 70f * sx, 2.6f); World.Add(p, 0.9f); Props.Fit("Rock", t, p + new Vector3(-sx * 1.2f, 0, -inward * 0.5f), 10f, 0.6f); return true; });
                    mood = KS.Hex("9fe0c0"); moodI = 1.3f;
                    break;
                default:
                    // Pawhaven: kedi heykeli, fıçı + sandık yığınları, el arabası
                    Props.CatStatue(t, statuePos, faceYaw, 1.15f);
                    Corner((p, sx) =>
                    {
                        if (Props.Fit("Barrel", t, p, 20f * sx, 1.15f) != null) World.Add(p, 0.55f);
                        var cr = p + new Vector3(-sx * 1.0f, 0, -inward * 0.3f);
                        if (Props.Fit("Crate", t, cr, 35f * sx, 0.95f) != null) World.Add(cr, 0.55f);
                        var cr2 = p + new Vector3(0, 0, -inward * 1.1f);
                        if (Props.Fit("Crate", t, cr2, -15f * sx, 0.8f) != null) World.Add(cr2, 0.5f);
                        return true;
                    });
                    break;
            }
            // Sancaklar yan duvarlarda (takım rengi)
            foreach (var sx in new[] { -1f, 1f })
            {
                Props.Banner(t, new Vector3(c.x + sx * (RoomHalfW - 0.7f), 0, zm - inward * 0.8f), sx < 0 ? 90f : -90f, teamColor);
                Props.Banner(t, new Vector3(c.x + sx * (RoomHalfW - 0.7f), 0, zm + inward * 1.6f), sx < 0 ? 90f : -90f, teamColor);
            }
            if (moodI > 0f)
            {
                var ml = new GameObject("odaTemaIsigi").AddComponent<Light>(); ml.transform.SetParent(t, false);
                ml.transform.position = statuePos + Vector3.up * 2.6f - new Vector3(0, 0, inward * 0.6f);
                ml.type = LightType.Point; ml.color = mood; ml.range = 9f; ml.intensity = moodI; ml.shadows = LightShadows.None;
            }
        }
    }

    /// <summary>Bekleme odasının parmaklıklı kapısı: geri sayım 1'e gelince yere iner, engel kalkar.</summary>
    public class ArenaGate : MonoBehaviour
    {
        public GameObject veil;
        public List<World.Obstacle> obstacles;
        public bool IsOpen { get; private set; }
        Vector3 home;
        void Awake() { home = transform.localPosition; }

        public void Close()
        {
            StopAllCoroutines();
            IsOpen = false;
            transform.localPosition = home;
            if (veil) veil.SetActive(true);
            if (obstacles != null) foreach (var o in obstacles) o.active = true;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            if (obstacles != null) foreach (var o in obstacles) o.active = false;
            if (veil) veil.SetActive(false);
            StartCoroutine(Sink());
        }

        IEnumerator Sink()
        {
            AudioFX.Play("gate", 0.9f, 0);
            Fx.Burst(transform.position + Vector3.up * 0.5f, new Color(0.75f, 0.7f, 0.6f, 0.7f), 30, 3f, 0.6f, 1.2f, -0.2f, false, 2f);
            CameraRig.I?.Shake(0.12f, 0.6f);
            var from = home; var to = home + Vector3.down * 5.8f;
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.4f)
            {
                transform.localPosition = Vector3.Lerp(from, to, KS.EaseInOut(t));
                yield return null;
            }
            transform.localPosition = to;
        }
    }

    /// <summary>
    /// Orta çizgi + ay bariyeri. Çizgi: zemine gömülü koyu taş şerit, iki yanda altın kakma, aralıklarla parlayan ay rünleri
    /// (sırayla nabız atar), üstünde yumuşak ışıma ve süzülen ay tozu. Bariyer: iki yarının minyonları ölene kadar
    /// çizginin üstünde yükselen ışık perdesi (geçilmez, görüşü keser); açılınca yere çöker, çizgi kalır.
    /// </summary>
    public class ArenaBarrier : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        List<World.Obstacle> obstacles;
        readonly List<Material> veilMats = new List<Material>();
        readonly List<Material> runeMats = new List<Material>();
        readonly List<Transform> veils = new List<Transform>();
        Color accent; float len; ParticleSystem motes;

        public static ArenaBarrier Build(Transform root, Vector3 c, float R, Color accent)
        {
            var t = KS.Node("OrtaBariyer", root, Vector3.zero); t.position = c;
            var b = t.gameObject.AddComponent<ArenaBarrier>();
            b.accent = accent;
            float L = R * 2f - 0.5f; b.len = L;
            // Kullanıcı (3.12): "ortada çizgi olmasına gerek yok, her arenada" → zemindeki taş şerit, altın kakmalar, rünler,
            // ışıma ve ay tozu kaldırıldı. Yalnız bariyer kapalıyken perde görünür (oynanış: iki yarıyı ayırdığı okunsun).
            // Bariyer perdesi: üst üste iki yumuşak ışık katmanı (yükseklik 6 m)
            for (int k = 0; k < 2; k++)
            {
                var m = new Material(Mat.FxAdd(new Color(accent.r, accent.g, accent.b, 0.3f), Tex.SoftDot()));
                b.veilMats.Add(m);
                var v = KS.Part(t, KS.Quad, m, new Vector3(0, 3f, k == 0 ? 0f : 0.05f), new Vector3(L, 6.5f, 1f), shadows: false, name: "perde").transform;
                b.veils.Add(v);
                var v2 = KS.Part(t, KS.Quad, m, new Vector3(0, 3f, k == 0 ? 0f : 0.05f), new Vector3(L, 6.5f, 1f), new Vector3(0, 180, 0), shadows: false, name: "perdeArka").transform;
                b.veils.Add(v2);
            }
            b.obstacles = World.AddLine(c + new Vector3(-L / 2f, 0, 0), c + new Vector3(L / 2f, 0, 0), 0.55f, b);
            return b;
        }

        void Update()
        {
            float t = Time.time;
            // Rünler sırayla nabız atar (merkezden dışa akan dalga)
            for (int i = 0; i < runeMats.Count; i++)
            {
                float k = 0.6f + 0.6f * Mathf.Max(0f, Mathf.Sin(t * 2.4f - Mathf.Abs(i - runeMats.Count / 2f) * 0.55f));
                Mat.SetEmission(runeMats[i], accent * (IsOpen ? k * 0.8f : k * 1.6f));
            }
            if (!IsOpen)
                for (int k = 0; k < veilMats.Count; k++)
                    Mat.SetFxColor(veilMats[k], new Color(accent.r, accent.g, accent.b, 0.1f + 0.04f * Mathf.Sin(t * 1.7f + k * 1.3f)));
        }

        public void Close()
        {
            StopAllCoroutines();
            IsOpen = false;
            foreach (var v in veils) if (v) { v.gameObject.SetActive(true); v.localScale = new Vector3(len, 6.5f, 1f); v.localPosition = new Vector3(0, 3f, v.localPosition.z); }
            if (obstacles != null) foreach (var o in obstacles) o.active = true;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            if (obstacles != null) foreach (var o in obstacles) o.active = false;
            StartCoroutine(Collapse());
        }

        IEnumerator Collapse()
        {
            AudioFX.Play("magic", 1f, 0);
            AudioFX.Play("gate", 0.7f, 0);
            CameraRig.I?.Shake(0.15f, 0.6f);
            Fx.Burst(transform.position + Vector3.up * 2f, accent, 80, 6f, 0.35f, 1.4f, -0.3f, true, 6f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 1.2f)
            {
                float h = Mathf.Lerp(6.5f, 0f, KS.EaseInOut(k));
                foreach (var v in veils) if (v) { v.localScale = new Vector3(len, Mathf.Max(0.01f, h), 1f); v.localPosition = new Vector3(0, h * 0.5f, v.localPosition.z); }
                yield return null;
            }
            foreach (var v in veils) if (v) v.gameObject.SetActive(false);
        }
    }
}
