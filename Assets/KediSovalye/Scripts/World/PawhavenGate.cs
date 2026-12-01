using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Pawhaven'ın kuzey kapısı (Bölüm I çıkışı). Kapı binası Meshy modeli (PawhavenGate: iki kule + kemer) ya da koddan kule/kemer;
    /// içinde demir kuşaklı iki ahşap kanat ve iner-kalkar demir parmaklık. İki yanda köy duvarı (VillageWall) orman sınırına uzanır,
    /// sancak + meşale. Önünde farelerin yığdığı barikat (sandık, fıçı, araba): kapı açılırken savrulur.
    /// root: kapının merkezi, ileri = kapıdan dışarı.
    /// </summary>
    public static class PawhavenGate
    {
        public class Extra { public Transform portcullis; public List<Transform> debris = new List<Transform>(); }

        const float HalfW = 2.1f;   // kemer içi yarı genişlik

        public static List<Transform> Build(Transform root, out Extra extra)
        {
            extra = new Extra();
            var parts = new List<Transform>();
            var pos = root.position; var right = root.right; var fwd = root.forward;
            float yaw = root.eulerAngles.y;

            // ---- Kapı binası
            var shell = Props.Fit("PawhavenGate", root.parent, pos, yaw, 9.5f);
            var stone = Mat.Lit(Color.white, 0.05f, 0.25f, default, Tex.Stone(78, KS.Hex("7d7670"), KS.Hex("b3aba2"), 4));
            if (shell == null)
            {
                var roof = Mat.Lit(KS.Hex("9c3b2a"), 0, 0.25f);
                foreach (var sx in new[] { -1f, 1f })
                {
                    var tw = new Vector3(sx * (HalfW + 1.6f), 0, 0);
                    KS.Part(root, KS.Cylinder, stone, tw + new Vector3(0, 3.4f, 0), new Vector3(2.8f, 3.4f, 2.8f));
                    KS.Part(root, KS.Cylinder, stone, tw + new Vector3(0, 6.9f, 0), new Vector3(3.2f, 0.25f, 3.2f));
                    KS.Part(root, MeshGen.Cone(12, 1.75f, 3.2f), roof, tw + new Vector3(0, 7.1f, 0), Vector3.one);
                    // Kedi kulağı süsleri
                    foreach (var ex in new[] { -0.5f, 0.5f })
                        KS.Part(root, MeshGen.Cone(4, 0.22f, 0.55f), roof, tw + new Vector3(ex, 9.6f, 0), Vector3.one, new Vector3(0, 45, ex * 30));
                    // Kule pencereleri (sıcak ışık)
                    KS.Part(root, KS.Cube, Mat.Lit(KS.Hex("ffcf7a"), 0, 0.5f, KS.Hex("ff9a2a") * 1.5f), tw + new Vector3(0, 4.6f, -1.38f), new Vector3(0.35f, 0.7f, 0.05f), shadows: false);
                }
                KS.Part(root, KS.Cube, stone, new Vector3(0, 5.3f, 0), new Vector3(HalfW * 2 + 1.2f, 1.6f, 2.2f));
                for (float x = -HalfW; x <= HalfW + 0.01f; x += 0.85f)
                    KS.Part(root, KS.Cube, stone, new Vector3(x, 6.4f, 0), new Vector3(0.5f, 0.6f, 2.2f));
                // Ay amblemi
                KS.Part(root, MeshGen.Torus(0.55f, 0.1f), Mat.Lit(Pal.Gold, 0.9f, 0.75f, KS.Hex("402800")), new Vector3(0, 5.3f, -1.13f), Vector3.one, new Vector3(0, 0, 0));
            }
            World.Add(pos - right * (HalfW + 1.6f), 1.5f);
            World.Add(pos + right * (HalfW + 1.6f), 1.5f);

            // ---- Kanatlar: kalın tahta, demir kuşaklar, perçinler, halka tokmak
            var wood = Mat.Lit(Color.white, 0, 0.25f, default, Tex.Wood());
            var iron = Mat.Lit(KS.Hex("2b2b30"), 0.85f, 0.45f);
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -1f : 1f;
                var hinge = KS.Node("mentese" + i, root, pos + right * (sx * HalfW));
                hinge.rotation = root.rotation;
                float cx = -sx * HalfW * 0.5f;
                KS.Part(hinge, KS.Cube, wood, new Vector3(cx, 2.1f, 0), new Vector3(HalfW, 4.2f, 0.3f));
                foreach (var y in new[] { 0.8f, 2.1f, 3.4f })
                {
                    KS.Part(hinge, KS.Cube, iron, new Vector3(cx, y, -0.17f), new Vector3(HalfW * 0.96f, 0.16f, 0.05f));
                    for (int k = 0; k < 4; k++)
                        KS.Part(hinge, KS.Sphere, iron, new Vector3(cx - HalfW * 0.4f + k * HalfW * 0.27f, y, -0.2f), Vector3.one * 0.07f, shadows: false);
                }
                KS.Part(hinge, MeshGen.Torus(0.14f, 0.025f), Mat.Lit(Pal.Gold, 0.9f, 0.7f), new Vector3(-sx * 0.25f, 2.1f, -0.2f), Vector3.one, new Vector3(90, 0, 0));
                parts.Add(hinge);
            }

            // ---- Parmaklık (kanatların önünde, kalkar)
            var pc = KS.Node("parmaklik", root, pos);
            pc.rotation = root.rotation;
            for (float x = -HalfW + 0.2f; x <= HalfW - 0.1f; x += 0.42f)
            {
                KS.Part(pc, KS.Cube, iron, new Vector3(x, 2.15f, -0.45f), new Vector3(0.09f, 4.3f, 0.09f));
                KS.Part(pc, MeshGen.Cone(4, 0.07f, 0.25f), iron, new Vector3(x, -0.05f, -0.45f), Vector3.one, new Vector3(180, 0, 0));
            }
            foreach (var y in new[] { 0.7f, 1.9f, 3.1f, 4.2f })
                KS.Part(pc, KS.Cube, iron, new Vector3(0, y, -0.45f), new Vector3(HalfW * 2 - 0.2f, 0.09f, 0.09f));
            extra.portcullis = pc;

            // ---- Duvarlar: kulelerden orman sınırına (köy duvarı modeli, yoksa taş duvar)
            float reach = 30f;
            foreach (var sx in new[] { -1f, 1f })
            {
                var a = pos + right * (sx * (HalfW + 2.8f));
                var b = pos + right * (sx * reach);
                Props.Wall(root.parent, a, b, 2.4f, stone);
                // Sancak + meşale çifti kapının iki yanında
                Props.Banner(root.parent, pos + right * (sx * (HalfW + 3.6f)) - fwd * 1.6f, yaw + 180f, KS.Hex("2c5aa0"));
                Props.Torch(root.parent, pos + right * (sx * (HalfW + 1.0f)) - fwd * 2.4f);
            }

            // ---- Farelerin barikatı: kapının içinde, kanatların önüne yığılmış (açılışta savrulur)
            var r = new KS.Rng(4242);
            var bpos = new List<Vector3> {
                pos - fwd * 1.6f + right * -1.4f, pos - fwd * 1.9f + right * 0.2f, pos - fwd * 1.5f + right * 1.5f,
                pos - fwd * 2.6f + right * -0.6f, pos - fwd * 2.4f + right * 1.0f };
            for (int i = 0; i < bpos.Count; i++)
            {
                var holder = KS.Node("barikat" + i, root.parent, bpos[i]);
                holder.rotation = Quaternion.Euler(0, r.Range(0f, 360f), 0);
                string m = i == 1 ? "Cart" : i % 2 == 0 ? "Crate" : "Barrel";
                if (Props.Fit(m, holder, bpos[i], holder.eulerAngles.y, m == "Cart" ? 1.4f : 1.0f) == null)
                    KS.Part(holder, KS.Cube, wood, new Vector3(0, 0.45f, 0), Vector3.one * 0.9f);
                extra.debris.Add(holder);
            }
            // Üstüne fare sancağı saplanmış (barikatı fareler kurdu)
            Props.Banner(root.parent, pos - fwd * 2.1f + right * 0.4f, yaw, KS.Hex("5a1414"), "RatBanner");
            return parts;
        }

        public static IEnumerator Open(Transform root, List<Transform> doors, Extra extra)
        {
            var fwd = root.forward;
            // 1) Barikat savrulur: ay ışığı dalgası çarpar, her parça yay çizerek kenarlara uçar ve döner
            Fx.Shockwave(root.position - fwd * 2f, KS.Hex("ffcf6b"), 6f, 0.5f);
            var starts = new List<Vector3>(); var vels = new List<Vector3>(); var spins = new List<Vector3>();
            foreach (var d in extra.debris)
            {
                starts.Add(d.position);
                var side = Vector3.Dot(d.position - root.position, root.right) >= 0 ? 1f : -1f;
                vels.Add(root.right * side * Random.Range(4f, 7f) - fwd * Random.Range(1f, 3f) + Vector3.up * Random.Range(5f, 8f));
                spins.Add(new Vector3(Random.Range(-400f, 400f), Random.Range(-300f, 300f), Random.Range(-400f, 400f)));
            }
            AudioFX.Play("slam", 0.9f, 0);
            CameraRig.I.Shake(0.35f, 0.5f);
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                for (int i = 0; i < extra.debris.Count; i++)
                {
                    var d = extra.debris[i]; if (!d) continue;
                    var p = starts[i] + vels[i] * t + Vector3.down * 9.8f * t * t * 0.5f;
                    if (p.y < 0) { p.y = 0; }
                    d.position = p;
                    d.Rotate(spins[i] * Time.deltaTime * (p.y > 0.05f ? 1f : 0.1f), Space.World);
                }
                yield return null;
            }
            foreach (var d in extra.debris) if (d) Fx.Burst(d.position + Vector3.up * 0.3f, new Color(0.6f, 0.5f, 0.4f, 0.8f), 10, 2f, 0.4f, 0.7f, -0.2f, false);

            // 2) Parmaklık zincir sesiyle yükselir
            AudioFX.Play("gate", 1f, 0);
            var pc = extra.portcullis; var p0 = pc.localPosition;
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.3f)
            {
                pc.localPosition = p0 + Vector3.up * Mathf.SmoothStep(0, 1, t) * 4.4f;
                if (Random.value < 0.15f) CameraRig.I.Shake(0.05f, 0.1f);
                yield return null;
            }
            // 3) Kanatlar dışarı açılır
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.4f)
            {
                float a = Mathf.SmoothStep(0, 1, t) * 100f;
                doors[0].localRotation = Quaternion.Euler(0, -a, 0); doors[1].localRotation = Quaternion.Euler(0, a, 0);
                yield return null;
            }
        }
    }
}
