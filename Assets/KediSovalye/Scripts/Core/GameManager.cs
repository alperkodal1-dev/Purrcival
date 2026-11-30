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
        public static readonly string[] ChapterNames = { "I · The Siege of Pawhaven", "II · The Whispering Woods Temple", "Interlude · Aldric's Oath", "III · Gnawrath's Castle", "IV · The Eclipse" };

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
        /// <summary>Ana menü: arkada iki kahramanın yakın çekimi, solda seçenekler.</summary>
        public void ShowTitle()
        {
            StopAllCoroutines();
            Paused = false; Time.timeScale = 1f;
            ClearLevel();
            state = State.Title;
            BuildTitleStage();
            AudioFX.PlayMusic("title");
            UI.I.ShowTitle();
        }

        /// <summary>Hikâye Modu: ilerleme varsa kaldığı bölümden devam, yoksa baştan başlar.</summary>
        public void PlayStory()
        {
            if (SaveSystem.HasProgress) Continue();
            else NewGame();
        }

        void BuildTitleStage()
        {
            if (titleStage != null) Destroy(titleStage);
            titleStage = new GameObject("TitleStage");
            var c = new Vector3(2000, 0, 0);
            var T = titleStage.transform;
            T.position = c;
            // Huzurlu altın saat: yumuşak orman ışığı, hafif sis
            LevelBuilder.ApplyTheme(LevelBuilder.Forest);
            RenderSettings.fogStartDistance = 25; RenderSettings.fogEndDistance = 140;
            LevelBuilder.Backdrop(T, "Pawhaven", 95f, 55f, -4f);

            // Zemin: çimenli tepe ve taş kaide
            KS.Part(T, MeshGen.Ground(200, 200, 6), Mat.Lit(KS.Hex("2f4a2c"), 0, 0.1f), Vector3.zero, Vector3.one, shadows: false);
            var stone = Mat.Lit(Color.white, 0, 0.25f, default, Tex.Stone(3, KS.Hex("4a4d54"), KS.Hex("7b7f88"), 4));
            KS.Part(T, KS.Cylinder, stone, new Vector3(0, 0.2f, 0), new Vector3(4.6f, 0.2f, 3.2f));

            // Çok uzakta, sakin yanardağ: sönük kızıl ağız ve tembelce yükselen ince duman
            var vPos = new Vector3(-18f, -2f, 80f);
            var rock = Mat.Lit(KS.Hex("4b3f45"), 0, 0.15f);
            KS.Part(T, MeshGen.Cone(28, 0.5f, 1f), rock, vPos, new Vector3(56f, 30f, 56f), shadows: false);
            KS.Part(T, MeshGen.Cone(20, 0.5f, 1f), Mat.Lit(KS.Hex("5a4c52"), 0, 0.15f), vPos + new Vector3(22f, 0, 6f), new Vector3(34f, 15f, 30f), shadows: false);
            var crater = vPos + Vector3.up * 26.5f;
            KS.Part(T, MeshGen.Torus(3.2f, 0.9f), Mat.Lit(KS.Hex("3a2a2a"), 0, 0.3f, KS.Hex("ff6a1a") * 1.4f), crater, Vector3.one, shadows: false);
            Fx.Loop(T, crater + Vector3.up * 2f, new Color(0.85f, 0.82f, 0.8f, 0.35f), 5, 1.2f, 6f, 12f, -0.05f, 2f, false);

            // Yakın çekim: solda menü, sağda iki kahraman. Kamera hafifçe alttan, göğüs hizasından bakar.
            var camCenter = c + new Vector3(-0.1f, 1.45f, 0);
            const float camDist = 3.4f, camPitch = 3f;
            var camPos = camCenter - Quaternion.Euler(camPitch, 0, 0) * Vector3.forward * camDist;
            float YawTo(Vector3 from) { var d = camPos - from; d.y = 0; return Quaternion.LookRotation(d).eulerAngles.y; }

            // Purrcival: ayakta, ciddi, kameraya dönük; pelerini rüzgârda dalgalanır
            var heroGo = new GameObject("TitleHero");
            heroGo.transform.SetParent(T, false);
            heroGo.transform.localPosition = new Vector3(0.05f, 0.4f, 0);
            heroGo.transform.rotation = Quaternion.Euler(0, YawTo(heroGo.transform.position) + 6f, 0);
            Models.CatKnight(heroGo.transform, new Models.CatOpts { swordId = SaveSystem.Data.equipped });
            heroGo.AddComponent<TitleCape>();
            // Aldric: yanında diz çökmüş, kızıl gözleri kameraya kilitli, kılıcı yere saplı
            var aldGo = new GameObject("TitleAldric");
            aldGo.transform.SetParent(T, false);
            aldGo.transform.localPosition = new Vector3(1.45f, 0.4f, 0.4f);
            aldGo.transform.rotation = Quaternion.Euler(0, YawTo(aldGo.transform.position), 0);
            Models.Arslan(aldGo.transform);
            aldGo.AddComponent<TitleKnight>();

            // Kenarlarda ağaçlar (merkezi açık bırak)
            var r = new KS.Rng(5);
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2;
                if (Mathf.Sin(a) > 0.55f) continue;   // yanardağ manzarası açık kalsın
                Props.Tree(T, c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r.Range(10, 16), r, true);
            }
            World.Clear();
            // Havada süzülen ateşböcekleri
            Fx.Loop(T, new Vector3(0.7f, 1.5f, -0.6f), new Color(1f, 0.92f, 0.6f, 0.7f), 10, 0.15f, 0.07f, 6f, -0.02f, 3.5f, true);
            var key = new GameObject("titleLight").AddComponent<Light>();
            key.transform.SetParent(T, false);
            key.transform.localPosition = new Vector3(-1.2f, 3.2f, -3.2f);
            key.type = LightType.Point; key.range = 14; key.intensity = 2.5f; key.color = KS.Hex("ffe2b8");
            CameraRig.I.target = null;
            CameraRig.I.Showcase(camCenter, camDist, camPitch);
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
            LevelBuilder.DecorateLast(current.heroSpawn);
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
