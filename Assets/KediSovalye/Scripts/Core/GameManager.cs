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

        void Start() => ShowTitle(true);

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
        /// <summary>Ana menü. withIntro: oyun ilk açıldığında giriş sinematiği oynar (dokunarak atlanabilir).</summary>
        public void ShowTitle() => ShowTitle(false);

        public void ShowTitle(bool withIntro)
        {
            StopAllCoroutines();
            Paused = false; Time.timeScale = 1f;
            ClearLevel();
            state = State.Title;
            BuildTitleStage();
            AudioFX.PlayMusic("title");
            if (withIntro) StartCoroutine(IntroCo());
            else UI.I.ShowTitle();
        }

        /// <summary>Hikâye Modu: ilerleme varsa kaldığı bölümden devam, yoksa baştan başlar.</summary>
        public void PlayStory()
        {
            if (SaveSystem.HasProgress) Continue();
            else NewGame();
        }

        // ------------------------------------------------------------------ Giriş sinematiği
        // 1) Yanardağa bakan geniş plan, kamera köye doğru alçalır (anlatıcı yazıları)
        // 2) Purrcival'ın etrafında alçak açıdan yay, kılıçta altın parıltı
        // 3) Aldric'e aşağıdan yukarı yükselen plan, mavi ruh patlaması
        // 4) Menü kadrajına geri çekilme, logo ışık patlamasıyla iner
        static bool SkipPressed() =>
            Input.anyKeyDown || Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        IEnumerator IntroCo()
        {
            var cam = CameraRig.I;
            var c = titleStage.transform.position;
            Vector3 showCenter = c + new Vector3(1.0f, 1.9f, 0);
            const float showDist = 8.5f, showPitch = 6f;
            Vector3 heroP = c + new Vector3(0.9f, 0.4f, 0), aldP = c + new Vector3(2.7f, 0.4f, 0.5f);
            var volcano = c + new Vector3(-18f, 24f, 80f);

            cam.target = null;
            cam.manual = true;
            UI.I.IntroOverlay(true);
            StartCoroutine(UI.I.FadeTo(1f, 0f));
            StartCoroutine(UI.I.FadeTo(0f, 1.6f));

            Quaternion Look(Vector3 from, Vector3 to) => Quaternion.LookRotation(to - from, Vector3.up);
            void Set(Vector3 p, Quaternion r) { cam.manualPos = p; cam.manualRot = r; }

            const float T1 = 5.2f, T2 = 8.8f, T3 = 12.0f, T4 = 14.0f;
            bool cap1 = false, cap2 = false, glint = false, spirit = false;
            float t = 0;
            yield return null;
            while (t < T4)
            {
                if (SkipPressed()) break;
                t += Time.unscaledDeltaTime;

                if (t < T1)   // 1) Geniş plan: gökyüzü ve yanardağdan köydeki kahramanlara
                {
                    float k = KS.EaseInOut(t / T1);
                    var p = Vector3.Lerp(c + new Vector3(-5f, 8f, -32f), c + new Vector3(0.5f, 3.2f, -15f), k);
                    var look = Vector3.Lerp(volcano, c + new Vector3(1.6f, 1.6f, 0), KS.EaseInOut(Mathf.Clamp01((t - 1.2f) / (T1 - 1.2f))));
                    Set(p, Look(p, look));
                    if (!cap1 && t > 0.5f) { cap1 = true; StartCoroutine(UI.I.IntroCaption("For three hundred years, the Moonstone has kept Pawhaven safe...", 1.6f)); }
                    if (!cap2 && t > 3.0f) { cap2 = true; StartCoroutine(UI.I.IntroCaption("...but tonight, darkness stirs.", 1.2f)); }
                }
                else if (t < T2)   // 2) Purrcival: alçak açıdan yay çizerek
                {
                    float k = KS.EaseInOut((t - T1) / (T2 - T1));
                    var h = heroP + Vector3.up * 0.95f;
                    float a = Mathf.Lerp(-150f, -78f, k) * Mathf.Deg2Rad;
                    var p = h + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Mathf.Lerp(3.0f, 2.3f, k) + Vector3.up * Mathf.Lerp(-0.45f, -0.1f, k);
                    Set(p, Look(p, h + Vector3.up * 0.2f));
                    if (!glint && t > T1 + 2.2f)
                    {
                        glint = true;
                        var sp = heroP + new Vector3(0.35f, 1.25f, -0.25f);
                        Fx.Burst(sp, new Color(1f, 0.88f, 0.45f), 40, 4f, 0.18f, 0.7f, 0, true, 0.15f);
                        AudioFX.Play("magic", 0.6f, 0);
                        StartCoroutine(UI.I.WhiteFlash(0.35f, 0.35f));
                    }
                }
                else if (t < T3)   // 3) Aldric: aşağıdan yukarı yükselen plan
                {
                    float k = KS.EaseInOut((t - T2) / (T3 - T2));
                    var p = Vector3.Lerp(aldP + new Vector3(1.9f, 0.7f, -2.8f), aldP + new Vector3(0.7f, 2.6f, -3.9f), k);
                    var look = Vector3.Lerp(aldP + Vector3.up * 1.6f, aldP + Vector3.up * 2.55f, k);
                    Set(p, Look(p, look));
                    if (!spirit && t > T2 + 1.0f)
                    {
                        spirit = true;
                        Fx.Burst(aldP + Vector3.up * 1.6f, new Color(0.45f, 0.85f, 1f), 60, 3.5f, 0.22f, 1.1f, -0.4f, true, 0.6f);
                        AudioFX.Play("summon", 0.55f, 0);
                    }
                }
                else   // 4) Menü kadrajına geri çekil
                {
                    float k = KS.EaseInOut((t - T3) / (T4 - T3));
                    cam.ShowcasePose(showCenter, showDist, showPitch, out var sp, out var sr);
                    var from = aldP + new Vector3(0.7f, 2.6f, -3.9f);
                    var p = Vector3.Lerp(from, sp, k);
                    Set(p, Quaternion.Slerp(Look(from, aldP + Vector3.up * 2.55f), sr, k));
                }
                yield return null;
            }

            // Logo inişi (atlandıysa sessizce menüye geç)
            bool skipped = t < T4;
            UI.I.IntroOverlay(false);
            cam.Showcase(showCenter, showDist, showPitch);
            if (skipped) { StartCoroutine(UI.I.FadeTo(0f, 0.2f)); UI.I.ShowTitle(); yield break; }
            UI.I.ShowTitle(true);
            yield return new WaitForSecondsRealtime(0.42f);
            AudioFX.Play("slam", 0.8f, 0);
            cam.Shake(0.22f, 0.35f);
            StartCoroutine(UI.I.WhiteFlash(0.75f, 0.6f));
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

            // Kahramanlar: Aldric ve Purrcival yan yana, kameraya dönük, dimdik
            var heroGo = new GameObject("TitleHero");
            heroGo.transform.SetParent(T, false);
            heroGo.transform.localPosition = new Vector3(0.9f, 0.4f, 0);
            heroGo.transform.localRotation = Quaternion.Euler(0, 172, 0);
            Models.CatKnight(heroGo.transform, new Models.CatOpts { swordId = SaveSystem.Data.equipped });
            var aldGo = new GameObject("TitleAldric");
            aldGo.transform.SetParent(T, false);
            aldGo.transform.localPosition = new Vector3(2.7f, 0.4f, 0.5f);
            aldGo.transform.localRotation = Quaternion.Euler(0, 190, 0);
            Models.Arslan(aldGo.transform);
            aldGo.AddComponent<StoicPose>();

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
            Fx.Loop(T, new Vector3(1.8f, 1.5f, 0), new Color(1f, 0.92f, 0.6f, 0.7f), 14, 0.18f, 0.1f, 6f, -0.02f, 6f, true);
            var key = new GameObject("titleLight").AddComponent<Light>();
            key.transform.SetParent(T, false);
            key.transform.localPosition = new Vector3(-1.5f, 4f, -4f);
            key.type = LightType.Point; key.range = 14; key.intensity = 2.5f; key.color = KS.Hex("ffe2b8");
            CameraRig.I.target = null;
            CameraRig.I.Showcase(c + new Vector3(1.0f, 1.9f, 0), 8.5f, 6f);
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
