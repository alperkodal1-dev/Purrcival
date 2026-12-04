using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using KediSovalye.PvP;

namespace KediSovalye
{
    /// <summary>
    /// Test (geliştirici, kullanıcı 3.12: "karakterlerin yürüyüşlerinde hâlâ problem var, incele tek tek"):
    /// Purrcival.exe -locoProbe -arenaOut klasör [-gripChamp warrior] → her şampiyonu boş sahnede oyundaki hızlarla
    /// ileri / geri / sola / sağa yürütür (Rig + animatör oyundaki gibi çalışır) ve her karede ayak kemiklerini izler:
    ///  • yere basan ayağın (en alçak ayak, yerden ≤ %3 boy) yatay kayma hızı (m/sn) — 0 olmalı,
    ///  • oynayan durum, animatör hızı,
    ///  • yandan 8 kare (adım döngüsü) → loco_{şampiyon}_{mod}.png
    /// Sonuç: loco.csv (mod başına özet) + loco_frames.csv (her kare).
    /// </summary>
    public class LocoProbe : MonoBehaviour
    {
        public static readonly bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-locoProbe") >= 0;
        string outDir; Camera cam; RenderTexture rt;

        static string Arg(string k, string def)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == k) return a[i + 1];
            return def;
        }

        static float MoveSpeed(Champion c) => c == Champion.Rogue ? 5.2f : c == Champion.Warrior ? 5.6f : c == Champion.Hunter ? 5.0f : 4.9f;

        IEnumerator Start()
        {
            Application.runInBackground = true;
            outDir = Arg("-arenaOut", Path.Combine(Application.persistentDataPath, "locoprobe"));
            Directory.CreateDirectory(outDir);
            string only = Arg("-gripChamp", "");
            yield return new WaitForSecondsRealtime(2f);
            var stage = new GameObject("LocoStage").transform;
            stage.position = new Vector3(0f, -400f, 0f);
            Light L(Vector3 p, float i) { var l = new GameObject("ll").AddComponent<Light>(); l.transform.SetParent(stage, false); l.transform.localPosition = p; l.type = LightType.Directional; l.transform.rotation = Quaternion.LookRotation(-p.normalized); l.intensity = i; l.shadows = LightShadows.None; return l; }
            L(new Vector3(1, 2, 2), 1.3f); L(new Vector3(-2, 1, -1), 0.6f);
            // Zemin çizgileri: kaymayı gözle de görmek için 0,5 m aralıklı koyu/açık şeritler
            for (int i = -40; i < 120; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(stage, false); g.transform.localPosition = new Vector3(0, -0.05f, i * 0.5f); g.transform.localScale = new Vector3(60f, 0.1f, 0.5f);
                g.GetComponent<Renderer>().material.color = (i & 1) == 0 ? new Color(0.25f, 0.25f, 0.28f) : new Color(0.4f, 0.4f, 0.44f);
            }
            rt = new RenderTexture(320, 320, 24);
            cam = new GameObject("LocoCam").AddComponent<Camera>();
            cam.targetTexture = rt; cam.fieldOfView = 34f; cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.68f);
            cam.enabled = false;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var sum = new StreamWriter(Path.Combine(outDir, "loco.csv"));
            var fr = new StreamWriter(Path.Combine(outDir, "loco_frames.csv"));
            sum.WriteLine("champ,mode,v,animSpeed,state,stanceFrac,slipMean,slipP90,slipRatio,stepHz,contactSigned,suggestRef,curRef");
            fr.WriteLine("champ,mode,t,state,as,lY,rY,lSlip,rSlip");
            var modes = new (string name, Vector3 dirLocal, float mul, float dir)[] {
                ("run", Vector3.forward, 1f, 1f), ("back", Vector3.back, 0.6f, -1f), ("strafeL", Vector3.left, 0.85f, 1f), ("strafeR", Vector3.right, 0.85f, 1f), ("walk", Vector3.forward, 0.45f, 1f) };
            foreach (var c in ChampInfo.All)
            {
                if (only != "" && ChampInfo.Key(c) != only) continue;
                var holder = new GameObject("Loco_" + c).transform;
                holder.SetParent(stage, false);
                var rig = ArenaModelPreview.BuildChampion(holder, c, ArenaShop.Equipped(ChampInfo.Key(c)));
                if (rig == null) { sum.WriteLine($"{c},NO_RIG"); continue; }
                ArenaFighter.ApplyStride(rig, c);
                var lF = Models.FindDeep(rig.transform, "mixamorig:LeftFoot"); var rF = Models.FindDeep(rig.transform, "mixamorig:RightFoot");
                var lT = Models.FindDeep(rig.transform, "mixamorig:LeftToeBase"); var rT = Models.FindDeep(rig.transform, "mixamorig:RightToeBase");
                if (lF == null || rF == null) { sum.WriteLine($"{c},NO_FEET"); Destroy(holder.gameObject); continue; }
                float H = ArenaModelPreview.Height(c);
                foreach (var md in modes)
                {
                    float v = MoveSpeed(c) * md.mul;
                    holder.localPosition = Vector3.zero; holder.localRotation = Quaternion.identity;
                    rig.speed01 = 0f; rig.moveDir = 1f;
                    for (int k = 0; k < 20; k++) yield return null;   // dur, otur
                    rig.moveDir = md.dir;
                    var recs = new List<(float ly, float ry, float lv, float rv, float a)>(); var ls = new List<float>(); int stance = 0, total = 0; float asSum = 0f; var states = new Dictionary<string, int>();
                    Vector3 pl = Foot(lF, lT), pr = Foot(rF, rT); float minY = float.MaxValue;
                    int lastLow = -1, switches = 0; float tRec = 0f, T = 3.2f, snapEvery = 0.6f / 8f, nextSnap = 2.2f; int snapN = 0;
                    var strip = new Texture2D(320 * 8, 320, TextureFormat.RGB24, false);
                    for (float t = 0f; t < T; )
                    {
                        float dt = Time.deltaTime;
                        holder.position += holder.TransformDirection(md.dirLocal) * v * dt;
                        rig.speed01 = Mathf.MoveTowards(rig.speed01, md.mul, dt * 6f);
                        yield return new WaitForEndOfFrame();
                        t += dt;
                        var nl = Foot(lF, lT); var nr = Foot(rF, rT);
                        float baseY = holder.position.y;
                        float ly = nl.y - baseY, ry = nr.y - baseY;
                        float lSlip = Flat(nl - pl).magnitude / Mathf.Max(1e-4f, dt), rSlip = Flat(nr - pr).magnitude / Mathf.Max(1e-4f, dt);
                        var mvW = holder.TransformDirection(md.dirLocal).normalized;
                        float lvS = Vector3.Dot(nl - pl, mvW) / Mathf.Max(1e-4f, dt), rvS = Vector3.Dot(nr - pr, mvW) / Mathf.Max(1e-4f, dt);
                        pl = nl; pr = nr;
                        string st = rig.StateName();
                        if (t > 1.0f)   // hızlanma ve geçiş bitti
                        {
                            minY = Mathf.Min(minY, Mathf.Min(ly, ry));
                            total++; asSum = asSum + (rig.animator ? rig.animator.speed : 0f);
                            states[st] = states.TryGetValue(st, out var n0) ? n0 + 1 : 1;
                            int low = ly < ry ? 0 : 1;
                            if (low != lastLow) { if (lastLow >= 0) switches++; lastLow = low; }
                            float lowY = Mathf.Min(ly, ry);
                            if (lowY - minY < 0.03f * H) { stance++; ls.Add(low == 0 ? lSlip : rSlip); }
                            tRec += dt; recs.Add((ly, ry, lvS, rvS, rig.animator ? rig.animator.speed : 1f));
                            fr.WriteLine(string.Format(inv, "{0},{1},{2:0.000},{3},{4:0.00},{5:0.000},{6:0.000},{7:0.00},{8:0.00}", c, md.name, t, st, rig.animator ? rig.animator.speed : 0f, ly, ry, lSlip, rSlip));
                        }
                        if (t >= nextSnap && snapN < 8) { Snap(strip, snapN++, holder, md.dirLocal, H); nextSnap += snapEvery; }
                    }
                    strip.Apply();
                    File.WriteAllBytes(Path.Combine(outDir, $"loco_{ChampInfo.Key(c)}_{md.name}.png"), AutoPlay.Png(strip.GetPixels32(), strip.width, strip.height));
                    Destroy(strip);
                    ls.Sort();
                    float mean = 0f; foreach (var x in ls) mean += x; mean /= Mathf.Max(1, ls.Count);
                    float p90 = ls.Count > 0 ? ls[Mathf.Min(ls.Count - 1, (int)(ls.Count * 0.9f))] : -1f;
                    // İşaretli temas kayması: yere basan ayağın hareket yönündeki hızı (+: adım kısa, ayak gövdeyle sürükleniyor; −: adım uzun)
                    var cs = new List<float>(); var sr = new List<float>();
                    foreach (var r in recs)
                    {
                        if (r.ly < minY + 0.012f * H) { cs.Add(r.lv); sr.Add((v - r.lv) / Mathf.Max(0.05f, r.a)); }
                        if (r.ry < minY + 0.012f * H) { cs.Add(r.rv); sr.Add((v - r.rv) / Mathf.Max(0.05f, r.a)); }
                    }
                    cs.Sort(); sr.Sort();
                    float cMed = cs.Count > 0 ? cs[cs.Count / 2] : 0f, sMed = sr.Count > 0 ? sr[sr.Count / 2] : 0f;
                    float curRef = md.name == "back" ? rig.backRef : md.name.StartsWith("strafe") ? rig.strafeRef : rig.runRef;
                    string topSt = "-"; int best = 0; foreach (var kv in states) if (kv.Value > best) { best = kv.Value; topSt = kv.Key; }
                    sum.WriteLine(string.Format(inv, "{0},{1},{2:0.00},{3:0.00},{4},{5:0.00},{6:0.00},{7:0.00},{8:0.00},{9:0.00}",
                        c, md.name, v, asSum / Mathf.Max(1, total), topSt + "(" + (100 * best / Mathf.Max(1, total)) + "%)", stance / (float)Mathf.Max(1, total), mean, p90, mean / Mathf.Max(0.01f, v), switches / Mathf.Max(0.01f, tRec))
                        + string.Format(inv, ",{0:0.00},{1:0.00},{2:0.00}", cMed, sMed, curRef));
                    sum.Flush(); fr.Flush();
                }
                Destroy(holder.gameObject);
                yield return null;
            }
            sum.Close(); fr.Close();
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        /// <summary>Ayağın yere değen noktası: ayak bileği ile parmak kökü arası (parmak yoksa bilek).</summary>
        static Vector3 Foot(Transform ankle, Transform toe) => toe != null ? Vector3.Lerp(ankle.position, toe.position, 0.5f) : ankle.position;

        void Snap(Texture2D strip, int i, Transform holder, Vector3 dirLocal, float H)
        {
            // Hareket yönüne dik yandan bakış (ayakların yere basışı ve zemin şeritleri görünür)
            var mv = holder.TransformDirection(dirLocal);
            var side = Vector3.Cross(Vector3.up, mv).normalized;
            var look = holder.position + Vector3.up * (0.42f * H);
            cam.transform.position = look + side * (2.3f * H) + Vector3.up * (0.1f * H);
            cam.transform.LookAt(look);
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            strip.ReadPixels(new Rect(0, 0, 320, 320), i * 320, 0);
            RenderTexture.active = prev;
        }
    }
}
