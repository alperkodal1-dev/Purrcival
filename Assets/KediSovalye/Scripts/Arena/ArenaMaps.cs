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
        public Rect roomSouth, roomNorth;   // bekleme odalarının yürünebilir dikdörtgeni (x, z) — bot kaçış testi
        public Vector3 packSouth, packNorth;          // minyon grubunun toplandığı yer (her yarıda)
        public Vector3[] entrySouth, entryNorth;      // minyonların toplu girdiği yan kapılar

        /// <summary>a ile b arasındaki görüşü bir sütun kesiyor mu? (rogue sütun arkasında yeniden gizlenebilir)</summary>
        public bool LineBlocked(Vector3 a, Vector3 b)
        {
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

        public static readonly ArenaMapDef[] All =
        {
            new ArenaMapDef { id = "moonfall", name = "Moonfall Sanctum", subtitle = "The Celestial Dragon Sanctum beneath the moon temple",
                tip = "Break line of sight behind a pillar to vanish again.", sky = "night", ambience = "night",
                prop = "DragonSanctum", scale = 66f, ringR = 34f, backdrop = "Temple", wallModel = "TempleWall",
                theme = MoonNight, accent = KS.Hex("8fd0ff"), light = new Color(0.6f, 0.75f, 1f) },
            new ArenaMapDef { id = "pawhaven", name = "Pawhaven Square", subtitle = "Gnasher's poisoned square, rebuilt as a fighting pit",
                tip = "Slay your Brute first: +15% damage for 30 seconds.", sky = "dusk", ambience = "village",
                prop = "GnasherArena", scale = 76f, ringR = 34f, backdrop = "Pawhaven", wallModel = "VillageWall",
                theme = Sunset, accent = KS.Hex("ffcf6b"), light = new Color(1f, 0.8f, 0.55f) },
            new ArenaMapDef { id = "frostpeak", name = "Frostpeak Summit", subtitle = "Where Aldric chained the dragon",
                tip = "Battle Shout reveals hidden rogues within 10 yards.", sky = "day", ambience = "wind",
                prop = "MountainArena", scale = 76f, yaw = 180f, ringR = 34f, backdrop = "Mountain", wallModel = "WallSegment",
                theme = LevelBuilder.Mountain, accent = KS.Hex("cfe8ff"), light = new Color(0.85f, 0.92f, 1f) },
            new ArenaMapDef { id = "gnawrath", name = "Throne of Gnawrath", subtitle = "The rat king's hall, now a gladiator ring",
                tip = "Brute's Might lasts 30 s: if the enemy has it, kite and stall.", sky = "dark", ambience = "castle",
                prop = "ThroneArena", scale = 76f, ringR = 34f, backdrop = "Castle", wallModel = "WallSegment",
                theme = LevelBuilder.Castle, accent = KS.Hex("b77bff"), light = new Color(0.75f, 0.45f, 1f), lightIntensity = 0.9f },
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
            if (m.id == "moonfall" || m.id == "gnawrath")
            {
                var outerTex = m.id == "moonfall" ? Tex.Marble(43, KS.Hex("4a5268"), KS.Hex("343a4c"), KS.Hex("1e2230")) : Tex.Stone(44, KS.Hex("3a3440"), KS.Hex("4c4552"), 4);
                var om = Mat.Lit(Color.white, 0.04f, 0.2f, default, outerTex);
                KS.Part(root, WorldRing(c, R + 1.2f, R + 70f, 5f), om, c - Vector3.up * 0.01f, Vector3.one, shadows: false, name: "DisAvluZemini");
            }
            float centerR = Fortress(root, c, R, m);

            var L = new ArenaLayout { root = root, center = c, ringR = R, pillarR = PillarRadius };
            World.Bounds = new Rect(c.x - R - 3f, c.z - R - 3f, (R + 3f) * 2f, (R + 3f) * 2f);
            for (int i = 0; i < 72; i++) { float a = i / 72f * Mathf.PI * 2; World.Add(c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (R + 0.9f), 1.2f); }
            if (centerR > 0f) { L.pillars.Add(c); L.pillarRadii.Add(centerR); }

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
            LevelBuilder.Backdrop(KS.Node("ArkaPlan", root, Vector3.zero), m.backdrop, R * 3.6f, 55f);

            var stone = StoneMat(m.id);
            // 2) 4 eşit saklanma sütunu (köşegenlerde)
            foreach (var deg in new[] { 45f, 135f, 225f, 315f })
            {
                var p = c + Quaternion.Euler(0, deg, 0) * Vector3.forward * (R * 0.5f);
                float pr = LosObject(root, c, p, stone, m.accent, m.id);
                World.Add(p, pr);
                L.pillars.Add(p); L.pillarRadii.Add(pr);
                // Geniş saklanma alanı (kullanıcı 4.12): anıtın iki yanında temaya uygun kanat parçaları → 8-9 m'lik gölge
                CoverWings(root, c, p, pr, m, L);
            }
            // Yanlarda (doğu/batı, minyon kapılarının iç tarafı) birer alçak siper: kaçarken kullanılacak ara durak
            foreach (var sx in new[] { -1f, 1f })
            {
                var p = c + new Vector3(sx * R * 0.62f, 0, 0);
                float r = SideCover(root, c, p, m);
                if (r > 0f) { L.pillars.Add(p); L.pillarRadii.Add(r); }
            }
            ArenaDressing(root, c, R, m);
            // 3) Başlangıç odaları (arenanın iki ucunda, içeride; parmaklık merkeze bakar)
            L.gateSouth = Room(root, c, R, -1, stone, KS.Hex("ffcf6b"), m.wallModel, out L.spawnSouth);
            L.gateNorth = Room(root, c, R, 1, stone, KS.Hex("b77bff"), m.wallModel, out L.spawnNorth);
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
                KS.Part(root, MeshGen.Ring(1.4f, 1.7f, 48), Mat.FxAdd(new Color(0.75f, 0.55f, 1f, 0.6f)), e + Vector3.up * 0.06f, Vector3.one, new Vector3(90, 0, 0), shadows: false, name: "minyonKapisi");
                Fx.Loop(root, e + Vector3.up * 0.2f, new Color(0.75f, 0.55f, 1f, 0.7f), 10, 0.4f, 0.15f, 1.2f, -0.4f, 1.2f, true);
            }
            L.ringR = R;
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
                _ => ("Tower", 12.5f),
            };
            Color roof = m.id switch { "pawhaven" => KS.Hex("8a3b2a"), "frostpeak" => KS.Hex("41586e"), "gnawrath" => KS.Hex("3b2a4a"), _ => KS.Hex("2e3e66") };
            for (int k = 0; k < 8; k++)
            {
                float deg = 22.5f + k * 45f;
                var p = P(deg, WR);
                float yaw = Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg;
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
                Props.Banner(t, p, yaw, k < 4 ? KS.Hex("b77bff") : KS.Hex("ffcf6b"));
            }
            // Sur dışı: temaya uygun manzara (yalnız görsel; sur aşılmaz)
            var rnd = new System.Random(m.id.GetHashCode());
            float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            string[] outer; float[] outerH;
            switch (m.id)
            {
                case "pawhaven": outer = new[] { "House", "House", "Tree", "MarketStall", "Tree" }; outerH = new[] { 9f, 8f, 10f, 4f, 9f }; break;
                case "frostpeak": outer = new[] { "Pine", "Rock", "Pine", "Pine", "Rock" }; outerH = new[] { 13f, 6f, 11f, 15f, 4f }; break;
                case "gnawrath": outer = new[] { "RatTent", "RatPalisade", "RatTotem", "RatTent", "RatWatchtower" }; outerH = new[] { 5f, 5f, 7f, 4.5f, 11f }; break;
                default: outer = new[] { "TempleArch", "HoodedStatue", "PillarBroken", "Pillar", "PillarBroken" }; outerH = new[] { 11f, 12f, 7f, 13f, 5f }; break;
            }
            for (int k = 0; k < 22; k++)
            {
                float deg = k * (360f / 22f) + Rf(-5f, 5f);
                var p = P(deg, WR + Rf(6f, 15f));
                int pick = rnd.Next(outer.Length);
                float yaw = Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg + Rf(-25f, 25f);
                Props.Fit(outer[pick], t, p, yaw, outerH[pick] * Rf(0.85f, 1.15f));
            }
            // Merkez parçası (küçük; kaide + parıltı halkası)
            var (centerModel, centerH) = m.id switch
            {
                "moonfall" => ("MoonPedestal", 2.4f),
                "pawhaven" => ("Well", 2.6f),
                "frostpeak" => ("DragonEgg", 2.6f),
                _ => ("TreasureHoard", 1.9f),
            };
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
            KS.Part(ct, MeshGen.Torus(cr + 0.52f, 0.06f, 64, 6), Mat.Lit(m.accent, 0, 0.6f, m.accent * 1.8f), new Vector3(0, 0.52f, 0), Vector3.one, shadows: false);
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
                case "frostpeak": tex = Resources.Load<Texture2D>("Ground/Mountain_Path"); tint = KS.Hex("e8eef6"); break;
                case "gnawrath": tex = Resources.Load<Texture2D>("Ground/Castle_Floor"); tint = KS.Hex("d6cfe2"); tile = 5f; break;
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
            var dark = Mat.Lit(KS.Hex("3a3d46"), 0.1f, 0.35f);
            var gold = Mat.Lit(KS.Hex("e2bd6a"), 0.9f, 0.75f, KS.Hex("402800"));
            KS.Part(root, MeshGen.Ring(radius - 0.9f, radius + 0.6f, 128), dark, c + Vector3.up * 0.045f, Vector3.one, new Vector3(90, 0, 0), shadows: false, name: "zeminKenar");
            KS.Part(root, MeshGen.Ring(radius - 1.05f, radius - 0.9f, 128), gold, c + Vector3.up * 0.065f, Vector3.one, new Vector3(90, 0, 0), shadows: false, name: "zeminKakma");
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
                World.Add(p, rad);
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
                else { var bc = go.AddComponent<BoxCollider>(); bc.center = mf.sharedMesh.bounds.center; bc.size = mf.sharedMesh.bounds.size * 0.92f; boxN++; }
            }
            Debug.Log($"[PvP] kamera carpismalari: mesh {meshN}, kutu {boxN}");
        }

        static Material StoneMat(string id)
        {
            var (a, b, seed) = id switch
            {
                "moonfall" => (KS.Hex("8f9aa8"), KS.Hex("c7ced8"), 71),
                "pawhaven" => (KS.Hex("8a7a66"), KS.Hex("bfae94"), 72),
                "frostpeak" => (KS.Hex("7a7f88"), KS.Hex("b8bec8"), 73),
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
                "frostpeak" => ("Pillar", 10f),
                _ => ("RatTotem", 9f),
            };
            const float Plinth = 0.7f;
            var t = KS.Node("SaklanmaObjesi", root, Vector3.zero); t.position = p;
            float yaw = Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg;   // arenanın ortasına bakar
            var go = Props.Fit(model, t, p, yaw, h);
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
            KS.Part(t, WorldRing(c, 0f, 7.2f, 3.5f), Mat.Lit(Color.Lerp(m.accent, Color.white, 0.45f), 0.05f, 0.45f, default, Tex.Marble(57, KS.Hex("9aa3b4"), KS.Hex("6a7690"), KS.Hex("3a4050"))), c + Vector3.up * 0.04f, Vector3.one, shadows: false, name: "zeminMadalyon");   // 5.12: zeminden ayrık (titreşen çizgi olmasın)
            // (Kullanıcı 4.12: ortadaki halkalar kaldırıldı)
            // Madalyonda 8 köşeli ay yıldızı (ince altın şeritler)
            // Kullanıcı (5.12): "ortadan yanlara uzanan çizgiler sürekli parlasın, kaybolmasın, göz yormasın": eskiden zeminden 8 mm
            // yukarıda parlak metaldi → uzaktan derinlik çakışması + kamera dönerken parıltı sıçraması (yanıp sönme). Şimdi zeminden
            // belirgin yüksek, mat altın + sabit, yumuşak kendi ışığı (titreşim/nabız yok).
            var glowGold = Mat.Lit(KS.Hex("d9b35e"), 0.15f, 0.25f, KS.Hex("8a5a10"));
            for (int i = 0; i < 8; i++)
            {
                var dir = Quaternion.Euler(0, i * 45f, 0) * Vector3.forward;
                KS.Part(t, KS.Cube, glowGold, c + dir * 4.1f + Vector3.up * 0.07f, new Vector3(0.18f, 0.05f, 5.6f), new Vector3(0, i * 45f, 0), shadows: false, name: "zeminYildiz");
            }
            // Aşınma/kir lekeleri: düz zemin tekdüze görünmesin
            var stain = Mat.FxAlpha(new Color(0.08f, 0.06f, 0.05f, 0.35f), Tex.SoftDot());
            for (int i = 0; i < 26; i++)
            {
                var pp = c + Quaternion.Euler(0, Rf(0, 360), 0) * Vector3.forward * Rf(9f, R - 2f);
                float sz = Rf(2.5f, 6.5f);
                KS.Part(t, KS.Quad, stain, pp + Vector3.up * 0.05f, new Vector3(sz, sz * Rf(0.6f, 1f), 1f), new Vector3(90, Rf(0, 360), 0), shadows: false, name: "zeminLeke");
            }
            // Sur dibi: moloz + haritaya göre yığınlar (odaların önü ve minyon kapıları hariç)
            string[] heap = m.id switch
            {
                "pawhaven" => new[] { "Barrel", "Crate", "Rock" },
                "gnawrath" => new[] { "Crate", "Barrel", "Rock" },
                "frostpeak" => new[] { "Rock", "Rock", "Pine" },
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
                float hh = nm == "Pine" ? Rf(4f, 6f) : nm == "PillarBroken" ? Rf(1.4f, 2.6f) : nm == "Rock" ? Rf(0.6f, 1.5f) : Rf(0.9f, 1.3f);
                Props.Fit(nm, t, pp, Rf(0, 360), hh);
            }
            // Mangallar: 4 çapraz noktada sur dibinde (ışık + alev) — gece haritalarında doluluk ve okunurluk
            foreach (var deg in new[] { 67.5f, 112.5f, 247.5f, 292.5f })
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
        static ArenaGate Room(Transform root, Vector3 c, float R, int side, Material stone, Color teamColor, string wallModel, out Vector3 spawn)
        {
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
            var shell = Props.Fit("PawhavenGate", t, gatePos, gateYaw, 9.5f);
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
            KS.Part(t, KS.Cube, stone, new Vector3(c.x, 0.03f, zm), new Vector3(RoomHalfW * 2f, 0.06f, RoomDepth), shadows: false, name: "OdaZemini");
            var rug = Mat.Lit(Color.Lerp(teamColor, Color.black, 0.55f), 0f, 0.15f);
            var gold = Mat.Lit(KS.Hex("e2bd6a"), 0.9f, 0.7f, KS.Hex("402800"));
            KS.Part(t, KS.Cube, gold, new Vector3(c.x, 0.07f, zm), new Vector3(2.6f, 0.02f, RoomDepth - 1.2f), shadows: false, name: "haliKenar");
            KS.Part(t, KS.Cube, rug, new Vector3(c.x, 0.08f, zm), new Vector3(2.3f, 0.02f, RoomDepth - 1.5f), shadows: false, name: "hali");
            spawn = new Vector3(c.x, 0, c.z + side * (R - RoomDepth * 0.6f));   // kapıya yakın: arkada kameraya yer kalsın
            KS.Part(t, MeshGen.Ring(1.5f, 1.75f, 48), Mat.FxAdd(new Color(teamColor.r, teamColor.g, teamColor.b, 0.7f)), spawn + Vector3.up * 0.1f, Vector3.one, new Vector3(90, 0, 0), shadows: false);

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
            // Takım heykeli: arka duvarın önünde, kapıya bakan kedi heykeli
            Props.CatStatue(t, new Vector3(c.x, 0, zBack - inward * 1.3f), side < 0 ? 0f : 180f, 1.15f);
            // Sancaklar yan duvarlarda
            foreach (var sx in new[] { -1f, 1f })
            {
                Props.Banner(t, new Vector3(c.x + sx * (RoomHalfW - 0.7f), 0, zm - inward * 0.8f), sx < 0 ? 90f : -90f, teamColor);
                Props.Banner(t, new Vector3(c.x + sx * (RoomHalfW - 0.7f), 0, zm + inward * 1.6f), sx < 0 ? 90f : -90f, teamColor);
            }
            // Arka köşelerde fıçı + sandık yığınları
            foreach (var sx in new[] { -1f, 1f })
            {
                var corner = new Vector3(c.x + sx * (RoomHalfW - 1.6f), 0, zBack - inward * 1.0f);
                if (Props.Fit("Barrel", t, corner, 20f * sx, 1.15f) != null) World.Add(corner, 0.55f);
                var cr = corner + new Vector3(-sx * 1.0f, 0, -inward * 0.3f);
                if (Props.Fit("Crate", t, cr, 35f * sx, 0.95f) != null) World.Add(cr, 0.55f);
                var cr2 = corner + new Vector3(0, 0, -inward * 1.1f);
                if (Props.Fit("Crate", t, cr2, -15f * sx, 0.8f) != null) World.Add(cr2, 0.5f);
            }

            // Parmaklıklı kapı
            var gateRoot = KS.Node("Kapi", t, Vector3.zero);
            gateRoot.position = new Vector3(c.x, 0, zFront);
            var iron = Mat.Lit(KS.Hex("2b2a30"), 0.8f, 0.45f);
            for (float x = -DoorHalfW; x <= DoorHalfW + 0.01f; x += 0.42f)
            {
                KS.Part(gateRoot, KS.Cylinder, iron, new Vector3(x, 2.75f, 0), new Vector3(0.12f, 2.75f, 0.12f));
                KS.Part(gateRoot, MeshGen.Cone(4, 0.12f, 0.35f), iron, new Vector3(x, 0.0f, 0), Vector3.one, new Vector3(180, 0, 0));
            }
            foreach (var y in new[] { 1.2f, 3.2f, 5.1f })
                KS.Part(gateRoot, KS.Cube, iron, new Vector3(0, y, 0), new Vector3(DoorHalfW * 2f + 0.2f, 0.16f, 0.16f));
            var veil = KS.Part(gateRoot, KS.Cube, Mat.FxAdd(new Color(teamColor.r, teamColor.g, teamColor.b, 0.22f)), new Vector3(0, 2.75f, 0), new Vector3(DoorHalfW * 2f, 5.5f, 0.05f), shadows: false, name: "perde");
            var gate = gateRoot.gameObject.AddComponent<ArenaGate>();
            gate.veil = veil;
            gate.obstacles = World.AddLine(new Vector3(c.x - DoorHalfW, 0, zFront), new Vector3(c.x + DoorHalfW, 0, zFront), 0.6f, gate);
            return gate;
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
            // Gömülü taş şerit + altın kakma kenarlar
            var dark = Mat.Lit(Color.white, 0.1f, 0.45f, default, Tex.Stone(91, KS.Hex("2a2c36"), KS.Hex("4a4c5a"), 6), new Vector2(L / 2f, 1));
            var gold = Mat.Lit(KS.Hex("e2bd6a"), 0.95f, 0.8f, KS.Hex("402800"));
            KS.Part(t, KS.Cube, dark, new Vector3(0, 0.03f, 0), new Vector3(L, 0.06f, 1.1f), shadows: false, name: "serit");
            foreach (var sz in new[] { -0.58f, 0.58f })
                KS.Part(t, KS.Cube, gold, new Vector3(0, 0.05f, sz), new Vector3(L, 0.05f, 0.08f), shadows: false, name: "kakma");
            // Yumuşak ışıma
            KS.Part(t, KS.Quad, Mat.FxAdd(new Color(accent.r, accent.g, accent.b, 0.13f), Tex.SoftDot()), new Vector3(0, 0.07f, 0), new Vector3(L, 1.5f, 1f), new Vector3(90, 0, 0), shadows: false, name: "isima");
            // Ay rünleri: her 2.4 m'de bir hilal + elmas taş
            int n = Mathf.FloorToInt(L / 2.4f);
            for (int i = 0; i <= n; i++)
            {
                float x = -L / 2f + i * (L / n);
                var m = new Material(Mat.Lit(accent, 0, 0.7f, accent * 1.2f));
                b.runeMats.Add(m);
                KS.Part(t, KS.Cube, m, new Vector3(x, 0.07f, 0), new Vector3(0.42f, 0.04f, 0.42f), new Vector3(0, 45, 0), shadows: false, name: "run");
                KS.Part(t, MeshGen.Torus(0.26f, 0.035f, 24, 4), gold, new Vector3(x, 0.08f, 0), Vector3.one, shadows: false);
            }
            // Ortada büyük ay mührü
            KS.Part(t, MeshGen.Ring(2.4f, 2.62f, 64), Mat.FxAdd(new Color(accent.r, accent.g, accent.b, 0.85f)), new Vector3(0, 0.07f, 0), Vector3.one, new Vector3(90, 0, 0), shadows: false);
            KS.Part(t, MeshGen.Torus(2.75f, 0.07f, 64, 6), gold, new Vector3(0, 0.07f, 0), Vector3.one, shadows: false);
            // Süzülen ay tozu
            b.motes = Fx.Loop(t, new Vector3(0, 0.4f, 0), new Color(accent.r, accent.g, accent.b, 0.8f), 40, 0.25f, 0.09f, 2.5f, -0.25f, 0.3f, true);
            var sh = b.motes.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(L, 0.1f, 0.6f);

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
