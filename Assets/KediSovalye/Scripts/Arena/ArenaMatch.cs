using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Arena modunun beyni (hikâyeden ayrı): lobi → sıra (eşleşme) → yükleme ekranı → bekleme odası geri sayımı →
    /// kapılar açılır → dövüş (minyonlar, Brute) → tur sonu. Üç turdan iki alan kazanır; puan ve Ay Sikkesi verilir.
    /// GameManager.StartArena bu bileşeni seviye kökü olarak kurar; ana menüye dönünce kökle birlikte silinir.
    /// </summary>
    public class ArenaMatch : MonoBehaviour
    {
        public static ArenaMatch I;
        public enum Phase { Lobby, Queue, Loading, Prep, Fight, RoundOver, MatchOver }
        public Phase phase = Phase.Lobby;

        public static float PrepFirst = 5f, PrepNext = 5f;   // Kullanıcı (4.12 gece): "şimdilik arena bekleme süresini 5 saniye yap, deneme yapıyoruz" — asıl değerler 35 / 20 sn
        public static bool AutoAccept;
        public const float MoonSightDelay = 45f;                         // bot: "maç hazır" penceresini kendiliğinden kabul et
        public const float RoundLimit = 240f;                 // 4 dk sonunda canı (yüzde) fazla olan kazanır
        public const float BarrierFallback = 30f, BarrierMax = 90f;   // bir yarı temizlenince en çok 30 sn, toplamda en çok 90 sn sonra bariyer açılır
        public const int RoundsToWin = 2;                     // 3 tur (en iyi 3)

        public ArenaUI ui;
        public ArenaLayout layout;
        public ArenaMapDef map;
        public ArenaFighter player, enemy;
        readonly List<ArenaMinion> minions = new List<ArenaMinion>();
        public List<ArenaMinion> Minions => minions;
        bool mightTaken;
        public bool BarrierOpen => layout != null && layout.barrier != null && layout.barrier.IsOpen;
        Transform mapRoot, actors;

        public bool ControlEnabled => (phase == Phase.Prep || phase == Phase.Fight) && !ArenaGameMenu.Paused;
        public bool FightOn => phase == Phase.Fight;
        /// <summary>Bot (silah incelemesi): tur saati durur.</summary>
        public static bool HoldClock;
        static int arenaTrack = -1;
        public static string[] ForceMaps; static int forceMapIdx;
        public float PrepElapsed { get; private set; }
        public float PrepLength { get; private set; }
        public float FightTime { get; private set; }
        public int Round { get; private set; }
        public int PlayerWins { get; private set; }
        public float MatchDealtP, MatchTakenP, MatchDealtE, MatchTakenE;
        public int MatchDodgeP, MatchDodgeE, MatchKillsP, MatchKillsE;
        public int EnemyWins { get; private set; }

        // Eşleşilen rakip
        public Champion playerChamp, enemyChamp;
        public string enemyName;
        public int enemyRating;

        static readonly string[] Names = { "Shadowpaw", "Ironmane", "Nightwhisker", "Grimclaw", "Ashfang", "Moonbane", "Thornpelt", "Silvertail", "Duskmaw", "Emberhide", "Frostwhisker", "Rookfang" };

        static bool autoQueued;
        void Awake() { I = this; }

        void Start()
        {
            ui = ArenaUI.Create(transform, this);
            if (ArenaBot.Enabled) gameObject.AddComponent<ArenaBot>();
            ShowLobby();
            if (GameManager.ArenaLaunch && !autoQueued) { autoQueued = true; JoinQueue(); }   // test başlatması: doğrudan sıraya
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            ArenaCamera.Detach();   // hikâye kamerası geri gelir
            World.Clear();
        }

        // ------------------------------------------------------------------ Lobi / sıra
        /// <summary>Puansız arena (lobi sekmesi): puan/seri değişmez, ödül yarım.</summary>
        public static bool Skirmish;

        public void ShowLobby()
        {
            StopAllCoroutines();
            ClearActors();
            if (mapRoot != null) Destroy(mapRoot.gameObject);
            mapRoot = null; layout = null;
            World.Clear();
            phase = Phase.Lobby;
            GameManager.I?.SetState(GameManager.State.Menu);
            AudioFX.PlayMusic("title");
            ui.ShowLobby();
        }

        public void JoinQueue()
        {
            var d = ArenaSave.Data;
            if (ArenaBot.ForcePair != null) d.champion = ArenaBot.ForcePair[0];   // bot hedefli deneme: 1. maç da zorlanır
            playerChamp = ChampInfo.FromKey(d.champion);
            ChampInfo.LoadTune();
            StartCoroutine(QueueCo());
        }

        public void LeaveQueue() { if (phase == Phase.Queue) ShowLobby(); }

        IEnumerator QueueCo()
        {
            phase = Phase.Queue;
            float wait = Random.Range(3.5f, 8f), t = 0f;
            ui.ShowQueue();
            while (t < wait)
            {
                t += Time.unscaledDeltaTime;
                ui.SetQueueTime(t);
                yield return null;
            }
            // Eşleşme: diğer şampiyon, puana yakın rakip
            // Rakip: diğer üç sınıftan biri (bot dengeleme koşusunda sırayla bütün eşleşmeler)
            var others = new System.Collections.Generic.List<Champion>(); foreach (var cc in ChampInfo.All) if (cc != playerChamp) others.Add(cc);
            enemyChamp = ArenaBot.Enabled ? others[ArenaBot.PairIndex++ % others.Count] : others[Random.Range(0, others.Count)];
            if (ArenaBot.ForcePair != null) foreach (var cc in ChampInfo.All) if (ChampInfo.Key(cc) == ArenaBot.ForcePair[1]) enemyChamp = cc;
            enemyName = Names[Random.Range(0, Names.Length)];
            enemyRating = Mathf.Max(800, ArenaSave.Data.rating + Random.Range(-70, 71));
            // WoW "Arena maçın hazır" penceresi: Enter Arena / Leave Queue; 10 sn sonra kendiliğinden girer
            int choice = 0;
            ui.ShowFound(() => choice = 1, () => choice = -1);
            const float AcceptTime = 10f;
            float at = 0f;
            while (choice == 0 && at < (AutoAccept ? 1f : AcceptTime))
            {
                at += Time.unscaledDeltaTime;
                ui.SetFoundTimer(1f - at / AcceptTime, AcceptTime - at);
                yield return null;
            }
            if (choice < 0) { ShowLobby(); yield break; }
            AudioFX.Play("click", 0.7f, 0);
            yield return UI.I.FadeTo(1f, 0.3f);
            StartCoroutine(UI.I.FadeTo(0f, 0.4f));
            yield return LoadingCo();
        }

        // ------------------------------------------------------------------ Yükleme ekranı
        IEnumerator LoadingCo()
        {
            phase = Phase.Loading;
            var d = ArenaSave.Data;
            int idx;
            do idx = Random.Range(0, ArenaMaps.All.Length); while (ArenaMaps.All.Length > 1 && idx == d.lastMap);
            // Bot: harita sırası zorlanabilir (-arenaMaps frostpeak,gnawrath,...): yeni düzenler ilk koşuda görülsün
            if (ForceMaps != null && ForceMaps.Length > 0)
            {
                string want = ForceMaps[forceMapIdx++ % ForceMaps.Length];
                for (int i = 0; i < ArenaMaps.All.Length; i++) if (ArenaMaps.All[i].id == want) { idx = i; break; }
            }
            d.lastMap = idx; ArenaSave.Save();
            map = ArenaMaps.All[idx];
            ui.ShowLoading(map);
            float shown = 0f;
            ui.SetLoading(0.05f);
            yield return null; yield return null;   // ekran çizilsin
            // Asıl kurulum (ekran kapalıyken)
            if (mapRoot != null) Destroy(mapRoot.gameObject);
            mapRoot = new GameObject("ArenaMap").transform;
            mapRoot.SetParent(transform, false);
            layout = ArenaMaps.Build(mapRoot, map, Vector3.zero);
            Solidify.Clear();   // engeller elle eklendi (Solidify kapı parmaklıklarını kalıcı engel yapardı)
            LevelBuilder.ApplySky(map.sky);
            AudioFX.PlayAmbience(map.ambience);
            AudioFX.StepKind = "step_rock";
            // Yükleme çubuğu: kurallar tek tek okunabilsin diye en az LoadingMinTime (kullanıcı 5.12)
            float minT = ui.LoadingMinTime;
            while (shown < minT)
            {
                shown += Time.unscaledDeltaTime;
                ui.SetLoading(Mathf.Clamp01(0.15f + shown / minT * 0.85f));
                yield return null;
            }
            yield return UI.I.FadeTo(1f, 0.35f);
            PlayerWins = 0; EnemyWins = 0; Round = 0;
            MatchDealtP = MatchTakenP = MatchDealtE = MatchTakenE = 0f; MatchDodgeP = MatchDodgeE = MatchKillsP = MatchKillsE = 0;
            StartCoroutine(RoundCo());
        }

        // ------------------------------------------------------------------ Tur
        IEnumerator StealthOpenLater()
        {
            yield return null; yield return null;   // rig ve modeller kurulsun (gizlilik malzemesi modele uygulanır)
            foreach (var f in new[] { player, enemy })
                if (f != null && f.IsRogue && !f.unit.Dead) f.EnterStealth();
        }

        IEnumerator RoundCo()
        {
            Round++;
            ClearActors();
            foreach (var g in new[] { layout.gateSouth, layout.gateNorth }) g.Close();
            layout.barrier?.Close();
            mightTaken = false; barrierCounting = false;
            actors = new GameObject("Actors").transform;
            actors.SetParent(transform, false);

            string myName = ChampInfo.Name(playerChamp);
            player = ArenaFighter.Spawn(playerChamp, true, layout.spawnSouth, 0f, actors, myName);
            enemy = ArenaFighter.Spawn(enemyChamp, false, layout.spawnNorth, 180f, actors, enemyName);
            player.match = enemy.match = this;
            player.foe = enemy; enemy.foe = player;
            player.homeHalf = -1; enemy.homeHalf = 1;
            float skill = Mathf.Clamp((enemyRating - 900f) / 1300f, 0.15f, 0.95f);
            enemy.brain = new ArenaBrain(enemy, skill);
            // Kullanıcı (3.12): Rogue her tura gizlilikte başlar (WoW arenası gibi) ve oyununu açılışa göre kurar
            StartCoroutine(StealthOpenLater());

            // WoW kamerası: karakterin arkasında, kapıya (arenaya) bakar
            var acam = ArenaCamera.Attach();
            ArenaCamera.ArenaCenter = layout.center; ArenaCamera.ArenaLimit = layout.ringR + 2.0f;
            acam.Follow(player.transform, true);
            GameManager.I?.SetState(GameManager.State.Playing);
            ui.ShowHUD();

            PrepLength = Round == 1 ? PrepFirst : PrepNext;
            PrepElapsed = 0f;
            phase = Phase.Prep;
            AudioFX.PlayMusic("title");
            yield return UI.I.FadeTo(0f, 0.6f);
            ui.Banner(Round == 1 ? "Round 1" : "Round " + Round + "   " + PlayerWins + " : " + EnemyWins, 2.2f);
            ui.ShowBriefing(true);   // WoW hedef takipçisi gibi kısa arena kuralları (yalnız hazırlıkta)

            int lastShown = -1;
            while (true)
            {
                PrepElapsed += Time.deltaTime / Mathf.Max(0.01f, GameManager.Speed);   // gerçek saniye (oyun hızı 0.85)
                float left = PrepLength - PrepElapsed;
                int shown = Mathf.Max(1, Mathf.CeilToInt(left));
                if (shown != lastShown)
                {
                    lastShown = shown;
                    ui.SetCountdown(shown);
                    if (shown <= 5) AudioFX.Play("click", 0.8f, 0);
                    if (shown == 60) ui.RaidWarning("One minute until the Arena battle begins!");
                    if (shown == 30) ui.RaidWarning("Thirty seconds until the Arena battle begins!");
                    if (shown == 15) ui.RaidWarning("Fifteen seconds until the Arena battle begins!");
                }
                if (left <= 1f) break;   // geri sayım 1'e ulaştı: kapılar açılır
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);   // "1" ekranda bir an kalsın
            ui.SetCountdown(0);
            ui.CloseInspect();
            if (!player.classBuff) player.ApplyClassBuff();
            if (!enemy.classBuff) enemy.ApplyClassBuff();
            layout.gateSouth.Open(); layout.gateNorth.Open();
            phase = Phase.Fight;
            FightTime = 0f;
            // Gerilimli, davullu arena müziği (her tur sıradaki parça; aynı parça art arda gelmez)
            arenaTrack = (arenaTrack + 1 + Random.Range(0, AudioFX.ArenaThemes.Length - 1)) % AudioFX.ArenaThemes.Length;
            AudioFX.PlayMusic(AudioFX.ArenaThemes[arenaTrack]);
            ui.Banner("FIGHT!", 1.4f);
            ui.RaidWarning("The Arena battle has begun!  A Moonstone Guardian rises in each half — slay yours first for Brute's Might!");
            AudioFX.Play("roar", 0.6f, 0);

            // İki yarıya toplu minyon grubu: Brute + 3 fare, iki yan kapıdan birlikte girer
            SpawnPack(-1); SpawnPack(1);
            ui.ShowBriefing(false);
            float firstClear = -1f, hiddenFor = 0f;
            while (!player.unit.Dead && !enemy.unit.Dead && FightTime < RoundLimit)
            {
                if (!HoldClock) FightTime += Time.deltaTime;   // bot silah incelemesi sırasında tur süresi akmaz
                // Moon Sight (kullanıcı, 5.12): biri 45 sn kesintisiz gizli kalırsa iki yanda birer küre belirir; alan gizliyi görür.
                // Küre alınınca ya da gizli açığa çıkınca sayaç sıfırlanır; tekrar 45 sn saklanırsa yine çıkar.
                if (player.unit.stealthed || enemy.unit.stealthed) hiddenFor += Time.deltaTime; else hiddenFor = 0f;
                if (hiddenFor >= MoonSightDelay && ArenaMoonSight.All.Count == 0)
                {
                    hiddenFor = 0f;
                    float R = layout.ringR;
                    ArenaMoonSight.Spawn(layout.center + new Vector3(R * 0.45f, 0, 0), actors, this);   // yan siperin önünde (arkasında ulaşılamıyordu)
                    ArenaMoonSight.Spawn(layout.center - new Vector3(R * 0.45f, 0, 0), actors, this);
                    ui.RaidWarning("Moon Sight orbs have appeared on the flanks!", KS.Hex("9fc2ff"));
                }
                if (!BarrierOpen && !barrierCounting)
                {
                    bool s = PackCleared(-1), n = PackCleared(1);
                    if ((s || n) && firstClear < 0f)
                    {
                        firstClear = FightTime;
                        if (!(s && n)) ui.RaidWarning("The barrier falls in " + BarrierFallback.ToString("0") + " seconds.");
                    }
                    if ((s && n) || (firstClear >= 0f && FightTime - firstClear >= BarrierFallback) || FightTime >= BarrierMax) OpenBarrier();
                }
                yield return null;
            }

            // Kazanan
            bool playerWon;
            if (player.unit.Dead != enemy.unit.Dead) playerWon = enemy.unit.Dead;
            else playerWon = player.unit.hp / player.unit.maxHp >= enemy.unit.hp / enemy.unit.maxHp;
            phase = Phase.RoundOver;
            if (playerWon) PlayerWins++; else EnemyWins++;
            var winner = playerWon ? player : enemy;
            winner.Celebrate();
            foreach (var mi in minions) if (mi != null && !mi.unit.Dead) mi.unit.invulnerable = 99f;
            AudioFX.Play(playerWon ? "levelup" : "die", 0.9f, 0);
            bool timeout = !player.unit.Dead && !enemy.unit.Dead;
            // Maç skor tablosu (WoW arena sonu tablosu): tur tur topla
            MatchDealtP += player.DealtTotal; MatchTakenP += player.taken; MatchDodgeP += player.dodges;
            MatchDealtE += enemy.DealtTotal; MatchTakenE += enemy.taken; MatchDodgeE += enemy.dodges;
            if (enemy.unit.Dead) MatchKillsP++;
            if (player.unit.Dead) MatchKillsE++;
            ui.Banner((playerWon ? "Round won" : "Round lost") + (timeout ? " (time)" : "") + "   " + PlayerWins + " : " + EnemyWins, 3f);
            yield return new WaitForSeconds(3.6f);
            if (PlayerWins >= RoundsToWin || EnemyWins >= RoundsToWin) { FinishMatch(PlayerWins > EnemyWins); yield break; }
            yield return UI.I.FadeTo(1f, 0.5f);
            StartCoroutine(RoundCo());
        }

        void FinishMatch(bool won)
        {
            phase = Phase.MatchOver;
            GameManager.I?.SetState(GameManager.State.Menu);
            var d = ArenaSave.Data;
            int oldRating = d.rating, oldRank = ArenaRanks.IndexOf(d.bestRating);
            // Skirmish (3.12): puan, seri ve galibiyet sayısı değişmez; sikke yarım
            if (!Skirmish) { d.winStreak = won ? d.winStreak + 1 : 0; d.bestStreak = Mathf.Max(d.bestStreak, d.winStreak); }
            int delta = Skirmish ? 0 : ArenaRewards.RatingDelta(d.rating, enemyRating, won, d.winStreak);
            int coins = ArenaRewards.Coins(won, PlayerWins);
            if (Skirmish) coins = Mathf.Max(1, coins / 2);
            d.rating = Mathf.Max(0, d.rating + delta);
            d.bestRating = Mathf.Max(d.bestRating, d.rating);
            d.moonCoins += coins;
            if (!Skirmish) { if (won) d.wins++; else d.losses++; }
            ArenaSave.Save();
            bool rankUp = ArenaRanks.IndexOf(d.bestRating) > oldRank;
            AudioFX.PlayMusic(won ? "ending" : "gameover");
            ui.ShowResults(won, oldRating, delta, coins, rankUp);
        }

        /// <summary>Arena158: oyun menüsünden "Arenadan Ayrıl" — maç olduğu yerde biter, yenilgi sayılır (WoW'da arenadan çıkmak gibi).</summary>
        public void Forfeit()
        {
            if (phase != Phase.Prep && phase != Phase.Fight && phase != Phase.RoundOver) return;
            StopAllCoroutines();   // tur döngüsü (yarım kalmış karartma dahil)
            StartCoroutine(UI.I.FadeTo(0f, 0.3f));
            if (player != null) { MatchDealtP += player.DealtTotal; MatchTakenP += player.taken; MatchDodgeP += player.dodges; }
            if (enemy != null) { MatchDealtE += enemy.DealtTotal; MatchTakenE += enemy.taken; MatchDodgeE += enemy.dodges; enemy.Celebrate(); }
            EnemyWins = RoundsToWin;
            FinishMatch(false);
        }

        public void QueueAgain() { StartCoroutine(AgainCo()); }
        IEnumerator AgainCo()
        {
            yield return UI.I.FadeTo(1f, 0.3f);
            ClearActors();
            if (mapRoot != null) Destroy(mapRoot.gameObject);
            mapRoot = null; layout = null;
            World.Clear();
            StartCoroutine(UI.I.FadeTo(0f, 0.3f));
            JoinQueue();
        }

        void SpawnPack(int side)
        {
            // Kullanıcı (5.12): Guardian bekleme odasının çıkışının hemen önünde, açık alanda doğar ve yerinden kıpırdamaz
            var gate = side < 0 ? layout.gateSouth : layout.gateNorth;
            var gp = gate != null ? gate.transform.position : (side < 0 ? layout.packSouth : layout.packNorth);
            // Kullanıcı (5.12): kapının dibinde oyuncu ne olduğunu anlamadan burun buruna geliyordu → kapı ile bariyerin
            // arasındaki açık alanda (kapıdan ~%60 uzak), altında parlayan işaret dairesi
            float gd = KS.FlatDist(gp, layout.center);
            var home = World.Resolve(gp + (layout.center - gp).Flat().normalized * Mathf.Min(14f, gd * 0.6f), 1.4f);
            // Köprülü harita: kapıdan ortaya giden eksende köprü rampası var → Guardian rampanın yanına (nokta simetrik)
            if (layout.bridge) home = World.Resolve(home + Vector3.right * (side < 0 ? 11.5f : -11.5f), 1.4f);
            // Arena48 bot/kullanıcı: Guardian altındaki işaret halkası + dolgu yarım kubbe gibi görünüyordu ("karakterin ortasındaki halka") → kaldırıldı
            var entries = new[] { home };
            // Kullanıcı (5.12): fareler kaldırıldı — her tarafta yalnız Guardian (eski Brute'un mekanikleriyle). İlk kesen buff'ı alır.
            var gmi = ArenaMinion.Spawn(true, entries[0], home, side, actors, this);
            minions.Add(gmi);
        }

        bool PackCleared(int side)
        {
            foreach (var mi in minions) if (mi != null && mi.side == side && !mi.unit.Dead) return false;
            return true;
        }

        bool barrierCounting;
        IEnumerator BarrierCountdown()
        {
            barrierCounting = true;
            for (int n = 3; n >= 1; n--)
            {
                if (!FightOn) yield break;
                ui.Banner(n.ToString(), 0.6f);
                AudioFX.Play("click", 0.8f, 0);
                yield return new WaitForSeconds(1f);
            }
            barrierCounting = false;
            OpenBarrier();
        }

        void OpenBarrier()
        {
            if (layout.barrier == null || layout.barrier.IsOpen) return;
            layout.barrier.Open();
            ui.Banner("THE BARRIER FALLS!", 1.8f);
            AudioFX.Play("roar", 0.8f, 0);
        }

        // ------------------------------------------------------------------ Olaylar
        public void OnMinionKilled(ArenaMinion mi, Unit killer)
        {
            var f = killer != null ? killer.GetComponent<ArenaFighter>() : null;
            if (f == null) return;
            if (mi.brute)
            {
                if (mightTaken) return;   // sadece ilk öldürülen Brute güç verir
                mightTaken = true;
                // Kural (kullanıcı): Brute'unu ilk kesen buff'ı alır, bariyer hemen kalkar, rakibin Brute'u yok olur
                foreach (var other in minions.ToArray())
                    if (other != null && other != mi && other.brute && !other.unit.Dead) other.Vanish();
                // Kullanıcı (5.12): kesildikten sonra 3 sn sayılır, sonra bariyer düşer (gizlenmek, hazırlanmak için)
                StartCoroutine(BarrierCountdown());
                f.bruteMight = true; f.mightT = ArenaFighter.MightDur;
                var gold = new Color(1f, 0.8f, 0.35f);
                Fx.Pillar(f.unit.Pos, gold, 8f, 1f, 1.6f);
                Fx.Burst(f.unit.Pos + Vector3.up, gold, 40, 3f, 0.3f, 1f, -0.4f, true, 0.6f);
                FloatingText.Show(f.unit.Pos + Vector3.up * (f.unit.hpBarHeight + 0.6f), "BRUTE'S MIGHT +10%", gold, 1.2f);
                AudioFX.Play("levelup", 0.7f, 0);
                // Tek, net duyuru: kim aldı + neye dikkat etmeli (aura ve buff simgesi de gösterir)
                if (f.isPlayer) ui.RaidWarning("You slew your Guardian first! Brute's Might: +10% damage for 20 s", gold);
                else ui.RaidWarning(f.displayName + " slew their Guardian first! +10% damage for 20 s — kite, hide or stall until it fades.", KS.Hex("ff7a5a"));
            }
            else
            {
                f.unit.Heal(f.unit.maxHp * 0.06f);
                if (f.IsWarrior) f.Gain(15f); else f.resource = Mathf.Min(f.maxResource, f.resource + 15f);
            }
        }

        void ClearActors()
        {
            foreach (var mi in minions) if (mi != null) Destroy(mi.gameObject);
            minions.Clear();
            if (actors != null) Destroy(actors.gameObject);
            actors = null; player = null; enemy = null;
            ArenaFighter.All.Clear();
        }
    }
}
