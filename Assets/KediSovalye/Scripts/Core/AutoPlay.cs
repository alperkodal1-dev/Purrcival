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
            // Kullanıcı: bot normal oyuncu gibi, acelesiz oynasın (hasar x1, mana normal). Eski hızlı test: -fast
            FastBot = System.Array.IndexOf(args, "-fast") >= 0;
            Mortal = System.Array.IndexOf(args, "-mortal") >= 0;   // gerçek oyuncu gibi: ölümsüzlük yok, iksir içer, alanlardan kaçar
            Unit.BotDamageMul = FastBot ? 8f : 1f;
            if (FastBot) GameManager.Speed = 1f;
            // Bot kendi kaydıyla sıfırdan başlar (eski koşulardan kalan seviye 36 / binlerce altın WC3 testini bozuyordu)
            PlayerPrefs.DeleteKey(SaveSystem.BotKey);
            SaveSystem.Load();
            // Argümanlar bileşen eklenmeden önce okunur (Awake hemen çalışır ve çıktı klasörünü kurar)
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-autoplayOut") argOut = args[i + 1];
                if (args[i] == "-classic") classicCam = true;
                if (args[i] == "-autoplayFrom") int.TryParse(args[i + 1], out argFrom);
                if (args[i] == "-shotEvery") float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out argEvery);
                if (args[i] == "-autoplayChapterTime") float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out argLimit);
            }
            CameraRig.ForceChase = !classicCam;   // oyunun varsayılanı arkadan (WoW) kamera; -classic ile eski üstten görünüm
            var go = new GameObject("AutoPlay");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoPlay>();
        }
        static bool classicCam; static string argOut; static int argFrom; static float argLimit = 420f; static float argEvery = 9f;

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
        public static byte[] Png(Color32[] px, int w, int h)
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
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-skilltest") >= 0) { yield return SkillTest(); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-fxgallery") >= 0) { yield return FxGallery(); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dragontest") >= 0) { yield return DragonTest(); yield break; }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-showreel") >= 0) { yield return Showreel(); yield break; }
            int n = GameManager.ChapterNames.Length;
            for (int c = startFrom; c < n; c++)
            {
                Note("=== CHAPTER " + c + " " + GameManager.ChapterNames[c]); chapterDeaths = 0;
                GameManager.I.StartChapter(c, true);
                yield return PlayChapter(c);
            }
            Note("ALL DONE");
            yield return new WaitForSeconds(2f);
            Application.Quit();
        }

        /// <summary>
        /// Yetenek denetimi (-skilltest): Bölüm III'te Aldric'i Çağır (R), Gölge Adımı İnfazı (V) ve düşman özel yetenekleri
        /// (Kalkan Darbesi, Ezici Darbe) sık karelerle çekilir. Bot normal koşuda bunları kullanmaz.
        /// </summary>
        IEnumerator SkillTest()
        {
            var d = SaveSystem.Data;
            foreach (var r in new[] { Relics.MoonCloak, Relics.OathSigil, Relics.Bond }) if (!d.relics.Contains(r)) d.relics.Add(r);
            d.level = Mathf.Max(d.level, 13);
            d.skillRanks.RemoveAll(x => x.StartsWith("ulti:") || x.StartsWith("shadow:") || x.StartsWith("dash:"));
            d.skillRanks.Add("ulti:1"); d.skillRanks.Add("shadow:3"); d.skillRanks.Add("dash:1");
            GameManager.I.StartChapter(3, true);
            float w = 0; while ((!GameManager.CanControl || Hero.I == null) && w < 60f) { w += Time.unscaledDeltaTime; if (GameManager.Paused) GameManager.I.Pause(false); yield return null; }
            // Bölüm açılış konuşmaları bitsin: kontrol 2 sn kesintisiz açık kalana dek bekle
            float ok = 0f; w = 0f;
            while (ok < 2f && w < 90f) { w += Time.deltaTime; ok = GameManager.CanControl ? ok + Time.deltaTime : 0f; if (GameManager.Paused) GameManager.I.Pause(false); yield return null; }
            d.level = Mathf.Max(d.level, 13);
            d.skillRanks.RemoveAll(x => x.StartsWith("ulti:") || x.StartsWith("shadow:") || x.StartsWith("dash:"));
            d.skillRanks.Add("ulti:1"); d.skillRanks.Add("shadow:3"); d.skillRanks.Add("dash:1");
            foreach (var r in new[] { Relics.MoonCloak, Relics.OathSigil, Relics.Bond }) if (!d.relics.Contains(r)) d.relics.Add(r);
            d.aldricSword = "volkan";   // Gnasher ganimeti Kor Yürek Aldric'te görünsün
            var h = Hero.I; h.unit.invulnerable = 999f; h.mana = h.maxMana;
            foreach (var a in h.abilities) a.cd = 0f;
            Note("SKILLTEST ready canControl=" + GameManager.CanControl + " ulti unlocked=" + h.abilities[h.AbilityIndex("ulti")].Unlocked + " shadow unlocked=" + h.abilities[h.AbilityIndex("shadow")].Unlocked);
            foreach (var u in Unit.All.ToArray()) if (u.team == Team.Enemy) u.gameObject.SetActive(false);
            var p = h.unit.Pos; var f = h.transform.forward.Flat().normalized;
            var e1 = EnemyAI.Spawn(Models.RatKind.Asker, World.Resolve(p + f * 7f, 0.4f), 180, GameManager.I.current.transform);
            var e2 = EnemyAI.Spawn(Models.RatKind.Kalkan, World.Resolve(p + f * 6f + Vector3.Cross(Vector3.up, f) * 3f, 0.4f), 180, GameManager.I.current.transform);
            var e3 = EnemyAI.Spawn(Models.RatKind.Iri, World.Resolve(p + f * 6f - Vector3.Cross(Vector3.up, f) * 3f, 0.4f), 180, GameManager.I.current.transform);
            foreach (var e in new[] { e1, e2, e3 }) { e.unit.maxHp = e.unit.hp = 5000; }
            yield return new WaitForSeconds(0.5f);
            Note("SKILLTEST ulti cast=" + h.CastId("ulti"));
            for (int i = 0; i < 12; i++) { yield return new WaitForSeconds(0.3f); Shot("sk_ulti_" + i.ToString("00")); }
            yield return new WaitForSeconds(2f); Shot("sk_aldric_fight");
            // Aldric'e ekipman: miğfer/zırh/çizme onun üstünde görünüyor mu + çanta Aldric sekmesi
            foreach (var id in new[] { "h_horned", "a_oath", "b_moonstride" }) { Loot.Give(id); Gear.EquipAldric(id); }
            yield return new WaitForSeconds(0.6f);
            var alAi = FindFirstObjectByType<ArslanAI>();
            if (alAi != null) { CameraRig.I.Orbit(alAi.unit.Pos + Vector3.up * 1.4f, 4f); CameraRig.I.distance = 6f; }
            yield return new WaitForSeconds(0.8f); Shot("sk_aldric_gear");
            yield return new WaitForSeconds(1.5f); Shot("sk_aldric_gear2");
            CameraRig.I.EndOrbit();
            // Aldric dururken (yandan): dik mi, zeminde sallanıyor mu
            var alI = FindFirstObjectByType<ArslanAI>();
            if (alI != null)
            {
                CameraRig.I.ShotRaw = true;
                var sideP = alI.unit.Pos + alI.transform.right * 5f + Vector3.up * 1.6f;
                CameraRig.I.Shot(sideP, sideP, alI.unit.Pos + Vector3.up * 1.3f, 2f);
                for (int i = 0; i < 8; i++) { yield return new WaitForSeconds(0.15f); Shot("sk_aldric_idle_" + i); }
                CameraRig.I.ShotRaw = false; CameraRig.I.EndOrbit();
            }
            UI.SheetAldric = true; UI.I.SendMessage("ShowInventory", SendMessageOptions.DontRequireReceiver);
            yield return new WaitForSecondsRealtime(1.5f); Shot("sk_aldric_sheet");
            var dimA = GameObject.Find("modalKarartma"); if (dimA != null) Destroy(dimA);
            GameManager.Paused = false; Time.timeScale = GameManager.Speed; UI.SheetAldric = false;
            foreach (var id in new[] { "h_horned", "a_oath", "b_moonstride" }) Gear.UnequipAldric(id);
            h.mana = h.maxMana; if (e1 == null || e1.unit.Dead) { e1 = EnemyAI.Spawn(Models.RatKind.Asker, World.Resolve(h.unit.Pos + h.transform.forward * 6f, 0.4f), 180, GameManager.I.current.transform); e1.unit.maxHp = e1.unit.hp = 5000; yield return new WaitForSeconds(0.3f); }
            h.CommandAttack(e1.unit);
            yield return new WaitForSeconds(0.3f);
            Note("SKILLTEST shadow stealth=" + h.CastId("shadow") + " stealthed=" + h.Stealthed);
            for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.3f); Shot("sk_stealth_" + i.ToString("00")); }
            Note("SKILLTEST shadow execute=" + h.CastId("shadow"));
            for (int i = 0; i < 12; i++) { yield return new WaitForSecondsRealtime(0.15f); Shot("sk_shadow_" + i.ToString("00")); }
            Note("SKILLTEST e1 dead=" + e1.unit.Dead);
            // Sırt görünümü: düşmanlar yokken kılıçlar sırta takılır; kedi ve Aldric arkadan
            foreach (var u in Unit.All.ToArray()) if (u.team == Team.Enemy) u.gameObject.SetActive(false);
            yield return new WaitForSeconds(6f);
            var alB = FindFirstObjectByType<ArslanAI>();
            foreach (var who in new Unit[] { h.unit, alB != null ? alB.unit : null })
            {
                if (who == null) continue;
                if (who.rig != null) { who.rig.SetSheathed(false, true); who.rig.SetSheathed(true, true); }
                var back = who.Pos - who.transform.forward * 3.2f + Vector3.up * (who == h.unit ? 1.6f : 2.6f);
                CameraRig.I.ShotRaw = true;
                CameraRig.I.Shot(back, back, who.Pos + Vector3.up * (who == h.unit ? 0.8f : 1.5f), 2f);
                yield return new WaitForSeconds(0.4f); Shot(who == h.unit ? "sk_back_cat" : "sk_back_aldric");
                CameraRig.I.ShotRaw = false;
            }
            if (alB != null)
            {
                // Düşman yokken dururken yandan: dik mi, sallanıyor mu (8 kare)
                CameraRig.I.ShotRaw = true;
                var sp2 = alB.unit.Pos + alB.transform.right * 5f + Vector3.up * 1.5f;
                CameraRig.I.Shot(sp2, sp2, alB.unit.Pos + Vector3.up * 1.3f, 3f);
                for (int i = 0; i < 8; i++) { yield return new WaitForSeconds(0.2f); Shot("sk_aldric_rest_" + i); }
                CameraRig.I.ShotRaw = false;
            }
            // Kedinin rogue yürüyüşü: sahnede sadece kedi; kamera yürüyen kediyi yandan / önden-çapraz izler
            {
                var hidden = new System.Collections.Generic.List<GameObject>();
                foreach (var u in Unit.All.ToArray()) if (u != h.unit && u.gameObject.activeSelf) { hidden.Add(u.gameObject); u.gameObject.SetActive(false); }
                yield return new WaitForSeconds(0.5f);
                var fw = h.transform.forward.Flat().normalized; var rt = Vector3.Cross(Vector3.up, fw);
                var from = h.unit.Pos; var dest = World.Resolve(from + fw * 10f, h.unit.radius);
                CameraRig.I.ShotRaw = true;
                h.CommandMove(dest);
                for (int i = 0; i < 14; i++)
                {
                    var c = h.unit.Pos + rt * 4.2f + Vector3.up * 1.1f;
                    CameraRig.I.Shot(c, c, h.unit.Pos + Vector3.up * 0.55f, 0.01f);
                    yield return new WaitForSeconds(0.13f); Shot("sk_walk_side_" + i.ToString("00"));
                }
                yield return new WaitForSeconds(1f);
                h.CommandMove(World.Resolve(from, h.unit.radius));
                for (int i = 0; i < 8; i++)
                {
                    var f2 = h.transform.forward.Flat().normalized;
                    var c = h.unit.Pos + f2 * 3.6f + Vector3.Cross(Vector3.up, f2) * 1.8f + Vector3.up * 1.3f;
                    CameraRig.I.Shot(c, c, h.unit.Pos + Vector3.up * 0.55f, 0.01f);
                    yield return new WaitForSeconds(0.18f); Shot("sk_walk_front_" + i);
                }
                // Gizlilikte sinsi yürüyüş (yandan)
                h.DebugStealth(10f);
                var sneakFrom = h.unit.Pos;
                h.CommandMove(World.Resolve(sneakFrom + h.transform.forward.Flat().normalized * 8f, h.unit.radius));
                for (int i = 0; i < 10; i++)
                {
                    var f3 = h.transform.forward.Flat().normalized;
                    var c3 = h.unit.Pos + Vector3.Cross(Vector3.up, f3) * 3.8f + Vector3.up * 1.1f;
                    CameraRig.I.Shot(c3, c3, h.unit.Pos + Vector3.up * 0.5f, 0.01f);
                    yield return new WaitForSeconds(0.25f); Shot("sk_sneak_" + i);
                }
                // Sırttaki hançer: düşmansız 5 sn → kınına girer; oyun kamerası açısından ve yakından arkadan
                yield return new WaitForSeconds(5f);
                Note("SHEATH cat sheathed=" + (h.unit.rig != null && h.unit.rig.sheathed));
                if (h.unit.rig != null && h.unit.rig.weapon != null)
                {
                    var sw = h.unit.rig.weapon; var rel = h.transform.InverseTransformPoint(sw.position);
                    var rs = sw.GetComponentsInChildren<Renderer>(true);
                    string rb = ""; foreach (var r in rs) rb += $" [{r.name} en={r.enabled} act={r.gameObject.activeInHierarchy} b={r.bounds.size} c={h.transform.InverseTransformPoint(r.bounds.center)}]";
                    Note($"SHEATH weapon parent={sw.parent?.name} rel={rel} lossy={sw.lossyScale} active={sw.gameObject.activeInHierarchy} renderers={rs.Length}{rb}");
                    var bs = h.unit.rig.backSocket; if (bs != null) Note($"SHEATH backSocket parent={bs.parent?.name} rel={h.transform.InverseTransformPoint(bs.position)} lossy={bs.lossyScale}");
                    var hr = h.GetComponentsInChildren<SkinnedMeshRenderer>(); foreach (var r in hr) Note($"SHEATH body {r.name} bounds={r.bounds.size} c={h.transform.InverseTransformPoint(r.bounds.center)}");
                }
                var bf = h.transform.forward.Flat().normalized;
                foreach (var (nm, back, up, side) in new[] { ("sk_backdagger_game", 6.8f, 3.2f, 0f), ("sk_backdagger_close", 2.6f, 1.5f, 0.8f), ("sk_backdagger_side", 2.4f, 1.3f, 2f) })
                {
                    var c = h.unit.Pos - bf * back + Vector3.Cross(Vector3.up, bf) * side + Vector3.up * up;
                    CameraRig.I.Shot(c, c, h.unit.Pos + Vector3.up * 0.9f, 0.01f);
                    yield return new WaitForSeconds(0.35f); Shot(nm);
                }
                // Aldric iki elli savuruş: sabit hedef, yandan, bir savuruş boyunca sık kare
                var alS = FindFirstObjectByType<ArslanAI>(FindObjectsInactive.Include);
                if (alS != null)
                {
                    alS.gameObject.SetActive(true);
                    var ap = World.Resolve(h.unit.Pos + rt * 4f, alS.unit.radius); alS.transform.position = ap;
                    var dummy = EnemyAI.Spawn(Models.RatKind.Iri, World.Resolve(ap + fw * 2.6f, 0.5f), 180, GameManager.I.current.transform);
                    dummy.unit.maxHp = dummy.unit.hp = 99999; dummy.enabled = false;
                    alS.unit.FaceInstant(dummy.unit.Pos - ap);
                    for (int s = 0; s < 2; s++)
                    {
                        if (alS == null || alS.unit == null || alS.unit.Dead) break;
                        float tw = Time.time + 4f;
                        yield return new WaitUntil(() => alS == null || alS.unit.rig.ActionProgress >= 0f || Time.time > tw);
                        if (alS == null) break;
                        string a = alS.unit.rig.action;
                        for (int i = 0; i < 12; i++)
                        {
                            if (alS == null || alS.unit == null || alS.unit.Dead) break;   // Aldric'in süresi dolup kaybolabilir
                            var sideC = alS.unit.Pos + alS.transform.right * 6f + alS.transform.forward * 1.2f + Vector3.up * 2f;
                            CameraRig.I.Shot(sideC, sideC, alS.unit.Pos + alS.transform.forward * 1f + Vector3.up * 1.6f, 0.01f);
                            Shot("sk_swing" + s + "_" + a + "_" + i.ToString("00"));
                            yield return new WaitForSeconds(0.085f);
                        }
                        float tw2 = Time.time + 3f; yield return new WaitUntil(() => alS == null || alS.unit.rig.ActionProgress < 0f || Time.time > tw2);
                    }
                    // Kalabalık: 6 fare Aldric ve kediye saldırır → iç içe giriyor mu, menzilden mi vuruyorlar
                    dummy.enabled = true;
                    for (int k = 0; k < 6; k++) { var e = EnemyAI.Spawn(k % 2 == 0 ? Models.RatKind.Asker : Models.RatKind.Kalkan, World.Resolve(ap + Quaternion.Euler(0, k * 60f, 0) * fw * 7f, 0.4f), 0, GameManager.I.current.transform); e.unit.maxHp = e.unit.hp = 99999; e.Alert(); }
                    var top = ap + Vector3.up * 13f - fw * 4f;
                    CameraRig.I.Shot(top, top, ap, 0.01f);
                    for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.7f); Shot("sk_crowd_" + i); }
                }
                foreach (var g in hidden) if (g != null && g.GetComponent<Unit>() != null && !g.GetComponent<Unit>().Dead && g.GetComponent<ArslanAI>() == null) g.SetActive(true);
                CameraRig.I.ShotRaw = false;
            }
            CameraRig.I.EndOrbit();
            for (int i = 0; i < 15; i++) { yield return new WaitForSeconds(0.5f); Shot("sk_pvp_" + i.ToString("00")); }
            // Görünür ekipman: efsanevi miğfer/zırh/çizme giyilince kahramanda ve çanta önizlemesinde görünüyor mu
            foreach (var id in new[] { "h_horned", "a_oath", "b_moonstride", "r_swift", "am_moon" }) { Loot.Give(id); Gear.Equip(id); }
            foreach (var u in Unit.All.ToArray()) if (u.team == Team.Enemy) u.gameObject.SetActive(false);
            yield return new WaitForSeconds(2.5f);
            // Deney: aynı modeller kahramanın önünde yerde, ayrı obje olarak (görünüyorsa sorun kemiğe takmada)
            var fwd2 = CameraRig.I.transform.forward.Flat().normalized; var rt2 = Vector3.Cross(Vector3.up, fwd2);
            int gi = 0;
            foreach (var gm in new[] { "Gear_Helm", "Gear_Armor", "Gear_BootL" })
            {
                var pf = Resources.Load<GameObject>("Props/" + gm);
                if (pf == null) { Note("GEARTEST no prefab " + gm); continue; }
                var go = Instantiate(pf); go.name = "Deney_" + gm;
                Models.ApplyTextures(go, gm);
                var bb = Props.BoundsOf(go); float lg = Mathf.Max(bb.size.x, Mathf.Max(bb.size.y, bb.size.z));
                go.transform.localScale *= 1.0f / Mathf.Max(0.001f, lg);
                go.transform.position = h.unit.Pos + fwd2 * 2.5f + rt2 * (gi - 1) * 1.3f + Vector3.up * 0.5f;
                int rc = 0; foreach (var rr in go.GetComponentsInChildren<Renderer>()) { rc++; Note($"GEARTEST {gm} renderer={rr.GetType().Name} enabled={rr.enabled} active={rr.gameObject.activeInHierarchy} layer={rr.gameObject.layer} mat={(rr.sharedMaterial ? rr.sharedMaterial.shader.name : "null")}"); }
                Note($"GEARTEST {gm} renderers={rc} bounds={Props.BoundsOf(go).size}");
                gi++;
            }
            yield return new WaitForSeconds(0.5f); Shot("sk_gear_ground");
            CameraRig.I.Orbit(h.unit.Pos + Vector3.up * 1f, 4f);   // test karesi: yakın (oyunda kullanılmaz)
            CameraRig.I.distance = 4.5f;
            yield return new WaitForSeconds(0.8f); Shot("sk_gear_front");
            yield return new WaitForSeconds(1.6f); Shot("sk_gear_side");
            CameraRig.I.EndOrbit();
            yield return new WaitForSeconds(1f); Shot("sk_gear_game");
            var bag = GameObject.Find("CantaBtn") ?? GameObject.Find("Canta");
            UI.I.SendMessage("ShowInventory", SendMessageOptions.DontRequireReceiver);
            yield return new WaitForSecondsRealtime(1.5f); Shot("sk_gear_sheet");
            Note("SKILLTEST DONE"); Time.timeScale = GameManager.Speed;
            yield return new WaitForSeconds(1f);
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
                s.unit.rig.airY = 4f;
                CameraRig.I.distance = CameraRig.I.maxDist;
                for (int k = 0; k < 4; k++) { yield return new WaitForSeconds(0.33f); Shot("fx_fly" + k); }
            }
            Note("FX TEST DONE");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>Efekt galerisi (-fxgallery): bağlı her paket efekti kahramanın önünde tek tek oynatılır, iki kare alınır (seçim için).</summary>
        IEnumerator FxGallery()
        {
            GameManager.I.StartChapter(0, true);
            float w = 0; while ((!GameManager.CanControl || Hero.I == null) && w < 60f) { w += Time.unscaledDeltaTime; if (GameManager.Paused) GameManager.I.Pause(false); yield return null; }
            UI.AutoAdvance = true;
            yield return new WaitForSecondsRealtime(3f);
            var h = Hero.I; h.unit.invulnerable = 9999f;
            foreach (var u in Unit.All.ToArray()) if (u.team == Team.Enemy) u.gameObject.SetActive(false);
            var links = PackLinks.I;
            if (links == null) { Note("NO PACKLINKS"); Application.Quit(); yield break; }
            var seen = new System.Collections.Generic.HashSet<GameObject>();
            foreach (var l in links.effects)
            {
                if (l.prefab == null || !seen.Add(l.prefab)) continue;
                var f = CameraRig.I.transform.forward; f.y = 0; f.Normalize();
                var p = h.unit.Pos + f * 3f + Vector3.up * 0.8f;
                var go = Instantiate(l.prefab, p, Quaternion.LookRotation(-f));
                go.transform.localScale *= 1.2f;
                string tag = "fx_" + l.key + "_" + System.Text.RegularExpressions.Regex.Replace(l.prefab.name, "[^A-Za-z0-9]+", "");
                yield return new WaitForSeconds(0.35f); Shot(tag + "_a");
                yield return new WaitForSeconds(0.6f); Shot(tag + "_b");
                yield return new WaitForSeconds(0.3f);
                Destroy(go);
                yield return new WaitForSeconds(0.3f);
            }
            Note("FX GALLERY DONE");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>Ejder testi (-dragontest): Bölüm IV'te Shadewing kalkış/iniş, Nyxmaw ateş nefesi ve Cehennem Girdabı; sık kare.</summary>
        IEnumerator DragonTest()
        {
            GameManager.I.StartChapter(4, true);
            float w = 0; while ((!GameManager.CanControl || Hero.I == null) && w < 60f) { w += Time.unscaledDeltaTime; if (GameManager.Paused) GameManager.I.Pause(false); yield return null; }
            for (int k = 0; k < 5; k++)   // bölüm başı pencereleri (yeni güç vb.) kapansın
            {
                yield return new WaitForSecondsRealtime(1.0f);
                var dim = GameObject.Find("modalKarartma");
                if (dim != null) { var bs = dim.GetComponentsInChildren<UnityEngine.UI.Button>(); if (bs.Length > 0) bs[bs.Length - 1].onClick.Invoke(); }
                if (GameManager.Paused) GameManager.I.Pause(false);
            }
            var h = Hero.I; h.unit.invulnerable = 9999f;
            foreach (var u in Unit.All.ToArray()) if (u.team == Team.Enemy) u.gameObject.SetActive(false);
            CameraRig.ForceChase = false; CameraRig.ForceClassic = true; CameraRig.I.yaw = 0f; CameraRig.I.distance = CameraRig.I.maxDist;
            yield return null;
            var f = CameraRig.I.transform.forward; f.y = 0; f.Normalize();
            // Shadewing: havalanma + iniş
            var sw = ShadewingAI.SpawnShadewing(h.unit.Pos + f * 8f, GameManager.I.current.transform);
            sw.enabled = false; sw.transform.rotation = Quaternion.LookRotation(-f);
            yield return new WaitForSeconds(1f);
            // Yandan kamera: yükselme açıkça görünsün; Aldric kadrajdan çıkarılır
            foreach (var u in Unit.All.ToArray()) if (u.team == Team.Player && u != h.unit) u.gameObject.SetActive(false);
            var side = Vector3.Cross(Vector3.up, f).normalized;
            CameraRig.I.enabled = false;
            var camT = Camera.main.transform;
            camT.position = sw.transform.position + side * 16f + Vector3.up * 4f;
            camT.LookAt(sw.transform.position + Vector3.up * 4.5f);
            var co = StartCoroutine(sw.SkyFire());
            for (int i = 0; i < 22; i++) { yield return new WaitForSeconds(0.35f); Shot("dragon_sw_" + i.ToString("00")); }
            CameraRig.I.enabled = true;
            yield return new WaitForSeconds(3f);
            Destroy(sw.gameObject);
            // Nyxmaw: ateş nefesi (ayaklar sabit, kafa sağa-sola)
            var wy = WyrmAI.SpawnWyrm(h.unit.Pos + f * 9f, GameManager.I.current.transform);
            wy.enabled = false; wy.transform.rotation = Quaternion.LookRotation(-f);
            yield return new WaitForSeconds(1f);
            StartCoroutine(wy.Breath());
            for (int i = 0; i < 18; i++) { yield return new WaitForSeconds(0.4f); Shot("dragon_breath_" + i.ToString("00")); }
            yield return new WaitForSeconds(1.5f);
            StartCoroutine(wy.InfernoSpin());
            for (int i = 0; i < 20; i++) { yield return new WaitForSeconds(0.4f); Shot("dragon_inferno_" + i.ToString("00")); }
            Note("DRAGON TEST DONE");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        // ---------------------------------------------------------------- Tanıtım videosu (-showreel)
        int recN;
        /// <summary>Oyun zamanı kayda kilitli (Time.captureFramerate): her kare 1/fps sn ilerler, PNG yazmak ne kadar sürerse sürsün akıcı.</summary>
        IEnumerator Record(float seconds, int fps = 20)
        {
            Time.captureFramerate = fps;
            int frames = Mathf.RoundToInt(seconds * fps);
            for (int i = 0; i < frames; i++)
            {
                yield return new WaitForEndOfFrame();
                int w = Screen.width, h = Screen.height;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                var px = tex.GetPixels32(); Destroy(tex);
                File.WriteAllBytes(Path.Combine(outDir, $"rec_{recN++:00000}.png"), Png(px, w, h));
            }
            Time.captureFramerate = 0;
        }

        IEnumerator CloseModals(int n)
        {
            for (int k = 0; k < n; k++)
            {
                yield return new WaitForSecondsRealtime(0.8f);
                var dim = GameObject.Find("modalKarartma");
                if (dim != null) { var bs = dim.GetComponentsInChildren<UnityEngine.UI.Button>(); if (bs.Length > 0) bs[bs.Length - 1].onClick.Invoke(); }
                if (GameManager.Paused) GameManager.I.Pause(false);
            }
        }

        IEnumerator Showreel()
        {
            Unit.BotDamageMul = 1.5f;   // dövüş videoda biraz sürsün
            // 1) Bölüm I: arkadan kamera, fare kampında dövüş (bot sürer)
            GameManager.I.StartChapter(0, true);
            float w = 0; while ((!GameManager.CanControl || Hero.I == null) && w < 90f) { w += Time.unscaledDeltaTime; if (GameManager.Paused) GameManager.I.Pause(false); yield return null; }
            yield return CloseModals(3);
            var h = Hero.I; h.unit.invulnerable = 9999f;
            var foe = Unit.Nearest(h.unit.Pos, Team.Enemy, 200f);
            if (foe != null)
            {
                var d = (h.unit.Pos - foe.Pos).Flat().normalized; if (d.sqrMagnitude < 0.1f) d = Vector3.back;
                h.transform.position = World.Resolve(foe.Pos + d * 9f, h.unit.radius);
                h.transform.rotation = Quaternion.LookRotation(-d);
                CameraRig.I.yaw = h.transform.eulerAngles.y; CameraRig.I.SnapTo(h.transform.position);
            }
            yield return new WaitForSeconds(0.5f);
            var drive = StartCoroutine(DriveFor(14f));
            yield return Record(12f);
            StopCoroutine(drive);
            // 2) Bölüm IV: Shadewing yandan kalkış (ejder testinin kurgusu)
            GameManager.I.StartChapter(4, true);
            w = 0; while ((!GameManager.CanControl || Hero.I == null) && w < 90f) { w += Time.unscaledDeltaTime; if (GameManager.Paused) GameManager.I.Pause(false); yield return null; }
            yield return CloseModals(5);
            h = Hero.I; h.unit.invulnerable = 9999f;
            foreach (var u in Unit.All.ToArray()) if (u.team == Team.Enemy || (u.team == Team.Player && u != h.unit)) u.gameObject.SetActive(false);
            CameraRig.ForceChase = false; CameraRig.ForceClassic = true; CameraRig.I.yaw = 0f; CameraRig.I.distance = CameraRig.I.maxDist;
            yield return null;
            var f = CameraRig.I.transform.forward; f.y = 0; f.Normalize();
            var sw = ShadewingAI.SpawnShadewing(h.unit.Pos + f * 8f, GameManager.I.current.transform);
            sw.enabled = false; sw.transform.rotation = Quaternion.LookRotation(-f);
            var side = Vector3.Cross(Vector3.up, f).normalized;
            CameraRig.I.enabled = false;
            var camT = Camera.main.transform;
            camT.position = sw.transform.position + side * 15f + Vector3.up * 3.5f;
            camT.LookAt(sw.transform.position + Vector3.up * 4f);
            yield return new WaitForSeconds(0.6f);
            StartCoroutine(sw.SkyFire());
            yield return Record(7f);
            Destroy(sw.gameObject);
            // 3) Nyxmaw ateş nefesi: önden-yukarıdan, ayaklar sabit kafa süpürür
            var wy = WyrmAI.SpawnWyrm(h.unit.Pos + f * 14f, GameManager.I.current.transform);
            wy.enabled = false; wy.transform.rotation = Quaternion.LookRotation(-f);
            // Kahramanın arkasından alçak açı: dev ejder ile kedinin boy farkı görünsün
            h.transform.rotation = Quaternion.LookRotation(f);   // kedi ejdere bakar
            camT.position = h.unit.Pos - f * 5f + side * 3f + Vector3.up * 2.2f;
            camT.LookAt(Vector3.Lerp(h.unit.Pos, wy.transform.position, 0.55f) + Vector3.up * 4f);   // kedi ön planda, dev ejder arkada
            yield return new WaitForSeconds(0.6f);
            StartCoroutine(wy.Breath());
            yield return Record(7.5f);
            Destroy(wy.gameObject);
            CameraRig.I.enabled = true;
            // 4) Oyunun son sahnesi: tavan yarığındaki izleyici döner ve uzaklaşır
            if (GameManager.I.current is Chapter4 ch4)
            {
                var fin = StartCoroutine(ch4.WatcherFinale(h.unit.Pos + f * 6f));
                yield return Record(19f);
            }
            Note("SHOWREEL DONE " + recN + " frames");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Ölümlü modda boss başına süre, en düşük can, iksir; bölüm sonunda özet.</summary>
        void TrackDifficulty(Hero h, int c)
        {
            float pct = h.unit.hp / h.unit.maxHp;
            minHpPct = Mathf.Min(minHpPct, pct);
            var b = CameraRig.BossFocus;
            if (b != null && bossName == null) { bossName = b.displayName; bossT0 = Time.time; bossMinHp = 1f; Note($"BOSS START {bossName} heroLv={SaveSystem.Data.level} heroHp={h.unit.maxHp:0} dmg={h.unit.damage:0} bossHp={b.maxHp:0} potions={SaveSystem.Data.potions}"); }
            if (bossName != null) bossMinHp = Mathf.Min(bossMinHp, pct);
            if (b == null && bossName != null) { Note($"BOSS END {bossName} time={Time.time - bossT0:0}s minHp={bossMinHp * 100f:0}% potionsLeft={SaveSystem.Data.potions}"); bossName = null; }
        }

        IEnumerator DriveFor(float sec)
        {
            float t = 0;
            while (t < sec) { t += Time.deltaTime; var h = Hero.I; if (h != null && GameManager.CanControl) { h.mana = h.maxMana; Drive(h, GameManager.I.current); } yield return null; }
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
                    Note($"CHAPTER {c} COMPLETE in {Time.time - t0:0}s" + (Mortal ? $" deaths={chapterDeaths} minHp={minHpPct * 100f:0}% potionsUsed={potionsUsed} lv={SaveSystem.Data.level}" : ""));
                    minHpPct = 1f; potionsUsed = 0;
                    yield return new WaitForSeconds(1.5f);
                    Shot($"c{c}_results");
                    yield break;
                }
                if (gm.state == GameManager.State.GameOver)
                {
                    deaths++; chapterDeaths++;
                    Note($"HERO DIED chapter {c} t={Time.time - t0:0}s boss={(bossName ?? "-")} objective='{Objective()}' deaths={chapterDeaths}");
                    Shot($"c{c}_died{chapterDeaths}");
                    if (!Mortal || chapterDeaths >= 4) { if (Mortal) Note($"GAVE UP chapter {c} after {chapterDeaths} deaths"); yield break; }
                    float w1 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - w1 < 3f) yield return null;
                    bossName = null; bossMinHp = 1f;
                    gm.RetryChapter(); t0 = Time.time;
                    yield return new WaitForSeconds(1f);
                    continue;
                }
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
                if (Time.time > nextShot)
                {
                    nextShot = Time.time + (cine ? Mathf.Min(2.5f, argEvery) : argEvery);
                    Shot($"c{c}_{(int)(Time.time - t0):000}s{(cine ? "_cine" : "")}");
                    // Kamera teşhisi: ilk 15 sn'de kamera konumu ve içinde kaldığı renderer'lar (siyah kare avı)
                    if (Time.time - t0 < 15f && CameraRig.I != null)
                    {
                        var cp = CameraRig.I.cam.transform.position; string inside = "";
                        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                            if (r.enabled && r.bounds.Contains(cp) && r.bounds.size.magnitude > 0.5f) inside += $" {r.name}({r.transform.parent?.name}) b={r.bounds.size}";
                        Note($"CAM pos={cp} fwd={CameraRig.I.cam.transform.forward} hero={(h != null ? h.unit.Pos.ToString() : "-")} inside:{inside}");
                    }
                }

                if (h != null && h.unit != null && !h.unit.Dead)
                {
                    if (!Mortal) h.unit.invulnerable = Mathf.Max(h.unit.invulnerable, 1f);
                    else TrackDifficulty(h, c);
                    if (FastBot) h.mana = h.maxMana;   // normal koşuda mana gerçek: yetenekler mana yettikçe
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
        readonly System.Collections.Generic.Dictionary<Unit, float> ignoreUntil = new System.Collections.Generic.Dictionary<Unit, float>();
        Unit chaseUnit; float chaseBest, chaseT;
        public static bool FastBot, Mortal;
        // Zorluk ölçümü (ölümlü mod)
        int deaths, chapterDeaths, potionsUsed; float minHpPct = 1f, bossMinHp = 1f, bossT0; string bossName; float potT, dodgeT;
        int fpsN; float fpsT;

        void Drive(Hero h, ChapterBase ch)
        {
            if (Hero.SkillPoints > 0) h.AutoLearn();
            actT -= Time.deltaTime; castT -= Time.deltaTime; potT -= Time.deltaTime; dodgeT -= Time.deltaTime;
            if (Mortal)
            {
                // İksir: can %40 altı (oyuncu gibi), mana %25 altı
                if (potT <= 0 && h.unit.hp < h.unit.maxHp * 0.4f && SaveSystem.Data.potions > 0) { potT = 4f; potionsUsed++; h.DrinkPotion(); Note($"POTION hp={h.unit.hp / h.unit.maxHp * 100f:0}% left={SaveSystem.Data.potions}"); }
                if (potT <= 0 && h.mana < h.maxMana * 0.25f && SaveSystem.Data.manaPotions > 0) { potT = 4f; h.DrinkManaPotion(); }
                // Uyarı alanından kaç (yetkin oyuncu): içindeysen kenarın dışına adım at
                Vector3? flee = null;
                foreach (var tg in TelegraphFx.Active)
                {
                    if (tg == null) continue;
                    var cpos = tg.transform.position; float r = tg.Radius;
                    var d = (h.unit.Pos - cpos).Flat(); if (d.magnitude > r + 0.4f || r > 12f) continue;   // arena geneli (güvenli bölge) ayrı
                    var dir = d.sqrMagnitude > 0.01f ? d.normalized : h.transform.right;
                    flee = cpos + dir * (r + 1.3f); break;
                }
                if (flee == null)
                    foreach (var cf in ConeFx.Active)
                    {
                        if (cf == null) continue;
                        var o = cf.transform.position; var to = (h.unit.Pos - o).Flat();
                        if (to.magnitude > cf.range + 0.5f || Vector3.Angle(cf.transform.forward, to) > cf.angle * 0.5f + 8f) continue;
                        flee = h.unit.Pos + Vector3.Cross(Vector3.up, cf.transform.forward).normalized * 4f * (Vector3.Dot(to, cf.transform.right) >= 0 ? 1f : -1f); break;
                    }
                if (flee.HasValue) { if (dodgeT <= 0) { dodgeT = 0.25f; h.CommandMove(World.Resolve(flee.Value, h.unit.radius)); } return; }
                // Boss dövüşünde ulti (Aldric'i çağır)
                if (CameraRig.BossFocus != null && castT <= 0 && h.CastId("ulti")) castT = 1f;
            }
            // 0) Raid mekanikleri: güvenli halkaya koş, işareti kenara taşı, kesilebilir büyüyü kes
            if (BossAI.SafeSpots.Count > 0)
            {
                Vector3 best = BossAI.SafeSpots[0]; foreach (var p in BossAI.SafeSpots) if (KS.FlatDist(h.unit.Pos, p) < KS.FlatDist(h.unit.Pos, best)) best = p;
                if (KS.FlatDist(h.unit.Pos, best) > BossAI.SafeRadius * 0.45f) { if (actT <= 0) { actT = 0.3f; h.CommandMove(best); } return; }
                return;   // halkada bekle
            }
            if (BossAI.MarkOn && World.ArenaCenter.HasValue)
            {
                var c0 = World.ArenaCenter.Value; var away = (h.unit.Pos - c0).Flat(); if (away.sqrMagnitude < 0.1f) away = Vector3.forward;
                var edge = c0 + away.normalized * Mathf.Max(2f, World.ArenaRadius - 1.5f);
                if (KS.FlatDist(h.unit.Pos, edge) > 1.2f) { if (actT <= 0) { actT = 0.3f; h.CommandMove(edge); } return; }
            }
            Unit caster = null;
            foreach (var u in Unit.All) if (!u.Dead && u.team == Team.Enemy && u.Casting && u.castInterruptible && KS.FlatDist(h.unit.Pos, u.Pos) < 9f) { caster = u; break; }
            if (caster != null)
            {
                if (actT <= 0) { actT = 0.4f; h.CommandAttack(caster); }
                if (KS.FlatDist(h.unit.Pos, caster.Pos) < h.unit.attackRange + caster.radius + 1.5f && castT <= 0) { castT = 1.2f; if (!h.CastId("cleave")) h.CastId("spin"); }
                return;
            }
            // 1) Etkileşim (sandık, eşya, kaide, kapı...)
            if (h.nearInteract != null && h.nearInteract.available && actT <= 0) { actT = 1f; h.Interact(); return; }
            // 2) Yakında uyanık düşman varsa dövüş
            Unit enemy = null; float ebd = 14f;
            foreach (var u in Unit.All)
            {
                if (u.Dead || u.team != Team.Enemy || u.invulnerable > 0f) continue;
                if (ignoreUntil.TryGetValue(u, out var iu) && Time.time < iu) continue;
                float d = KS.FlatDist(h.unit.Pos, u.Pos); if (d < ebd) { ebd = d; enemy = u; }
            }
            // Ulaşılamayan düşman (kafes/duvar arkasına sıkışmış): 8 sn'de yaklaşılamazsa 30 sn yok say
            if (enemy != chaseUnit) { chaseUnit = enemy; chaseBest = ebd; chaseT = Time.time; }
            else if (enemy != null)
            {
                if (ebd < chaseBest - 0.5f || ebd < h.unit.attackRange + enemy.radius + 0.6f) { chaseBest = Mathf.Min(chaseBest, ebd); chaseT = Time.time; }
                else if (Time.time - chaseT > 8f && !enemy.isBoss) { ignoreUntil[enemy] = Time.time + 30f; Note($"UNREACHABLE {enemy.displayName} at {enemy.Pos} - ignoring"); chaseUnit = null; enemy = null; }
            }
            if (enemy != null)
            {
                if (actT <= 0) { actT = 0.5f; h.CommandAttack(enemy); }
                if (castT <= 0) { castT = 2.5f; h.Cast(Random.Range(0, 2)); }
                return;
            }
            // 3) Görev hedefi
            var gt = ch != null ? ch.GuideTarget : null;
            if (gt.HasValue) { if (actT <= 0) { actT = 0.4f; h.CommandMove(gt.Value); } return; }
            // 4) Uzaktaki düşmanlar
            var far = Unit.Nearest(h.unit.Pos, Team.Enemy, 80f);
            if (far != null && ignoreUntil.TryGetValue(far, out var fu) && Time.time < fu) far = null;
            if (far != null && actT <= 0) { actT = 0.5f; h.CommandAttack(far); }
        }
    }
}
