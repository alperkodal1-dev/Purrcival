using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>Bir arena haritasının tanımı (yükleme ekranı görseli: Resources/Arena/Loading_{id}.jpg).</summary>
    public class ArenaMapDef
    {
        public string id, name, subtitle, tip, sky, ambience;
        public LevelBuilder.Theme theme;
        public Color accent;
        public int style;   // 0 ay tapınağı, 1 köy meydanı, 2 dağ zirvesi, 3 taht salonu
    }

    /// <summary>Kurulan arena: doğuş odaları, kapılar, sütunlar, minyon noktaları.</summary>
    public class ArenaLayout
    {
        public Transform root;
        public float ringR;
        public Vector3 center;
        public Vector3 spawnSouth, spawnNorth;
        public ArenaGate gateSouth, gateNorth;
        public readonly List<Vector3> pillars = new List<Vector3>();
        public float pillarR;
        public Vector3 bruteSpot, minionEast, minionWest;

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
            return false;
        }

        /// <summary>Oyuncunun yarısı güney (z &lt; 0), rakibinki kuzey.</summary>
        public int HalfOf(Vector3 p) => p.z - center.z < 0f ? -1 : 1;
    }

    /// <summary>
    /// 4 arena (hikâyedeki boss arenalarının büyütülmüş, WoW arena düzenine çevrilmiş halleri).
    /// Ortak düzen: 24 m yarıçaplı yuvarlak savaş alanı, köşelerde 4 kalın sütun (görüş kesme / saklanma),
    /// kuzeyde ve güneyde kapılı bekleme odaları, ortada yarı alan çizgisi.
    /// </summary>
    public static class ArenaMaps
    {
        public const float RingR = 24f;
        public const float PillarDist = 11.5f, PillarRadius = 1.7f;
        const float RoomHalfW = 5.5f, RoomDepth = 10f, DoorHalfW = 2.3f;

        static LevelBuilder.Theme MoonNight => new LevelBuilder.Theme
        {
            name = "Forest",
            grassDensity = 4, grassHealthy = KS.Hex("5f9a7a"), grassDry = KS.Hex("7f9a8a"),
            grassA = KS.Hex("2a4a44"), grassB = KS.Hex("3e6a5e"), dirt = KS.Hex("5a6070"), fog = KS.Hex("2a3a66"),
            ambientSky = KS.Hex("9fb8ff"), ambientEquator = KS.Hex("5a6aa0"), ambientGround = KS.Hex("252a3a"),
            sun = KS.Hex("cfdcff"), sunIntensity = 1.45f, sunEuler = new Vector3(52, 150, 0), tuft = KS.Hex("3f6a5a"), flowers = false,
            fogStart = 40, fogEnd = 130, heroLight = 0f,
            grade = new Color(0.96f, 0.98f, 1.04f), saturation = 8f, contrast = 12f, exposure = 0.75f,
            splitShadows = KS.Hex("3a4f8a"), splitHighlights = KS.Hex("d9c9a0")
        };

        public static readonly ArenaMapDef[] All =
        {
            new ArenaMapDef { id = "moonfall", name = "Moonfall Sanctum", subtitle = "The ruined moon temple of the Whispering Woods",
                tip = "Break line of sight behind a pillar to vanish again.", sky = "night", ambience = "night",
                theme = MoonNight, accent = KS.Hex("8fd0ff"), style = 0 },
            new ArenaMapDef { id = "pawhaven", name = "Pawhaven Square", subtitle = "The siege square, rebuilt as a fighting pit",
                tip = "Slay the Brute first: +20% damage while you hold your own half.", sky = "dusk", ambience = "village",
                theme = LevelBuilder.Village, accent = KS.Hex("ffcf6b"), style = 1 },
            new ArenaMapDef { id = "frostpeak", name = "Frostpeak Summit", subtitle = "Where Aldric chained the dragon",
                tip = "Battle Shout reveals hidden rogues within 10 yards.", sky = "day", ambience = "wind",
                theme = LevelBuilder.Mountain, accent = KS.Hex("cfe8ff"), style = 2 },
            new ArenaMapDef { id = "gnawrath", name = "Throne of Gnawrath", subtitle = "The rat king's hall, now a gladiator ring",
                tip = "Crossing into enemy territory removes the Brute's Might.", sky = "dark", ambience = "castle",
                theme = LevelBuilder.Castle, accent = KS.Hex("b77bff"), style = 3 },
        };

        public static Texture2D LoadingArt(ArenaMapDef m) => Resources.Load<Texture2D>("Arena/Loading_" + m.id);

        // ------------------------------------------------------------------ Kurulum
        public static ArenaLayout Build(Transform parent, ArenaMapDef m, Vector3 c)
        {
            var L = new ArenaLayout { center = c, ringR = RingR, pillarR = PillarRadius };
            var root = KS.Node("Arena_" + m.id, parent, Vector3.zero);
            root.position = c;
            L.root = root;
            var r = new KS.Rng(900 + m.style * 37);

            LevelBuilder.ApplyTheme(m.theme);
            World.Clear();
            World.Bounds = new Rect(c.x - RingR - 12f, c.z - RingR - RoomDepth - 4f, (RingR + 12f) * 2f, (RingR + RoomDepth + 4f) * 2f);

            // Zemin: dokulu Terrain + ortada taş döşeli savaş alanı (yol dokusu)
            LevelBuilder.ArenaGround(root, c, (RingR + RoomDepth + 30f) * 2f, 640 + m.style, RingR + 0.8f);
            var th = m.theme;
            KS.Part(root, MeshGen.Ground(260, 260, 2), Mat.Lit(Color.Lerp(th.grassA, Color.black, 0.35f), 0, 0.05f), c + new Vector3(0, -0.6f, 0), Vector3.one, shadows: false, name: "DisZemin");

            var stone = StoneMat(m.style);
            var accent = m.accent;

            // Kenar: alçak taş korkuluk halkası (kapı boşlukları açık) + sınır engelleri
            for (int i = 0; i < 72; i++)
            {
                float a = i / 72f * Mathf.PI * 2f;
                var p = c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (RingR + 1f);
                if (Mathf.Abs(p.x - c.x) < DoorHalfW + 0.6f) continue;   // kuzey/güney kapıları
                World.Add(p, 1.2f);
                if (i % 2 == 0) KS.Part(root, KS.Cube, stone, p + Vector3.up * 0.6f, new Vector3(2.3f, 1.2f, 0.9f), new Vector3(0, a * Mathf.Rad2Deg, 0));
            }
            KS.Part(root, MeshGen.Ring(RingR - 0.15f, RingR + 0.25f, 96), Mat.FxAdd(new Color(accent.r, accent.g, accent.b, 0.35f)), c + Vector3.up * 0.05f, Vector3.one, new Vector3(90, 0, 0), shadows: false, name: "SinirIsigi");

            // Yarı alan çizgisi (doğu-batı) + ortada ay mührü
            KS.Part(root, KS.Cube, Mat.FxAdd(new Color(accent.r, accent.g, accent.b, 0.55f)), c + Vector3.up * 0.05f, new Vector3(RingR * 2f - 1f, 0.02f, 0.16f), shadows: false, name: "OrtaCizgi");
            KS.Part(root, MeshGen.Ring(2.6f, 2.85f, 64), Mat.FxAdd(new Color(accent.r, accent.g, accent.b, 0.8f)), c + Vector3.up * 0.06f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            KS.Part(root, KS.Quad, Mat.FxAdd(new Color(accent.r, accent.g, accent.b, 0.35f), Tex.SoftDot()), c + Vector3.up * 0.07f, Vector3.one * 7f, new Vector3(90, 0, 0), shadows: false);
            // Takım yarıları: güney altın, kuzey mor (hafif ışıltı)
            KS.Part(root, MeshGen.Arc(RingR - 1.2f, RingR - 0.3f, 100f, 260f, 48), Mat.FxAdd(new Color(1f, 0.8f, 0.35f, 0.35f)), c + Vector3.up * 0.06f, Vector3.one, shadows: false, name: "AltinYari");
            KS.Part(root, MeshGen.Arc(RingR - 1.2f, RingR - 0.3f, -80f, 80f, 48), Mat.FxAdd(new Color(0.7f, 0.45f, 1f, 0.35f)), c + Vector3.up * 0.06f, Vector3.one, shadows: false, name: "MorYari");

            // 4 köşe sütunu (kalın: arkasına saklanılır)
            foreach (var deg in new[] { 45f, 135f, 225f, 315f })
            {
                var p = c + Quaternion.Euler(0, deg, 0) * Vector3.forward * PillarDist;
                BigPillar(root, p, stone, accent, m.style);
                World.Add(p, PillarRadius);
                L.pillars.Add(p);
            }

            // Bekleme odaları ve kapılar
            L.gateSouth = Room(root, c, -1, stone, KS.Hex("ffcf6b"), m.style, out L.spawnSouth);
            L.gateNorth = Room(root, c, 1, stone, KS.Hex("b77bff"), m.style, out L.spawnNorth);

            // Minyon noktaları: Brute ortada, küçükler doğu/batı kanatta
            L.bruteSpot = c;
            L.minionEast = c + new Vector3(RingR - 5f, 0, 0);
            L.minionWest = c - new Vector3(RingR - 5f, 0, 0);
            foreach (var p in new[] { L.minionEast, L.minionWest })
            {
                KS.Part(root, MeshGen.Ring(1.3f, 1.55f, 48), Mat.FxAdd(new Color(0.6f, 1f, 0.5f, 0.55f)), p + Vector3.up * 0.06f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            }

            // Kenar ışıkları (karanlık sahne olmasın)
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
                var p = c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (RingR + 2.2f);
                Brazier(root, p, accent, m.style);
            }
            var top = new GameObject("arenaTepeIsigi").AddComponent<Light>();
            top.transform.SetParent(root, false); top.transform.position = c + Vector3.up * 14f;
            top.type = LightType.Point; top.color = Color.Lerp(Color.white, accent, 0.3f); top.range = 40f; top.intensity = 1.3f; top.shadows = LightShadows.None;

            // Haritaya özel çevre
            switch (m.style)
            {
                case 0: DecorTemple(root, c, r, accent); break;
                case 1: DecorVillage(root, c, r); break;
                case 2: DecorSummit(root, c, r); break;
                default: DecorThrone(root, c, r, accent); break;
            }
            LevelBuilder.Backdrop(KS.Node("ArkaPlan", root, Vector3.zero), m.style == 1 ? "Pawhaven" : m.style == 2 ? "Mountain" : m.style == 3 ? "Castle" : "Temple", 90f, 50f);
            return L;
        }

        static Material StoneMat(int style)
        {
            var (a, b, seed) = style switch
            {
                0 => (KS.Hex("8f9aa8"), KS.Hex("c7ced8"), 71),
                1 => (KS.Hex("8a7a66"), KS.Hex("bfae94"), 72),
                2 => (KS.Hex("7a7f88"), KS.Hex("b8bec8"), 73),
                _ => (KS.Hex("4a4552"), KS.Hex("7c7584"), 74),
            };
            return Mat.Lit(Color.white, 0.05f, 0.22f, default, Tex.Stone(seed, a, b, 4), new Vector2(1, 2));
        }

        /// <summary>Saklanma sütunu: geniş kaide, kalın gövde, parlayan rün bandı, başlık.</summary>
        static void BigPillar(Transform root, Vector3 p, Material stone, Color accent, int style)
        {
            var t = KS.Node("ArenaSutunu", root, Vector3.zero); t.position = p;
            float h = style == 3 ? 9f : 7.5f;
            KS.Part(t, KS.Cube, stone, new Vector3(0, 0.35f, 0), new Vector3(4.2f, 0.7f, 4.2f), new Vector3(0, 45, 0));
            KS.Part(t, KS.Cylinder, stone, new Vector3(0, 0.9f, 0), new Vector3(3.9f, 0.3f, 3.9f));
            KS.Part(t, KS.Cylinder, stone, new Vector3(0, h / 2f + 0.6f, 0), new Vector3(3.2f, h / 2f, 3.2f));
            KS.Part(t, KS.Cylinder, stone, new Vector3(0, h + 0.8f, 0), new Vector3(3.8f, 0.35f, 3.8f));
            KS.Part(t, KS.Cube, stone, new Vector3(0, h + 1.25f, 0), new Vector3(4.2f, 0.5f, 4.2f), new Vector3(0, 45, 0));
            var glow = Mat.Lit(accent, 0, 0.6f, accent * 1.6f);
            KS.Part(t, KS.Cylinder, glow, new Vector3(0, 2.6f, 0), new Vector3(3.26f, 0.08f, 3.26f), shadows: false);
            KS.Part(t, KS.Cylinder, glow, new Vector3(0, h - 0.6f, 0), new Vector3(3.26f, 0.08f, 3.26f), shadows: false);
            if (style == 1) Props.Banner(t, new Vector3(0, 0, -1.75f), 180f, KS.Hex("c9302c"));
            if (style == 3) Props.Banner(t, new Vector3(0, 0, -1.75f), 180f, KS.Hex("6b2fa0"));
        }

        /// <summary>Bir yandaki bekleme odası: üç duvar, kapı kemeri, demir parmaklıklı kapı.</summary>
        static ArenaGate Room(Transform root, Vector3 c, int side, Material stone, Color teamColor, int style, out Vector3 spawn)
        {
            float z0 = c.z + side * (RingR + 0.6f), z1 = c.z + side * (RingR + 0.6f + RoomDepth);
            float x0 = c.x - RoomHalfW, x1 = c.x + RoomHalfW;
            var t = KS.Node(side < 0 ? "GuneyOdasi" : "KuzeyOdasi", root, Vector3.zero);
            void WallSeg(Vector3 a, Vector3 b, float h)
            {
                World.AddLine(a, b, 0.65f);
                CastleKit.Wall(t, a, b, h, true);
            }
            WallSeg(new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), 4.5f);
            WallSeg(new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), 4.5f);
            WallSeg(new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), 4.5f);
            WallSeg(new Vector3(x0, 0, z0), new Vector3(c.x - DoorHalfW - 0.4f, 0, z0), 4.5f);
            WallSeg(new Vector3(c.x + DoorHalfW + 0.4f, 0, z0), new Vector3(x1, 0, z0), 4.5f);
            // Oda zemini (taş) + takım rengi hazırlık dairesi
            float zm = (z0 + z1) * 0.5f;
            KS.Part(t, KS.Cube, stone, new Vector3(c.x, 0.03f, zm), new Vector3(RoomHalfW * 2f, 0.06f, RoomDepth), shadows: false, name: "OdaZemini");
            spawn = new Vector3(c.x, 0, c.z + side * (RingR + 0.6f + RoomDepth * 0.55f));
            KS.Part(t, MeshGen.Ring(1.6f, 1.85f, 48), Mat.FxAdd(new Color(teamColor.r, teamColor.g, teamColor.b, 0.7f)), spawn + Vector3.up * 0.08f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            // Oda ışığı + iki meşale
            var l = new GameObject("odaIsigi").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = spawn + Vector3.up * 4f;
            l.type = LightType.Point; l.color = Color.Lerp(Color.white, teamColor, 0.4f); l.range = 13; l.intensity = 1.8f; l.shadows = LightShadows.None;
            foreach (var sx in new[] { -1f, 1f })
                Fx.Loop(t, new Vector3(c.x + sx * (RoomHalfW - 0.9f), 2.6f, z1 - side * 0.9f), new Color(1f, 0.7f, 0.35f), 22, 0.5f, 0.3f, 0.8f, -0.5f, 0.2f, true);
            Props.Banner(t, new Vector3(c.x - 2.5f, 0, z1 - side * 1.2f), side < 0 ? 0f : 180f, teamColor);
            Props.Banner(t, new Vector3(c.x + 2.5f, 0, z1 - side * 1.2f), side < 0 ? 0f : 180f, teamColor);

            // Kapı kemeri
            var archMat = stone;
            foreach (var sx in new[] { -1f, 1f })
                KS.Part(t, KS.Cube, archMat, new Vector3(c.x + sx * (DoorHalfW + 0.4f), 3f, z0), new Vector3(1.1f, 6f, 1.6f));
            KS.Part(t, KS.Cube, archMat, new Vector3(c.x, 6.2f, z0), new Vector3(DoorHalfW * 2f + 1.9f, 1f, 1.7f));
            KS.Part(t, KS.Cube, Mat.Lit(teamColor, 0, 0.5f, teamColor * 1.3f), new Vector3(c.x, 6.2f, z0 - side * 0.86f), new Vector3(1.2f, 0.6f, 0.06f), shadows: false);

            // Parmaklıklı kapı
            var gateRoot = KS.Node("Kapi", t, Vector3.zero);
            gateRoot.position = new Vector3(c.x, 0, z0);
            var iron = Mat.Lit(KS.Hex("2b2a30"), 0.8f, 0.45f);
            for (float x = -DoorHalfW; x <= DoorHalfW + 0.01f; x += 0.45f)
                KS.Part(gateRoot, KS.Cylinder, iron, new Vector3(x, 2.75f, 0), new Vector3(0.12f, 2.75f, 0.12f));
            foreach (var y in new[] { 1.2f, 3.2f, 5.1f })
                KS.Part(gateRoot, KS.Cube, iron, new Vector3(0, y, 0), new Vector3(DoorHalfW * 2f + 0.2f, 0.16f, 0.16f));
            for (float x = -DoorHalfW; x <= DoorHalfW + 0.01f; x += 0.45f)
                KS.Part(gateRoot, MeshGen.Cone(4, 0.12f, 0.35f), iron, new Vector3(x, 0.0f, 0), Vector3.one, new Vector3(180, 0, 0));
            // Kapalıyken parlayan büyü perdesi
            var veil = KS.Part(gateRoot, KS.Cube, Mat.FxAdd(new Color(teamColor.r, teamColor.g, teamColor.b, 0.25f)), new Vector3(0, 2.75f, 0), new Vector3(DoorHalfW * 2f, 5.5f, 0.05f), shadows: false, name: "perde");
            var gate = gateRoot.gameObject.AddComponent<ArenaGate>();
            gate.veil = veil;
            gate.obstacles = World.AddLine(new Vector3(c.x - DoorHalfW, 0, z0), new Vector3(c.x + DoorHalfW, 0, z0), 0.6f, gate);
            return gate;
        }

        static void Brazier(Transform root, Vector3 p, Color accent, int style)
        {
            var fire = style == 0 ? accent : style == 3 ? KS.Hex("b77bff") : new Color(1f, 0.62f, 0.25f);
            float fy = 1.3f;
            if (Props.Fit("Torch", root, p, 0f, 3.2f) != null) fy = 3.05f;
            else
            {
                var s = Mat.Lit(KS.Hex("3a3640"), 0.6f, 0.4f);
                KS.Part(root, KS.Cylinder, s, p + Vector3.up * 0.55f, new Vector3(0.5f, 0.55f, 0.5f));
                KS.Part(root, KS.Cylinder, s, p + Vector3.up * 1.15f, new Vector3(1.1f, 0.1f, 1.1f));
            }
            Fx.Loop(root, p + Vector3.up * fy, fire, 28, 0.6f, 0.35f, 0.9f, -0.6f, 0.3f, true);
            var l = new GameObject("mangal").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = p + Vector3.up * (fy + 0.6f);
            l.type = LightType.Point; l.color = fire; l.range = 11; l.intensity = 1.7f; l.shadows = LightShadows.None;
            World.Add(p, 0.6f);
        }

        static Vector3 P(Vector3 c, float deg, float rad) => c + new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad), 0, Mathf.Cos(deg * Mathf.Deg2Rad)) * rad;
        static bool NearRoom(float deg) => Mathf.Abs(Mathf.DeltaAngle(deg, 0f)) < 26f || Mathf.Abs(Mathf.DeltaAngle(deg, 180f)) < 26f;

        static void DecorTemple(Transform root, Vector3 c, KS.Rng r, Color moon)
        {
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f + 11f;
                if (NearRoom(a)) continue;
                Props.Pillar(root, P(c, a, RingR + 4f), r, r.Range(5f, 7f), r.Next() < 0.35f);
            }
            var crystal = Mat.Lit(moon, 0.2f, 0.9f, moon * 1.4f);
            foreach (var a in new[] { 60f, 120f, 240f, 300f })
            {
                var p = P(c, a, RingR + 7f);
                for (int k = 0; k < 5; k++)
                {
                    float h = r.Range(1f, 2.8f);
                    KS.Part(root, MeshGen.Prism(0.5f, 0.5f, h), crystal, p + new Vector3(r.Range(-1f, 1f), h * 0.4f, r.Range(-1f, 1f)), Vector3.one, new Vector3(r.Range(-20f, 20f), r.Range(0f, 360f), r.Range(-20f, 20f)), shadows: false);
                }
            }
            for (int i = 0; i < 34; i++)
            {
                float a = i * (360f / 34f) + r.Range(-4f, 4f);
                Props.Tree(root, P(c, a, RingR + 14f + r.Range(0f, 6f)), r, r.Next() < 0.5f, KS.Hex("3f6d5a"));
            }
            Fx.Loop(root, c + Vector3.up * 3f, new Color(moon.r, moon.g, moon.b, 0.6f), 30, 0.12f, 0.08f, 6f, 0.05f, RingR, true);
        }

        static void DecorVillage(Transform root, Vector3 c, KS.Rng r)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f + 15f;
                if (NearRoom(a)) continue;
                var p = P(c, a, RingR + 4.5f);
                Props.Banner(root, p, a + 180f, i % 2 == 0 ? KS.Hex("c9302c") : KS.Hex("e2bd6a"));
                if (Props.Fit(i % 2 == 0 ? "Barrel" : "Crate", root, P(c, a + 6f, RingR + 3.5f), r.Range(0f, 360f), 1.1f) != null) World.Add(P(c, a + 6f, RingR + 3.5f), 0.6f);
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f + 18f;
                if (NearRoom(a)) continue;
                if (Props.Fit("House", root, P(c, a, RingR + 12f), a + 180f, 7f) == null) Props.Rock(root, P(c, a, RingR + 12f), r, 2.5f, false);
            }
            for (int i = 0; i < 30; i++) Props.Tree(root, P(c, i * 12f + r.Range(-4f, 4f), RingR + 20f + r.Range(0f, 6f)), r, false);
        }

        static void DecorSummit(Transform root, Vector3 c, KS.Rng r)
        {
            var snow = Mat.Lit(KS.Hex("eef4ff"), 0f, 0.35f);
            for (int i = 0; i < 26; i++)
            {
                var p = P(c, r.Range(0f, 360f), r.Range(RingR + 2f, RingR + 10f));
                KS.Part(root, KS.Sphere, snow, p + Vector3.up * 0.02f, new Vector3(r.Range(1.5f, 3.5f), 0.18f, r.Range(1.2f, 2.8f)), new Vector3(0, r.Range(0f, 360f), 0), shadows: false);
            }
            for (int i = 0; i < 20; i++)
            {
                float a = i * 18f + r.Range(-5f, 5f);
                if (!NearRoom(a)) Props.Rock(root, P(c, a, RingR + r.Range(6f, 9f)), r, r.Range(1.5f, 3f), false);
                Props.Rock(root, P(c, a + 9f, RingR + r.Range(16f, 20f)), r, r.Range(4f, 6f), false);
                Props.Tree(root, P(c, a + 4f, RingR + r.Range(22f, 28f)), r, true, KS.Hex("2f4f45"));
            }
            Fx.Loop(root, c + Vector3.up * 6f, new Color(1f, 1f, 1f, 0.75f), 60, 0.1f, 0.07f, 5f, 0.4f, RingR + 8f, true);
        }

        static void DecorThrone(Transform root, Vector3 c, KS.Rng r, Color purple)
        {
            // Dış sur halkası (kapı yönleri açık) + kuleler
            for (int i = 0; i < 12; i++)
            {
                float a0 = i * 30f, a1 = a0 + 30f;
                if (NearRoom(a0 + 15f)) continue;
                CastleKit.Wall(root, P(c, a0 + 2f, RingR + 8f), P(c, a1 - 2f, RingR + 8f), 6f, true);
                if (i % 3 == 0) CastleKit.Tower(root, P(c, a0, RingR + 8f), 10f, KS.Hex("4b1d6b"));
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                if (!NearRoom(a)) Props.Banner(root, P(c, a, RingR + 5f), a + 180f, KS.Hex("6b2fa0"));
            }
            Fx.Loop(root, c + Vector3.up * 2.5f, new Color(purple.r, purple.g, purple.b, 0.5f), 20, 0.15f, 0.1f, 5f, -0.05f, RingR, true);
        }
    }

    /// <summary>Bekleme odasının parmaklıklı kapısı: geri sayım bitince yere iner, engel kalkar.</summary>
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
}
