using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Arena botu (test): Purrcival.exe -arenabot [-arenaMatches N] [-arenaOut klasör] [-arenaSpeed 1.6]
    /// İki tarafı da yapay zekâ oynar (aynı beceri). Ölçer ve kaydeder:
    /// - kaçış testi: bekleme odasında 16 yöne yürü + zıpla; oda dışına çıkış = HATA
    /// - her tur: süre, kazanan, kalan can, kaynağa göre verilen hasar (otomatik vuruş/yetenek/zehir), kaçınma, bariyer, Brute
    /// - ekran görüntüleri (yarı çözünürlük PNG): oda, kapı açılışı, savaş, tepeden genel görünüm
    /// Sonunda sınıflara göre özet (kazanma, saniyede hasar) ve oyundan çıkış.
    /// </summary>
    public class ArenaBot : MonoBehaviour
    {
        /// <summary>-arenaPair oyuncu:rakip (ör. warrior:hunter) — tek eşleşmeyi tekrar tekrar dener.</summary>
        public static readonly string[] ForcePair = Arg("-arenaPair", "") is var fp && fp.Contains(":") ? fp.Split(':') : null;
        public static int PairIndex;   // dengeleme: rakip sınıfı sırayla (bütün eşleşmeler)
        public static readonly bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-arenabot") >= 0;
        static string Arg(string k, string def)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == k) return a[i + 1];
            return def;
        }

        ArenaMatch m;
        StreamWriter log;
        static StreamWriter slog;
        /// <summary>Oyun kodundan bot günlüğüne satır (yalnız -arenabot).</summary>
        public static void Ext(string s) => slog?.WriteLine($"[{Time.time:0.0}] {s}");
        string outDir;
        int shot, maxMatches;
        float skill;
        readonly Dictionary<string, int> wins = new Dictionary<string, int>();
        readonly Dictionary<string, int> games = new Dictionary<string, int>();
        readonly Dictionary<string, int> pairWins = new Dictionary<string, int>();
        /// <summary>-weaponProbe: her maçın ilk turunda oyuncu sınıfının bütün eylemleri yakın çekimle (silah tutuşu incelemesi).</summary>
        public static readonly bool ProbeOnly = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-probeOnly") >= 0;
        public static readonly bool WeaponProbeOn = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-weaponProbe") >= 0;
        static readonly bool Tune = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-arenaTune") >= 0;
        readonly Dictionary<string, float> dps = new Dictionary<string, float>();
        readonly Dictionary<string, int> dpsN = new Dictionary<string, int>();
        int escapes;
        /// <summary>-arenaPro: oyuncu e-sporcu gibi — fareyle kamera (rakibe çevirme, tarama, zoom), sık zıplama; takılma/donma kaydı.</summary>
        public static readonly bool Pro = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-arenaPro") >= 0;
        float camScanDir = 1f, camNoiseT, camYawVel, hitchCount, stallP, stallE, nextStallShot, nextFightShot; int fightShotN;
        string lastHitchPhase;

        void Start()
        {
            m = GetComponent<ArenaMatch>();
            outDir = Arg("-arenaOut", Path.Combine(Application.persistentDataPath, "arenabot"));
            Directory.CreateDirectory(outDir);
            maxMatches = int.Parse(Arg("-arenaMatches", "3"));
            var fm = Arg("-arenaMaps", "");
            if (fm != "") ArenaMatch.ForceMaps = fm.Split(',');
            skill = float.Parse(Arg("-arenaSkill", "0.6"), System.Globalization.CultureInfo.InvariantCulture);
            Application.runInBackground = true;   // pencere odağı kaybolunca donmasın
            GameManager.Speed = float.Parse(Arg("-arenaSpeed", "1.6"), System.Globalization.CultureInfo.InvariantCulture);
            Time.timeScale = GameManager.Speed;
            ArenaMatch.PrepFirst = 30f; ArenaMatch.PrepNext = 5f; ArenaMatch.AutoAccept = true;
            log = new StreamWriter(Path.Combine(outDir, "arena_log.txt"), false) { AutoFlush = true }; slog = log;
            Application.logMessageReceived += OnLog;
            Note($"ARENABOT matches={maxMatches} skill={skill} speed={GameManager.Speed}");
            StartRecorders();
            StartCoroutine(Run());
        }

        Unity.Profiling.ProfilerRecorder recMain, recRender, recGpu, recBatch, recSetPass, recTris, recGc;
        void StartRecorders()
        {
            recMain = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Internal, "Main Thread", 15);
            recRender = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Internal, "Render Thread", 15);
            recGpu = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "GPU Frame Time", 15);
            recBatch = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Batches Count", 15);
            recSetPass = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count", 15);
            recTris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count", 15);
            recGc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 15);
        }
        static double Rec(Unity.Profiling.ProfilerRecorder r)
        {
            if (!r.Valid || r.Count == 0) return -1;
            double sum = 0; for (int i = 0; i < r.Count; i++) sum += r.GetSample(i).Value;
            return sum / r.Count;
        }
        static int LightCount() { int n = 0; foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.isActiveAndEnabled) n++; return n; }
        static int ParticleCount() { int n = 0; foreach (var p in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) n += p.particleCount; return n; }

        readonly System.Collections.Generic.List<float> perfFrames = new System.Collections.Generic.List<float>(1024);
        float perfStart;

        void OnDestroy() { Application.logMessageReceived -= OnLog; log?.Dispose(); }

        /// <summary>Oyun kodu görsel kontrol karesi ister (ör. Bone Ward açıldı): kısa gecikmeyle bir kare (aynı etiket tur başına bir kez).</summary>
        static string shotReq; static float shotReqT;
        readonly System.Collections.Generic.HashSet<string> shotDone = new System.Collections.Generic.HashSet<string>();
        public static void RequestShot(string tag, float delay = 0.3f) { if (Enabled && shotReq == null) { shotReq = tag; shotReqT = Time.time + delay; } }
        void Update()
        {
            if (m == null) return;
            if (shotReq != null && Time.time >= shotReqT)
            {
                string key = shotReq + "_" + m.Round;
                if (shotDone.Add(key)) Shot("gorsel_" + shotReq);
                shotReq = null;
            }
            float udt = Time.unscaledDeltaTime;
            // Kare donması: 100 ms'den uzun kare (yükleme ekranları dışında) kaydedilir
            if (udt > 0.1f && Time.realtimeSinceStartup > 8f && m.phase != ArenaMatch.Phase.Loading)
            {
                hitchCount++;
                string ph = m.phase.ToString();
                Note($"HITCH {udt * 1000f:0}ms phase={ph} main={(recMain.Valid ? recMain.LastValue / 1e6 : -1):0} render={(recRender.Valid ? recRender.LastValue / 1e6 : -1):0} gpu={(recGpu.Valid ? recGpu.LastValue / 1e6 : -1):0} gcKB={(recGc.Valid ? recGc.LastValue / 1024 : -1):0} ps={ParticleCount()}");
                lastHitchPhase = ph;
            }
            // Performans özeti (kullanıcı 3.12: "her şeyi optimize et"): 10 sn'de bir ortalama FPS ve en kötü %5 kare süresi
            if (m.phase != ArenaMatch.Phase.Loading)
            {
                perfFrames.Add(udt);
                if (Time.realtimeSinceStartup - perfStart > 10f)
                {
                    perfFrames.Sort();
                    float sum = 0f; foreach (var x in perfFrames) sum += x;
                    float avg = sum / perfFrames.Count, p95 = perfFrames[Mathf.Min(perfFrames.Count - 1, (int)(perfFrames.Count * 0.95f))];
                    Note($"PERF fps={1f / avg:0} avg={avg * 1000f:0.0}ms p95={p95 * 1000f:0.0}ms phase={m.phase} main={Rec(recMain) / 1e6:0.0}ms render={Rec(recRender) / 1e6:0.0}ms gpu={Rec(recGpu) / 1e6:0.0}ms batches={Rec(recBatch):0} setpass={Rec(recSetPass):0} tris={Rec(recTris) / 1000:0}k gcKB={Rec(recGc) / 1024:0.0} lights={LightCount()} ps={ParticleCount()}");
                    perfFrames.Clear(); perfStart = Time.realtimeSinceStartup;
                    if (m.phase == ArenaMatch.Phase.Fight && m.map != null && dumpedMap != m.map.id + m.Round) { dumpedMap = m.map.id + m.Round; if (m.Round == 1) SceneDump(); }
                }
            }
            if (!Pro) return;
            var p = m.player; var e = m.enemy;
            if (p == null || p.unit == null) return;
            ProCamera(p, e, udt);
            if (m.FightOn)
            {
                Stall(p, ref stallP, udt);
                if (e != null && e.unit != null) Stall(e, ref stallE, udt);
                NoReach(p, ref reachP); if (e != null && e.unit != null) NoReach(e, ref reachE);
                if (Time.time > nextFightShot) { nextFightShot = Time.time + 9f; Shot($"pro_savas{++fightShotN}"); }
            }
            else { stallP = stallE = 0f; }
        }

        /// <summary>İnsan gibi fare: rakip görünürse kamerayı rakibe çevirir (hızlı ama sınırlı dönüş, hafif titreme), görünmüyorsa çevreyi tarar.</summary>
        void ProCamera(ArenaFighter p, ArenaFighter e, float dt)
        {
            var cam = ArenaCamera.I;
            if (cam == null || cam.IsInspecting || cam.target != p.transform) return;
            // Kullanıcı (3.12): "botun kamerası sürekli dönüyor, karaktere kilitle" → arama taraması ve el titremesi kaldırıldı;
            // kamera hep karakterin arkasında, yumuşakça onun baktığı yöne döner (WoW'da sağ tık basılı oyuncu gibi)
            float want = p.transform.eulerAngles.y, wantPitch = 18f, wantZoom = 12f;
            if (e != null && e.unit != null && !e.unit.Dead && p.CanSee(e.unit))
            {
                float dist = KS.FlatDist(e.unit.Pos, p.unit.Pos);
                wantZoom = dist < 5f ? 10.5f : dist < 14f ? 12.5f : 14.5f;
                wantPitch = dist < 5f ? 15f : 19f;
            }
            float diff = Mathf.DeltaAngle(cam.yaw, want);
            if (Mathf.Abs(diff) < 4f) diff = 0f;   // küçük dönüşlerde kamera kıpırdamasın
            camYawVel = Mathf.Lerp(camYawVel, Mathf.Clamp(diff * 2.5f, -140f, 140f), 1f - Mathf.Exp(-dt * 6f));
            float yaw = cam.yaw + camYawVel * dt;
            float pitch = Mathf.Lerp(cam.pitch, wantPitch, 1f - Mathf.Exp(-dt * 2f));
            float zoom = Mathf.Lerp(cam.zoom, wantZoom, 1f - Mathf.Exp(-dt * 1.5f));
            cam.BotLook(yaw, pitch, zoom);
        }

        /// <summary>Açık model önizlemelerinin (Dressing Room vb.) render dokusunu tam çözünürlükte kaydeder; silah parçalarını kayda yazar.</summary>
        void DumpPreviews(string tag)
        {
            int k = 0;
            foreach (var p in FindObjectsByType<ArenaModelPreview>(FindObjectsSortMode.None))
            {
                if (p == null || p.rt == null) continue;
                var prev = RenderTexture.active; RenderTexture.active = p.rt;
                var tex = new Texture2D(p.rt.width, p.rt.height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, p.rt.width, p.rt.height), 0, 0); tex.Apply(); RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(outDir, $"{++shot:000}_{tag}{k++}.png"), AutoPlay.Png(tex.GetPixels32(), tex.width, tex.height)); Destroy(tex);
                var rig = p.GetComponentInChildren<Rig>(true);
                if (rig != null && rig.weapon != null)
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var r in rig.weapon.GetComponentsInChildren<Renderer>(true))
                        sb.Append($"[{r.name} en={r.enabled && r.gameObject.activeInHierarchy} b={r.bounds.size.magnitude:0.00} layer={r.gameObject.layer}]");
                    Note($"   PREVIEW {tag}{k - 1} weapon={rig.weapon.name} childs={rig.weapon.childCount} {sb}");
                }
            }
        }

        static string NearObs(Vector3 p)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var o in World.Obstacles)
                if (o.active && KS.FlatDist(p, o.p) < o.r + 1.5f)
                    sb.Append($"[({o.p.x:0.0},{o.p.z:0.0}) r{o.r:0.00} y{(o.yMin < -900f ? "-" : o.yMin.ToString("0.0"))}..{(o.yMax > 900f ? "-" : o.yMax.ToString("0.0"))}{(o.tag != null ? " " + o.tag.GetType().Name : "")}]");
            return sb.ToString();
        }

        /// <summary>bot109 (Frostpeak): Warrior 23 sn Hunter'a hiç yaklaşamadı (0 hasar) ama yürüdüğü için STALL düşmedi.
        /// Yakın dövüşçü görünür rakibi kovalarken 6 sn'de 1.5 m yaklaşamazsa NOREACH kaydı (yön, kat ara noktası, iki birimin yüksekliği).</summary>
        (float t, float d, Vector3 p) reachP = (-1f, 0f, default), reachE = (-1f, 0f, default);
        void NoReach(ArenaFighter f, ref (float t, float d, Vector3 p) st)
        {
            var foe = f.foe;
            bool melee = f.IsRogue || f.IsWarrior;
            if (!melee || foe == null || foe.unit.Dead || f.unit.Dead || m == null || !m.FightOn || !f.CanSee(foe.unit) || f.unit.stealthed
                || (m.layout != null && m.layout.barrier != null && !m.BarrierOpen)) { st = (-1f, 0f, default); return; }   // hazırlıkta bariyer kapalı: ulaşamaz, normal
            float d = KS.FlatDist(f.unit.Pos, foe.unit.Pos);
            if (d < 5f) { st = (-1f, 0f, default); return; }
            // Korku/sersem/kök altında ya da kilitliyken yürüyemez: ulaşamama değil (bot116 yanlış alarm), süreyi baştan say
            if (f.fearT > 0f || f.unit.stunTime > 0f || f.rootT > 0f || f.lockT > 0f || f.castingSpell) { st = (Time.time, d, f.unit.Pos); return; }
            // Can azken büyüden siper arkasına bilerek saklanıyor (CounterCast) ya da geri çekiliyor: ulaşamama değil
            if (f.brain != null && (f.brain.state == "counter" || f.brain.state.StartsWith("los"))) { st = (Time.time, d, f.unit.Pos); return; }
            if (st.t < 0f || d < st.d - 1.5f) { st = (Time.time, d, f.unit.Pos); return; }
            if (Time.time - st.t > 6f && KS.FlatDist(f.unit.Pos, st.p) > 7f) { st = (Time.time, d, f.unit.Pos); return; }   // koşuyor, rakip kaçıyor (kite): takılma değil
            if (Time.time - st.t > 6f)
            {
                var lw = World.LevelWaypoint(f.unit.Pos, foe.unit.Pos);
                Note($"NOREACH {f.champ} pos=({f.unit.Pos.x:0.0},{f.unit.Pos.y:0.0},{f.unit.Pos.z:0.0}) foe=({foe.unit.Pos.x:0.0},{foe.unit.Pos.y:0.0},{foe.unit.Pos.z:0.0}) d={d:0.0} wd={f.wantDir.magnitude:0.0} chase={f.chase} tgt={(f.target != null ? f.target.name : "-")} lw={(lw.HasValue ? lw.Value.ToString() : "-")} steer={f.lastSteer} brain={(f.brain != null ? f.brain.state : "-")} obs={NearObs(f.unit.Pos)}");
                if (Time.time > nextStallShot) { nextStallShot = Time.time + 8f; StartCoroutine(StallShot(f)); }
                st = (Time.time, d, f.unit.Pos);
            }
        }

        /// <summary>Yürümek isteyip yerinde sayma (1.5 sn+): STALL kaydı ve görüntü.</summary>
        void Stall(ArenaFighter f, ref float acc, float dt)
        {
            bool wants = f.wantDir.sqrMagnitude > 0.25f || f.moveTarget.HasValue;
            bool blocked = f.castingSpell || f.lockT > 0f || f.rootT > 0f || f.unit.stunTime > 0f || f.unit.Dead || f.Airborne;
            float mv = f.unit.rig != null ? f.unit.rig.MeasuredSpeed : 1f;
            if (wants && !blocked && mv < 0.25f) acc += dt; else acc = 0f;
            if (acc > 1.5f)
            {
                acc = 0f;
                Note($"STALL {f.champ} pos=({f.unit.Pos.x:0.0},{f.unit.Pos.z:0.0}) wd={f.wantDir.magnitude:0.0} mt={(f.moveTarget.HasValue ? f.moveTarget.Value.ToString() : "-")} brain={(f.brain != null ? f.brain.state : "-")} anim={(f.unit.rig != null ? f.unit.rig.StateName() : "-")} y={f.unit.Pos.y:0.00} steer={f.lastSteer} obs={NearObs(f.unit.Pos)}");
                if (Time.time > nextStallShot) { nextStallShot = Time.time + 8f; StartCoroutine(StallShot(f)); }
            }
        }

        static readonly bool BridgeTestOn = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-arenaBridgeTest") >= 0;

        /// <summary>-arenaBridgeTest (6.12, kullanıcı: "köprüyü geçilebilir yap, üstünde savaşılabilir ve kenarından atlanabilir"):
        /// rampadan tepeye çıkış, rampanın ortasından yana atlayış, yerden gövdeye yürüme (girmemeli), tünelden geçiş.
        /// Her adımda konum/yükseklik kaydı (BRIDGE ...) ve görüntü.</summary>
        IEnumerator BridgeTest(ArenaFighter p, ArenaFighter e, int mi)
        {
            while (m.phase == ArenaMatch.Phase.Prep) yield return null;
            if (!m.FightOn || p == null || e == null) yield break;
            yield return new WaitForSeconds(1f);
            ArenaMatch.HoldClock = true;
            var guards = FindObjectsByType<ArenaMinion>(FindObjectsSortMode.None);
            foreach (var g in guards) if (g != null) g.gameObject.SetActive(false);
            var pb = p.brain; var eb = e.brain;
            p.brain = null; e.brain = null; p.autopilot = true; e.forcedDir = null;
            var c = m.layout.center;
            var e0 = e.unit.Pos; e.transform.position = c + new Vector3(0f, 0f, 26f);
            string tagBase = $"m{mi + 1}_kopru_{p.champ}";
            void Tp(Vector3 local) { p.transform.position = World.Resolve(c + local, p.unit.radius); p.unit.hp = p.unit.maxHp; p.unit.invulnerable = 30f; ArenaCamera.I?.Follow(p.transform, true); }
            IEnumerator Walk(Vector3 local, float maxT, string tag, float shotEvery)
            {
                var goal = c + local; float t = 0f, nextLog = 0f, nextShot = 0.2f; int k = 0;
                while (t < maxT && KS.FlatDist(p.unit.Pos, goal) > 0.6f)
                {
                    var d = (goal - p.unit.Pos).Flat(); p.forcedDir = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.zero;
                    if (t >= nextLog) { nextLog += 0.25f; var q = p.unit.Pos - c; Note($"BRIDGE {tag} t={t:0.00} local=({q.x:0.0},{q.z:0.0}) y={p.unit.Pos.y:0.00}"); }
                    if (shotEvery > 0f && t >= nextShot) { nextShot += shotEvery; Shot($"{tagBase}_{tag}{k++}"); }
                    yield return null; t += Time.deltaTime;
                }
                p.forcedDir = null;
                var r = p.unit.Pos - c;
                Note($"BRIDGE {tag} SON t={t:0.0} local=({r.x:0.0},{r.z:0.0}) y={p.unit.Pos.y:0.00} hedefe={(KS.FlatDist(p.unit.Pos, goal) <= 0.6f ? "VARDI" : "VARAMADI")}");
                yield return new WaitForSeconds(0.3f);
            }
            // 1) Güney rampa ayağından tepeye
            Tp(new Vector3(0f, 0f, -24.5f)); yield return new WaitForSeconds(0.4f);
            yield return Walk(new Vector3(0f, 0f, -2.5f), 10f, "cikis", 1.6f);
            Shot($"{tagBase}_tepe");
            // 2) Rampanın ortasına in, yana atla (gövdenin dışına kayarak yere)
            yield return Walk(new Vector3(0f, 0f, -9f), 4f, "rampa", 0f);
            yield return Walk(new Vector3(10f, 0f, -9f), 3f, "atlama", 0.25f);
            var lp = p.unit.Pos - c;
            Note($"BRIDGE inis local=({lp.x:0.0},{lp.z:0.0}) y={p.unit.Pos.y:0.00} govdeIcinde={(Mathf.Abs(lp.x) < 6.25f && p.unit.Pos.y < 0.5f ? "EVET(hata)" : "hayir")}");
            Shot($"{tagBase}_inis");
            // 3) Yerden gövdeye yürü: içeri girmemeli (x ≈ 6.25 + yarıçap'ta durmalı)
            Tp(new Vector3(11f, 0f, -12f)); yield return new WaitForSeconds(0.3f);
            yield return Walk(new Vector3(0f, 0f, -12f), 3f, "govde", 1.2f);
            // 4) Tünelden geçiş (köprünün altından doğudan batıya)
            Tp(new Vector3(11f, 0f, 0f)); yield return new WaitForSeconds(0.3f);
            yield return Walk(new Vector3(-11f, 0f, 0f), 6f, "tunel", 1.5f);
            // Geri al
            e.transform.position = e0;
            foreach (var g in guards) if (g != null) g.gameObject.SetActive(true);
            p.brain = pb; e.brain = eb;
            ArenaMatch.HoldClock = false;
            if (m.player != null) ArenaCamera.I?.Follow(m.player.transform, true);
            Note("BRIDGE done");
        }

        /// <summary>Kullanıcı (6.12): "bir şeyler takılıyorsa görüntüye takip et" → takılan birim rakip olsa da kamera ona döner,
        /// yakından görüntü alınır, sonra oyuncuya geri döner.</summary>
        IEnumerator StallShot(ArenaFighter f)
        {
            var cam = ArenaCamera.I;
            var p = m.player;
            bool other = cam != null && f != null && p != null && f != p && !cam.IsInspecting;
            if (other) { cam.Follow(f.transform, true); yield return new WaitForSecondsRealtime(0.15f); }
            Shot($"takilma_{f.champ}");
            yield return new WaitForSecondsRealtime(0.1f);
            if (other && ArenaCamera.I == cam && m.player != null) cam.Follow(m.player.transform, true);
        }

        void OnLog(string cond, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error) { log?.WriteLine($"[{Time.time:0.0}] {type}: {cond}"); log?.WriteLine("   " + stack.Replace("\n", "\n   ")); }
            else if (cond.StartsWith("[PvP]")) log?.WriteLine($"[{Time.time:0.0}] {cond}");
        }

        void Note(string s) => log?.WriteLine($"[{Time.time:0.0}] {s}");

        IEnumerator Run()
        {
            // Bot kaydı: çanta ve karakter penceresi dolu görünsün diye iki efsanevi silah (yalnız bot kaydında)
            foreach (var wid in new[] { "crescent_fangs", "lunar_greatblade" }) if (!ArenaSave.Data.owned.Contains(wid)) ArenaSave.Data.owned.Add(wid);
            // -arenaLegendary: dört sınıfın efsanevi silahı kuşanılır (6.12: Dawnbound / Aethercoil / Stormspear görsel testi; yalnız bot kaydı)
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-arenaLegendary") >= 0)
            {
                var d = ArenaSave.Data;
                d.rogueWeapon = "gladiator_moonfangs"; d.warriorWeapon = "gladiator_moonbrand"; d.hunterWeapon = "gladiator_thunderbore"; d.warlockWeapon = "gladiator_grimscepter";
                foreach (var wid in new[] { d.rogueWeapon, d.warriorWeapon, d.hunterWeapon, d.warlockWeapon }) if (!d.owned.Contains(wid)) d.owned.Add(wid);
                Note("efsanevi silahlar kuşanıldı (bot)");
            }
            for (int mi = 0; mi < maxMatches; mi++)
            {
                ArenaSave.Data.champion = ChampInfo.Key(ChampInfo.All[mi % ChampInfo.All.Length]);
                if (ForcePair != null) ArenaSave.Data.champion = ForcePair[0];   // hedefli deneme: -arenaPair warrior:hunter
                if (mi > 0)
                {
                    m.ShowLobby(); yield return new WaitForSecondsRealtime(1.2f);
                    Shot($"m{mi + 1}_lobi");
                    // Lobi ekranları: karakter penceresi ve cephanelik (görüntü kontrolü)
                    ArenaCharacterSheet.Toggle(m.ui.transform.GetChild(0), ArenaSave.Data.champion == "warrior" ? Champion.Warrior : Champion.Rogue);
                    yield return new WaitForSecondsRealtime(1.5f);
                    Shot($"m{mi + 1}_karakter");
                    yield return TipShot(ArenaCharacterSheet.Open != null ? ArenaCharacterSheet.Open.transform : null, mi % 2 == 0 ? 0 : 13, $"m{mi + 1}_karakter_ipucu");
                    yield return new WaitForSecondsRealtime(0.4f);
                    ArenaCharacterSheet.Open?.Close();
                    yield return null;
                    m.ui.ToggleBag();
                    yield return new WaitForSecondsRealtime(0.8f);
                    Shot($"m{mi + 1}_canta");
                    yield return TipShot(ArenaBag.Open != null ? ArenaBag.Open.transform : null, 0, $"m{mi + 1}_canta_ipucu");
                    ArenaBag.Open?.Close();
                    yield return null;
                    m.ShowLobby(); yield return null;
                    m.ui.ShowShop();
                    yield return new WaitForSecondsRealtime(0.8f);
                    Shot($"m{mi + 1}_cephanelik");
                    DumpPreviews($"m{mi + 1}_kabin");
                    yield return new WaitForSecondsRealtime(0.4f);
                    m.ShowLobby(); yield return null;
                    m.ui.ShowShop();
                    yield return new WaitForSecondsRealtime(0.8f);
                    yield return TipShot(GameObject.Find("Dukkan") != null ? GameObject.Find("Dukkan").transform : null, 2, $"m{mi + 1}_cephanelik_ipucu");
                    m.ShowLobby(); yield return null;
                    m.JoinQueue();
                    float lt = Time.realtimeSinceStartup;
                    while (m.phase != ArenaMatch.Phase.Loading && Time.realtimeSinceStartup - lt < 30f) yield return null;
                    yield return new WaitForSecondsRealtime(1.2f);
                    Shot($"m{mi + 1}_yukleme");
                }
                Note($"=== MATCH {mi + 1}: player={ArenaSave.Data.champion}");
                int lastRound = 0;
                while (m.phase != ArenaMatch.Phase.MatchOver)
                {
                    if (m.phase == ArenaMatch.Phase.Prep && m.Round != lastRound && m.player != null)
                    {
                        lastRound = m.Round;
                        yield return RoundCo(mi, m.Round);
                    }
                    yield return null;
                }
                Note($"MATCH {mi + 1} OVER rounds {m.PlayerWins}:{m.EnemyWins}  map={m.map.id}");
                yield return new WaitForSecondsRealtime(1.2f);
                Shot($"m{mi + 1}_sonuc");
                yield return new WaitForSecondsRealtime(0.8f);
            }
            Summary();
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        IEnumerator RoundCo(int mi, int round)
        {
            var p = m.player; var e = m.enemy;
            Note($"-- ROUND {round} map={m.map.id} R={m.layout.ringR:0.0} player={p.champ} enemy={e.champ}");
            p.autopilot = true;
            p.brain = new ArenaBrain(p, skill);
            e.brain = new ArenaBrain(e, skill);
            if (Pro) { p.brain.pro = true; p.brain.jumpMul = 5f; }
            yield return new WaitForSeconds(1f);
            Shot($"m{mi + 1}r{round}_oda");
            if (round == 1) yield return EscapeTest(p);
            if (round == 1 && m.phase == ArenaMatch.Phase.Prep)
            {
                // İnceleme testi: karakter kadrajda mı (ekran görüntüsüne bakılır)
                m.ui.ToggleInspect(p);
                yield return new WaitForSeconds(1.6f);
                Shot($"m{mi + 1}r{round}_inceleme");
                yield return TipShot(GameObject.Find("Inceleme") != null ? GameObject.Find("Inceleme").transform : null, 12, $"m{mi + 1}r{round}_inceleme_ipucu");
                yield return new WaitForSeconds(0.4f);
                m.ui.CloseInspect();
            }
            if (round == 1 && m.phase == ArenaMatch.Phase.Prep)
            {
                // Arena158: oyun menüsü (Esc) ve ayarlar sayfası görüntü kontrolü
                ArenaGameMenu.Toggle(m.ui.transform.GetChild(0), m);
                yield return new WaitForSecondsRealtime(0.8f);
                Shot($"m{mi + 1}r{round}_menu");
                yield return new WaitForSecondsRealtime(1.2f);   // çekim kare sonunu bekler (odak dışında gecikebiliyor)
                ArenaGameMenu.Open?.ShowSettings();
                yield return new WaitForSecondsRealtime(0.8f);
                Shot($"m{mi + 1}r{round}_ayarlar");
                yield return new WaitForSecondsRealtime(1.2f);
                ArenaGameMenu.Open?.Close();
                yield return null;
            }
            if (round == 1 && m.phase == ArenaMatch.Phase.Prep && !WeaponProbeOn) yield return AnimProbe(p, mi);   // tek maç Aldric, çift maç kedi
            if (round == 1 && WeaponProbeOn && m.phase == ArenaMatch.Phase.Prep)
            {
                // Sakin mod oyalanması (Aldric: kılıca bakma/poz, kedi: hançer taklası) — bekleme odasında yakın çekim
                var pb0 = p.brain; p.brain = null; p.forcedDir = null;
                yield return new WaitForSeconds(0.6f);
                if (p.unit.stealthed) p.BreakStealth(true);
                p.ForceFidget();
                for (int k = 0; k < 5 && m.phase == ArenaMatch.Phase.Prep; k++) { yield return new WaitForSeconds(0.8f); yield return CloseUp(p, $"m{mi + 1}_sakin_{p.champ}_{k}", 0.6f); }
                p.brain = pb0;
            }
            if (round == 1 && WeaponProbeOn)
            {
                yield return WeaponProbe(p, e, mi);
                // -probeOnly: yalnız film/yakın çekim (maçı oynamadan çıkar; sıradaki eşleşmeye geçmek için -arenaMatches ile birlikte)
                if (ProbeOnly)
                {
                    Note("PROBE ONLY: çıkılıyor"); Summary();
                    yield return new WaitForSecondsRealtime(1.5f);
                    Application.Quit(); yield break;
                }
            }
            if (round == 1 && BridgeTestOn && m.layout != null && m.layout.bridge) yield return BridgeTest(p, e, mi);
            // Kapı
            while (m.phase == ArenaMatch.Phase.Prep) yield return null;
            float gateT = Time.time;
            yield return new WaitForSeconds(2.5f);
            Shot($"m{mi + 1}r{round}_kapi");
            yield return Overview($"m{mi + 1}r{round}_genel");
            if (round == 1 && TourOn)
            {
                yield return PropTour(mi);
                Summary();
                yield return new WaitForSecondsRealtime(1f);
                Application.Quit();
                yield break;
            }
            // Dövüş
            bool barrierNoted = false, bruteNoted = false, fightShot = false, kiteDone = round != 1;
            float nextClose = Time.time + 6f; int closeN = 0;
            float barrierOpenAt = -1f; float nextDiag = Time.time + 5f;
            while (m.phase == ArenaMatch.Phase.Fight)
            {
                if (!barrierNoted && m.BarrierOpen) { barrierNoted = true; barrierOpenAt = Time.time - gateT; Note($"barrier open at {barrierOpenAt:0.0}s"); }
                if (!kiteDone && (!(p.IsRogue || e.IsRogue) || !(p.IsWarrior || e.IsWarrior))) kiteDone = true;   // kaçış testi sadece rogue-warrior eşleşmesinde
                if (!kiteDone && barrierNoted && Time.time - gateT - barrierOpenAt > 4f)
                {
                    kiteDone = true;
                    var rogue = p.IsRogue ? p : e; var war = p.IsRogue ? e : p;
                    yield return KiteTest(rogue, war, 8f);
                    if (m.phase == ArenaMatch.Phase.Fight) yield return KiteTest(war, rogue, 6f);
                    continue;
                }
                if (Time.time > nextDiag)
                {
                    nextDiag = Time.time + 10f;
                    foreach (var ff in new[] { p, e })
                        Note($"   DIAG {ff.champ} pos=({ff.unit.Pos.x:0},{ff.unit.Pos.z:0}) hp={ff.unit.hp / ff.unit.maxHp:P0} tgt={(ff.target != null ? ff.target.name : "-")} mt={(ff.moveTarget.HasValue ? "y" : "n")} wd={ff.wantDir.magnitude:0.0} lock={ff.lockT:0.0} cast={ff.castingSpell} root={ff.rootT:0.0} fear={ff.fearT:0.0} stl={ff.unit.stealthed} stun={ff.unit.stunTime:0.0} spd={ff.unit.CurrentSpeed:0.0} brain={(ff.brain != null ? ff.brain.state : "null")} ap={ff.autopilot} anim={(ff.unit.rig != null ? ff.unit.rig.StateName() : "-")} as={(ff.unit.rig != null && ff.unit.rig.animator != null ? ff.unit.rig.animator.speed : 0f):0.00} mv={(ff.unit.rig != null ? ff.unit.rig.MeasuredSpeed : 0f):0.0} slide={(ff.unit.rig != null ? ff.unit.rig.slideSec : 0f):0.0} idleMove={(ff.unit.rig != null ? ff.unit.rig.idleMoveSec : 0f):0.0} swingHO={(ff.unit.rig != null ? ff.unit.rig.swingHandoffs : 0)} udmg={ff.unit.damage:0} inv={ff.unit.invulnerable:0.0} y={ff.transform.position.y:0.00}");
                }
                if (!bruteNoted && (p.bruteMight || e.bruteMight)) { bruteNoted = true; Note($"brute might -> {(p.bruteMight ? p.champ : e.champ)}"); }
                if (!fightShot && barrierNoted && Time.time - gateT - barrierOpenAt > 12f) { fightShot = true; Shot($"m{mi + 1}r{round}_savas"); }
                // Yakın çekim (yandan): kılıç tutuşu, saldırı, yürüyüş kontrolü
                if (Time.time > nextClose && closeN < 6)
                {
                    nextClose = Time.time + 12f; closeN++;
                    var who = closeN % 2 == 0 ? e : p;
                    if (!who.unit.Dead) yield return CloseUp(who, $"m{mi + 1}r{round}_yakin{closeN}_{who.champ}");
                }
                yield return null;
            }
            float dur = Time.time - gateT;
            bool pw = !p.unit.Dead && (e.unit.Dead || p.unit.hp / p.unit.maxHp >= e.unit.hp / e.unit.maxHp);
            var winner = pw ? p : e;
            string W = winner.champ.ToString();
            wins.TryGetValue(W, out var w); wins[W] = w + 1;
            foreach (var ff in new[] { p, e }) { games.TryGetValue(ff.champ.ToString(), out var gg); games[ff.champ.ToString()] = gg + 1; }
            string pair = p.champ < e.champ ? p.champ + "-" + e.champ : e.champ + "-" + p.champ;
            pairWins.TryGetValue(pair + ":" + W, out var pwc); pairWins[pair + ":" + W] = pwc + 1;
            Note($"ROUND {round} END winner={W} dur={dur:0.0}s (pvp {dur - Mathf.Max(0f, barrierOpenAt):0.0}s) hp: {p.champ}={p.unit.hp / p.unit.maxHp:P0} {e.champ}={e.unit.hp / e.unit.maxHp:P0}");
            foreach (var f in new[] { p, e })
            {
                var parts = new List<string>();
                foreach (var kv in f.dealt) parts.Add($"{kv.Key}={kv.Value:0}");
                Note($"   {f.champ,-8} dealt={f.DealtTotal:0} taken={f.taken:0} dodges={f.dodges}  [{string.Join(" ", parts)}]");
                float pvp = Mathf.Max(5f, dur - Mathf.Max(0f, barrierOpenAt));
                string k = f.champ.ToString();
                dps.TryGetValue(k, out var s); dps[k] = s + f.DealtTotal / dur;
                dpsN.TryGetValue(k, out var n); dpsN[k] = n + 1;
            }
            yield return Wait(ArenaMatch.Phase.RoundOver);
        }

        IEnumerator Wait(ArenaMatch.Phase ph) { while (m.phase == ph) yield return null; }

        /// <summary>Bekleme odasında 16 yöne yürü (yarısında zıpla); oda dikdörtgeninin dışına çıkış = kaçış hatası.</summary>
        IEnumerator EscapeTest(ArenaFighter p)
        {
            var room = p.homeHalf < 0 ? m.layout.roomSouth : m.layout.roomNorth;
            var spawn = p.homeHalf < 0 ? m.layout.spawnSouth : m.layout.spawnNorth;
            float margin = p.unit.radius + 0.35f;
            int bad = 0;
            for (int i = 0; i < 16 && m.phase == ArenaMatch.Phase.Prep; i++)
            {
                var dir = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
                p.forcedDir = dir;
                float t = 0f; Vector3 worst = p.unit.Pos; float worstOut = 0f;
                while (t < 1.1f)
                {
                    t += Time.deltaTime;
                    if (t > 0.5f && i % 2 == 1 && !p.Airborne) p.Jump();
                    var q = p.unit.Pos;
                    float ox = Mathf.Max(0f, room.xMin - margin - q.x, q.x - room.xMax - margin);
                    float oz = Mathf.Max(0f, room.yMin - margin - q.z, q.z - room.yMax - margin);
                    float o = Mathf.Max(ox, oz);
                    if (o > worstOut) { worstOut = o; worst = q; }
                    yield return null;
                }
                if (worstOut > 0.05f) { bad++; escapes++; Note($"ESCAPE dir={i * 22.5f:0} out={worstOut:0.00}m pos=({worst.x:0.0},{worst.z:0.0}) room=({room.xMin:0.0}..{room.xMax:0.0}, {room.yMin:0.0}..{room.yMax:0.0})"); Shot($"kacis_{i * 22.5f:0}"); }
                p.forcedDir = null;
                p.transform.position = spawn;
                yield return null;
            }
            p.forcedDir = null;
            Note(bad == 0 ? "escape test OK (16 directions)" : $"escape test FAILED {bad}/16");
        }

        /// <summary>Kaçabilme testi: kaçan rakipten uzağa koşar (arena kenarında teğete döner), kovalayan kendi yapay zekâsıyla kovalar.</summary>
        IEnumerator KiteTest(ArenaFighter runner, ArenaFighter chaser, float dur)
        {
            if (runner == null || chaser == null || runner.unit.Dead || chaser.unit.Dead) yield break;
            var c = m.layout.center; float R = m.layout.ringR;
            float d0 = KS.FlatDist(runner.unit.Pos, chaser.unit.Pos), dMin = d0, t = 0f, nearT = 0f;
            int charges0 = 0; var ch = chaser.AbilityIndex("charge"); float chCd0 = ch >= 0 ? chaser.abilities[ch].cd : 0f;
            while (t < dur && m.phase == ArenaMatch.Phase.Fight && !runner.unit.Dead)
            {
                t += Time.deltaTime;
                var away = (runner.unit.Pos - chaser.unit.Pos).Flat().normalized;
                var fromC = (runner.unit.Pos - c).Flat();
                if (fromC.magnitude > R * 0.8f)   // kenara gelince teğet yönde dön
                {
                    var tan = Vector3.Cross(Vector3.up, fromC.normalized);
                    if (Vector3.Dot(tan, away) < 0f) tan = -tan;
                    away = (tan * 0.85f - fromC.normalized * 0.4f).normalized;
                }
                runner.forcedDir = away;
                float d = KS.FlatDist(runner.unit.Pos, chaser.unit.Pos);
                dMin = Mathf.Min(dMin, d);
                if (d < 3.2f) nearT += Time.deltaTime;
                if (ch >= 0 && chaser.abilities[ch].cd > chCd0 + 1f) { charges0++; chCd0 = chaser.abilities[ch].cd; } else if (ch >= 0) chCd0 = chaser.abilities[ch].cd;
                yield return null;
            }
            runner.forcedDir = null;
            float d1 = KS.FlatDist(runner.unit.Pos, chaser.unit.Pos);
            Note($"KITE {runner.champ} flees {chaser.champ} {t:0.0}s: dist {d0:0.0} -> {d1:0.0} (min {dMin:0.0}), in melee {nearT:0.0}s, charges {charges0}, runner hp {runner.unit.hp / runner.unit.maxHp:P0}");
        }

        IEnumerator CloseUp(ArenaFighter f, string tag, float distMul = 1f)
        {
            var cam = ArenaCamera.I;
            if (cam == null || f == null) yield break;
            float h = f.unit.hpBarHeight;
            var look = f.unit.Pos + Vector3.up * h * 0.5f;
            // En açık yönü seç: her aday yönde ışın at, engele kadar olan mesafe en uzun olanı al; engel varsa önünde dur
            float want = (h * 1.6f + 1.5f) * distMul;
            Vector3 pos = look + f.transform.right * want; float bestClear = -1f;
            foreach (var d0 in new[] { f.transform.right + f.transform.forward * 0.4f, -f.transform.right + f.transform.forward * 0.4f, f.transform.forward, f.transform.forward + f.transform.right, f.transform.forward - f.transform.right, -f.transform.forward + f.transform.right * 0.5f })
            {
                var dir = (d0.normalized + Vector3.up * 0.18f).normalized;
                float clear = want;
                if (Physics.SphereCast(look, 0.3f, dir, out var hit, want, ArenaCamera.CollisionMask, QueryTriggerInteraction.Collide)) clear = hit.distance - 0.2f;
                if (clear > bestClear + 0.3f) { bestClear = clear; pos = look + dir * Mathf.Max(1.2f, clear); }
                if (clear >= want - 0.01f) break;
            }
            cam.Inspect(pos, pos, look);
            yield return null; yield return null;
            Shot(tag);
            yield return new WaitForEndOfFrame();
            yield return null;
            if (m.player != null) cam.Follow(m.player.transform, false);
        }

        /// <summary>
        /// Aldric animasyon kontrolü (kullanıcı 4.12: "kılıçla saçma hareketler, yuvarlanıyor"): bekleme odasında
        /// saldırı 1, saldırı 2 ve koşudan art arda yakın çekim; kareler bir şeritte incelenir.
        /// </summary>
        IEnumerator AnimProbe(ArenaFighter w, int mi)
        {
            if (w == null || w.unit.rig == null) yield break;
            var cam = ArenaCamera.I;
            foreach (var act in new[] { "attack", "attack2" })
            {
                w.transform.rotation = Quaternion.LookRotation(Vector3.right);   // yana dön: kamera oda içinde kalsın (kapı perdesi arkasına düşmesin)
                w.unit.rig.Play(act, ArslanAI.SwingDur);
                for (int i = 0; i < 5; i++)
                {
                    yield return new WaitForSeconds(ArslanAI.SwingDur / 5f);
                    yield return CloseUp(w, $"m{mi + 1}_anim_{w.champ}_{act}_{i}", 0.5f);
                }
                yield return new WaitForSeconds(0.4f);
            }
            // Koşu: odanın içinde yana koş (yüzü doğuya), sonra yüzü kapıya dönükken yana kay (strafe), sonra yerinde dönüş
            var dir = Vector3.right;
            w.forcedDir = dir;
            for (int i = 0; i < 3; i++) { yield return new WaitForSeconds(0.28f); yield return CloseUp(w, $"m{mi + 1}_anim_{w.champ}_run_{i}", 0.55f); }
            w.forcedDir = -dir;
            yield return new WaitForSeconds(1.1f);
            w.forcedDir = null;
            // Strafe: yüz kapıya (merkeze), yön doğu-batı, yüz sabit
            var face = (m.layout.center - w.unit.Pos).Flat().normalized;
            w.transform.rotation = Quaternion.LookRotation(face);
            w.forcedKeepFacing = true;
            w.forcedDir = Vector3.right; yield return new WaitForSeconds(0.5f); yield return CloseUp(w, $"m{mi + 1}_anim_{w.champ}_strafeR", 0.55f);
            w.forcedDir = Vector3.left; yield return new WaitForSeconds(0.9f); yield return CloseUp(w, $"m{mi + 1}_anim_{w.champ}_strafeL", 0.55f);
            w.forcedDir = null; w.forcedKeepFacing = false;
            // Yerinde dönüş
            for (int i = 0; i < 20; i++) { w.transform.Rotate(0, 150f * Time.deltaTime, 0); if (i == 12) yield return CloseUp(w, $"m{mi + 1}_anim_{w.champ}_turn", 0.55f); yield return null; }
            // Parmak kavrama (WeaponFingerGrip): silah tutan ellere yakın çekim, iki yandan
            yield return new WaitForSeconds(0.4f);
            yield return HandCloseUp(w, $"m{mi + 1}_anim_{w.champ}_el_sag", true);
            yield return HandCloseUp(w, $"m{mi + 1}_anim_{w.champ}_el_sol", false);
        }

        /// <summary>
        /// Silah incelemesi (kullanıcı 5.12: "skill atarken, kaçarken, her aksiyonda silahı nasıl tutuyor, silahla mı vuruyor,
        /// silah ters mi bakıyor — tek tek yakın çekimle incele"). Kapılar açılınca: Guardian'lar gizlenir, tur saati durur,
        /// iki dövüşçü kendi yarısının açık ortasına alınır, rakip kıpırdamaz. Oyuncu her yeteneği, iki saldırıyı ve
        /// hareketleri (koşu, geri, yana, zıplama, sersem) oynar; her biri 3 anda, 2 açıdan, HUD'suz yakın çekim.
        /// Kareler: {n}_m{maç}_silah_{sınıf}_{eylem}_{an}{açı}.png → şerit hâlinde incelenir.
        /// </summary>
        IEnumerator WeaponProbe(ArenaFighter p, ArenaFighter e, int mi)
        {
            while (m.phase == ArenaMatch.Phase.Prep) yield return null;
            if (!m.FightOn || p == null || e == null) yield break;
            yield return new WaitForSeconds(1.5f);
            ArenaMatch.HoldClock = true;
            var guards = FindObjectsByType<ArenaMinion>(FindObjectsSortMode.None);
            foreach (var g in guards) if (g != null) g.gameObject.SetActive(false);
            var pb = p.brain; var eb = e.brain;
            p.brain = null; e.brain = null; p.autopilot = true;
            m.ui.SetHudVisible(false);
            var c = m.layout.center;
            var home = (p.unit.Pos - c).Flat(); home = home.sqrMagnitude > 0.01f ? home.normalized : Vector3.back;
            var side = Vector3.Cross(Vector3.up, home).normalized;
            var ppos = World.Resolve(c + home * Mathf.Min(10f, m.layout.ringR * 0.45f), p.unit.radius);
            Vector3 Place(float dist) => World.Resolve(ppos + side * dist, e.unit.radius);
            void Setup()
            {
                p.unit.hp = p.unit.maxHp; e.unit.hp = e.unit.maxHp; p.unit.invulnerable = 5f;
                p.resource = p.maxResource; p.lockT = 0f; p.target = e.unit; p.forcedDir = null; p.forcedKeepFacing = false;
                e.unit.stunTime = 0f;
                // Rakip gizlenirse (rogue) hedef alınamıyor, hedefli yetenekler hiç atılmıyordu (Arena42 Warlock: bolt/rot/fear/siphon)
                if (e.unit.stealthed) e.BreakStealth(true);
                e.revealedT = 30f;
                if (p.unit.stealthed) p.BreakStealth(true);   // Arena45: kedi gizlilikte yarı saydamdı, hançerler seçilmiyordu
            }
            p.transform.position = ppos; e.transform.position = Place(3.2f);
            Setup(); p.unit.Face(e.unit.Pos - p.unit.Pos, 1f, 999f);
            yield return new WaitForSeconds(0.6f);
            string who = p.champ.ToString();
            // 1) Duruş ve iki saldırı
            yield return ProbeShots(p, $"m{mi + 1}_silah_{who}_idle", new[] { 0f });
            foreach (var act in new[] { "attack", "attack2" })
            {
                Setup(); p.unit.Face(e.unit.Pos - p.unit.Pos, 1f, 999f);
                p.unit.rig.Play(act, 1.1f);
                yield return ProbeShots(p, $"m{mi + 1}_silah_{who}_{act}", new[] { 0.2f, 0.45f, 0.8f });
                yield return new WaitForSeconds(0.5f);
            }
            // 1b) Film (kullanıcı 4.12 gece: "her hareketi her skilli kare kare incele, silahını savurduğu görünmüyor"):
            // gerçek otomatik saldırı yolu 4.5 sn, sabit yan kameradan ~14 kare/sn
            Setup(); e.transform.position = Place(Mathf.Min(2.4f, p.unit.attackRange + e.unit.radius - 0.3f)); p.transform.position = ppos;
            p.unit.Face(e.unit.Pos - p.unit.Pos, 1f, 999f); p.attackTimer = 0f;
            var ePin = e.transform.position;
            yield return Film(p, $"m{mi + 1}_film_{who}_otosaldiri", 5f, 0.07f, () =>
            {
                p.target = e.unit; e.unit.hp = e.unit.maxHp; e.transform.position = ePin;
                if (e.unit.stealthed) e.BreakStealth(true);
                e.revealedT = 30f; p.ProbeSwing();
            });
            yield return new WaitForSeconds(0.6f);
            // 2) Her yetenek (gizlilik isteyenler önce gizlenir; Charge için rakip uzağa)
            for (int i = 0; i < p.abilities.Length; i++)
            {
                var a = p.abilities[i];
                // Önceki kanal/büyü (Siphon Life 3 sn) sürerken yeni yetenek atılamıyordu (Arena48: ward/burrow atılmadı)
                for (float w0 = Time.time; (p.castingSpell || p.lockT > 0f) && Time.time - w0 < 4f; ) yield return null;
                Setup();
                e.transform.position = Place(a.id == "charge" ? 11f : a.id == "aimed" || a.id == "bolt" || a.id == "fear" ? 8f : 2.6f);
                p.transform.position = ppos;
                p.unit.Face(e.unit.Pos - p.unit.Pos, 1f, 999f);
                if (a.stealthOnly && !p.unit.stealthed) { p.lastCombat = -99f; p.revealedT = 0f; p.EnterStealth(); yield return new WaitForSeconds(0.4f); }
                foreach (var b in p.abilities) b.cd = 0f;
                p.resource = p.maxResource;
                bool ok = p.Cast(i);
                Note($"PROBE {who} {a.id} cast={ok}");
                if (!ok) continue;
                yield return Film(p, $"m{mi + 1}_film_{who}_{a.id}", a.id == "tempest" ? 2.2f : 1.5f, a.id == "tempest" ? 0.05f : 0.08f, null);
                yield return new WaitForSeconds(1.2f);
                if (p.unit.stealthed) p.BreakStealth(true);
                p.fearT = 0f; p.rootT = 0f;
            }
            // 3) Hareketler: koşu, geri, yana, zıplama, sersem
            Setup(); e.transform.position = Place(14f); p.transform.position = ppos;
            var fwd = -side;
            p.unit.Face(fwd, 1f, 999f);
            p.forcedDir = fwd; yield return new WaitForSeconds(0.5f);
            yield return ProbeShots(p, $"m{mi + 1}_silah_{who}_kosu", new[] { 0f, 0.25f });
            p.forcedDir = null; yield return new WaitForSeconds(0.4f);
            p.transform.position = ppos; p.unit.Face(fwd, 1f, 999f);
            p.forcedKeepFacing = true; p.forcedDir = -fwd; yield return new WaitForSeconds(0.5f);
            yield return ProbeShots(p, $"m{mi + 1}_silah_{who}_geri", new[] { 0f });
            p.forcedDir = home; yield return new WaitForSeconds(0.5f);
            yield return ProbeShots(p, $"m{mi + 1}_silah_{who}_yana", new[] { 0f });
            p.forcedDir = null; p.forcedKeepFacing = false; yield return new WaitForSeconds(0.4f);
            p.Jump(); yield return ProbeShots(p, $"m{mi + 1}_silah_{who}_ziplama", new[] { 0.2f });
            yield return new WaitForSeconds(1f);
            p.unit.stunTime = 2.5f; yield return ProbeShots(p, $"m{mi + 1}_silah_{who}_sersem", new[] { 0.6f });
            yield return new WaitForSeconds(2.2f);
            // Geri al
            Setup();
            foreach (var g in guards) if (g != null) g.gameObject.SetActive(true);
            p.brain = pb; e.brain = eb;
            m.ui.SetHudVisible(true);
            ArenaMatch.HoldClock = false;
            if (m.player != null) ArenaCamera.I?.Follow(m.player.transform, false);
            Note($"PROBE {who} done");
        }

        /// <summary>Eylem başladıktan sonra verilen anlarda iki açıdan (ön-sağ, arka-sol) karakter boyu yakın çekim.</summary>
        /// <summary>Sabit kameradan sık kare dizisi (hareket akışı incelemesi): kamera başlangıç yönüne göre yan-önde, tüm boy ve silah kadrajda.</summary>
        IEnumerator Film(ArenaFighter f, string tag, float dur, float step, System.Action each, float ang = 62f)
        {
            var cam = ArenaCamera.I;
            if (cam == null || f == null) yield break;
            float h = f.unit.hpBarHeight;
            // Kamera yönü sabit (başlangıçtaki bakışa göre), konumu karakteri izler: karakter yürüse/fırlasa da kadrajda kalır
            var dir = (Quaternion.Euler(0f, ang, 0f) * f.transform.forward + Vector3.up * 0.32f).normalized;
            float want = h * 0.95f + 1.9f;
            var other = f.target;
            float t0 = Time.time, next = 0f; int k = 0;
            while (Time.time - t0 < dur)
            {
                each?.Invoke();
                var look = f.unit.Pos + Vector3.up * h * 0.45f;
                float wd = want;
                if (Physics.SphereCast(look, 0.25f, dir, out var hit, want, ArenaCamera.CollisionMask, QueryTriggerInteraction.Ignore)) wd = Mathf.Max(1.6f, hit.distance - 0.2f);
                var pos = look + dir * wd;
                cam.Inspect(pos, pos, look);
                if (Time.time - t0 >= next)
                {
                    next += step;
                    var r = f.unit.rig;
                    string st = "?"; float nt = 0f;
                    if (r != null && r.animator != null)
                    {
                        var si = r.animator.GetCurrentAnimatorStateInfo(0); nt = si.normalizedTime;
                        foreach (var n in FilmStates) if (si.shortNameHash == Animator.StringToHash(n)) { st = n; break; }
                    }
                    var mdl = r != null && r.model != null ? r.model.localPosition : Vector3.zero;
                    string tg = f.target != null ? $" hedef={KS.FlatDist(f.unit.Pos, f.target.Pos):0.00}m" : " hedef=yok";
                    Note($"FILM {tag}_{k:00} t={Time.time - t0:0.00} poz=({f.unit.Pos.x:0.00},{f.unit.Pos.z:0.00}) model=({mdl.x:0.00},{mdl.y:0.00},{mdl.z:0.00}) eylem={(r != null ? r.action : "")} durum={st}@{nt:0.00} animHiz={(r != null && r.animator != null ? r.animator.speed : 0f):0.00}{tg}");
                    Shot($"{tag}_{k++:00}");
                }
                yield return null;
            }
        }

        static readonly string[] FilmStates = { "Idle", "Attack", "Attack2", "Crit", "LionStrike", "Pummel", "Shout", "Combo", "Tempest", "Run", "RunBlend", "Draw", "Hit", "Instant", "Cast", "Kick", "Pounce", "Garrote", "Sinister", "Ambush", "Aimed", "Powder", "Jump", "Roll", "Dash", "Spin", "StrafeL", "StrafeR", "RunBack", "Sheathe", "Victory", "Death" };

        IEnumerator ProbeShots(ArenaFighter f, string tag, float[] times)
        {
            var cam = ArenaCamera.I;
            if (cam == null || f == null) yield break;
            float t0 = Time.time;
            for (int k = 0; k < times.Length; k++)
            {
                while (Time.time - t0 < times[k]) yield return null;
                float h = f.unit.hpBarHeight;
                var look = f.unit.Pos + Vector3.up * h * 0.5f;
                int ai = 0;
                foreach (var ang in new[] { 35f, 205f })
                {
                    var dir = Quaternion.Euler(0f, ang, 0f) * f.transform.forward;
                    dir = (dir + Vector3.up * 0.3f).normalized;
                    float want = h * 0.62f + 0.9f;   // Arena42: karakter kadrajda küçüktü, silah seçilmiyordu
                    if (Physics.SphereCast(look, 0.25f, dir, out var hit, want, ArenaCamera.CollisionMask, QueryTriggerInteraction.Ignore)) want = Mathf.Max(1.2f, hit.distance - 0.2f);
                    var pos = look + dir * want;
                    cam.Inspect(pos, pos, look);
                    yield return null; yield return null;
                    Shot($"{tag}_{k}{(ai == 0 ? "a" : "b")}");
                    yield return new WaitForEndOfFrame();
                    ai++;
                }
            }
        }

        IEnumerator HandCloseUp(ArenaFighter f, string tag, bool rightSide)
        {
            var cam = ArenaCamera.I;
            if (cam == null || f == null || f.unit.rig == null) yield break;
            var hand = Models.FindDeep(f.transform, rightSide ? "mixamorig:RightHand" : "mixamorig:LeftHand");
            if (hand == null) yield break;
            float h = f.unit.hpBarHeight;
            var look = hand.position;
            var side = (rightSide ? f.transform.right : -f.transform.right) + f.transform.forward * 0.8f;
            var dir = (side.normalized + Vector3.up * 0.25f).normalized;
            float want = Mathf.Max(0.9f, h * 0.38f);
            if (Physics.SphereCast(look, 0.15f, dir, out var hit, want, ArenaCamera.CollisionMask, QueryTriggerInteraction.Collide)) want = Mathf.Max(0.5f, hit.distance - 0.1f);
            var pos = look + dir * want;
            cam.Inspect(pos, pos, look);
            yield return null; yield return null;
            Shot(tag);
            yield return new WaitForEndOfFrame();
            yield return null;
            if (m.player != null) cam.Follow(m.player.transform, false);
        }

        /// <summary>-arenaTour: kapı açılınca arenadaki model objelere (3.12 Meshy CC0 seti) yakın çekim, sonra oyun kapanır.
        /// Uzun maç beklemeden harita görselini kontrol etmek için.</summary>
        static readonly bool TourOn = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-arenaTour") >= 0;
        static readonly string[] TourProps = { "GnawThrone", "GnawStairs", "OssuaryObelisk", "SkullBrazier", "BoneCairn", "Ribcage", "PedestalBrazier", "HeraldicPillar" };
        IEnumerator PropTour(int mi)
        {
            var cam = ArenaCamera.I;
            if (cam == null) yield break;
            var c = m.layout.center;
            var all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var nm in TourProps)
            {
                int n = 0;
                foreach (var tr in all)
                {
                    if (tr == null || tr.name != nm || n >= 2) continue;
                    n++;
                    var b = Props.BoundsOf(tr.gameObject);
                    float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
                    var flat = c - b.center; flat.y = 0f;
                    var dir = flat.sqrMagnitude < 1f ? Vector3.back : flat.normalized;
                    dir = Quaternion.Euler(0, n == 1 ? 25f : -25f, 0) * dir;
                    var from = b.center + dir * (size * 1.6f + 2.5f) + Vector3.up * (size * 0.45f + 1f);
                    cam.Inspect(from, from, b.center);
                    yield return null; yield return null; yield return new WaitForSecondsRealtime(0.25f);
                    Note($"TOUR {nm} at ({b.center.x:0.0},{b.center.y:0.0},{b.center.z:0.0}) size=({b.size.x:0.0},{b.size.y:0.0},{b.size.z:0.0})");
                    Shot($"m{mi + 1}_tur_{nm}_{n}");
                    yield return new WaitForEndOfFrame(); yield return null;
                }
            }
            if (m.player != null) cam.Follow(m.player.transform, true);
        }

        IEnumerator Overview(string tag)
        {
            var cam = ArenaCamera.I;
            if (cam == null) yield break;
            var c = m.layout.center; float R = m.layout.ringR;
            var from = c + new Vector3(R * 0.15f, R * 1.25f, -R * 1.25f);
            cam.Inspect(from, from, c);
            yield return null; yield return null;
            Shot(tag);
            yield return new WaitForEndOfFrame();
            yield return null;
            if (m.player != null) cam.Follow(m.player.transform, true);
        }

        /// <summary>Penceredeki idx'inci eşya yuvasının WoW ipucunu açıp ekran görüntüsü alır.</summary>
        IEnumerator TipShot(Transform root, int idx, string tag)
        {
            if (root == null) yield break;
            var trg = root.GetComponentsInChildren<WowTipTrigger>();
            if (trg.Length == 0) { Note("no tooltip triggers in " + root.name); yield break; }
            trg[Mathf.Clamp(idx, 0, trg.Length - 1)].OnPointerEnter(null);
            yield return new WaitForSecondsRealtime(0.5f);
            Shot(tag);
            yield return null; yield return null;   // görüntü kare sonunda alınır: önce çekilsin, sonra kapat
            WowTooltip.Hide();
        }

        void Shot(string tag)
        {
            shot++;
            var ac = ArenaCamera.I;
            if (ac != null && ac.target != null && !ac.IsInspecting)
                Note($"   cam: pos=({ac.transform.position.x:0.0},{ac.transform.position.y:0.0},{ac.transform.position.z:0.0}) target={ac.target.name} at ({ac.target.position.x:0.0},{ac.target.position.z:0.0}) zoom={ac.zoom:0.0} cur={ac.CurDist:0.0} pitch={ac.pitch:0} yaw={ac.yaw:0}");
            StartCoroutine(Capture(Path.Combine(outDir, $"{shot:000}_{tag}.png")));
        }

        IEnumerator Capture(string f)
        {
            yield return new WaitForEndOfFrame();
            int w = Screen.width, h = Screen.height;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            var px = tex.GetPixels32(); Destroy(tex);
            Note("shot " + Path.GetFileName(f));
            // Küçültme + PNG kodlama + yazma arka planda (Arena89: her çekimde ana iş parçacığında ~280 ms donma → izlerken takılıyordu)
            System.Threading.Tasks.Task.Run(() =>
            {
                int w2 = w / 2, h2 = h / 2; var half = new Color32[w2 * h2];
                for (int y = 0; y < h2; y++) for (int x = 0; x < w2; x++) half[y * w2 + x] = px[(y * 2) * w + x * 2];
                File.WriteAllBytes(f, AutoPlay.Png(half, w2, h2));
            });
        }

        string dumpedMap;
        /// <summary>Performans dökümü (3.12): sahnedeki üçgenleri mesh adına göre (örnek sayısı × üçgen), parçacık sistemlerini
        /// ve ışıkları ada göre toplar; en ağır 18'er kalem log'a yazılır.</summary>
        static long Tris(Mesh m) { long n = 0; for (int i = 0; i < m.subMeshCount; i++) n += (long)m.GetIndexCount(i) / 3; return n; }
        void SceneDump()
        {
            var tri = new Dictionary<string, long>(); var cnt = new Dictionary<string, int>();
            void Add(string k, long t) { tri[k] = (tri.TryGetValue(k, out var v) ? v : 0) + t; cnt[k] = (cnt.TryGetValue(k, out var c) ? c : 0) + 1; }
            foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (mf.sharedMesh == null || r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                Add(mf.sharedMesh.name + (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off ? "*" : ""), Tris(mf.sharedMesh));
            }
            foreach (var sm in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
                if (sm.sharedMesh != null && sm.gameObject.activeInHierarchy) Add("skin:" + sm.sharedMesh.name, Tris(sm.sharedMesh));
            foreach (var tr in FindObjectsByType<Terrain>(FindObjectsSortMode.None)) Add("terrain:" + tr.name + " detail=" + tr.detailObjectDensity + " pix=" + tr.heightmapPixelError, 0);
            var keys = new List<string>(tri.Keys); keys.Sort((a, b) => tri[b].CompareTo(tri[a]));
            long total = 0; foreach (var k in keys) total += tri[k];
            Note($"DUMP meshes total={total / 1000}k kinds={keys.Count} (* = gölge düşürür)");
            for (int i = 0; i < Mathf.Min(18, keys.Count); i++) Note($"DUMP   {tri[keys[i]] / 1000,6}k  x{cnt[keys[i]],-3} {keys[i]}");
            var ps = new Dictionary<string, int>();
            foreach (var p in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) { if (!p.gameObject.activeInHierarchy) continue; var k = p.transform.root.name + "/" + p.name; ps[k] = (ps.TryGetValue(k, out var v) ? v : 0) + 1; }
            var pk = new List<string>(ps.Keys); pk.Sort((a, b) => ps[b].CompareTo(ps[a]));
            for (int i = 0; i < Mathf.Min(12, pk.Count); i++) Note($"DUMP   ps x{ps[pk[i]],-3} {pk[i]}");
            var lt = new Dictionary<string, int>();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) { if (!l.isActiveAndEnabled) continue; var k = l.name + (l.shadows != LightShadows.None ? "*" : ""); lt[k] = (lt.TryGetValue(k, out var v) ? v : 0) + 1; }
            var lk = new List<string>(lt.Keys); lk.Sort((a, b) => lt[b].CompareTo(lt[a]));
            for (int i = 0; i < Mathf.Min(10, lk.Count); i++) Note($"DUMP   light x{lt[lk[i]],-3} {lk[i]}");
            var cams = new List<string>();
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.isActiveAndEnabled) cams.Add(c.transform.root.name + "/" + c.name + (c.targetTexture != null ? $"[{c.targetTexture.width}x{c.targetTexture.height}]" : "[ekran]"));
            Note($"DUMP   cameras={cams.Count}: {string.Join(", ", cams)}");
        }

        void Summary()
        {
            Note("===== SUMMARY =====");
            foreach (var c in ChampInfo.All)
            {
                string k = c.ToString();
                wins.TryGetValue(k, out var w); games.TryGetValue(k, out var g); dps.TryGetValue(k, out var d); dpsN.TryGetValue(k, out var n);
                float wr = g > 0 ? (float)w / g : 0.5f;
                Note($"{k,-8} rounds={g} wins={w} winrate={wr:P0}  avg dmg/s={(n > 0 ? d / n : 0):0.0}  power={ChampInfo.Power[c]:0.000}");
                // Dengeleme (-arenaTune): kazanma oranı %50'den saptıkça sınıf gücü yumuşakça düzeltilir (büyük adım yok)
                if (Tune && g >= 2) ChampInfo.Power[c] = Mathf.Clamp(ChampInfo.Power[c] * Mathf.Clamp(1f + 0.5f * (0.5f - wr), 0.88f, 1.12f), 0.6f, 1.6f);
            }
            foreach (var kv in pairWins) Note($"   pair {kv.Key} = {kv.Value}");
            if (Tune) { PlayerPrefs.SetString(ChampInfo.TuneKey, ChampInfo.TuneString()); PlayerPrefs.Save(); Note("TUNE -> " + ChampInfo.TuneString()); }
            Note($"escapes={escapes}");
            Note($"hitches={hitchCount}");
        }
    }
}
