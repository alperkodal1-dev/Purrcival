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
        string outDir;
        int shot, maxMatches;
        float skill;
        readonly Dictionary<string, int> wins = new Dictionary<string, int>();
        readonly Dictionary<string, int> games = new Dictionary<string, int>();
        readonly Dictionary<string, int> pairWins = new Dictionary<string, int>();
        /// <summary>-weaponProbe: her maçın ilk turunda oyuncu sınıfının bütün eylemleri yakın çekimle (silah tutuşu incelemesi).</summary>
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
            log = new StreamWriter(Path.Combine(outDir, "arena_log.txt"), false) { AutoFlush = true };
            Application.logMessageReceived += OnLog;
            Note($"ARENABOT matches={maxMatches} skill={skill} speed={GameManager.Speed}");
            StartCoroutine(Run());
        }

        void OnDestroy() { Application.logMessageReceived -= OnLog; log?.Dispose(); }

        void Update()
        {
            if (m == null) return;
            float udt = Time.unscaledDeltaTime;
            // Kare donması: 100 ms'den uzun kare (yükleme ekranları dışında) kaydedilir
            if (udt > 0.1f && Time.realtimeSinceStartup > 8f && m.phase != ArenaMatch.Phase.Loading)
            {
                hitchCount++;
                string ph = m.phase.ToString();
                Note($"HITCH {udt * 1000f:0}ms phase={ph}");
                lastHitchPhase = ph;
            }
            if (!Pro) return;
            var p = m.player; var e = m.enemy;
            if (p == null || p.unit == null) return;
            ProCamera(p, e, udt);
            if (m.FightOn)
            {
                Stall(p, ref stallP, udt);
                if (e != null && e.unit != null) Stall(e, ref stallE, udt);
                if (Time.time > nextFightShot) { nextFightShot = Time.time + 9f; Shot($"pro_savas{++fightShotN}"); }
            }
            else { stallP = stallE = 0f; }
        }

        /// <summary>İnsan gibi fare: rakip görünürse kamerayı rakibe çevirir (hızlı ama sınırlı dönüş, hafif titreme), görünmüyorsa çevreyi tarar.</summary>
        void ProCamera(ArenaFighter p, ArenaFighter e, float dt)
        {
            var cam = ArenaCamera.I;
            if (cam == null || cam.IsInspecting || cam.target != p.transform) return;
            float want = cam.yaw, wantPitch = 16f, wantZoom = 12f;
            bool see = e != null && e.unit != null && !e.unit.Dead && p.CanSee(e.unit);
            if (see)
            {
                var d = e.unit.Pos - p.unit.Pos; d.y = 0f; float dist = d.magnitude;
                want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                wantZoom = dist < 5f ? 9.5f : dist < 14f ? 12.5f : 15.5f;   // yakın dövüşte içeri, menzilde dışarı
                wantPitch = dist < 5f ? 14f : 20f;
            }
            else if (m.FightOn)
            {
                // Rakip gizlide: kamerayı yavaşça döndürerek arar (oyuncu "etrafı kollar")
                want = cam.yaw + camScanDir * 70f * dt * 6f;
                camNoiseT -= dt; if (camNoiseT <= 0f) { camNoiseT = UnityEngine.Random.Range(1.5f, 3.5f); if (UnityEngine.Random.value < 0.4f) camScanDir = -camScanDir; }
                wantZoom = 14f; wantPitch = 24f;
            }
            else { want = p.transform.eulerAngles.y; wantZoom = 11f; }
            // Fare: hedefe doğru ivmeli dönüş (en fazla ~300°/sn), küçük el titremesi
            float diff = Mathf.DeltaAngle(cam.yaw, want);
            float maxV = 300f;
            camYawVel = Mathf.Lerp(camYawVel, Mathf.Clamp(diff * 6f, -maxV, maxV), 1f - Mathf.Exp(-dt * 10f));
            float yaw = cam.yaw + camYawVel * dt + Mathf.PerlinNoise(Time.unscaledTime * 0.7f, 3.1f) * 0.6f - 0.3f;
            float pitch = Mathf.Lerp(cam.pitch, wantPitch, 1f - Mathf.Exp(-dt * 3f));
            float zoom = Mathf.Lerp(cam.zoom, wantZoom, 1f - Mathf.Exp(-dt * 2f));
            cam.BotLook(yaw, pitch, zoom);
        }

        static string NearObs(Vector3 p)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var o in World.Obstacles)
                if (o.active && KS.FlatDist(p, o.p) < o.r + 1.5f)
                    sb.Append($"[({o.p.x:0.0},{o.p.z:0.0}) r{o.r:0.00} y{(o.yMin < -900f ? "-" : o.yMin.ToString("0.0"))}..{(o.yMax > 900f ? "-" : o.yMax.ToString("0.0"))}{(o.tag != null ? " " + o.tag.GetType().Name : "")}]");
            return sb.ToString();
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
                if (Time.time > nextStallShot) { nextStallShot = Time.time + 8f; Shot($"takilma_{f.champ}"); }
            }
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
            for (int mi = 0; mi < maxMatches; mi++)
            {
                ArenaSave.Data.champion = ChampInfo.Key(ChampInfo.All[mi % ChampInfo.All.Length]);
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
            if (round == 1 && WeaponProbeOn) yield return WeaponProbe(p, e, mi);
            // Kapı
            while (m.phase == ArenaMatch.Phase.Prep) yield return null;
            float gateT = Time.time;
            yield return new WaitForSeconds(2.5f);
            Shot($"m{mi + 1}r{round}_kapi");
            yield return Overview($"m{mi + 1}r{round}_genel");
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
                        Note($"   DIAG {ff.champ} pos=({ff.unit.Pos.x:0},{ff.unit.Pos.z:0}) hp={ff.unit.hp / ff.unit.maxHp:P0} tgt={(ff.target != null ? ff.target.name : "-")} mt={(ff.moveTarget.HasValue ? "y" : "n")} wd={ff.wantDir.magnitude:0.0} lock={ff.lockT:0.0} cast={ff.castingSpell} root={ff.rootT:0.0} fear={ff.fearT:0.0} stl={ff.unit.stealthed} stun={ff.unit.stunTime:0.0} spd={ff.unit.CurrentSpeed:0.0} brain={(ff.brain != null ? ff.brain.state : "null")} ap={ff.autopilot} anim={(ff.unit.rig != null ? ff.unit.rig.StateName() : "-")} as={(ff.unit.rig != null && ff.unit.rig.animator != null ? ff.unit.rig.animator.speed : 0f):0.00} mv={(ff.unit.rig != null ? ff.unit.rig.MeasuredSpeed : 0f):0.0} slide={(ff.unit.rig != null ? ff.unit.rig.slideSec : 0f):0.0} idleMove={(ff.unit.rig != null ? ff.unit.rig.idleMoveSec : 0f):0.0}");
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
                yield return ProbeShots(p, $"m{mi + 1}_silah_{who}_{a.id}", new[] { 0.15f, 0.45f, 0.9f });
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
            int w2 = w / 2, h2 = h / 2; var half = new Color32[w2 * h2];
            for (int y = 0; y < h2; y++) for (int x = 0; x < w2; x++) half[y * w2 + x] = px[(y * 2) * w + x * 2];
            File.WriteAllBytes(f, AutoPlay.Png(half, w2, h2));
            Note("shot " + Path.GetFileName(f));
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
