using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Oyunun beyni: açılış, ana menü, bölüm yükleme, oyun durumu, kayıt.
    /// Sahneye bir şey koymaya gerek yoktur: oyun başlarken kendini otomatik oluşturur.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public enum State { Title, Playing, Dialogue, Menu, Cutscene, GameOver, Results }

        public static GameManager I;
        public State state = State.Title;
        public static bool Paused;
        public static bool CanControl => I != null && I.state == State.Playing && !Paused;
        public static bool Simulating => I != null && I.state == State.Cutscene;

        /// <summary>Bölüm sırası. Ara bölümde oyuncu Aldric'i yönetir.</summary>
        public static readonly Type[] ChapterOrder = { typeof(Chapter1), typeof(Chapter2), typeof(AldricChapter), typeof(Chapter3), typeof(Chapter4) };
        public static readonly string[] ChapterNames = { "I · Pawhaven Kuşatması", "II · Fısıldayan Orman Tapınağı", "Ara Bölüm · Aldric'in Yemini", "III · Gnawrath'ın Kalesi", "IV · Tutulma" };

        public int Chapter { get; private set; }
        public ChapterBase current;
        GameObject levelRoot, titleStage;
        float chapterTime;
        int chestsThisChapter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("GameManager");
            DontDestroyOnLoad(go);
            go.AddComponent<GameManager>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
            SaveSystem.Load();
            AudioFX.Create();
            CameraRig.Create();
            UI.Create();
            PortraitStudio.Create();
        }

        void Start() => ShowTitle();

        void Update()
        {
            if (state == State.Playing) chapterTime += Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (state == State.Playing) Pause(!Paused);
                else if (state == State.Menu && Paused) Pause(false);
            }
        }

        public void SetState(State s) => state = s;

        public void Pause(bool on)
        {
            Paused = on;
            Time.timeScale = on ? 0f : 1f;
            UI.I.ShowPause(on);
        }

        // ------------------------------------------------------------------ Ana menü
        public void ShowTitle()
        {
            Paused = false; Time.timeScale = 1f;
            ClearLevel();
            state = State.Title;
            BuildTitleStage();
            AudioFX.PlayMusic("title");
            UI.I.ShowTitle();
        }

        void BuildTitleStage()
        {
            if (titleStage != null) Destroy(titleStage);
            titleStage = new GameObject("TitleStage");
            var c = new Vector3(2000, 0, 0);
            titleStage.transform.position = c;
            LevelBuilder.ApplyTheme(LevelBuilder.Forest);
            RenderSettings.fogStartDistance = 12; RenderSettings.fogEndDistance = 40;
            var stone = Mat.Lit(Color.white, 0, 0.25f, default, Tex.Stone(3, KS.Hex("3a3d44"), KS.Hex("6b6f78"), 4));
            KS.Part(titleStage.transform, KS.Cylinder, stone, new Vector3(0, 0.25f, 0), new Vector3(3.2f, 0.25f, 3.2f));
            KS.Part(titleStage.transform, MeshGen.Torus(1.6f, 0.06f), Mat.Lit(KS.Hex("bfe0ff"), 0, 1, KS.Hex("3d8cff") * 2f), new Vector3(0, 0.5f, 0), Vector3.one, shadows: false);
            KS.Part(titleStage.transform, MeshGen.Ground(60, 60, 4), Mat.Lit(KS.Hex("1c2a24"), 0, 0.1f), Vector3.zero, Vector3.one, shadows: false);
            var heroGo = new GameObject("TitleHero");
            heroGo.transform.SetParent(titleStage.transform, false);
            heroGo.transform.localPosition = new Vector3(0, 0.5f, 0);
            heroGo.transform.localRotation = Quaternion.Euler(0, 180, 0);
            Models.CatKnight(heroGo.transform, new Models.CatOpts { swordId = SaveSystem.Data.equipped });
            var r = new KS.Rng(5);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2;
                Props.Tree(titleStage.transform, c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r.Range(9, 14), r, true);
            }
            World.Clear();
            Fx.Loop(titleStage.transform, new Vector3(0, 1.5f, 0), new Color(0.6f, 0.9f, 1f, 0.7f), 18, 0.25f, 0.12f, 6f, -0.03f, 6f, true);
            var key = new GameObject("titleLight").AddComponent<Light>();
            key.transform.SetParent(titleStage.transform, false);
            key.transform.localPosition = new Vector3(2.5f, 3.5f, -3f);
            key.type = LightType.Point; key.range = 12; key.intensity = 3f; key.color = KS.Hex("bfe0ff");
            CameraRig.I.target = null;
            CameraRig.I.Orbit(c + Vector3.up * 1.6f, 6.5f);
        }

        // ------------------------------------------------------------------ Bölümler
        public void NewGame()
        {
            SaveSystem.NewGame();
            StartChapter(0);
        }

        public void Continue() => StartChapter(Mathf.Clamp(SaveSystem.Data.currentChapter, 0, ChapterOrder.Length - 1));

        public void StartChapter(int index)
        {
            StopAllCoroutines();
            Paused = false; Time.timeScale = 1f;
            if (titleStage != null) Destroy(titleStage);
            ClearLevel();
            Chapter = index;
            SaveSystem.Data.currentChapter = index;
            SaveSystem.Save();
            chapterTime = 0; chestsThisChapter = 0;

            levelRoot = new GameObject("Level_" + index);
            current = (ChapterBase)levelRoot.AddComponent(ChapterOrder[index]);
            current.Init(1000 + index * 77);
            current.Build();
            bool asAldric = current is AldricChapter;
            var hero = Hero.Spawn(current.heroSpawn, current.heroYaw, asAldric);
            hero.unit.Died += (u, k) => StartCoroutine(HeroDied());
            CameraRig.I.target = hero.transform;
            CameraRig.I.SnapTo(hero.transform.position);
            PostFX.I?.SetFlashback(asAldric);
            PostFX.I?.SetEclipse(false);
            PortraitStudio.I?.SetHero(asAldric);
            AudioFX.PlayMusic(current.Music);
            UI.I.ShowHUD(hero);
            StartCoroutine(RunChapter());
        }

        IEnumerator RunChapter()
        {
            state = State.Cutscene;
            yield return UI.I.ChapterCard(current.Title, current.Subtitle);
            state = State.Playing;
            yield return current.Run();
        }

        void ClearLevel()
        {
            if (levelRoot != null) Destroy(levelRoot);
            if (Hero.I != null) Destroy(Hero.I.gameObject);
            foreach (var u in new List<Unit>(Unit.All)) if (u) Destroy(u.gameObject);
            Unit.All.Clear();
            Interactable.All.Clear();
            World.Clear();
            current = null;
            UI.I?.SetBoss(null);
        }

        public void CompleteChapter()
        {
            if (state == State.Results) return;
            StartCoroutine(CompleteCo());
        }

        IEnumerator CompleteCo()
        {
            state = State.Results;
            var d = SaveSystem.Data;
            int next = Chapter + 1;
            d.unlockedChapter = Mathf.Max(d.unlockedChapter, Mathf.Min(next, ChapterOrder.Length - 1));
            d.currentChapter = Mathf.Min(next, ChapterOrder.Length - 1);
            SaveSystem.Save();
            AudioFX.Play("levelup", 0.9f, 0);
            bool last = next >= ChapterOrder.Length;
            bool done = false;
            UI.I.ShowResults(current.Title + " — " + current.Subtitle, chapterTime, chestsThisChapter, last, () => done = true);
            while (!done) yield return null;
            if (last) { yield return UI.I.Credits(); ShowTitle(); }
            else StartChapter(next);
        }

        IEnumerator HeroDied()
        {
            state = State.GameOver;
            yield return new WaitForSeconds(1.6f);
            UI.I.ShowGameOver();
        }

        public void RetryChapter() => StartChapter(Chapter);

        public void OnChestOpened(Chest c) { chestsThisChapter++; }

        public void OnUltiUsed()
        {
            PostFX.I?.Flash(0.6f);
        }

        /// <summary>Hikâye sahneleri sırasında oyuncu kontrolünü kapat/aç.</summary>
        public void Cutscene(bool on)
        {
            if (state == State.GameOver || state == State.Results) return;
            state = on ? State.Cutscene : State.Playing;
        }
    }
}
