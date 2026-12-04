using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using KediSovalye.PvP;

namespace KediSovalye
{
    /// <summary>
    /// Test (geliştirici, kullanıcı 3.12: "her skillde incele, kavrayıp kavramadıklarını, her saniyesini"):
    /// Purrcival.exe -gripProbe -arenaOut klasör → her şampiyonu boş bir sahnede kurar, animatördeki HER klibi 0,2 sn arayla
    /// oynatır (kavrama kodu dahil, oyundaki gibi) ve her karede:
    ///  • sağ elin (iki elli silahta sol elin de) sapa uzaklığını (el boyu oranı) ve parmakların sapın içine girip girmediğini ölçer,
    ///  • elin yakın çekimini (ön + yan) kaydeder.
    /// Sonuç: grip.csv (her satır bir kare) + yakın çekimler {şampiyon}_{klip}_{t}.png.
    /// </summary>
    public class GripProbe : MonoBehaviour
    {
        public static readonly bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-gripProbe") >= 0;
        string outDir;
        Camera cam; RenderTexture rt;

        static string Arg(string k, string def)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == k) return a[i + 1];
            return def;
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            outDir = Arg("-arenaOut", Path.Combine(Application.persistentDataPath, "gripprobe"));
            Directory.CreateDirectory(outDir);
            string only = Arg("-gripChamp", "");
            float step = float.Parse(Arg("-gripStep", "0.2"), System.Globalization.CultureInfo.InvariantCulture);
            yield return new WaitForSecondsRealtime(2f);
            var stage = new GameObject("GripStage").transform;
            stage.position = new Vector3(0f, -400f, 0f);
            // Işık: önden beyaz anahtar + yandan dolgu (sahne ışığından bağımsız)
            Light L(Vector3 p, float i) { var l = new GameObject("gl").AddComponent<Light>(); l.transform.SetParent(stage, false); l.transform.localPosition = p; l.type = LightType.Point; l.range = 12f; l.intensity = i; l.shadows = LightShadows.None; return l; }
            L(new Vector3(0, 2.5f, 3f), 3f); L(new Vector3(-3, 2f, -1f), 2f); L(new Vector3(3, 2f, -1f), 2f);
            rt = new RenderTexture(240, 240, 24);
            cam = new GameObject("GripCam").AddComponent<Camera>();
            cam.targetTexture = rt; cam.fieldOfView = 30f; cam.nearClipPlane = 0.02f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.32f, 0.34f, 0.38f);
            cam.enabled = false;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            using (var csv = new StreamWriter(Path.Combine(outDir, "grip.csv")))
            {
                csv.WriteLine("champ,clip,t,len,R_gripErr,R_penCount,R_penDepth,L_dist,L_penCount,L_penDepth");
                foreach (var c in ChampInfo.All)
                {
                    if (only != "" && ChampInfo.Key(c) != only) continue;
                    var holder = new GameObject("Grip_" + c).transform;
                    holder.SetParent(stage, false);
                    var rig = ArenaModelPreview.BuildChampion(holder, c, ArenaShop.Equipped(ChampInfo.Key(c)));
                    yield return null; yield return null; yield return null;
                    if (rig == null || rig.animator == null) { csv.WriteLine($"{c},NO_RIG"); continue; }
                    var anim = rig.animator;
                    var ctrl = anim.runtimeAnimatorController;
                    anim.runtimeAnimatorController = null;   // denetleyici pozu ezmesin: yalnız denenen klip
                    var clips = new List<AnimationClip>();
                    if (ctrl != null) foreach (var cl in ctrl.animationClips) if (cl != null && !clips.Contains(cl)) clips.Add(cl);
                    var fg = rig.GetComponent<WeaponFingerGrip>();
                    var rH = Models.FindDeep(rig.transform, "mixamorig:RightHand"); var lH = Models.FindDeep(rig.transform, "mixamorig:LeftHand");
                    float H = ArenaModelPreview.Height(c);
                    foreach (var clip in clips)
                    {
                        var graph = PlayableGraph.Create("grip_" + clip.name);
                        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                        var outp = AnimationPlayableOutput.Create(graph, "o", anim);
                        var p = AnimationClipPlayable.Create(graph, clip);
                        p.SetApplyFootIK(false);
                        outp.SetSourcePlayable(p);
                        graph.Play();
                        float len = Mathf.Max(clip.length, 0.01f);
                        int n = Mathf.Max(1, Mathf.CeilToInt(len / step));
                        for (int k = 0; k <= n; k++)
                        {
                            float t = Mathf.Min(len, k * step);
                            p.SetTime(t); p.SetTime(t); graph.Evaluate(0f);
                            yield return new WaitForEndOfFrame();   // oyundaki gibi: klip pozu + bu karenin LateUpdate'leri (kavrama, IK)
                            var sR = fg != null ? fg.Measure(true) : default;
                            var sL = fg != null ? fg.Measure(false) : default;
                            float lDist = -1f;
                            if (rig.weapon != null && lH != null && WeaponFingerGrip.Axis(rig.weapon, out var wc, out var wax))
                                lDist = Vector3.Cross(lH.position - wc, wax).magnitude / Mathf.Max(0.01f, H);
                            csv.WriteLine(string.Format(inv, "{0},{1},{2:0.00},{3:0.00},{4:0.000},{5},{6:0.000},{7:0.000},{8},{9:0.000}",
                                c, clip.name, t, len, sR.ok ? sR.gripErr : -1f, sR.penCount, sR.penDepth, lDist, sL.penCount, sL.penDepth));
                            // Yakın çekim: sağ el (önden ve yandan) + tüm beden küçük
                            if (rH != null) Snap($"{ChampInfo.Key(c)}_{clip.name}_{t:00.0}", rig, rH, H);
                        }
                        graph.Destroy();
                        csv.Flush();
                    }
                    Destroy(holder.gameObject);
                    yield return null;
                }
            }
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        void Snap(string tag, Rig rig, Transform hand, float H)
        {
            var tex = new Texture2D(240 * 3, 240, TextureFormat.RGB24, false);
            var root = rig.transform;
            Vector3[] eyes = {
                hand.position + root.forward * (0.5f * H) + Vector3.up * (0.12f * H),
                hand.position + root.right * (0.5f * H) - root.forward * (0.1f * H) + Vector3.up * (0.1f * H),
                root.position + root.forward * (1.6f * H) + Vector3.up * (0.55f * H) };
            Vector3[] looks = { hand.position, hand.position, root.position + Vector3.up * (0.5f * H) };
            for (int i = 0; i < 3; i++)
            {
                cam.transform.position = eyes[i]; cam.transform.LookAt(looks[i]);
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 240, 240), i * 240, 0);
                RenderTexture.active = prev;
            }
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, tag.Replace(' ', '_').Replace('|', '_') + ".png"), AutoPlay.Png(tex.GetPixels32(), tex.width, tex.height));
            Destroy(tex);
        }
    }
}
