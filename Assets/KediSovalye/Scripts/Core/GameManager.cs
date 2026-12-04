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
        /// <summary>Genel oyun hızı (kullanıcı: "biraz ağır çekim, hareketler çok hızlı olmasın"). Bot -fast ile 1.</summary>
        public static float Speed = 0.85f;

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

        /// <summary>
        /// Arena174: "ekranı kaplayan pencere" (MaximizedWindow) modunda Unity fareyi kaymış okuyordu (yatay ~%7, dikey ~%12):
        /// sağdaki küçük düğmeler tıklanmıyor ya da yandaki düğme açılıyordu. Bu modda açılırsa / sonradan büyütülürse
        /// kenarlıksız tam ekrana (yerel çözünürlük) geçer — WoW gibi.
        /// </summary>
        static void FixMaximizedWindow()
        {
            if (Application.isEditor || Screen.fullScreenMode != FullScreenMode.MaximizedWindow) return;
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }
        float screenCheckT;

        void Awake()
        {
            I = this;
            // Arena174: sayılar her yerde İngilizce biçimde (1,071 · 0.70); Türkçe Windows'ta "1.071 / 0,70" çıkıyordu.
            // Kayıtlar JsonUtility ile (kültürden bağımsız) — eski kayıtlar etkilenmez.
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            FixMaximizedWindow();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
            SaveSystem.Load();
            AudioFX.Create();
            CameraRig.Create();
            UI.Create();
            PortraitStudio.Create();
        }

        /// <summary>Test: "-arena" ile açılırsa menüye uğramadan Arena sırasına girer (eşleşme → yükleme ekranı → bekleme odası).</summary>
        public static readonly bool ArenaLaunch = Array.IndexOf(Environment.GetCommandLineArgs(), "-arena") >= 0 || Array.IndexOf(Environment.GetCommandLineArgs(), "-arenabot") >= 0;

        void Start()
        {
            Time.timeScale = Speed; ShowTitle();
            if (ArenaLaunch) StartArena();
            else if (TitleProbe.Enabled) gameObject.AddComponent<TitleProbe>();
            else if (GripProbe.Enabled) gameObject.AddComponent<GripProbe>();
            else if (LocoProbe.Enabled) gameObject.AddComponent<LocoProbe>();
        }

        void Update()
        {
            if ((screenCheckT -= Time.unscaledDeltaTime) <= 0f) { screenCheckT = 1f; FixMaximizedWindow(); }   // pencere sonradan büyütülürse
            if (state == State.Playing) chapterTime += Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (state == State.Playing) Pause(!Paused);
                else if (state == State.Menu && Paused) Pause(false);
            }
            // Geliştirici kısayolu (sadece editör / development build): F9 = kahramanın çevresindeki düşmanları öldür (hızlı test)
            if (Debug.isDebugBuild && state == State.Playing && Input.GetKeyDown(KeyCode.F9))
            {
                Unit heroU = null;
                foreach (var u in Unit.All) if (u != null && u.team == Team.Player) { heroU = u; break; }
                foreach (var u in Unit.All.ToArray())
                    if (u != null && !u.Dead && u.team == Team.Enemy && (heroU == null || KS.FlatDist(u.Pos, heroU.Pos) < 30f))
                        u.TakeDamage(99999f, heroU, false, false);
            }
        }

        public void SetState(State s) => state = s;

        public void Pause(bool on)
        {
            Paused = on;
            Time.timeScale = on ? 0f : GameManager.Speed;
            UI.I.ShowPause(on);
        }

        // ------------------------------------------------------------------ Ana menü
        /// <summary>Ana menü: arkada iki kahramanın yakın çekimi, solda seçenekler.</summary>
        public void ShowTitle()
        {
            Loc.EnglishOnly = false; UISkin.BodyOverride = null;
            StopAllCoroutines();
            Paused = false; Time.timeScale = GameManager.Speed;
            ClearLevel();
            state = State.Title;
            Props.Season = "";
            BuildTitleStage();
            AudioFX.PlayMusic("title");
            AudioFX.PlayAmbience("night");
            LevelBuilder.ApplySky("night");
            UI.I.ShowTitle();
        }

        /// <summary>Hikâye Modu: ilerleme varsa kaldığı bölümden devam, yoksa baştan başlar.</summary>
        public void PlayStory()
        {
            if (storyStarting) return;
            if (titleStage != null && state == State.Title && titleChamp != null) StartCoroutine(ChampionStoryCo());
            else if (titleStage != null && state == State.Title) StartCoroutine(StoryIntroCo());
            else if (SaveSystem.HasProgress) Continue();
            else NewGame();
        }

        bool storyStarting;
        TitleKnight titleAldric;
        GameObject titleHeroGo;
        TitleChampion titleChamp;
        readonly System.Collections.Generic.List<GameObject> titleRats = new System.Collections.Generic.List<GameObject>();
        Vector3 titleCamCenter; float titleCamDist, titleCamPitch;

        /// <summary>
        /// Giriş ekranı (kullanıcı 3.12): seçilen şampiyon sahnede tek başına kalır (Purrcival ile Aldric gizlenir), kamera ona
        /// döner ve şampiyon gösteriş klibini oynar. Klip bitince döner (menü bundan sonra belirir).
        /// </summary>
        public IEnumerator ShowcaseChampion(KediSovalye.PvP.Champion c)
        {
            if (titleStage == null) yield break;
            if (titleHeroGo != null) titleHeroGo.SetActive(false);
            if (titleAldric != null) titleAldric.gameObject.SetActive(false);
            foreach (var rg in titleRats) if (rg != null) rg.SetActive(false);
            if (titleChamp != null) Destroy(titleChamp.gameObject);
            var T = titleStage.transform;
            var pos = T.position + new Vector3(0.6f, 0.4f, 0.2f);
            titleChamp = TitleChampion.Spawn(T, pos, 180f + 10f, c);   // kameraya (−z) dönük, hafif yan
            float h = titleChamp.height;
            if (Resources.Load<Texture2D>("Backdrops/TitleBG") != null) TitleBlob(T, titleChamp.transform, Mathf.Max(1.1f, h * 0.7f));
            CameraRig.I.Showcase(pos + Vector3.up * (h * 0.52f), 2.0f + h * 1.15f, 4f);
            float t = 0f; bool cleared = false;
            while (titleChamp != null && !titleChamp.done && t < 5f)
            {
                t += Time.unscaledDeltaTime;
                if (!cleared && t > 0.5f) { cleared = true; HideTitleOccluders(); }
                yield return null;
            }
            if (!cleared) HideTitleOccluders();
        }

        /// <summary>Vitrinde kamera ile şampiyon arasındaki dekor (kaya, mezar taşı) gizlenir (Arena58: Hunter'ı kaya kapatıyordu).</summary>
        readonly System.Collections.Generic.List<Renderer> titleHidden = new System.Collections.Generic.List<Renderer>();
        void HideTitleOccluders()
        {
            var cam = Camera.main;
            if (cam == null || titleChamp == null || titleStage == null) return;
            var target = titleChamp.transform.position + Vector3.up * titleChamp.height * 0.5f;
            var from = cam.transform.position;
            float dist = Vector3.Distance(from, target);
            foreach (var r in titleStage.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r.transform.IsChildOf(titleChamp.transform) || r is ParticleSystemRenderer) continue;
                bool hit = false;
                // Merkez ve üç yan ışın (gövdenin üst/alt/yanları) — iri kayanın kenarı da yakalanır
                foreach (var off in new[] { Vector3.zero, Vector3.up * titleChamp.height * 0.4f, Vector3.down * titleChamp.height * 0.4f, cam.transform.right * titleChamp.height * 0.3f, -cam.transform.right * titleChamp.height * 0.3f })
                {
                    var dir = (target + off) - from;
                    if (r.bounds.IntersectRay(new Ray(from, dir.normalized), out float d) && d < dist - titleChamp.height * 0.35f && !r.bounds.Contains(target)) { hit = true; break; }
                }
                if (hit) { r.enabled = false; titleHidden.Add(r); }
            }
        }

        /// <summary>"Change champion": vitrindeki şampiyon kalkar, Purrcival ile Aldric geri gelir, kamera eski yerine.</summary>
        public void ResetTitleChampions()
        {
            if (titleChamp != null) Destroy(titleChamp.gameObject);
            titleChamp = null;
            foreach (var r in titleHidden) if (r != null) r.enabled = true;
            titleHidden.Clear();
            if (titleHeroGo != null) titleHeroGo.SetActive(true);
            if (titleAldric != null) titleAldric.gameObject.SetActive(true);
            foreach (var rg in titleRats) if (rg != null) rg.SetActive(true);
            if (titleStage != null) CameraRig.I.Showcase(titleCamCenter, titleCamDist, titleCamPitch);
        }

        /// <summary>Şampiyon seçiliyken Story Mode: menü kaybolur, kamera yaklaşır, karartma, bölüm.</summary>
        IEnumerator ChampionStoryCo()
        {
            storyStarting = true;
            StartCoroutine(UI.I.HideTitleMenu());
            var cam = CameraRig.I;
            float d0 = cam.distance;
            for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime) { cam.distance = Mathf.Lerp(d0, d0 * 0.85f, KS.EaseInOut(t / 1.2f)); yield return null; }
            yield return UI.I.FadeTo(1f, 0.45f);
            storyStarting = false;
            UI.I.StartCoroutine(UI.I.FadeTo(0f, 0.5f));
            if (SaveSystem.HasProgress) Continue();
            else NewGame();
        }
        TitleCape titleCape;

        /// <summary>Story Mode'a basınca: menü kaybolur, kamera yaklaşır, Aldric kılıcını kaldırır, Purrcival savurur, sonra bölüm.</summary>
        IEnumerator StoryIntroCo()
        {
            storyStarting = true;
            StartCoroutine(UI.I.HideTitleMenu());
            if (titleAldric != null) StartCoroutine(titleAldric.Action());
            if (titleCape != null) StartCoroutine(titleCape.Action());
            var cam = CameraRig.I;
            float d0 = cam.distance, t = 0;
            // Aldric ayağa kalkıp kılıcını çekene dek (en çok 5.5 sn) kamera yavaşça yaklaşır
            float total = titleAldric != null ? 4.2f : 1.9f;
            while (t < 1.9f || (titleAldric != null && !titleAldric.actionDone && t < 5.5f))
            {
                t += Time.unscaledDeltaTime;
                cam.distance = Mathf.Lerp(d0, d0 * 0.82f, KS.EaseInOut(Mathf.Clamp01(t / total)));
                yield return null;
            }
            yield return UI.I.FadeTo(1f, 0.45f);
            storyStarting = false;
            UI.I.StartCoroutine(UI.I.FadeTo(0f, 0.5f));   // bölüm kartı zaten siyah açılır; perde arkadan kalkar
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
            // Ay ışıklı gece: soğuk mavi ortam, arkadan kenar ışığı, önde sıcak fener ışığı
            LevelBuilder.ApplyTheme(LevelBuilder.TitleNight);
            RenderSettings.fogStartDistance = 45; RenderSettings.fogEndDistance = 320;   // dağlar puslu ama silinmez
            // 3.12 (kullanıcı: "giriş ekranını sıfırdan tasarla, arka plan ChatGPT'de ürettiğimiz gibi görünsün"): hazır tablo
            // (ay, şato, karlı dağlar, çayır) tam ekran arka plan; eski ağaçlar, diorama, zemin ve kod dağları kurulmaz.
            var paint = Resources.Load<Texture2D>("Backdrops/TitleBG");
            GameObject dio = null;
            if (paint != null)
            {
                TitlePaintFit.Create(T, paint);
                RenderSettings.fog = false;   // tablo zaten puslu; karakterler griye boğulmasın
                var fill = new GameObject("titleFill").AddComponent<Light>();   // önden yumuşak ay dolgusu (kara zırhlı Purrcival tabloda kayboluyordu)
                fill.transform.SetParent(T, false);
                fill.transform.localPosition = new Vector3(0.4f, 2.4f, -3.8f);
                fill.type = LightType.Point; fill.range = 9f; fill.intensity = 1.6f; fill.color = KS.Hex("c8d6ff"); fill.shadows = LightShadows.None;
            }
            else
            {
                TitleScenery.Build(T);   // gece: katmanlı karlı dağlar, ay, yıldızlar
                var grassTex = Resources.Load<Texture2D>("Ground/Forest_Grass");
                var groundMat = grassTex != null ? Mat.Lit(Color.white, 0, 0.08f, default, grassTex, new Vector2(40, 40)) : Mat.Lit(KS.Hex("2f4a2c"), 0, 0.1f);
                KS.Part(T, MeshGen.Ground(200, 200, 6), groundMat, Vector3.zero, Vector3.one, shadows: false);
                var dioCenter = c + new Vector3(1.4f, 0, 0);
                dio = Props.Decor("TitleDiorama", T, dioCenter, 0, 10f);
                if (dio != null) FitDiorama(dio, dioCenter, 10f, 0.4f);
            }

            // Yakın çekim: solda menü, sağda iki kahraman. Kamera hafifçe alttan, göğüs hizasından bakar.
            var camCenter = c + new Vector3(-0.1f, 1.75f, 0);
            const float camDist = 4.2f, camPitch = 3f;
            var camPos = camCenter - Quaternion.Euler(camPitch, 0, 0) * Vector3.forward * camDist;
            float YawTo(Vector3 from) { var d = camPos - from; d.y = 0; return Quaternion.LookRotation(d).eulerAngles.y; }

            // Purrcival: ayakta, ciddi, kameraya dönük; pelerini rüzgârda dalgalanır
            var heroGo = new GameObject("TitleHero");
            heroGo.transform.SetParent(T, false);
            heroGo.transform.localPosition = new Vector3(0.05f, 0.4f, 0);
            heroGo.transform.rotation = Quaternion.Euler(0, YawTo(heroGo.transform.position) + 6f, 0);
            Models.CatKnight(heroGo.transform, new Models.CatOpts { swordId = SaveSystem.Data.equipped });
            titleCape = heroGo.AddComponent<TitleCape>();
            titleHeroGo = heroGo; titleChamp = null;
            // Aldric: yanında ayakta, ciddi duruş, kızıl gözleri kameraya kilitli
            var aldGo = new GameObject("TitleAldric");
            aldGo.transform.SetParent(T, false);
            aldGo.transform.localPosition = new Vector3(1.5f, 0.4f, 1.2f);
            aldGo.transform.rotation = Quaternion.Euler(0, YawTo(aldGo.transform.position), 0);
            Models.Arslan(aldGo.transform);
            titleAldric = aldGo.AddComponent<TitleKnight>();
            titleAldric.swordIdle = true;   // 4.12 gece (kullanıcı seçti): Mixamo Great Sword Look Around Idle, kılıç elde; Story Mode'da kılıcını kaldırır
            // Kullanıcı (Arena176): "giriş ekranına diğer 2 karakteri de koy" — iki fare şampiyon da sahnede:
            // Captain Gnasher Purrcival'ın solunda biraz geride, King Gnawrath Aldric'in sağında daha geride (dört kahraman yelpaze gibi)
            titleRats.Clear();
            foreach (var (rc, lp, rh) in new[] { (KediSovalye.PvP.Champion.Hunter, new Vector3(-1.5f, 0.4f, 1.5f), 1.3f), (KediSovalye.PvP.Champion.Warlock, new Vector3(3.0f, 0.4f, 2.6f), 1.4f) })
            {
                var rg = new GameObject("Title_" + rc);
                rg.transform.SetParent(T, false);
                rg.transform.localPosition = lp;
                rg.transform.rotation = Quaternion.Euler(0, YawTo(rg.transform.position) + (lp.x < 0 ? 8f : -8f), 0);
                KediSovalye.PvP.ArenaModelPreview.BuildChampion(rg.transform, rc, KediSovalye.PvP.ArenaShop.Equipped(KediSovalye.PvP.ChampInfo.Key(rc)));
                titleRats.Add(rg);
                if (paint != null) TitleBlob(T, rg.transform, rh);
            }
            // Kullanıcı (2.12 gece): giriş ekranında ilk hali daha iyiydi → ayakta nöbet duruşu, Story Mode'da doğrudan kılıcını çeker (diz çökme yok)
            TitleLive.Build(T, aldGo.transform, paint == null);   // dönen Ay Taşı, Aldric ruh parıltısı, sis, gökte Nyxmaw silueti
            if (paint != null) TitleStatues(T, camPos);

            // Kenarlarda ağaçlar (merkezi açık bırak)
            var r = new KS.Rng(5);
            for (int i = 0; i < (paint != null ? 0 : 16); i++)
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
            key.type = LightType.Point; key.range = 14; key.intensity = 2.1f; key.color = KS.Hex("d6e2ff");   // ay ışığı (sıcak ışık zırhı turuncuya boyuyordu)
            CameraRig.I.target = null;
            CameraRig.I.Showcase(camCenter, camDist, camPitch);
            titleCamCenter = camCenter; titleCamDist = camDist; titleCamPitch = camPitch;
            // Ayakları zemine oturt (havada süzülmesinler): poz oturduktan sonra bir kare bekle
            var snap = new System.Collections.Generic.List<Transform> { heroGo.transform, aldGo.transform };
            foreach (var rg in titleRats) if (rg != null) snap.Add(rg.transform);
            StartCoroutine(SnapFeetLater(snap.ToArray(), dio));
            if (paint != null) { TitleBlob(T, heroGo.transform, 1.1f); TitleBlob(T, aldGo.transform, 1.5f); }
        }

        /// <summary>
        /// 3.12 (kullanıcı: "heykellerden iki tane sağa sola, hafif uzağa; gözlerine kırmızı efekt"): kapüşonlu taş heykeller
        /// kahramanların arkasında iki yanda, kameraya hafif içe dönük; kapüşonun içinde kırmızı yanan gözler, dipte sis.
        /// </summary>
        void TitleStatues(Transform T, Vector3 camPos)
        {
            foreach (var sx in new[] { -1f, 1f })
            {
                const float H = 5.0f;
                var sp = T.position + new Vector3(sx * 7.0f + 0.4f, -2.45f, 10f);   // kaide tablonun en karanlık yerinde (ön çayır)
                var d = camPos - sp; d.y = 0;
                float yaw = Quaternion.LookRotation(d).eulerAngles.y - sx * 10f;   // kameraya bakar, biraz da meydana
                var statue = Props.Fit("HoodedStatue", T, sp, yaw, H);
                if (statue == null) continue;
                foreach (var r in statue.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    foreach (var m in r.materials) if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.5f, 0.52f, 0.62f));   // ay ışığında soğuk taş
                }
                var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                var right = Vector3.Cross(Vector3.up, fwd);
                var eye = sp + Vector3.up * (H * 0.873f) + fwd * (H * 0.073f);
                var red = new Color(1f, 0.12f, 0.06f);
                var eyeM = Mat.Lit(red, 0, 0.9f, red * 6f);
                var glowM = Mat.FxAdd(new Color(1f, 0.15f, 0.05f, 0.55f), Tex.SoftDot());
                foreach (var ex in new[] { -1f, 1f })
                {
                    var ep = eye + right * (ex * H * 0.0227f);
                    KS.Part(T, KS.Sphere, eyeM, ep - T.position, new Vector3(H * 0.016f, H * 0.008f, H * 0.008f), shadows: false, name: "heykelGoz");
                    var g = KS.Part(T, KS.Quad, glowM, ep + fwd * 0.05f - T.position, Vector3.one * H * 0.07f, shadows: false, name: "gozParilti");
                    g.AddComponent<Billboard>();
                }
                var el = new GameObject("heykelGozIsik").AddComponent<Light>();
                el.transform.SetParent(T, false); el.transform.position = eye + fwd * 0.5f;
                el.type = LightType.Point; el.color = red; el.range = 1.6f; el.intensity = 1.1f; el.shadows = LightShadows.None;
                el.gameObject.AddComponent<Flicker>();
                Fx.Loop(T, sp - T.position + Vector3.up * 0.6f, new Color(0.6f, 0.68f, 0.95f, 0.26f), 12, 0.35f, 2.2f, 6f, -0.03f, 3f, false);   // dipte sis
                KS.Part(T, KS.Quad, Mat.FxAlpha(new Color(0f, 0f, 0.02f, 0.7f), Tex.SoftDot()), sp - T.position + Vector3.up * 0.02f, new Vector3(3.2f, 2.4f, 1f), new Vector3(90, 0, 0), shadows: false, name: "heykelGolge");
                // Kaide tablonun en karanlık yerinde; alttan koyu çayır rengine eriyen perde eteği örter, üstünden ince sis yükselir
                // (kullanıcı Arena87 halini seçti: "bu versiyonu kullan, daha iyi").
                var veil = KS.Part(T, KS.Quad, Mat.FxAlpha(new Color(0.02f, 0.025f, 0.05f, 1f), BaseFadeTex()), sp - T.position + fwd * 1.6f + Vector3.up * 1.0f, new Vector3(6.0f, 4.0f, 1f), shadows: false, name: "heykelEtekPerdesi");
                veil.AddComponent<Billboard>();
                Fx.Loop(T, sp - T.position + fwd * 1.4f + Vector3.up * 1.6f, new Color(0.55f, 0.62f, 0.9f, 0.22f), 10, 0.45f, 2.6f, 7f, -0.04f, 3.2f, false);
            }
        }

        static Texture2D baseFade;
        /// <summary>Alt yarısı opak, yukarı doğru yumuşakça saydamlaşan, yanları eriyen perde dokusu.</summary>
        static Texture2D BaseFadeTex()
        {
            if (baseFade != null) return baseFade;
            const int S = 64;
            baseFade = Tex.New(S, S, true, TextureWrapMode.Clamp);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float v = (y + 0.5f) / S, u = Mathf.Abs((x + 0.5f) / S * 2 - 1);
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, v));
                    a *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, u));
                    px[y * S + x] = new Color(1, 1, 1, a);
                }
            baseFade.SetPixels(px); baseFade.Apply();
            return baseFade;
        }

        /// <summary>Tablolu girişte karakterin ayağının altında yumuşak koyu gölge lekesi (zemin yok, havada durmasın).</summary>
        static void TitleBlob(Transform stage, Transform ch, float size)
        {
            var b = KS.Part(ch, KS.Quad, Mat.FxAlpha(new Color(0f, 0f, 0.02f, 0.75f), Tex.SoftDot()), new Vector3(0, 0.015f, 0), new Vector3(size, size * 0.75f, 1f), new Vector3(90, 0, 0), shadows: false);
            b.name = "golgeLekesi";
        }

        /// <summary>
        /// Karakterin en alttaki ayak/parmak kemiğini altındaki zemine (diorama yüzeyi ya da düz zemin) hizalar.
        /// </summary>
        System.Collections.IEnumerator SnapFeetLater(Transform[] chars, GameObject surface)
        {
            yield return null; yield return null;   // Animator ilk pozu uygulasın
            var cols = new List<MeshCollider>();
            if (surface != null)
                foreach (var mf in surface.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols.Add(mc); }
            Physics.SyncTransforms();
            foreach (var ch in chars)
            {
                if (ch == null) continue;
                // Zemin: çevreye ışınlar; sadece diorama yüzeyine gelen isabetler (karakterin kendi çarpıştırıcısı, alttaki düzlem
                // ya da modeldeki bir boşluk sayılmaz), ortancası alınır ve meydanın bilinen yüksekliğine yakın tutulur.
                float surfaceY = titleStage != null ? titleStage.transform.position.y + 0.4f : 0f;   // FitDiorama hedefi
                var hs = new List<float>();
                for (int i = 0; i < 13; i++)
                {
                    var o = ch.position + (i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 30f, 0) * Vector3.forward * (i % 2 == 0 ? 0.55f : 0.3f));
                    foreach (var hit in Physics.RaycastAll(o + Vector3.up * 5f, Vector3.down, 20f))
                        if (hit.collider is MeshCollider mc && cols.Contains(mc) && Mathf.Abs(hit.point.y - surfaceY) < 0.35f) { hs.Add(hit.point.y); break; }
                }
                float floor = surfaceY;
                if (hs.Count > 0) { hs.Sort(); floor = Mathf.Clamp(hs[hs.Count / 2], surfaceY - 0.08f, surfaceY + 0.15f); }
                float foot = float.MaxValue;
                foreach (var t in ch.GetComponentsInChildren<Transform>())
                    if (t.name.Contains("Foot") || t.name.Contains("Toe")) foot = Mathf.Min(foot, t.position.y);
                if (foot == float.MaxValue)
                {
                    var b = Props.BoundsOf(ch.gameObject);
                    foot = b.min.y;
                }
                else foot -= 0.04f;   // kemik ayak tabanının biraz üstündedir
                ch.position += Vector3.up * (floor - foot);
            }
            foreach (var c in cols) if (c) Destroy(c);
        }

        /// <summary>
        /// Dioramayı yerleştirir: ışınla en yüksek noktayı (ay taşı) bulup kameranın karşısına (+Z) döndürür,
        /// ortadaki meydanın yüzeyini surfaceY yüksekliğine oturtur. Model eksen yönüne güvenmez.
        /// </summary>
        static void FitDiorama(GameObject dio, Vector3 center, float scale, float surfaceY)
        {
            var cols = new List<MeshCollider>();
            foreach (var mf in dio.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols.Add(mc); }
            Physics.SyncTransforms();
            float Cast(Vector3 p) => Physics.Raycast(p + Vector3.up * scale * 2f, Vector3.down, out var hit, scale * 4f) ? hit.point.y : float.MinValue;
            // 1) Ay taşı: halka üzerinde en yüksek nokta
            float best = float.MinValue, bestAng = 0;
            for (int i = 0; i < 48; i++)
            {
                float a = i * 7.5f;
                foreach (var r in new[] { 0.3f, 0.36f, 0.42f })
                {
                    float h = Cast(center + Quaternion.Euler(0, a, 0) * Vector3.forward * (scale * r));
                    if (h > best) { best = h; bestAng = a; }
                }
            }
            dio.transform.rotation = Quaternion.Euler(0, -bestAng, 0) * dio.transform.rotation;
            Physics.SyncTransforms();
            // 2) Meydan yüzeyi: merkez çevresinin ortanca yüksekliği
            var hs = new List<float>();
            for (int i = 0; i < 9; i++)
            {
                var p = center + (i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 40f, 0) * Vector3.forward * scale * 0.07f);
                float h = Cast(p);
                if (h > float.MinValue) hs.Add(h);
            }
            foreach (var col in cols) Destroy(col);
            if (hs.Count > 0) { hs.Sort(); dio.transform.position += Vector3.up * (surfaceY + center.y - hs[hs.Count / 2]); }
        }

        // ------------------------------------------------------------------ Arena (PvP, hikâyeden ayrı: Scripts/Arena)
        /// <summary>Ana menü → Arena: giriş sahnesi kaldırılır, Arena modu seviye kökü olarak kurulur (ana menüye dönünce silinir).</summary>
        public void StartArena()
        {
            if (storyStarting) return;
            Loc.EnglishOnly = true;   // arena WoW gibi İngilizce (hikâye kendi dilinde kalır)
            UISkin.BodyOverride = UISkin.Story;   // arena gövde fontu: klasik serif
            StopAllCoroutines();
            Paused = false; Time.timeScale = GameManager.Speed;
            if (titleStage != null) Destroy(titleStage);
            ClearLevel();
            UI.I?.Letterbox(false); PostFX.I?.SetCinematic(false); PostFX.I?.SetEclipse(false); PostFX.I?.SetFlashback(false);
            UI.I?.HideForMode();
            CameraRig.I.EndOrbit();
            state = State.Menu;
            levelRoot = new GameObject("ArenaMode");
            levelRoot.AddComponent<PvP.ArenaMatch>();
        }

        // ------------------------------------------------------------------ Bölümler
        public void NewGame()
        {
            devRun = false;
            SaveSystem.NewGame();
            StartChapter(0);
        }

        public void Continue() { devRun = false; StartChapter(Mathf.Clamp(SaveSystem.Data.currentChapter, 0, ChapterOrder.Length - 1)); }

        /// <summary>Geliştirici bölüm seçimiyle başlatılan oyun: hikâye ilerlemesi (bölüm) kayda yazılmaz.</summary>
        bool devRun;

        public void StartChapter(int index, bool dev)
        {
            devRun = dev;
            StartChapter(index);
        }

        public void StartChapter(int index)
        {
            StopAllCoroutines();
            Paused = false; Time.timeScale = GameManager.Speed;
            if (titleStage != null) Destroy(titleStage);
            ClearLevel();
            Chapter = index;
            if (!devRun)
            {
                SaveSystem.Data.currentChapter = index;
                SaveSystem.Save();
            }
            chapterTime = 0; chestsThisChapter = 0;

            UI.I?.Letterbox(false); PostFX.I?.SetCinematic(false);   // önceki bölümden kalan bant/bulanıklık temizlensin
            levelRoot = new GameObject("Level_" + index);
            current = (ChapterBase)levelRoot.AddComponent(ChapterOrder[index]);
            current.Init(1000 + index * 77);
            current.Build();
            LevelBuilder.DecorateLast(current.heroSpawn);
            Solidify.Clear();
            Solidify.Run(levelRoot.transform, current.heroSpawn);   // katı objeler: karakter içinden geçmez, kamera içine girmez
            bool asAldric = current is AldricChapter;
            if (!asAldric) Hero.EnsureChapterLevel(index);
            var hero = Hero.Spawn(current.heroSpawn, current.heroYaw, asAldric);
            // Karanlık bölgeler: kahramanı her zaman görünür kılan, onu takip eden yumuşak ışık
            var th = LevelBuilder.Current;
            if (th != null && th.heroLight > 0)
            {
                var hl = new GameObject("KahramanIsigi").AddComponent<Light>();
                hl.transform.SetParent(hero.transform, false);
                hl.transform.localPosition = new Vector3(0, 3.2f, -1.6f);
                hl.type = LightType.Point; hl.range = 7f; hl.intensity = th.heroLight; hl.shadows = LightShadows.None;
                hl.color = Color.Lerp(Color.white, th.sun, 0.35f);
            }
            hero.unit.Died += (u, k) => StartCoroutine(HeroDied());
            CameraRig.I.distance = CameraRig.DefaultDistance;   // giriş ekranının yakın kadrajı bölüme taşınmasın
            CameraRig.I.target = hero.transform;
            CameraRig.I.SnapTo(hero.transform.position);
            PostFX.I?.SetEclipse(false);
            PostFX.I?.SetFlashback(asAldric);   // tutulmadan sonra: sepya tonu silinmesin
            PortraitStudio.I?.SetHero(asAldric);
            AudioFX.PlayMusic(current.Music);
            AudioFX.PlayAmbience(current.Ambience);
            LevelBuilder.ApplySky(current.Sky);
            AudioFX.StepKind = current.Footsteps;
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
            if (!devRun)
            {
                d.unlockedChapter = Mathf.Max(d.unlockedChapter, Mathf.Min(next, ChapterOrder.Length - 1));
                d.currentChapter = Mathf.Min(next, ChapterOrder.Length - 1);
                SaveSystem.Save();
            }
            if (current != null) yield return current.Outro();   // bölüm sonu ara sahnesi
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
            PostFX.I?.SetCinematic(on);
            UI.I?.Letterbox(on);   // her ara sahne sinema bantlarıyla yumuşakça girer/çıkar
            // Ara sahne bitince kamera her zaman kahramana döner (yörüngede/sabit çekimde takılı kalmasın)
            if (!on && CameraRig.I != null && Hero.I != null) { CameraRig.I.EndOrbit(); CameraRig.I.target = Hero.I.transform; }
            if (state == State.GameOver || state == State.Results) return;
            state = on ? State.Cutscene : State.Playing;
        }
    }
}
