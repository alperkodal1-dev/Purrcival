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
        public Vector3 packSouth, packNorth;          // minyon grubunun toplandığı yer (her yarıda)
        public Vector3[] entrySouth, entryNorth;      // minyonların toplu girdiği yan kapılar

        /// <summary>a ile b arasındaki görüşü bir sütun kesiyor mu? (rogue sütun arkasında yeniden gizlenebilir)</summary>
        public bool LineBlocked(Vector3 a, Vector3 b)
        {
            a.y = 0; b.y = 0;
            var ab = b - a; float len2 = ab.sqrMagnitude;
            if (len2 < 0.01f) return false;
            foreach (var p in pillars)
            {
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
                if (KS.FlatDist(a + ab * t, p) < pillarR * 0.95f) return true;
            }
            return barrier != null && !barrier.IsOpen && (a.z - center.z) * (b.z - center.z) < 0f;   // kapalı bariyer görüşü de keser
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
        const float RoomDepth = 6.5f, RoomHalfW = 4.2f, DoorHalfW = 2.1f;

        static LevelBuilder.Theme MoonNight => new LevelBuilder.Theme
        {
            name = "Forest",
            grassDensity = 3, grassHealthy = KS.Hex("5f9a7a"), grassDry = KS.Hex("7f9a8a"),
            grassA = KS.Hex("2a4a44"), grassB = KS.Hex("3e6a5e"), dirt = KS.Hex("5a6070"), fog = KS.Hex("24305a"),
            ambientSky = KS.Hex("a8c0ff"), ambientEquator = KS.Hex("5a6aa0"), ambientGround = KS.Hex("252a3a"),
            sun = KS.Hex("d6e2ff"), sunIntensity = 1.5f, sunEuler = new Vector3(52, 150, 0), tuft = KS.Hex("3f6a5a"), flowers = false,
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
                prop = "DragonSanctum", scale = 54f, ringR = 25f, backdrop = "Temple", wallModel = "TempleWall",
                theme = MoonNight, accent = KS.Hex("8fd0ff"), light = new Color(0.6f, 0.75f, 1f) },
            new ArenaMapDef { id = "pawhaven", name = "Pawhaven Square", subtitle = "Gnasher's poisoned square, rebuilt as a fighting pit",
                tip = "Slay your Brute first: +20% damage while you hold your own half.", sky = "dusk", ambience = "village",
                prop = "GnasherArena", scale = 56f, ringR = 21f, backdrop = "Pawhaven", wallModel = "VillageWall",
                theme = Sunset, accent = KS.Hex("ffcf6b"), light = new Color(1f, 0.8f, 0.55f) },
            new ArenaMapDef { id = "frostpeak", name = "Frostpeak Summit", subtitle = "Where Aldric chained the dragon",
                tip = "Battle Shout reveals hidden rogues within 10 yards.", sky = "day", ambience = "wind",
                prop = "MountainArena", scale = 56f, yaw = 180f, ringR = 22f, backdrop = "Mountain", wallModel = "WallSegment",
                theme = LevelBuilder.Mountain, accent = KS.Hex("cfe8ff"), light = new Color(0.85f, 0.92f, 1f) },
            new ArenaMapDef { id = "gnawrath", name = "Throne of Gnawrath", subtitle = "The rat king's hall, now a gladiator ring",
                tip = "Crossing into enemy territory removes the Brute's Might.", sky = "dark", ambience = "castle",
                prop = "ThroneArena", scale = 56f, ringR = 21f, backdrop = "Castle", wallModel = "WallSegment",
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

            // 1) Hikâyedeki 3D arena modeli (iyice büyütülmüş)
            var go = Props.Decor(m.prop, root, c, m.yaw, m.scale);
            float gy = 0f;
            if (go != null)
            {
                if (m.prop == "DragonSanctum") go.transform.position -= go.transform.rotation * new Vector3(0f, 0f, 0.093f) * m.scale;   // yürünen platform modelin merkezinden kaymış
                var cols = new List<MeshCollider>();
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols.Add(mc); }
                Physics.SyncTransforms();
                // Zemin: merkezin çevresine yukarıdan ışın, ortanca yükseklik y=0'a
                var hs = new List<float>();
                for (int i = 0; i < 13; i++)
                {
                    var o = c + (i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 30f, 0) * Vector3.forward * m.scale * (i % 2 == 0 ? 0.08f : 0.16f));
                    if (Physics.Raycast(o + Vector3.up * m.scale, Vector3.down, out var hit, m.scale * 2f)) hs.Add(hit.point.y);
                }
                if (hs.Count > 0) { hs.Sort(); go.transform.position += Vector3.down * hs[hs.Count / 2]; gy = hs.Count < 3 ? 0f : -0.35f; }
                Physics.SyncTransforms();
                // Duvar yarıçapı: bel hizasında 24 yöne ışın, ilk dik yüzey (halka duvarın biraz içine)
                var wall = new List<float>();
                for (int i = 0; i < 24; i++)
                {
                    var dir = Quaternion.Euler(0, i * 15f, 0) * Vector3.forward;
                    var o = c + Vector3.up * 1.0f + dir * 2.5f;
                    var hitsAll = Physics.RaycastAll(o, dir, R * 2f);
                    System.Array.Sort(hitsAll, (x, y) => x.distance.CompareTo(y.distance));
                    foreach (var wh in hitsAll) if (Mathf.Abs(wh.normal.y) < 0.5f) { wall.Add(wh.distance + 2.5f); break; }
                }
                if (wall.Count >= 10)
                {
                    wall.Sort();
                    float wr = wall[wall.Count / 3];
                    if (wr >= R * 0.5f && wr - 1f < R - 1.5f) R = Mathf.Max(14f, wr - 1f);
                    Debug.Log($"[PvP] {m.prop}: halka {R:0.0} m (ölçülen duvar {wr:0.0} m)");
                }
                foreach (var col in cols) Object.Destroy(col);
                bool covers = LevelBuilder.ArenaOuter(root, c + Vector3.up * (gy - 0.03f), m.prop, m.scale * 7f);
                if (!covers) LevelBuilder.ArenaGround(root, c + Vector3.up * gy, m.scale * 1.05f, 515);
            }
            else
            {
                // Model yoksa: koddan ay tapınağı avlusu
                LevelBuilder.MoonTempleArena(root, c, R, 412);
                LevelBuilder.ArenaGround(root, c, (R + 30f) * 2f, 515, R + 1.5f);
            }

            var L = new ArenaLayout { root = root, center = c, ringR = R, pillarR = PillarRadius };
            World.Bounds = new Rect(c.x - R - 3f, c.z - R - 3f, (R + 3f) * 2f, (R + 3f) * 2f);
            for (int i = 0; i < 72; i++) { float a = i / 72f * Mathf.PI * 2; World.Add(c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (R + 0.9f), 1.2f); }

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
                var p = c + Quaternion.Euler(0, deg, 0) * Vector3.forward * (R * 0.52f);
                BigPillar(root, p, stone, m.accent, m.id);
                World.Add(p, PillarRadius);
                L.pillars.Add(p);
            }
            // 3) Başlangıç odaları (arenanın iki ucunda, içeride; parmaklık merkeze bakar)
            L.gateSouth = Room(root, c, R, -1, stone, KS.Hex("ffcf6b"), m.wallModel, out L.spawnSouth);
            L.gateNorth = Room(root, c, R, 1, stone, KS.Hex("b77bff"), m.wallModel, out L.spawnNorth);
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
            return L;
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

        /// <summary>Saklanma sütunu: geniş kaide, kalın gövde, parlayan rün bantları, başlık, sancak.</summary>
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
            var t = KS.Node(side < 0 ? "GuneyOdasi" : "KuzeyOdasi", root, Vector3.zero);
            void WallSeg(Vector3 a, Vector3 b, float h)
            {
                World.AddLine(a, b, 0.65f);
                if (!Props.Segmented(wallModel, t, a, b, h)) CastleKit.Wall(t, a, b, h, true);
            }
            WallSeg(new Vector3(x0, 0, zBack), new Vector3(x0, 0, zFront), 4.2f);
            WallSeg(new Vector3(x1, 0, zBack), new Vector3(x1, 0, zFront), 4.2f);
            WallSeg(new Vector3(x0, 0, zFront), new Vector3(c.x - DoorHalfW - 0.35f, 0, zFront), 4.2f);
            WallSeg(new Vector3(c.x + DoorHalfW + 0.35f, 0, zFront), new Vector3(x1, 0, zFront), 4.2f);
            float zm = (zBack + zFront) * 0.5f;
            KS.Part(t, KS.Cube, stone, new Vector3(c.x, 0.03f, zm), new Vector3(RoomHalfW * 2f, 0.06f, RoomDepth), shadows: false, name: "OdaZemini");
            spawn = new Vector3(c.x, 0, c.z + side * (R - RoomDepth * 0.42f));
            KS.Part(t, MeshGen.Ring(1.5f, 1.75f, 48), Mat.FxAdd(new Color(teamColor.r, teamColor.g, teamColor.b, 0.7f)), spawn + Vector3.up * 0.08f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            var l = new GameObject("odaIsigi").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = spawn + Vector3.up * 4f;
            l.type = LightType.Point; l.color = Color.Lerp(Color.white, teamColor, 0.4f); l.range = 11; l.intensity = 1.8f; l.shadows = LightShadows.None;
            Props.Banner(t, new Vector3(x0 + 0.9f, 0, zm), 90f, teamColor);
            Props.Banner(t, new Vector3(x1 - 0.9f, 0, zm), -90f, teamColor);

            // Kapı kemeri
            foreach (var sx in new[] { -1f, 1f })
                KS.Part(t, KS.Cube, stone, new Vector3(c.x + sx * (DoorHalfW + 0.35f), 2.9f, zFront), new Vector3(1f, 5.8f, 1.5f));
            KS.Part(t, KS.Cube, stone, new Vector3(c.x, 6f, zFront), new Vector3(DoorHalfW * 2f + 1.8f, 0.9f, 1.6f));
            KS.Part(t, KS.Cube, Mat.Lit(teamColor, 0, 0.5f, teamColor * 1.3f), new Vector3(c.x, 6f, zFront - side * 0.81f), new Vector3(1.1f, 0.55f, 0.05f), shadows: false);
            foreach (var sx in new[] { -1f, 1f })
                Fx.Loop(t, new Vector3(c.x + sx * (DoorHalfW + 0.35f), 4.3f, zFront - side * 0.9f), new Color(1f, 0.7f, 0.35f), 18, 0.5f, 0.28f, 0.8f, -0.5f, 0.15f, true);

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
            KS.Part(t, KS.Quad, Mat.FxAdd(new Color(accent.r, accent.g, accent.b, 0.35f), Tex.SoftDot()), new Vector3(0, 0.07f, 0), new Vector3(L, 2.6f, 1f), new Vector3(90, 0, 0), shadows: false, name: "isima");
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
                    Mat.SetFxColor(veilMats[k], new Color(accent.r, accent.g, accent.b, 0.22f + 0.08f * Mathf.Sin(t * 1.7f + k * 1.3f)));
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
