using System;
using System.Collections;
using System.IO;
using UnityEngine;
using KediSovalye.PvP;

namespace KediSovalye
{
    /// <summary>
    /// Test (geliştirici): Purrcival.exe -titleProbe -arenaOut klasör → giriş ekranında sırayla her şampiyonu seçer,
    /// vitrin klibini kare kare, mod menüsünü ve lig ayrıntılarını kaydeder, sonra çıkar. Kayıttaki seçili şampiyonu geri yazar.
    /// </summary>
    public class TitleProbe : MonoBehaviour
    {
        public static readonly bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-titleProbe") >= 0;
        string outDir; int shot;

        static string Arg(string k, string def)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == k) return a[i + 1];
            return def;
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            outDir = Arg("-arenaOut", Path.Combine(Application.persistentDataPath, "titleprobe"));
            Directory.CreateDirectory(outDir);
            string keep = ArenaSave.Data.champion;
            // Kullanıcı (3.12): "oyun açılır açılmaz Aldric saçma bir şekilde ekrana koşuyor" → ilk saniyeler kare kare
            for (int i = 0; i < 16; i++) { yield return null; Shot("acilis" + i); yield return new WaitForSecondsRealtime(0.2f); }
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("secim");
            // 3.12 (kullanıcı: "giriş ekranında Aldric'in tutuşu bozuk, eli yok"): Aldric'in elleri yakın çekim (önden, yandan, üstten)
            foreach (var tk in FindObjectsByType<TitleKnight>(FindObjectsSortMode.None))
            {
                var rH = Models.FindDeep(tk.transform, "mixamorig:RightHand"); var lH = Models.FindDeep(tk.transform, "mixamorig:LeftHand");
                if (rH == null) continue;
                var mid = lH != null ? (rH.position + lH.position) * 0.5f : rH.position;
                var rt = new RenderTexture(512, 512, 24); var cam = new GameObject("ElKamera").AddComponent<Camera>();
                cam.targetTexture = rt; cam.fieldOfView = 30f; cam.nearClipPlane = 0.02f; cam.enabled = false;
                var fw = tk.transform.forward; var rgt = tk.transform.right;
                Vector3[] eyes = { mid + fw * 1.2f + Vector3.up * 0.2f, mid + rgt * 1.2f + fw * 0.3f, mid - rgt * 1.2f + fw * 0.3f, mid + Vector3.up * 1.1f + fw * 0.4f };
                for (int i = 0; i < eyes.Length; i++)
                {
                    cam.transform.position = eyes[i]; cam.transform.LookAt(mid); cam.Render();
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    var tex = new Texture2D(512, 512, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); tex.Apply(); RenderTexture.active = prev;
                    File.WriteAllBytes(Path.Combine(outDir, $"aldric_el_{i}.png"), AutoPlay.Png(tex.GetPixels32(), 512, 512)); Destroy(tex);
                }
                Destroy(cam.gameObject); rt.Release();
                using (var w = new StreamWriter(Path.Combine(outDir, "aldric_el.txt")))
                {
                    w.WriteLine($"rH={rH.position} lH={(lH != null ? lH.position.ToString() : "-")} root={tk.transform.position} kneel={tk.kneel}");
                    foreach (var r in tk.GetComponentsInChildren<SkinnedMeshRenderer>(true)) w.WriteLine($"smr {r.name} en={r.enabled} act={r.gameObject.activeInHierarchy} bones={r.bones.Length}");
                }
            }
            // Teşhis: portre önizlemeleri (Arena58'de Rogue kartı simsiyahtı)
            using (var w = new StreamWriter(Path.Combine(outDir, "portreler.txt")))
                foreach (var p in FindObjectsByType<ArenaModelPreview>(FindObjectsSortMode.None))
                {
                    var cam = p.GetComponentInChildren<Camera>(true);
                    int rn = 0, ren = 0; Bounds b = new Bounds(p.transform.position, Vector3.zero);
                    foreach (var r in p.GetComponentsInChildren<Renderer>(true)) { rn++; if (r.enabled && r.gameObject.activeInHierarchy) { ren++; b.Encapsulate(r.bounds); } }
                    w.WriteLine($"{p.name} pos={p.transform.position} active={p.gameObject.activeInHierarchy} cam={(cam != null ? cam.transform.position + " en=" + cam.enabled + " mask=" + cam.cullingMask : "yok")} renderers={rn}/{ren} bounds={b.center} {b.size} rt={(p.rt != null ? p.rt.IsCreated().ToString() : "null")} {p.DebugInfo}");
                    if (p.rt != null)
                    {
                        var prev = RenderTexture.active; RenderTexture.active = p.rt;
                        var tex = new Texture2D(p.rt.width, p.rt.height, TextureFormat.RGBA32, false);
                        tex.ReadPixels(new Rect(0, 0, p.rt.width, p.rt.height), 0, 0); tex.Apply(); RenderTexture.active = prev;
                        File.WriteAllBytes(Path.Combine(outDir, $"rt_{p.transform.position.x:0}.png"), AutoPlay.Png(tex.GetPixels32(), tex.width, tex.height)); Destroy(tex);
                    }
                }
            foreach (var c in ChampInfo.All)
            {
                UI.I.ProbePick(c);
                yield return new WaitForSecondsRealtime(0.5f);
                Shot(c + "_kaybol");
                // Arena178: Aldric diz çökme → kalkış → kılıcı yerden alma ~7 sn: sık ve tam çözünürlüklü kareler
                bool w = c == Champion.Warrior;
                for (int i = 0; i < (w ? 26 : 9); i++) { yield return new WaitForSecondsRealtime(w ? 0.28f : 0.55f); full = w; Shot(c + "_vitrin" + i); }
                full = false;
                yield return new WaitForSecondsRealtime(1.5f);
                Shot(c + "_modlar");
                if (c == Champion.Rogue)
                {
                    UI.I.ProbeLeague();
                    yield return new WaitForSecondsRealtime(0.8f);
                    Shot("lig");
                    UI.I.ShowTitle(); yield return new WaitForSecondsRealtime(0.3f);
                    UI.I.ProbePick(c); yield return new WaitForSecondsRealtime(6f);
                    UI.I.ProbeStoryPick();
                    yield return new WaitForSecondsRealtime(0.8f);
                    Shot("hikaye_sec");
                }
                GameManager.I.ResetTitleChampions(); GameManager.I.Pause(false); UI.I.ShowTitle();
                yield return new WaitForSecondsRealtime(2.5f);
            }
            ArenaSave.Data.champion = keep; ArenaSave.Save();
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        bool full;
        void Shot(string tag) { shot++; StartCoroutine(Capture(Path.Combine(outDir, $"{shot:000}_{tag}.png"), full)); }

        IEnumerator Capture(string f, bool fullRes)
        {
            yield return new WaitForEndOfFrame();
            int w = Screen.width, h = Screen.height;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            var px = tex.GetPixels32(); Destroy(tex);
            if (fullRes) { File.WriteAllBytes(f, AutoPlay.Png(px, w, h)); yield break; }
            int w2 = w / 2, h2 = h / 2; var half = new Color32[w2 * h2];
            for (int y = 0; y < h2; y++) for (int x = 0; x < w2; x++) half[y * w2 + x] = px[(y * 2) * w + x * 2];
            File.WriteAllBytes(f, AutoPlay.Png(half, w2, h2));
        }
    }
}
