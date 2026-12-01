using System.Linq;
using System.Collections;
using System.IO;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Otomatik test botu (geliştirici aracı). Oyun "-autoplay" argümanıyla başlatılırsa:
    /// giriş ekranından başlar, bütün bölümleri sırayla oynar (diyalogları geçer, görev hedefine yürür,
    /// düşmanlarla dövüşür, etkileşimleri kullanır), düzenli ekran görüntüsü alır ve tüm hataları kaydeder.
    /// Çıktı: -autoplayOut klasörü (yoksa Application.persistentDataPath/autoplay).
    /// İsteğe bağlı: -autoplayFrom N (bölüm N'den başla), -autoplayChapterTime S (bölüm başına süre sınırı).
    /// </summary>
    public class AutoPlay : MonoBehaviour
    {
        public static bool Active;
        string outDir;
        StreamWriter log;
        int shot;
        float chapterLimit = 420f;
        int startFrom;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-autoplay") < 0) return;
            Active = true;
            Application.runInBackground = true;
            Unit.BotDamageMul = 8f;   // bot hızlı öldürsün: testler dövüşte zaman kaybetmesin   // pencere odağı kaybedince oyun durmasın (bot gözetimsiz koşar)
            // Bot kendi kaydıyla sıfırdan başlar (eski koşulardan kalan seviye 36 / binlerce altın WC3 testini bozuyordu)
            PlayerPrefs.DeleteKey(SaveSystem.BotKey);
            SaveSystem.Load();
            // Argümanlar bileşen eklenmeden önce okunur (Awake hemen çalışır ve çıktı klasörünü kurar)
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-autoplayOut") argOut = args[i + 1];
                if (args[i] == "-chase") CameraRig.ForceChase = true;
                if (args[i] == "-autoplayFrom") int.TryParse(args[i + 1], out argFrom);
                if (args[i] == "-shotEvery") float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out argEvery);
                if (args[i] == "-autoplayChapterTime") float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out argLimit);
            }
            var go = new GameObject("AutoPlay");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoPlay>();
        }
        static string argOut; static int argFrom; static float argLimit = 420f; static float argEvery = 9f;

        void Awake()
        {
            outDir = argOut; startFrom = argFrom; chapterLimit = argLimit;
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Application.persistentDataPath, "autoplay");
            Directory.CreateDirectory(outDir);
            log = new StreamWriter(Path.Combine(outDir, "log.txt"), false) { AutoFlush = true };
            Application.logMessageReceived += OnLog;
            UI.AutoAdvance = true;
        }

        void OnDestroy() { Application.logMessageReceived -= OnLog; log?.Dispose(); }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Log && !msg.StartsWith("[")) return;
            string ch = GameManager.I != null && GameManager.I.current != null ? GameManager.I.current.GetType().Name : "Title";
            log?.WriteLine($"[{Time.time:0.0}s][{ch}][{type}] {msg}");
            if (type == LogType.Exception || type == LogType.Error) log?.WriteLine("   " + stack.Replace("\n", "\n   "));
        }

        void Note(string s) => log?.WriteLine($"[{Time.time:0.0}s] >>> {s}");

        void Shot(string tag)
        {
            shot++;
            var f = Path.Combine(outDir, $"{shot:000}_{tag}.png");
            StartCoroutine(Capture(f));
            Note("shot " + Path.GetFileName(f));
        }

        // ScreenCapture modülü projede kapalı: kare sonunda ekranı okuyup küçültülmüş JPG yazar
        IEnumerator Capture(string f)
        {
            yield return new WaitForEndOfFrame();
            int w = Screen.width, h = Screen.height;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            var px = tex.GetPixels32();
            Destroy(tex);
            File.WriteAllBytes(f, Png(px, w, h));
        }

        // Basit PNG yazıcı (ImageConversion modülü glTFast ile çakıştığı için kapalı): RGB, filtre yok, Deflate
        static byte[] Png(Color32[] px, int w, int h)
        {
            var raw = new MemoryStream();
            for (int y = h - 1; y >= 0; y--)
            {
                raw.WriteByte(0);
                for (int x = 0; x < w; x++) { var c = px[y * w + x]; raw.WriteByte(c.r); raw.WriteByte(c.g); raw.WriteByte(c.b); }
            }
            byte[] data = raw.ToArray();
            var z = new MemoryStream();
            z.WriteByte(0x78); z.WriteByte(0x01);
            using (var d = new System.IO.Compression.DeflateStream(z, System.IO.Compression.CompressionLevel.Fastest, true)) d.Write(data, 0, data.Length);
            uint a = 1, b = 0;
            foreach (var v in data) { a = (a + v) % 65521; b = (b + a) % 65521; }
            uint adler = (b << 16) | a;
            z.WriteByte((byte)(adler >> 24)); z.WriteByte((byte)(adler >> 16)); z.WriteByte((byte)(adler >> 8)); z.WriteByte((byte)adler);
            var o = new MemoryStream();
            o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            var ihdr = new byte[13];
            Be(ihdr, 0, (uint)w); Be(ihdr, 4, (uint)h); ihdr[8] = 8; ihdr[9] = 2;
            Chunk(o, "IHDR", ihdr); Chunk(o, "IDAT", z.ToArray()); Chunk(o, "IEND", new byte[0]);
            return o.ToArray();
        }

        static void Be(byte[] b, int i, uint v) { b[i] = (byte)(v >> 24); b[i + 1] = (byte)(v >> 16); b[i + 2] = (byte)(v >> 8); b[i + 3] = (byte)v; }

        static uint[] crcT;
        static void Chunk(Stream o, string type, byte[] data)
        {
            if (crcT == null)
            {
                crcT = new uint[256];
                for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; crcT[n] = c; }
            }
            var len = new byte[4]; Be(len, 0, (uint)data.Length); o.Write(len, 0, 4);
            var t = System.Text.Encoding.ASCII.GetBytes(type); o.Write(t, 0, 4); o.Write(data, 0, data.Length);
            uint crc = 0xFFFFFFFFu;
            foreach (var x in t) crc = crcT[(crc ^ x) & 0xFF] ^ (crc >> 8);
            foreach (var x in data) crc = crcT[(crc ^ x) & 0xFF] ^ (crc >> 8);
            crc ^= 0xFFFFFFFFu;
            var cb = new byte[4]; Be(cb, 0, crc); o.Write(cb, 0, 4);
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(4f);
            Shot("title");
            yield return new WaitForSeconds(2f);
            Shot("title2");
            // Mağaza görseli için arayüzsüz kare
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var cv in canvases) cv.enabled = false;
            yield return null; Shot("title_clean"); yield return new WaitForSeconds(0.3f);
            foreach (var cv in canvases) if (cv != null) cv.enabled = true;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-fxtest") >= 0) { yield return FxTest(); yield break; }
            int n = GameManager.ChapterNames.Length;
            for (int c = startFrom; c < n; c++)
            {
                Note("=== CHAPTER " + c + " " + GameManager.ChapterNames[c]);
                GameManager.I.StartChapter(c, true);
                yield return PlayChapter(c);
            }
            Note("ALL DONE");
            yield return new WaitForSeconds(2f);
            Application.Quit();
        }

        /// <summary>Efekt denetimi (-fxtest): Bölüm IV'te kahramanın yanında yanma alanları + zehir gölcüğü, ekran görüntüsü, çıkış.</summary>
        IEnumerator FxTest()
        {
            GameManager.I.StartChapter(4, true);
            float w = 0; while ((!GameManager.CanControl || Hero.I == null) && w < 60f) { w += Time.unscaledDeltaTime; if (GameManager.Paused) GameManager.I.Pause(false); yield return null; }
            for (int k = 0; k < 4; k++)   // bölüm başı pencereleri (yeni güç vb.) kapansın
            {
                yield return new WaitForSecondsRealtime(1.2f);
                var dim = GameObject.Find("modalKarartma");
                if (dim != null) { var bs = dim.GetComponentsInChildren<UnityEngine.UI.Button>(); if (bs.Length > 0) bs[bs.Length - 1].onClick.Invoke(); }
            }
            var h = Hero.I; h.unit.invulnerable = 999f;
            foreach (var u in Unit.All.ToArray()) if (u.team == Team.Enemy) u.gameObject.SetActive(false);
            var p = h.unit.Pos; var f = CameraRig.I.transform.forward; f.y = 0; f.Normalize(); var r = Vector3.Cross(Vector3.up, f);
            GroundFire.Spawn(p + f * 3.5f - r * 3f, 2.2f, 20f, 0f, h.unit, new Color(0.55f, 0.2f, 1f));
            GroundFire.Spawn(p + f * 3.5f + r * 3f, 2.0f, 20f, 0f, h.unit, new Color(1f, 0.4f, 0.1f));
            PoisonPuddle.Spawn(p + f * 0.5f + r * 4.5f, 1.8f, 20f, 0f, h.unit);
            GroundFire.Spawn(p - r * 4f, 0.9f, 20f, 0f, h.unit, new Color(0.65f, 0.25f, 1f));
            yield return new WaitForSeconds(1.5f); Shot("fx_ground_fire");
            yield return new WaitForSeconds(1.5f); Shot("fx_ground_fire2");
            // WoW tarzı simge bildirimleri: yeni yetenek (eylem çubuğuna uçar) + efsanevi eşya (Çanta'ya uçar)
            UI.I.AbilityUnlocked(h.abilities[1]);
            UI.I.ItemToast("h_horned");
            yield return new WaitForSecondsRealtime(1.0f); Shot("fx_toast_ability");
            yield return new WaitForSecondsRealtime(1.75f); Shot("fx_toast_fly");
            yield return new WaitForSecondsRealtime(1.3f); Shot("fx_toast_item");
            // Diyalog kutusu görünümü (taş isim plakası + sarmaşıklı ayraç)
            UI.AutoAdvance = false;
            UI.I.Dialogue(new[] { new Line("aldric", "The tablet speaks of the old order: moon, stars, wind and sun.") }, null);
            yield return new WaitForSecondsRealtime(1.6f); Shot("fx_dialogue");
            UI.AutoAdvance = true;
            yield return new WaitForSecondsRealtime(3f);
            // "+" (yetenek öğren) gerçek arayüz ışın testiyle tıklanır: en üstteki nesne ve derece artışı kaydedilir
            yield return new WaitForSecondsRealtime(1.5f);
            foreach (var ab in UI.I.AbilityButtons)
            {
                var lr = ab.LearnRt;
                if (lr == null || !lr.gameObject.activeInHierarchy) continue;
                var a = h.abilities[ab.Index]; int before = a.Rank;
                var es = UnityEngine.EventSystems.EventSystem.current;
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, lr.position);
                var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = sp, button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
                var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                es.RaycastAll(ped, hits);
                string top = hits.Count > 0 ? hits[0].gameObject.name : "(yok)";
                if (hits.Count > 0)
                {
                    var go = UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(hits[0].gameObject);
                    ped.pointerPress = go; ped.rawPointerPress = hits[0].gameObject;
                    UnityEngine.EventSystems.ExecuteEvents.Execute(go, ped, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                }
                Note($"LEARN TEST {a.id}: top={top} rank {before} -> {a.Rank}");
                yield return new WaitForSecondsRealtime(0.3f);
            }
            Shot("fx_learn");
            // Ejder uçuşu: Shadewing kahramanın önünde havada (kanat çırpışı + süzülme)
            var sw = Resources.FindObjectsOfTypeAll<ShadewingAI>();
            if (sw.Length > 0 && sw[0] != null)
            {
                var s = sw[0]; s.gameObject.SetActive(true); s.enabled = false;
                s.transform.position = h.unit.Pos + CameraRig.I.transform.forward.Flat().normalized * 9f;
                s.transform.rotation = Quaternion.LookRotation(-CameraRig.I.transform.forward.Flat());
                var m = s.unit.rig.model; if (m) m.localPosition = Vector3.up * 4f;
                CameraRig.I.distance = CameraRig.I.maxDist;
                for (int k = 0; k < 4; k++) { yield return new WaitForSeconds(0.33f); Shot("fx_fly" + k); }
            }
            Note("FX TEST DONE");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        Vector3? arenaShot;
        IEnumerator ArenaTour(Hero h, Vector3 center, float r, int c)
        {
            var cam = CameraRig.I; float d0 = cam.distance;
            cam.distance = cam.maxDist;
            var back = h.transform.position;
            foreach (var dir in new[] { Vector3.forward, Vector3.back })
            {
                h.transform.position = center + dir * (r - 1.5f);
                cam.SnapTo(h.transform.position);
                yield return new WaitForSeconds(0.6f);
                Shot($"c{c}_arena_{(dir.z > 0 ? "N" : "S")}");
                yield return new WaitForSeconds(0.2f);
            }
            h.transform.position = back; cam.SnapTo(back); cam.distance = d0;
        }

        IEnumerator PlayChapter(int c)
        {
            float t0 = Time.time, nextShot = Time.time + 3f, lastMove = Time.time;
            Vector3 lastPos = Vector3.zero;
            int stuckShots = 0;
            while (true)
            {
                var gm = GameManager.I;
                var h = Hero.I;
                // Açılır pencere (ödül, ganimet): oyun durur; bir sn sonra son düğmeye bas
                if (GameManager.Paused)
                {
                    float w0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - w0 < 1.2f) yield return null;
                    var dim = GameObject.Find("modalKarartma");
                    if (dim != null)
                    {
                        Shot($"c{c}_popup");
                        var bs = dim.GetComponentsInChildren<UnityEngine.UI.Button>();
                        if (bs.Length > 0) { Note("popup → " + bs[bs.Length - 1].name); bs[bs.Length - 1].onClick.Invoke(); }
                    }
                    else gm.Pause(false);
                    yield return null;
                    continue;
                }
                if (gm.Chapter != c && gm.current != null) { Note("chapter auto-advanced"); yield break; }
                if (gm.state == GameManager.State.Results)
                {
                    Note($"CHAPTER {c} COMPLETE in {Time.time - t0:0}s");
                    yield return new WaitForSeconds(1.5f);
                    Shot($"c{c}_results");
                    yield break;
                }
                if (gm.state == GameManager.State.GameOver) { Note("HERO DIED"); Shot($"c{c}_died"); yield break; }
                if (Time.time - t0 > chapterLimit) { Note($"TIMEOUT chapter {c} (objective: {Objective()})"); Shot($"c{c}_timeout"); yield break; }
                // Arena turu: her arenaya girişte uzak kamerayla kuzey/güney kenardan birer kare (dış zemin denetimi)
                if (World.ArenaCenter.HasValue && arenaShot != World.ArenaCenter && GameManager.CanControl && h != null)
                {
                    arenaShot = World.ArenaCenter;
                    yield return ArenaTour(h, World.ArenaCenter.Value, World.ArenaRadius, c);
                }
                // Performans: 5 sn'de bir ortalama FPS, 30'un altındaysa kaydet
                fpsN++; fpsT += Time.unscaledDeltaTime;
                if (fpsT > 5f) { float fps = fpsN / fpsT; if (fps < 30f) Note($"LOW FPS {fps:0} at {(h != null ? h.unit.Pos.ToString() : "-")}"); fpsN = 0; fpsT = 0; }
                bool cine = CameraRig.I != null && CameraRig.I.InOrbit;   // ara sahne kamerası: kadrajı denetlemek için sık çekim
                if (Time.time > nextShot) { nextShot = Time.time + (cine ? Mathf.Min(2.5f, argEvery) : argEvery); Shot($"c{c}_{(int)(Time.time - t0):000}s{(cine ? "_cine" : "")}"); }

                if (h != null && h.unit != null && !h.unit.Dead)
                {
                    h.unit.invulnerable = Mathf.Max(h.unit.invulnerable, 1f);
                    h.mana = h.maxMana;
                    if (GameManager.CanControl) Drive(h, gm.current);
                    // Takılma tespiti
                    if (KS.FlatDist(h.unit.Pos, lastPos) > 1f || Unit.Nearest(h.unit.Pos, Team.Enemy, 6f) != null) { lastPos = h.unit.Pos; lastMove = Time.time; }   // yerinde dövüşmek takılma değil
                    else if (Time.time - lastMove > 25f && GameManager.CanControl)
                    {
                        lastMove = Time.time;
                        Note($"STUCK? pos={h.unit.Pos} objective='{Objective()}'");
                        if (stuckShots++ < 3) Shot($"c{c}_stuck");
                        // Hedefe ışınla (bulmaca/engel nedeniyle ilerleyemiyorsa)
                        var gt = gm.current != null ? gm.current.GuideTarget : null;
                        if (gt.HasValue && KS.FlatDist(h.unit.Pos, gt.Value) > 4f) h.transform.position = gt.Value;
                        else if (gm.current != null) { Note("DevSkipPuzzle"); gm.current.DevSkipPuzzle(); }   // bulmaca: bot çözemez
                    }
                }
                yield return null;
            }
        }

        string Objective()
        {
            var t = UI.I != null ? UI.I.ObjectiveText : null;
            return t ?? "";
        }

        float actT, castT;
        int fpsN; float fpsT;

        void Drive(Hero h, ChapterBase ch)
        {
            if (Hero.SkillPoints > 0) h.AutoLearn();
            actT -= Time.deltaTime; castT -= Time.deltaTime;
            // 1) Etkileşim (sandık, eşya, kaide, kapı...)
            if (h.nearInteract != null && h.nearInteract.available && actT <= 0) { actT = 1f; h.Interact(); return; }
            // 2) Yakında uyanık düşman varsa dövüş
            var enemy = Unit.Nearest(h.unit.Pos, Team.Enemy, 14f);
            if (enemy != null && enemy.invulnerable <= 0f)
            {
                if (actT <= 0) { actT = 0.5f; h.CommandAttack(enemy); }
                if (castT <= 0) { castT = 2.5f; h.Cast(Random.Range(0, 3)); }
                return;
            }
            // 3) Görev hedefi
            var gt = ch != null ? ch.GuideTarget : null;
            if (gt.HasValue) { if (actT <= 0) { actT = 0.4f; h.CommandMove(gt.Value); } return; }
            // 4) Uzaktaki düşmanlar
            var far = Unit.Nearest(h.unit.Pos, Team.Enemy, 80f);
            if (far != null && actT <= 0) { actT = 0.5f; h.CommandAttack(far); }
        }
    }
}
