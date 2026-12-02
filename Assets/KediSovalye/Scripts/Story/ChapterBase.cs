using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    public struct Line
    {
        public string who, text;
        public Line(string who, string text) { this.who = who; this.text = text; }
    }

    public static class Speakers
    {
        // ---- Sahnedeki konuşmacıyı bulma (konuşma balonu + WC3 kamera)
        static readonly System.Collections.Generic.Dictionary<string, Transform> reg = new System.Collections.Generic.Dictionary<string, Transform>();
        /// <summary>Unit olmayan konuşmacılar (yaşlı, NPC) kendini kaydeder.</summary>
        public static void Register(string id, Transform t, float height = 0f) { if (t != null) { reg[id] = t; if (height > 0f) regH[id] = height; else regH.Remove(id); } }
        static readonly System.Collections.Generic.Dictionary<string, float> regH = new System.Collections.Generic.Dictionary<string, float>();

        /// <summary>Konuşan karakterin sahnedeki gövdesi (yoksa null → alt şerit). height: baş üstü yüksekliği.</summary>
        public static Transform Find(string id, out float height)
        {
            height = 2.1f;
            if (string.IsNullOrEmpty(id)) return null;
            var hero = Hero.I;
            if (hero != null && hero.unit != null && ((id == "hero" && !hero.isAldric) || (id == "aldric" && hero.isAldric)))
            { height = hero.isAldric ? 2.4f : 2.1f; return hero.transform; }
            if (id == "aldric")
            {
                var a = Object.FindObjectOfType<ArslanAI>();
                if (a != null && a.isActiveAndEnabled) { height = 2.4f; return a.transform; }
            }
            if (reg.TryGetValue(id, out var r) && r != null && r.gameObject.activeInHierarchy) { if (regH.TryGetValue(id, out var rh)) height = rh; return r; }
            string name = Name(id);
            if (string.IsNullOrEmpty(name)) return null;
            Transform best = null; float bd = float.MaxValue;
            var near = hero != null ? hero.transform.position : Vector3.zero;
            foreach (var u in Unit.All)
            {
                if (u == null || !u.gameObject.activeInHierarchy || u.displayName != name) continue;
                float d = (u.transform.position - near).sqrMagnitude;
                if (d < bd) { bd = d; best = u.transform; height = u.hpBarHeight + 0.2f; }
            }
            return best;
        }

        public static string Name(string id) => id switch
        {
            "hero" => "Sir Purrcival",
            "elder" => "Elder Moonwhisker",
            "king" => "King Gnawrath",
            "aldric" => "Aldric the Undying",
            "nyxmaw" => "Nyxmaw",
            "rat" => "Gnawling",
            "gnasher" => "Captain Gnasher",
            "guardian" => "Corrupted Guardian",
            "shadewing" => "Shadewing",
            "watcher" => "???",
            "bromgar" => "Bromgar, Badger King",
            _ => ""
        };

        public static Color Color(string id) => id switch
        {
            "hero" => KS.Hex("ffe2b8"),
            "elder" => KS.Hex("b8e6a0"),
            "king" => KS.Hex("d59cff"),
            "aldric" => KS.Hex("8fe9ff"),
            "nyxmaw" => KS.Hex("c08aff"),
            "rat" => KS.Hex("ff9a8a"),
            "gnasher" => KS.Hex("ff7a5a"),
            "guardian" => KS.Hex("c79bff"),
            "shadewing" => KS.Hex("9b8bff"),
            "watcher" => KS.Hex("59a6ff"),
            _ => KS.Hex("e2bd6a")
        };
    }

    /// <summary>Her bölüm bunu genişletir: Build() dünyayı kurar, Run() hikâyeyi oynatır.</summary>
    public abstract class ChapterBase : MonoBehaviour
    {
        public abstract string Title { get; }
        public abstract string Subtitle { get; }
        public abstract string Music { get; }
        public virtual string Ambience => "village";
        public virtual string Sky => "day";              // day / dusk / night / dark (paket gökyüzü)     // Resources/Audio/amb_{ad}
        public virtual string Footsteps => "step_grass"; // step_grass / step_rock / step_wood
        public Vector3 heroSpawn;
        public float heroYaw;
        public string objective = "";
        public float size = 70;
        protected KS.Rng rng;
        protected Hero hero => Hero.I;

        public abstract void Build();
        public abstract IEnumerator Run();

        public void Init(int seed) { rng = new KS.Rng(seed); }

        // ---------------------------------------------------------------- Yardımcılar
        /// <summary>
        /// Sinematik konuşma: bantlar kayarak gelir, kamera konuşulan noktanın (ör. boss) etrafında yavaşça döner,
        /// diyalog biter, kamera kahramana döner. Oyun içi ani diyalog yerine boss girişlerinde kullanılır.
        /// </summary>
        /// <summary>Boss giriş sahneleri: birimi yavaşça bir yöne döndürür.</summary>
        protected IEnumerator TurnUnit(Unit u, Vector3 dir, float dur)
        {
            if (u == null) yield break;
            dir.y = 0; if (dir.sqrMagnitude < 0.001f) yield break;
            var from = u.transform.rotation; var to = Quaternion.LookRotation(dir.normalized);
            for (float k = 0; k < 1f && u != null; k += Time.deltaTime / dur) { u.transform.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, k)); yield return null; }
            if (u != null) u.transform.rotation = to;
        }

        /// <summary>Kanatlı boss gökten kanat çırparak iner (Rig.airY yüksekten sıfıra), iniş tozu ve sarsıntı.</summary>
        protected IEnumerator SkyLanding(Unit u, float alt, float dur, int beats)
        {
            if (u == null || u.rig == null || u.rig.model == null) yield break;
            var w = u.GetComponent<WingSpread>() ?? u.gameObject.AddComponent<WingSpread>();
            u.rig.airY = alt;
            yield return w.Fly(u.rig.model, Vector3.up * alt, Vector3.zero, dur, beats, true, false);
            w.forceFly = false;
            Fx.Shockwave(u.Pos, new Color(0.7f, 0.6f, 0.9f), 9f, 0.6f);
            Fx.Burst(u.Pos + Vector3.up * 0.3f, new Color(0.55f, 0.5f, 0.55f, 0.8f), 40, 6f, 0.8f, 1.2f, -0.2f, false, 2f);
            AudioFX.Play("slam", 1f, 0);
            CameraRig.I.Shake(0.6f, 0.7f);
        }

        protected IEnumerator CinematicSay(Vector3 focus, float dist, params Line[] lines)
        {
            GameManager.I.Cutscene(true);
            CameraRig.I.Orbit(focus + Vector3.up * 1.6f, dist);
            yield return new WaitForSeconds(0.7f);
            yield return Say(lines);
            CameraRig.I.EndOrbit();
            GameManager.I.Cutscene(false);
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>
        /// İki noktayı (iki karakter) birlikte yandan çeken sinematik açı: aralarındaki mesafeye göre geri çekilir,
        /// engelsiz ve kameraya yakın taraftan bakar, yavaşça yaklaşır. Kadraj koruması (FrameSubjects) ayrıca devrede.
        /// </summary>
        protected void ShotTwo(Vector3 a, Vector3 b, float height = 1f, float dur = 6f, float lift = 0.35f)
        {
            var mid = (a + b) / 2f + Vector3.up * height;
            var ab = (b - a).Flat(); float sep = ab.magnitude;
            var dir = sep > 0.01f ? ab / sep : Vector3.forward;
            var side = Vector3.Cross(Vector3.up, dir);
            bool blockedA = World.Blocked(mid + side * 5f, 1f), blockedB = World.Blocked(mid - side * 5f, 1f);
            if (blockedA && !blockedB) side = -side;
            else if (!blockedB && Vector3.Dot(side, CameraRig.I.transform.position - mid) < 0) side = -side;   // kameranın bulunduğu taraf
            float dist = Mathf.Max(4.5f, sep * 0.9f + 3.5f);
            var from = mid + side * dist + Vector3.up * dist * lift;
            var to = from + (mid - from).normalized * Mathf.Min(1.2f, dist * 0.15f);
            CameraRig.I.Shot(from, to, mid, dur);
        }

        protected IEnumerator Say(params Line[] lines)
        {
            bool done = false;
            UI.I.Dialogue(lines, () => done = true);
            while (!done) yield return null;
            // Ara sahne dışında açılan sinematik kamera (CineSay) diyalog bitince oyuna döner
            if (GameManager.I.state != GameManager.State.Cutscene && CameraRig.I.InOrbit && hero != null) { CameraRig.I.EndOrbit(); CameraRig.I.target = hero.transform; }
        }

        protected void Objective(string text)
        {
            objective = text;
            UI.I.SetObjective(text);
        }

        protected List<EnemyAI> Group(params (Models.RatKind kind, Vector3 pos)[] list)
        {
            var g = new List<EnemyAI>();
            foreach (var e in list) g.Add(EnemyAI.Spawn(e.kind, e.pos, 180 + rng.Range(-40, 40), transform));
            return g;
        }

        /// <summary>
        /// WC3 tarzı fare kampı: yakın dövüşçüler (asker/iri) önde sıra, sapancı ve büyücüler arkada; hepsi aynı yöne
        /// (faceTo, genelde oyuncunun geleceği yön) bakar. props: arkalarına kamp ateşi, çadırlar, sancak kurulur.
        /// </summary>
        protected List<EnemyAI> Camp(Vector3 center, Vector3 faceTo, bool props, params Models.RatKind[] kinds)
        {
            var fwd = (faceTo - center).Flat();
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.back;
            fwd.Normalize();
            var right = Vector3.Cross(Vector3.up, fwd);
            float yaw = Quaternion.LookRotation(fwd).eulerAngles.y;
            if (props) RatCamp.Build(transform, center - fwd * 2.6f, yaw);
            var front = new List<Models.RatKind>(); var back = new List<Models.RatKind>();
            foreach (var k in kinds)
                if (k == Models.RatKind.Sapanci || k == Models.RatKind.Buyucu || k == Models.RatKind.Okcu) back.Add(k); else front.Add(k);
            // İri fare ön sıranın ortasında
            front.Sort((a, b) => (a == Models.RatKind.Iri || a == Models.RatKind.Kalkan ? 0 : 1).CompareTo(b == Models.RatKind.Iri || b == Models.RatKind.Kalkan ? 0 : 1));   // iri/kalkanlı ortada önde
            var g = new List<EnemyAI>();
            void Row(List<Models.RatKind> row, float depth, float spacing)
            {
                for (int i = 0; i < row.Count; i++)
                {
                    int slot = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2);   // 0, -1, 1, -2, 2: ortadan dışa
                    float x = slot * spacing + (row.Count % 2 == 0 ? spacing * 0.5f : 0f);
                    var p = World.Resolve(center + fwd * depth + right * x, 0.45f);
                    g.Add(EnemyAI.Spawn(row[i], p, yaw + rng.Range(-6f, 6f), transform));
                }
            }
            Row(front, 0.9f, 1.5f);
            Row(back, -0.9f, 1.8f);
            foreach (var e in g) e.home = e.unit.Pos;
            return g;
        }

        protected static bool AllDead(List<EnemyAI> g)
        {
            foreach (var e in g) if (e != null && !e.unit.Dead) return false;
            return true;
        }

        protected static int AliveCount(List<EnemyAI> g)
        {
            int n = 0;
            foreach (var e in g) if (e != null && !e.unit.Dead) n++;
            return n;
        }

        protected IEnumerator WaitReach(Vector3 p, float r, bool beacon = true)
        {
            GameObject b = beacon ? Beacon(p) : null;
            guideTarget = p; guideEnemies = null;
            while (hero == null || KS.FlatDist(hero.unit.Pos, p) > r) yield return null;
            guideTarget = null;
            if (b) Destroy(b);
        }

        /// <summary>
        /// İşaretli rota: noktalar sırayla gösterilir ama oyuncu ilerideki bir noktaya kestirmeden ulaşırsa öncekiler sayılır
        /// (ok, atlanmış bir noktaya geri götürmesin). Son noktaya varınca biter.
        /// </summary>
        protected IEnumerator WaitReachPath(Vector3[] pts, float r)
        {
            int next = 0;
            while (next < pts.Length)
            {
                GameObject b = Beacon(pts[next]);
                guideTarget = pts[next]; guideEnemies = null;
                int cur = next;
                while (next == cur)
                {
                    if (hero != null)
                        for (int i = pts.Length - 1; i >= cur; i--)
                            if (KS.FlatDist(hero.unit.Pos, pts[i]) <= r) { next = i + 1; break; }
                    yield return null;
                }
                if (b) Destroy(b);
            }
            guideTarget = null;
        }

        // ---------------------------------------------------------------- Görev yönlendirici
        // Kahramanın etrafında, görevin hedefine dönen altın ok. Hedef: gidilecek nokta / alınacak eşya / en yakın kalan düşman.
        protected Vector3? guideTarget;
        public void SetGuide(Vector3? p) => guideTarget = p;
        protected List<EnemyAI> guideEnemies;
        public Vector3? GuideTarget => guideTarget;   // Otomatik test botu için
        /// <summary>Geliştirici/test botu: bölümün o anki bulmacasını çözülmüş say.</summary>
        public virtual void DevSkipPuzzle() { }
        Transform guideArrow;
        Material guideMat;

        void LateUpdate()
        {
            if (hero == null || hero.unit == null || hero.unit.Dead || !GameManager.CanControl) { SetArrow(false); return; }
            Vector3? t = guideTarget;
            float hideNear = 5f;
            if (t == null && guideEnemies != null)
            {
                // Düşman temizleme: yakında (12 m) düşman yoksa en yakın kalanı göster
                EnemyAI best = null; float bd = float.MaxValue;
                foreach (var e in guideEnemies)
                {
                    if (e == null || e.unit.Dead) continue;
                    float d = KS.FlatDist(e.unit.Pos, hero.unit.Pos);
                    if (d < bd) { bd = d; best = e; }
                }
                if (best != null) { t = best.unit.Pos; hideNear = 12f; }
            }
            if (t == null) { SetArrow(false); return; }
            var to = (t.Value - hero.unit.Pos).Flat();
            if (to.magnitude < hideNear) { SetArrow(false); return; }
            if (guideArrow == null) BuildArrow();
            SetArrow(true);
            var dir = to.normalized;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
            guideArrow.position = hero.unit.Pos + dir * (2.1f + pulse * 0.3f) + Vector3.up * 0.08f;
            guideArrow.rotation = Quaternion.LookRotation(dir);
            Mat.SetFxColor(guideMat, new Color(1f, 0.86f, 0.42f, 0.75f + 0.25f * pulse));
        }

        void SetArrow(bool on) { if (guideArrow != null && guideArrow.gameObject.activeSelf != on) guideArrow.gameObject.SetActive(on); }

        void BuildArrow()
        {
            // WoW tarzı yön işareti: iki kat çift ok (chevron), koyu kehribar kenar + parlak altın iç; düz bej üçgen kâğıt gibi duruyordu
            Mesh Chevrons(float grow)
            {
                var v = new System.Collections.Generic.List<Vector3>(); var tri = new System.Collections.Generic.List<int>();
                foreach (float z0 in new[] { 0f, 0.42f })
                {
                    float w = 0.42f + grow, th = 0.16f + grow * 0.8f, z = z0 - grow * 0.3f;
                    int b0 = v.Count;
                    v.Add(new Vector3(-w, 0, z)); v.Add(new Vector3(0, 0, z + 0.38f + grow)); v.Add(new Vector3(w, 0, z));
                    v.Add(new Vector3(w, 0, z - th)); v.Add(new Vector3(0, 0, z + 0.38f - th * 1.3f)); v.Add(new Vector3(-w, 0, z - th));
                    int[] q = { 0, 1, 4, 0, 4, 5, 1, 2, 3, 1, 3, 4 };
                    foreach (var i in q) tri.Add(b0 + i);
                    for (int i = 0; i < q.Length; i += 3) { tri.Add(b0 + q[i]); tri.Add(b0 + q[i + 2]); tri.Add(b0 + q[i + 1]); }
                }
                var m = new Mesh { name = "yonOku" }; m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
                return m;
            }
            var go = new GameObject("GorevOku");
            go.transform.SetParent(transform, false);
            var rim = KS.Part(go.transform, Chevrons(0.07f), Mat.FxAlpha(new Color(0.3f, 0.15f, 0.02f, 0.45f)), new Vector3(0, -0.005f, 0), Vector3.one, shadows: false);
            guideMat = new Material(Mat.FxAdd(Pal.UIGold));
            KS.Part(go.transform, Chevrons(0f), guideMat, Vector3.zero, Vector3.one, shadows: false);
            go.transform.localScale = Vector3.one * 0.95f;
            guideArrow = go.transform;
        }

        /// <summary>Hedef noktasını gösteren altın ışık sütunu.</summary>
        protected GameObject Beacon(Vector3 p)
        {
            var go = new GameObject("hedef");
            go.transform.SetParent(transform, false);
            go.transform.position = p;
            KS.Part(go.transform, MeshGen.Ring(0.85f, 1f), Mat.FxAdd(Pal.UIGold * 0.8f), new Vector3(0, 0.05f, 0), Vector3.one * 1.6f, shadows: false);
            var col = KS.Part(go.transform, KS.Cylinder, Mat.FxAdd(Pal.UIGold * 0.35f, Tex.SoftDot()), new Vector3(0, 4f, 0), new Vector3(1.2f, 4f, 1.2f), shadows: false);
            Fx.Loop(go.transform, new Vector3(0, 0.3f, 0), Pal.UIGold, 10, 1.2f, 0.25f, 1.5f, -0.6f, 0.8f, true);
            go.AddComponent<MinimapBeacon>();
            return go;
        }

        protected IEnumerator Fight(List<EnemyAI> g, string label)
        {
            int total = g.Count;
            guideTarget = null; guideEnemies = g;
            var farT = new Dictionary<EnemyAI, float>();
            while (!AllDead(g))
            {
                UI.I.SetObjective($"{label} ({total - AliveCount(g)}/{total})");
                // Ulaşılamayan düşman (ağaç sırasının ardı, engel arası) görevi kilitlemesin: 20 sn uzak kalırsa kahramanın yakınında belirir
                if (hero != null && !hero.unit.Dead)
                    foreach (var e in g)
                    {
                        if (e == null || e.unit.Dead) continue;
                        bool far = KS.FlatDist(e.unit.Pos, hero.unit.Pos) > 15f;
                        farT[e] = far ? (farT.TryGetValue(e, out var ft) ? ft : 0f) + 0.2f : 0f;
                        if (farT[e] > 20f)
                        {
                            farT[e] = 0f;
                            var p = World.Resolve(hero.unit.Pos + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * 6f, e.unit.radius);
                            Fx.Burst(e.unit.Pos + Vector3.up * 0.5f, new Color(0.3f, 0.3f, 0.35f, 0.8f), 14, 2f, 0.4f, 0.6f, -0.2f, false, 0.4f);
                            e.transform.position = p;
                            Fx.Burst(p + Vector3.up * 0.5f, new Color(0.3f, 0.3f, 0.35f, 0.8f), 14, 2f, 0.4f, 0.6f, -0.2f, false, 0.4f);
                            e.Alert();
                        }
                    }
                yield return new WaitForSeconds(0.2f);
            }
            guideEnemies = null;
            UI.I.SetObjective($"{Loc.T(label)} ({total}/{total}) ✓");
        }


        // ------------------------------------------------------------------ Boss arenası
        /// <summary>Arena yüklendiyse merkezi (dünya); yoksa null ve bölüm eski düzenle devam eder.</summary>
        protected Vector3? arena;
        Rect? savedBounds;

        /// <summary>
        /// Tripo arena modelini ana haritadan uzakta kurar, zemin yüksekliğini ışın atarak bulur,
        /// ekranı karartıp kahramanı (ve yakındaki dostları) arenaya taşır.
        /// </summary>
        public const float ArenaGrow = 1.3f;
        protected IEnumerator EnterArena(string prop, string backdrop, Color lightColor, float scale = 60f, float ringR = 21f, bool stayDark = false, Vector3? at = null, Line[] walkIn = null)
        {
            // Kullanıcı (2.12 gece): ekran birden kararıp ışınlanma olmasın → walkIn verilirse kararma yok: kahraman haritada
            // yürümeye başlar, kamera arenanın girişine geçer, kahraman kenardan içeri yürürken hikâyeyi bağlayan kısa konuşma.
            bool walk = walkIn != null && !stayDark;
            var origin = at ?? new Vector3(600f, 0, 0);
            // Kullanıcı (2.12 akşam): boss arenaları kenarlara doğru daha geniş olsun → model ve halka birlikte büyür
            scale *= ArenaGrow; ringR *= ArenaGrow;
            // "VillageSquare": koddan kurulan köy meydanı (Tripo VillageGate sadece tabansız çit halkasıydı)
            // "MoonTemple": koddan Ay Tapınağı avlusu (Tripo TempleArena büyütülünce zemin kabartmaları devleşiyordu)
            bool temple = prop == "MoonTemple";
            bool summit = prop == "MountainSummit";
            bool cave = prop == "DragonCave";
            bool square = prop == "VillageSquare" || temple || summit || cave;
            var go = prop == "VillageSquare" ? LevelBuilder.VillageSquareArena(transform, origin, ringR, 311)
                   : temple ? LevelBuilder.MoonTempleArena(transform, origin, ringR, 412)
                   : summit ? LevelBuilder.MountainSummitArena(transform, origin, ringR, 518)
                   : cave ? CaveArena.Build(transform, origin, ringR, 733)
                   : Props.Decor(prop, transform, origin, prop == "MountainArena" ? 180f : 0f, scale);   // dağ: yüksek kayalar kuzeyde kalsın (kamerayı kapatmasın)
            if (go == null) { arena = null; yield break; }
            // Göksel Ejder Mabedi (kullanıcının Meshy modeli): yürünen yuvarlak platform modelin merkezinden biraz kaymış → ortala
            if (prop == "DragonSanctum") go.transform.position -= go.transform.rotation * new Vector3(0f, 0f, 0.093f) * scale;
            if (walk)
            {
                GameManager.I.Cutscene(true);
                hero.scriptedDir = hero.transform.forward.Flat().normalized;
                yield return new WaitForSeconds(1.4f);
            }
            else yield return UI.I.FadeTo(1f, 0.45f, Color.black);
            // Zemin yüksekliği: merkezin etrafına yukarıdan ışın at, ortanca değeri al
            var cols = new List<MeshCollider>();
            if (!square) foreach (var mf in go.GetComponentsInChildren<MeshFilter>())   // koddan meydan zaten y=0'da
                if (mf.sharedMesh != null) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols.Add(mc); }
            Physics.SyncTransforms();
            var hs = new List<float>();
            for (int i = 0; i < 9; i++)
            {
                var o = origin + (i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 45f, 0) * Vector3.forward * scale * 0.12f);
                if (Physics.Raycast(o + Vector3.up * scale, Vector3.down, out var hit, scale * 2f)) hs.Add(hit.point.y);
            }
            if (hs.Count > 0) { hs.Sort(); go.transform.position += Vector3.down * hs[hs.Count / 2]; }
            // Duvar/çit yarıçapını ölç: merkezden 24 yöne bel hizasında ışın. Elle verilen halka görünen çitten genişse
            // kahraman çitin dışına çıkıp boss'tan ayrı düşüyordu (Gnasher arenası). Halka duvarın biraz içine çekilir.
            if (cols.Count > 0)
            {
                Physics.SyncTransforms();
                var wall = new List<float>();
                for (int i = 0; i < 24; i++)
                {
                    var dir = Quaternion.Euler(0, i * 15f, 0) * Vector3.forward;
                    var o = origin + Vector3.up * 1.0f + dir * 2.5f;
                    // İlk dik yüzey (normali yatay) duvardır; engebeli zemin/kaya tümsekleri (normali yukarı) sayılmaz
                    var hitsAll = Physics.RaycastAll(o, dir, ringR * 2f);
                    System.Array.Sort(hitsAll, (x, y) => x.distance.CompareTo(y.distance));
                    foreach (var wh in hitsAll) if (Mathf.Abs(wh.normal.y) < 0.5f) { wall.Add(wh.distance + 2.5f); break; }
                }
                if (wall.Count >= 10)
                {
                    wall.Sort();
                    float wr = wall[wall.Count / 3];   // alt üçte bir: kapı boşlukları/uzak parçalar yarıçapı büyütmesin
                    if (wr < ringR * 0.5f) Debug.Log($"[Arena] {prop}: ölçüm güvenilmez ({wr:0.0} m), halka {ringR:0.0} m kaldı");
                    else if (wr - 1.0f < ringR - 1.5f) { Debug.Log($"[Arena] {prop}: halka {ringR:0.0} → {wr - 1f:0.0} m (ölçülen duvar {wr:0.0})"); ringR = Mathf.Max(6f, wr - 1.0f); }
                    else Debug.Log($"[Arena] {prop}: halka {ringR:0.0} m, ölçülen duvar {wr:0.0} m");
                }
            }
            foreach (var c in cols) Destroy(c);
            // Zemin: arena modellerinin çoğunda taban yok (sadece çit/kule). Dokulu zemin + çim çite kadar, ötesi ufka uzanan düz zemin
            var th = LevelBuilder.Current;
            // Tabansız arenada (ör. çit halkası) asıl zemin; tabanlıda modelin biraz altında: kabartma arası boşluklardan düz renk değil doku görünür
            if (!square)
            {
                // Tripo arenası: dışı arenanın malzemesiyle (mermer/kale taşı/kaya/lav/çim) ufka kadar döşenir
                float gy = hs.Count < 3 ? 0f : -0.35f;
                bool covers = LevelBuilder.ArenaOuter(transform, origin + Vector3.up * (gy - 0.03f), prop, scale * 7f);
                if (!covers) LevelBuilder.ArenaGround(transform, origin + Vector3.up * gy, scale * 1.05f, 515);
            }
            else LevelBuilder.ArenaGround(transform, origin, (ringR + 30f) * 2f, 515, ringR + 1.5f);
            if (square && th != null) KS.Part(transform, MeshGen.Ground(scale * 6f, scale * 6f, 2), Mat.Lit(Color.Lerp(th.grassA, Color.black, 0.35f), 0, 0.05f), origin + new Vector3(0, -0.6f, 0), Vector3.one, shadows: false, name: "ArenaDisZemin");   // dokulu zeminin altında kalsın
            // Sınır halkası, ışıklar, arka plan
            for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2; World.Add(origin + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * ringR, 1.2f); }
            foreach (var p0 in new[] { new Vector3(-12, 0, 0), new Vector3(12, 0, 0), new Vector3(0, 0, 14), new Vector3(0, 0, -12) })
            {
                var l = new GameObject("arenaIsigi").AddComponent<Light>(); l.transform.SetParent(transform, false); var p = p0 * ArenaGrow; l.transform.position = origin + p + Vector3.up * 3;
                l.type = LightType.Point; l.color = lightColor; l.range = 18f * ArenaGrow; l.intensity = prop == "ThroneArena" ? 0.85f : 1.8f; l.shadows = LightShadows.None;   // taht salonunun açık mermeri 1.8'de soluk lavantaya dönüyordu
            }
            var bd = KS.Node("ArenaArkaPlan", transform, origin);
            LevelBuilder.Backdrop(bd, backdrop, 70f, 45f);
            // Kahraman ve yakındaki dostlar arenanın güneyine
            var start = origin + new Vector3(0, 0, walk ? -(ringR - 1.3f) : -ringR * 0.6f);
            Solidify.Run(go.transform, start);
            // Hareket sınırı arenaya taşınır (yoksa kahraman yürüyünce köy haritasının sınırına geri kıstırılıyordu)
            savedBounds = World.Bounds;
            World.Bounds = new Rect(origin.x - ringR - 2f, origin.z - ringR - 2f, (ringR + 2f) * 2f, (ringR + 2f) * 2f);
            World.ArenaCenter = origin; World.ArenaRadius = ringR - 1.0f;   // engel halkasının iç kenarı
            var from = hero.unit.Pos;
            foreach (var u in Unit.InRadius(from, 25f, Team.Player))
                u.transform.position = start + (u.Pos - from).normalized * (u == hero.unit ? 0 : 2f);
            hero.transform.rotation = Quaternion.identity;
            CameraRig.I.SnapTo(hero.transform.position);
            arena = origin;
            if (walk)
            {
                // Kenardan içeri yürüyüş: kamera yandan-arkadan arenanın ortasına bakar; kahraman halkanın %60'ında durur
                hero.scriptedDir = Vector3.forward;
                CameraRig.I.Shot(start + new Vector3(-7f, 6f, -10f), start + new Vector3(-6f, 5f, 3f), origin + Vector3.up * 1.5f, 5.5f);
                var stopZ = origin.z - ringR * 0.6f;
                StartCoroutine(StopWalkAt(stopZ));
                yield return Say(walkIn);
                while (hero.scriptedDir.sqrMagnitude > 0.01f) yield return null;
                CameraRig.I.EndOrbit(); CameraRig.I.SnapTo(hero.transform.position);
                GameManager.I.Cutscene(false);
                yield break;
            }
            yield return new WaitForSeconds(0.2f);
            if (!stayDark) yield return UI.I.FadeTo(0f, 0.6f, Color.black);
        }

        IEnumerator StopWalkAt(float z)
        {
            float t = 0;
            while (hero.scriptedDir.sqrMagnitude > 0.01f && hero.unit.Pos.z < z && t < 8f) { t += Time.deltaTime; yield return null; }
            hero.scriptedDir = Vector3.zero;
        }

        /// <summary>Arena içindeki konum (arena yoksa verilen yedek konum).</summary>
        protected Vector3 AP(Vector3 arenaLocal, Vector3 fallback) => arena.HasValue ? arena.Value + arenaLocal : fallback;

        protected IEnumerator LeaveArena(Vector3 back)
        {
            if (!arena.HasValue) yield break;
            yield return UI.I.FadeTo(1f, 0.45f, Color.black);
            if (savedBounds.HasValue) { World.Bounds = savedBounds.Value; savedBounds = null; }
            World.ArenaCenter = null;
            foreach (var u in Unit.InRadius(hero.unit.Pos, 30f, Team.Player))
                u.transform.position = back + (u == hero.unit ? Vector3.zero : new Vector3(1.5f, 0, -1.5f));
            CameraRig.I.SnapTo(hero.transform.position);
            arena = null;
            yield return new WaitForSeconds(0.2f);
            yield return UI.I.FadeTo(0f, 0.6f, Color.black);
        }

        // ------------------------------------------------------------------ Bölüm çıkışı: eşya yerleştir, yol açılsın
        public enum ExitStyle { Doors, Portal, Crumble, Bridge }

        /// <summary>
        /// Bölüm sonu bulmacası: yerde parlayan bir eşya belirir, kahraman alır, kaidesine yerleştirir,
        /// yol bölüme özgü bir şekilde açılır (kapı / portal / çöken duvar / yükselen köprü) ve kahraman içinden geçer.
        /// </summary>
        protected IEnumerator PlaceItemExit(Vector3 center, ExitStyle style, string itemName, string socketLabel, Color color, string openLine)
        {
            if (hero == null) yield break;
            // Her şey "center" çevresinde kurulur (harita/arena içinde kalsın); yön: kahramandan merkeze
            var fwd = (center - hero.unit.Pos).Flat();
            fwd = fwd.sqrMagnitude > 1f ? fwd.normalized : hero.transform.forward.Flat().normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            var right = Vector3.Cross(Vector3.up, fwd);
            var itemPos = center - fwd * 3.5f + right * 1.8f;
            // Boss sandığının yanına düşerse sandık engeli eşyayı alınamaz yapıyordu: sandıktan uzaklaştır
            if (BossChest.Last != null && KS.FlatDist(BossChest.Last.transform.position, itemPos) < 3f) itemPos = center - fwd * 3.5f - right * 1.8f;
            itemPos = World.Resolve(itemPos, 1.2f);
            var socketPos = World.Resolve(center, 0.8f);
            var gatePos = center + fwd * 5f;
            var root = KS.Node("Cikis_" + style, transform, gatePos);
            root.rotation = Quaternion.LookRotation(fwd);
            var stone = Mat.Lit(Color.white, 0, 0.25f, default, Tex.Stone(77, KS.Hex("5a5660"), KS.Hex("8c8794"), 4));
            var glow = Mat.Lit(color, 0.2f, 0.9f, color * 2.2f);

            // ---- Çıkış yapısı (kapalı hali)
            var parts = new List<Transform>();
            PawhavenGate.Extra gateExtra = null;
            switch (style)
            {
                case ExitStyle.Doors:
                    parts.AddRange(PawhavenGate.Build(root, out gateExtra));
                    break;
                case ExitStyle.Portal:
                    KS.Part(root, KS.Cylinder, stone, new Vector3(0, 0.15f, 0), new Vector3(5f, 0.15f, 5f));
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 2;
                        KS.Part(root, KS.Cube, stone, new Vector3(Mathf.Cos(a) * 2.6f, 1.2f, Mathf.Sin(a) * 2.6f), new Vector3(0.5f, 2.4f, 0.5f));
                    }
                    break;
                case ExitStyle.Crumble:
                    var rock = Mat.Lit(Color.white, 0, 0.2f, default, Tex.Stone(31, KS.Hex("6a625a"), KS.Hex("9a9088"), 5));
                    for (int x = -3; x <= 3; x++)
                        for (int y = 0; y < 3; y++)
                        {
                            var p = KS.Part(root, KS.Sphere, rock, new Vector3(x * 0.95f + Random.Range(-0.2f, 0.2f), 0.6f + y * 1.1f, Random.Range(-0.3f, 0.3f)),
                                Vector3.one * Random.Range(1.2f, 1.6f)).transform;
                            parts.Add(p);
                        }
                    break;
                case ExitStyle.Bridge:
                    // Mor ışıltılı yarık (yumuşak kenarlı karanlık + mor hale); taşlar sonradan yükselecek. Eski: düz siyah küp
                    {
                        var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                        KS.Part(root, quad, Mat.FxAdd(new Color(0.5f, 0.15f, 0.95f, 0.55f), Tex.SoftDot()), new Vector3(0, 0.02f, 2f), new Vector3(12f, 8f, 1f), new Vector3(90, 0, 0), false);
                        KS.Part(root, quad, Mat.FxAlpha(new Color(0.02f, 0f, 0.05f, 0.95f), Tex.SoftDot()), new Vector3(0, 0.03f, 2f), new Vector3(10f, 6.2f, 1f), new Vector3(90, 0, 0), false);
                        KS.Part(root, quad, Mat.FxAlpha(new Color(0.01f, 0f, 0.03f, 0.9f), Tex.SoftDot()), new Vector3(0, 0.035f, 2f), new Vector3(7.5f, 4.4f, 1f), new Vector3(90, 0, 0), false);
                        var lv = new GameObject("yarikIsigi").AddComponent<Light>(); lv.transform.SetParent(root, false); lv.transform.localPosition = new Vector3(0, 0.6f, 2f);
                        lv.type = LightType.Point; lv.color = new Color(0.6f, 0.25f, 1f); lv.range = 7f; lv.intensity = 1.6f; lv.shadows = LightShadows.None;
                    }
                    Fx.Loop(root, new Vector3(0, -0.2f, 2f), new Color(0.6f, 0.2f, 1f, 0.5f), 12, 0.8f, 0.6f, 2f, -0.3f, 3f, true);
                    for (int i = 0; i < 6; i++)
                    {
                        var p = KS.Part(root, KS.Cube, stone, new Vector3(0, -3f, -0.4f + i * 0.95f), new Vector3(2.2f, 0.4f, 0.85f)).transform;
                        parts.Add(p);
                    }
                    break;
            }
            var block = World.AddLine(gatePos - root.right * 3f, gatePos + root.right * 3f, 1.1f);

            // ---- Kaide (yerleştirilecek yer)
            var socket = KS.Node("Kaide", transform, socketPos);
            switch (style)
            {
                case ExitStyle.Crumble:   // Eski mangal
                    KS.Part(socket, KS.Cylinder, Mat.Lit(KS.Hex("3a2a20"), 0.6f, 0.4f), new Vector3(0, 0.5f, 0), new Vector3(0.9f, 0.5f, 0.9f));
                    KS.Part(socket, MeshGen.Torus(0.55f, 0.08f), Mat.Lit(KS.Hex("2a2a2a"), 0.8f, 0.4f), new Vector3(0, 1.0f, 0), Vector3.one);
                    break;
                case ExitStyle.Bridge:    // Ay aynası: basamaklı kaide, altın silmeler, altın çerçeveli parlayan ay diski
                {
                    socket.rotation = Quaternion.LookRotation(-fwd);
                    var gold = Mat.Lit(Pal.Gold, 0.9f, 0.7f, KS.Hex("2a1800"));
                    KS.Part(socket, KS.Cylinder, stone, new Vector3(0, 0.12f, 0), new Vector3(1.7f, 0.12f, 1.7f));
                    KS.Part(socket, KS.Cylinder, stone, new Vector3(0, 0.34f, 0), new Vector3(1.25f, 0.1f, 1.25f));
                    KS.Part(socket, KS.Cylinder, stone, new Vector3(0, 0.85f, 0), new Vector3(0.75f, 0.45f, 0.75f));
                    KS.Part(socket, MeshGen.Torus(0.4f, 0.05f), gold, new Vector3(0, 1.32f, 0), Vector3.one);
                    KS.Part(socket, KS.Cylinder, gold, new Vector3(0, 1.55f, 0), new Vector3(0.12f, 0.22f, 0.12f));
                    KS.Part(socket, MeshGen.Torus(0.66f, 0.07f), gold, new Vector3(0, 2.25f, 0), Vector3.one, new Vector3(90, 0, 0));
                    KS.Part(socket, KS.Cylinder, Mat.Lit(KS.Hex("cfd8ff"), 0.9f, 0.95f, new Color(0.35f, 0.4f, 0.6f)), new Vector3(0, 2.25f, 0), new Vector3(1.22f, 0.025f, 1.22f), new Vector3(90, 0, 0));
                    KS.Part(socket, MeshGen.Torus(0.5f, 0.03f), Mat.Lit(color * 0.3f, 0, 0.6f, color * 1.4f), new Vector3(0, 2.25f, -0.03f), Vector3.one, new Vector3(90, 0, 0), false);
                    break;
                }
                default:                  // Rünlü kaide: basamaklı taş, altın silme, parlayan rün halkası
                {
                    var gold = Mat.Lit(Pal.Gold, 0.9f, 0.7f, KS.Hex("2a1800"));
                    KS.Part(socket, KS.Cylinder, stone, new Vector3(0, 0.12f, 0), new Vector3(1.6f, 0.12f, 1.6f));
                    KS.Part(socket, KS.Cylinder, stone, new Vector3(0, 0.62f, 0), new Vector3(0.95f, 0.5f, 0.95f));
                    KS.Part(socket, MeshGen.Torus(0.5f, 0.05f), gold, new Vector3(0, 1.12f, 0), Vector3.one);
                    KS.Part(socket, MeshGen.Torus(0.62f, 0.035f), Mat.Lit(color * 0.3f, 0, 0.6f, color * 1.6f), new Vector3(0, 0.26f, 0), Vector3.one, default, false);
                    break;
                }
            }

            // ---- Eşya: yerde parlıyor, alınır
            var item = KS.Node("Esya", transform, itemPos + Vector3.up * 1.1f);
            KS.Part(item, MeshGen.Prism(0.35f, 0.35f, 0.55f), glow, Vector3.zero, Vector3.one);
            item.gameObject.AddComponent<FloatSpin>();
            Fx.Loop(item, Vector3.zero, color, 14, 0.4f, 0.15f, 1f, -0.3f, 0.3f, true);
            bool taken = false, placed = false;
            Interactable takeIt = null;
            takeIt = Interactable.Add(item.gameObject, "Take the " + itemName, 2.4f, () =>
            {
                if (taken) return;
                taken = true; takeIt.available = false;   // Kaideye taşınınca tekrar "Al" yazmasın
                AudioFX.Play("coin", 0.8f);
                Fx.Burst(item.position, color, 20, 3f, 0.2f, 0.6f, -0.5f, true);
                item.gameObject.SetActive(false);
            });
            Objective("Take the " + itemName);
            var itemBeacon = Beacon(item.position);   // alınacak eşya: ışık sütunu + ok
            guideTarget = item.position; guideEnemies = null;
            while (!taken) yield return null;
            guideTarget = null;
            if (itemBeacon) Destroy(itemBeacon);
            var use = Interactable.Add(socket.gameObject, socketLabel, 2.6f, () => placed = true);
            Objective(socketLabel);
            yield return WaitReach(socketPos, 2.4f, true);
            placed = true;   // eşya elde, kaideye varınca kendiliğinden yerleşir (ayrıca dokunmak gerekmesin)
            use.available = false;

            // ---- Yerleştirme animasyonu
            GameManager.I.Cutscene(true);
            hero.unit.FaceInstant(socketPos - hero.unit.Pos);
            hero.unit.rig?.Play("interact", 0.8f);
            item.gameObject.SetActive(true);
            item.position = hero.unit.Pos + Vector3.up * 1.4f;
            var top = socketPos + Vector3.up * (style == ExitStyle.Bridge ? 2.1f : 1.5f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f) { item.position = Vector3.Lerp(hero.unit.Pos + Vector3.up * 1.4f, top, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.8f; yield return null; }
            item.position = top;
            AudioFX.Play("correct", 0.9f);
            Fx.Pillar(socketPos, color, 10f, 0.8f, 1.4f);
            Fx.Shockwave(socketPos, color, 4f, 0.5f);
            var cam = new GameObject("cikisKamera").transform; cam.position = Vector3.Lerp(socketPos, gatePos, 0.6f);
            CameraRig.I.target = cam;
            yield return new WaitForSeconds(0.6f);
            // Kaideden çıkışa uzanan ışık şeridi
            for (int i = 0; i < 10; i++)
            {
                Fx.Burst(Vector3.Lerp(top, gatePos + Vector3.up * 1.5f, i / 9f), color, 8, 1f, 0.3f, 0.6f, -0.2f, true, 0.1f);
                yield return new WaitForSeconds(0.05f);
            }

            // ---- Açılış (bölüme özgü)
            AudioFX.Play("gate", 1f, 0);
            CameraRig.I.Shake(0.25f, 1.2f);
            switch (style)
            {
                case ExitStyle.Doors:
                    yield return PawhavenGate.Open(root, parts, gateExtra);
                    break;
                case ExitStyle.Portal:
                    var ring = KS.Part(root, MeshGen.Torus(1.6f, 0.12f), glow, new Vector3(0, 1.9f, 0), Vector3.zero, new Vector3(90, 0, 0), shadows: false).transform;
                    var disc = KS.Part(root, KS.Cylinder, Mat.FxAdd(new Color(color.r, color.g, color.b, 0.55f)), new Vector3(0, 1.9f, 0), Vector3.zero, new Vector3(90, 0, 0), shadows: false).transform;
                    for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f)
                    {
                        float k = Mathf.SmoothStep(0, 1, t);
                        ring.localScale = Vector3.one * k; disc.localScale = new Vector3(3f, 0.02f, 3f) * k;
                        yield return null;
                    }
                    Fx.Loop(root, new Vector3(0, 1.9f, 0), color, 30, 1.5f, 0.2f, 1f, 0, 1.5f, true);
                    break;
                case ExitStyle.Crumble:
                    Fx.Loop(socket, new Vector3(0, 1.1f, 0), new Color(1f, 0.55f, 0.15f), 40, 1.6f, 0.35f, 0.8f, -1.2f, 0.4f, true);   // mangal yanar
                    yield return new WaitForSeconds(0.5f);
                    foreach (var p in parts)
                    {
                        Fx.Burst(p.position, new Color(0.6f, 0.55f, 0.5f, 0.8f), 10, 2f, 0.6f, 0.8f, 1f, false, 0.4f);
                        StartCoroutine(Sink(p, 1.2f + Random.Range(0, 0.6f)));
                        yield return new WaitForSeconds(0.06f);
                    }
                    yield return new WaitForSeconds(1.2f);
                    break;
                case ExitStyle.Bridge:
                    foreach (var p in parts)
                    {
                        var to = new Vector3(p.localPosition.x, 0.05f, p.localPosition.z);
                        var from = p.localPosition;
                        for (float t = 0; t < 1f; t += Time.deltaTime / 0.25f) { p.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t)); yield return null; }
                        Fx.Burst(p.position + Vector3.up * 0.2f, color, 8, 2f, 0.2f, 0.4f, 0, true);
                        AudioFX.Play("slam", 0.4f);
                    }
                    break;
            }
            foreach (var o in block) o.active = false;
            yield return Say(new Line("hero", openLine));
            Destroy(cam.gameObject);
            CameraRig.I.target = hero.transform;
            GameManager.I.Cutscene(false);
            Objective("Go through");
            yield return WaitReach(gatePos + fwd * (style == ExitStyle.Bridge ? 4f : 0.5f), 2f, true);
            if (style == ExitStyle.Portal) { Fx.Pillar(hero.unit.Pos, color, 14f, 1.2f, 1.5f); AudioFX.Play("magic", 0.8f); }
            yield return UI.I.FadeTo(1f, 0.6f, Color.black);
            yield return UI.I.FadeTo(0f, 0.3f, Color.black);
        }

        static IEnumerator Sink(Transform p, float dur)
        {
            var from = p.localPosition; var s0 = p.localScale;
            for (float t = 0; t < 1f && p != null; t += Time.deltaTime / dur)
            {
                p.localPosition = from + Vector3.down * t * 2.5f + new Vector3(Mathf.Sin(t * 40) * 0.05f, 0, 0);
                p.localScale = s0 * (1f - t * 0.6f);
                yield return null;
            }
            if (p != null) p.gameObject.SetActive(false);
        }

        /// <summary>
        /// Bölüm geçişi: bir sonraki bölümün boss'u kahramanın karşısında belirir, gövde gösterisi yapar, konuşur ve kaybolur.
        /// spawn: boss'u kuran fonksiyon (AI kapatılır, hasar almaz). action: rig hareketi (roar/slam/cast...).
        /// </summary>
        protected IEnumerator BossTeaser(System.Func<Vector3, Component> spawn, float dist, Color color, string action, params Line[] lines)
        {
            if (hero == null) yield break;
            GameManager.I.Cutscene(true);
            var fwd = hero.transform.forward.Flat().normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            var pos = World.Resolve(hero.unit.Pos + fwd * dist, 1.5f);
            yield return UI.I.FadeTo(0.6f, 0.3f, Color.black);
            var c = spawn(pos);
            var go = c.gameObject;
            foreach (var mb in go.GetComponents<MonoBehaviour>()) if (mb is EnemyAI) mb.enabled = false;
            var u = go.GetComponent<Unit>();
            if (u != null) { u.invulnerable = 999f; u.showHpBar = false; }
            go.transform.rotation = Quaternion.LookRotation((hero.unit.Pos - pos).Flat().normalized);
            var cam = new GameObject("teaserCam").transform; cam.position = Vector3.Lerp(hero.unit.Pos, pos, 0.65f);
            CameraRig.I.target = cam;
            yield return UI.I.FadeTo(0f, 0.5f, Color.black);
            if (u != null) Story.Entrance(u, color);
            var rig = go.GetComponentInChildren<Rig>();
            if (rig != null) rig.Play(action, 1.4f);
            CameraRig.I.Shake(0.4f, 0.8f);
            yield return new WaitForSeconds(1.2f);
            yield return Say(lines);
            // Kayboluş: duman ve ışık
            FleeingKing.SmokeBomb(go.transform.position);
            Fx.Pillar(go.transform.position, color, 14f, 1f, 1.5f);
            Destroy(go);
            Destroy(cam.gameObject, 0.1f);
            yield return new WaitForSeconds(0.8f);
            CameraRig.I.target = hero.transform;
            GameManager.I.Cutscene(false);
        }

        /// <summary>Warcraft tarzı sinematik replik: kamera konuşana yakın çekim yapar.</summary>
        protected IEnumerator CineSay(Transform focus, float height, float dist, params Line[] lines)
        {
            if (focus != null) CameraRig.I.Showcase(focus.position + Vector3.up * height, dist, 24f);
            yield return Say(lines);
        }

        protected void Complete() => GameManager.I.CompleteChapter();

        // ---------------------------------------------------------------- Bölüm sonu ara sahnesi
        /// <summary>Bölümün kapanış anlatımı (null = ara sahne yok, ör. finalin kendi sinematiği var).</summary>
        protected virtual Line[] OutroLines => null;

        /// <summary>
        /// Bölüm bitince: sinema bantları, kamera kahramanın etrafında yavaşça döner, altın ışık, kapanış anlatımı;
        /// kısa kararma ile sonuç ekranına geçilir (kamera dönmeye devam eder, sonuç paneli sahnenin üstünde).
        /// </summary>
        public IEnumerator Outro()
        {
            var lines = OutroLines;
            if (lines == null || hero == null || hero.unit == null || hero.unit.Dead) yield break;
            GameManager.I.Cutscene(true);
            yield return UI.I.FadeTo(1f, 0.6f, Color.black);
            hero.unit.FaceInstant(Vector3.back);
            CameraRig.I.Orbit(hero.unit.Pos + Vector3.up * 1.1f, 6.5f);
            yield return UI.I.FadeTo(0f, 0.9f, Color.black);
            Fx.Pillar(hero.unit.Pos, KS.Hex("ffd56b"), 12f, 1.2f, 2.5f);
            AudioFX.Play("levelup", 0.6f, 0);
            if (!(this is AldricChapter)) hero.unit.rig?.Play("cast", 1.2f);   // ara bölümde genç Aldric yerde yatıyor
            yield return new WaitForSeconds(1.4f);
            yield return Say(lines);
            yield return new WaitForSeconds(0.4f);
            GameManager.I.Cutscene(false);
        }
    }

    /// <summary>Minimap'te hedef noktası gösterir.</summary>
    public class MinimapBeacon : MonoBehaviour
    {
        void Start()
        {
            var m = new GameObject("mm");
            m.transform.SetParent(transform, false);
            m.transform.localPosition = new Vector3(0, 20f, 0);
            m.transform.localScale = Vector3.one * 2.4f;
            m.AddComponent<MeshFilter>().sharedMesh = MeshGen.Ring(0.5f, 1f, 16);
            var mr = m.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAlpha(Pal.UIGold);
            m.layer = KS.LayerMinimap;
        }
    }
}
