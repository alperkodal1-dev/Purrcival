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
            yield return new WaitForSecondsRealtime(4f);
            Shot("secim");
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
                for (int i = 0; i < 9; i++) { yield return new WaitForSecondsRealtime(0.55f); Shot(c + "_vitrin" + i); }
                yield return new WaitForSecondsRealtime(1.5f);
                Shot(c + "_modlar");
                if (c == Champion.Rogue)
                {
                    UI.I.ProbeLeague();
                    yield return new WaitForSecondsRealtime(0.8f);
                    Shot("lig");
                }
                GameManager.I.ResetTitleChampions(); GameManager.I.Pause(false); UI.I.ShowTitle();
                yield return new WaitForSecondsRealtime(2.5f);
            }
            ArenaSave.Data.champion = keep; ArenaSave.Save();
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        void Shot(string tag) { shot++; StartCoroutine(Capture(Path.Combine(outDir, $"{shot:000}_{tag}.png"))); }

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
        }
    }
}
