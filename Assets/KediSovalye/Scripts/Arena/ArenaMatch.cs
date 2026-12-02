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

        public const float PrepFirst = 35f, PrepNext = 20f;   // ilk tur 35 sn, sonraki turlar 20 sn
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

        public bool ControlEnabled => phase == Phase.Prep || phase == Phase.Fight;
        public bool FightOn => phase == Phase.Fight;
        public float PrepElapsed { get; private set; }
        public float PrepLength { get; private set; }
        public float FightTime { get; private set; }
        public int Round { get; private set; }
        public int PlayerWins { get; private set; }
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
            ShowLobby();
            if (GameManager.ArenaLaunch && !autoQueued) { autoQueued = true; JoinQueue(); }   // test başlatması: doğrudan sıraya
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            World.Clear();
        }

        // ------------------------------------------------------------------ Lobi / sıra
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
            playerChamp = d.champion == "warrior" ? Champion.Warrior : Champion.Rogue;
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
            enemyChamp = playerChamp == Champion.Rogue ? Champion.Warrior : Champion.Rogue;
            enemyName = Names[Random.Range(0, Names.Length)];
            enemyRating = Mathf.Max(800, ArenaSave.Data.rating + Random.Range(-70, 71));
            AudioFX.Play("gate", 0.6f, 0);
            ui.ShowFound();
            yield return new WaitForSecondsRealtime(2.6f);
            yield return LoadingCo();
        }

        // ------------------------------------------------------------------ Yükleme ekranı
        IEnumerator LoadingCo()
        {
            phase = Phase.Loading;
            var d = ArenaSave.Data;
            int idx;
            do idx = Random.Range(0, ArenaMaps.All.Length); while (ArenaMaps.All.Length > 1 && idx == d.lastMap);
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
            // Yükleme çubuğu: en az 3.5 sn (görsel okunabilsin)
            while (shown < 3.5f)
            {
                shown += Time.unscaledDeltaTime;
                ui.SetLoading(Mathf.Clamp01(0.15f + shown / 3.5f * 0.85f));
                yield return null;
            }
            yield return UI.I.FadeTo(1f, 0.35f);
            PlayerWins = 0; EnemyWins = 0; Round = 0;
            StartCoroutine(RoundCo());
        }

        // ------------------------------------------------------------------ Tur
        IEnumerator RoundCo()
        {
            Round++;
            ClearActors();
            foreach (var g in new[] { layout.gateSouth, layout.gateNorth }) g.Close();
            layout.barrier?.Close();
            mightTaken = false;
            actors = new GameObject("Actors").transform;
            actors.SetParent(transform, false);

            string myName = playerChamp == Champion.Rogue ? "Sir Purrcival" : "Aldric";
            player = ArenaFighter.Spawn(playerChamp, true, layout.spawnSouth, 0f, actors, myName);
            enemy = ArenaFighter.Spawn(enemyChamp, false, layout.spawnNorth, 180f, actors, enemyName);
            player.match = enemy.match = this;
            player.foe = enemy; enemy.foe = player;
            player.homeHalf = -1; enemy.homeHalf = 1;
            float skill = Mathf.Clamp((enemyRating - 900f) / 1300f, 0.15f, 0.95f);
            enemy.brain = new ArenaBrain(enemy, skill);

            var cam = CameraRig.I;
            cam.EndOrbit();
            cam.distance = CameraRig.DefaultDistance;
            cam.target = player.transform;
            cam.SnapTo(player.transform.position);
            GameManager.I?.SetState(GameManager.State.Playing);
            ui.ShowHUD();

            PrepLength = Round == 1 ? PrepFirst : PrepNext;
            PrepElapsed = 0f;
            phase = Phase.Prep;
            AudioFX.PlayMusic("title");
            yield return UI.I.FadeTo(0f, 0.6f);
            ui.Banner(Round == 1 ? "Round 1" : "Round " + Round + "   " + PlayerWins + " : " + EnemyWins, 2.2f);
            if (Round == 1) ui.Toast("Prepare in your room. The gates open when the countdown reaches 1.", UISkin.Parchment);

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
                    if (shown == 15 && !player.classBuff) ui.Toast("Don't forget your " + ArenaFighter.ClassBuffName(playerChamp) + " (B)!", new Color(1f, 0.85f, 0.4f));
                }
                if (left <= 1f) break;   // geri sayım 1'e ulaştı: kapılar açılır
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);   // "1" ekranda bir an kalsın
            ui.SetCountdown(0);
            if (!player.classBuff) player.ApplyClassBuff();
            if (!enemy.classBuff) enemy.ApplyClassBuff();
            layout.gateSouth.Open(); layout.gateNorth.Open();
            phase = Phase.Fight;
            FightTime = 0f;
            AudioFX.PlayMusic("boss");
            ui.Banner("FIGHT!", 1.4f);
            AudioFX.Play("roar", 0.6f, 0);

            // İki yarıya toplu minyon grubu: Brute + 3 fare, iki yan kapıdan birlikte girer
            SpawnPack(-1); SpawnPack(1);
            ui.Toast("Minions storm both halves! Clear yours to bring down the barrier. First Brute slain grants Brute's Might.", new Color(0.8f, 0.65f, 1f));
            float firstClear = -1f;
            while (!player.unit.Dead && !enemy.unit.Dead && FightTime < RoundLimit)
            {
                FightTime += Time.deltaTime;
                if (!BarrierOpen)
                {
                    bool s = PackCleared(-1), n = PackCleared(1);
                    if ((s || n) && firstClear < 0f)
                    {
                        firstClear = FightTime;
                        if (!(s && n)) ui.Toast((s ? "You" : enemyName) + " cleared their minions! The barrier falls in " + BarrierFallback.ToString("0") + " s.", UISkin.Parchment);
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
            int delta = ArenaRewards.RatingDelta(d.rating, enemyRating, won);
            int coins = ArenaRewards.Coins(won, PlayerWins);
            d.rating = Mathf.Max(0, d.rating + delta);
            d.bestRating = Mathf.Max(d.bestRating, d.rating);
            d.moonCoins += coins;
            if (won) d.wins++; else d.losses++;
            ArenaSave.Save();
            bool rankUp = ArenaRanks.IndexOf(d.bestRating) > oldRank;
            AudioFX.PlayMusic(won ? "ending" : "gameover");
            ui.ShowResults(won, oldRating, delta, coins, rankUp);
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
            var home = side < 0 ? layout.packSouth : layout.packNorth;
            var entries = side < 0 ? layout.entrySouth : layout.entryNorth;
            minions.Add(ArenaMinion.Spawn(true, entries[0], home, side, actors, this));
            minions.Add(ArenaMinion.Spawn(false, entries[1], home + new Vector3(2.2f, 0, 0), side, actors, this));
            minions.Add(ArenaMinion.Spawn(false, entries[0] + new Vector3(0, 0, side * 1.5f), home + new Vector3(-2.2f, 0, 0), side, actors, this));
            minions.Add(ArenaMinion.Spawn(false, entries[1] + new Vector3(0, 0, side * 1.5f), home + new Vector3(0, 0, -side * 2.2f), side, actors, this));
        }

        bool PackCleared(int side)
        {
            foreach (var mi in minions) if (mi != null && mi.side == side && !mi.unit.Dead) return false;
            return true;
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
                if (layout.HalfOf(f.unit.Pos) != f.homeHalf)
                {
                    // Karşı yarıda öldürdü: buff hemen düşer (kural)
                    FloatingText.Show(f.unit.Pos + Vector3.up * 3f, "Might lost (enemy half)", new Color(1f, 0.5f, 0.4f), 1f);
                    if (f.isPlayer) ui.Toast("You slew the Brute in enemy territory: its might fades.", new Color(1f, 0.5f, 0.4f));
                    return;
                }
                f.bruteMight = true;
                var gold = new Color(1f, 0.8f, 0.35f);
                Fx.Pillar(f.unit.Pos, gold, 8f, 1f, 1.6f);
                Fx.Burst(f.unit.Pos + Vector3.up, gold, 40, 3f, 0.3f, 1f, -0.4f, true, 0.6f);
                FloatingText.Show(f.unit.Pos + Vector3.up * (f.unit.hpBarHeight + 0.6f), "BRUTE'S MIGHT +20%", gold, 1.2f);
                AudioFX.Play("levelup", 0.7f, 0);
                ui.Toast(f.isPlayer ? "Brute's Might: +20% damage while you stay in your own half!" : f.displayName + " slew the Brute: +20% damage in their half.", gold);
            }
            else
            {
                f.unit.Heal(f.unit.maxHp * 0.06f);
                if (f.IsRogue) f.resource = Mathf.Min(f.maxResource, f.resource + 15f); else f.Gain(15f);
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
