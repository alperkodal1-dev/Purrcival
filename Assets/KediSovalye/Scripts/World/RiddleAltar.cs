using System.Collections;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Bölüm II bilmece sunağı (koddan): üç basamaklı sekizgen kaide, oymalı taş masa, arkada hilal kemer, iki yanda mavi alevli
    /// mangallar, masada parlayan rün halkası. Reveal(): halka parlar, bilmecenin dört simgesi (Ay, Yıldız, Rüzgâr, Güneş)
    /// sırayla masadan yükselip havada döner; okuma diyaloğu bundan sonra.
    /// </summary>
    public class RiddleAltar : MonoBehaviour
    {
        static readonly Color Moon = new Color(0.55f, 0.85f, 1f);
        Transform ring; Material ringM;
        readonly Transform[] symbols = new Transform[4];
        bool revealed;

        public static RiddleAltar Build(Transform parent, Vector3 pos, float yaw)
        {
            var root = KS.Node("BilmeceSunagi", parent, pos);
            root.rotation = Quaternion.Euler(0, yaw, 0);
            var a = root.gameObject.AddComponent<RiddleAltar>();
            var stone = Mat.Lit(Color.white, 0.05f, 0.25f, default, Tex.Stone(48, KS.Hex("7d8590"), KS.Hex("b8c0ca"), 4));
            var dark = Mat.Lit(Color.white, 0.05f, 0.2f, default, Tex.Stone(49, KS.Hex("4f5660"), KS.Hex("7b838e"), 0));
            var moss = Mat.Lit(KS.Hex("4f7a34"), 0, 0.15f);
            var gold = Mat.Lit(Pal.Gold, 0.9f, 0.75f, KS.Hex("402800"));
            // Basamaklar (sekizgen)
            float[] rr = { 2.1f, 1.6f, 1.15f };
            for (int i = 0; i < 3; i++)
                KS.Part(root, KS.Cylinder, i == 1 ? dark : stone, new Vector3(0, 0.12f + i * 0.24f, 0), new Vector3(rr[i], 0.12f, rr[i]), new Vector3(0, 22.5f, 0));
            KS.Part(root, KS.Sphere, moss, new Vector3(-1.2f, 0.26f, 0.9f), new Vector3(0.9f, 0.08f, 0.6f), shadows: false);
            // Masa: ayak + üst levha + altın kenar
            KS.Part(root, KS.Cube, dark, new Vector3(0, 0.95f, 0), new Vector3(0.7f, 0.5f, 0.5f));
            KS.Part(root, KS.Cube, stone, new Vector3(0, 1.25f, 0), new Vector3(1.5f, 0.16f, 1.0f));
            KS.Part(root, KS.Cube, gold, new Vector3(0, 1.335f, -0.505f), new Vector3(1.46f, 0.03f, 0.02f));
            // Masa üstünde rün halkası
            a.ringM = Mat.FxAdd(new Color(Moon.r, Moon.g, Moon.b, 0.45f));
            a.ring = KS.Part(root, MeshGen.Ring(0.32f, 0.4f, 48), a.ringM, new Vector3(0, 1.345f, 0), Vector3.one, shadows: false).transform;
            // Masanın üstünde kadim büyü kitabı (kullanıcının modeli): rün halkasının ortasında, kapağı sunağa yaklaşana dönük, hafif geriye yaslı
            var book = Props.Fit("MagicBook", root, root.TransformPoint(new Vector3(0, 1.335f, 0.08f)), yaw + 180f, 0.62f);
            if (book != null)
            {
                book.transform.RotateAround(root.TransformPoint(new Vector3(0, 1.335f, 0.08f)), root.right, -12f);
                var bl = new GameObject("kitapIsik").AddComponent<Light>(); bl.transform.SetParent(root, false); bl.transform.localPosition = new Vector3(0, 1.9f, -0.5f);
                bl.type = LightType.Point; bl.color = Moon; bl.range = 3f; bl.intensity = 1.2f; bl.shadows = LightShadows.None;
            }
            // Arkada hilal kemer (iki sütun + yay)
            foreach (var sx in new[] { -1f, 1f })
            {
                KS.Part(root, KS.Cylinder, stone, new Vector3(sx * 1.35f, 1.55f, 1.1f), new Vector3(0.28f, 1.3f, 0.28f));
                KS.Part(root, KS.Cube, dark, new Vector3(sx * 1.35f, 2.9f, 1.1f), new Vector3(0.42f, 0.12f, 0.42f));
            }
            KS.Part(root, KS.Cube, dark, new Vector3(0, 3.08f, 1.1f), new Vector3(3.3f, 0.26f, 0.5f));   // lento (tam halka masanın içinden geçiyordu)
            KS.Part(root, KS.Cube, gold, new Vector3(0, 2.94f, 0.84f), new Vector3(3.1f, 0.04f, 0.03f));
            KS.Part(root, MeshGen.Torus(0.35f, 0.07f), Mat.Lit(Moon, 0.2f, 0.9f, Moon * 2f), new Vector3(0, 3.62f, 1.1f), Vector3.one, new Vector3(90, 0, 0), false);
            // İki yanda mavi alevli mangallar
            foreach (var sx in new[] { -1f, 1f })
            {
                var bp = new Vector3(sx * 1.75f, 0, -0.6f);
                KS.Part(root, KS.Cylinder, dark, bp + new Vector3(0, 0.55f, 0), new Vector3(0.14f, 0.55f, 0.14f));
                KS.Part(root, MeshGen.Cone(8, 0.3f, 0.3f), Mat.Lit(KS.Hex("2b2b30"), 0.8f, 0.45f), bp + new Vector3(0, 1.4f, 0), Vector3.one, new Vector3(180, 0, 0));
                var wp = root.TransformPoint(bp + new Vector3(0, 1.45f, 0));
                Fx.Loop(root, bp + new Vector3(0, 1.45f, 0), Moon, 18, 0.8f, 0.25f, 0.6f, -0.4f, 0.08f);
                var l = new GameObject("mangalIsik").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = bp + new Vector3(0, 1.9f, 0);
                l.type = LightType.Point; l.color = Moon; l.range = 6f; l.intensity = 1.6f; l.shadows = LightShadows.None; l.gameObject.AddComponent<Flicker>();
            }
            World.Add(pos, 1.6f);
            a.BuildSymbols(root);
            return a;
        }

        void BuildSymbols(Transform root)
        {
            Color[] cols = { new Color(0.65f, 0.85f, 1f), new Color(1f, 0.95f, 0.6f), new Color(0.6f, 1f, 0.8f), new Color(1f, 0.6f, 0.2f) };
            for (int i = 0; i < 4; i++)
            {
                var s = KS.Node("simge" + i, root, root.TransformPoint(new Vector3(0, 1.4f, 0)));
                var m = Mat.Lit(cols[i], 0.2f, 0.9f, cols[i] * 2.6f);
                switch (i)
                {
                    case 0: KS.Part(s, MeshGen.Torus(0.16f, 0.045f), m, Vector3.zero, Vector3.one, new Vector3(90, 0, 0), false);   // Ay (halka)
                            KS.Part(s, KS.Sphere, Mat.Lit(KS.Hex("0d1a2a"), 0, 0.2f), new Vector3(0.07f, 0.03f, -0.02f), Vector3.one * 0.22f, shadows: false); break;
                    case 1: for (int k = 0; k < 5; k++) KS.Part(s, MeshGen.Cone(4, 0.05f, 0.18f), m, Vector3.zero, Vector3.one, new Vector3(0, 0, k * 72f), false); break;   // Yıldız
                    case 2: for (int k = 0; k < 3; k++) KS.Part(s, KS.Cube, m, new Vector3(k * 0.04f - 0.04f, 0.09f - k * 0.09f, 0), new Vector3(0.32f - k * 0.06f, 0.035f, 0.035f), shadows: false); break;   // Rüzgâr
                    default: KS.Part(s, KS.Sphere, m, Vector3.zero, Vector3.one * 0.18f, shadows: false);
                             for (int k = 0; k < 8; k++) KS.Part(s, KS.Cube, m, Quaternion.Euler(0, 0, k * 45f) * Vector3.up * 0.17f, new Vector3(0.03f, 0.09f, 0.03f), new Vector3(0, 0, k * 45f), false); break;   // Güneş
                }
                Fx.Loop(s, Vector3.zero, cols[i], 6, 0.2f, 0.05f, 1f, -0.2f, 0.12f, true);
                s.gameObject.SetActive(false);
                symbols[i] = s;
            }
        }

        public IEnumerator Reveal()
        {
            var basePos = transform.TransformPoint(new Vector3(0, 1.4f, 0));
            if (revealed) { foreach (var s in symbols) if (s) s.gameObject.SetActive(true); yield break; }
            revealed = true;
            AudioFX.Play("magic", 0.8f, 0);
            // Halka parlar ve genişler
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.8f)
            {
                Mat.SetFxColor(ringM, new Color(Moon.r, Moon.g, Moon.b, Mathf.Lerp(0.45f, 1f, t)));
                ring.localScale = Vector3.one * Mathf.Lerp(1f, 1.5f, t);
                yield return null;
            }
            Fx.Pillar(basePos, Moon, 6f, 0.6f, 1.2f);
            // Simgeler sırayla yükselir: soldan sağa, okunma sırası
            for (int i = 0; i < 4; i++)
            {
                var s = symbols[i]; s.gameObject.SetActive(true);
                var target = basePos + transform.right * (-0.9f + i * 0.6f) + Vector3.up * 1.1f;
                AudioFX.Play("correct", 0.4f, 0.1f);
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.45f) { s.position = Vector3.Lerp(basePos, target, t * (2 - t)); yield return null; }
                Fx.Burst(target, Color.white, 10, 1.5f, 0.12f, 0.4f, 0f, true, 0.1f);
                yield return new WaitForSeconds(0.15f);
            }
        }

        void Update()
        {
            if (!revealed) { if (ring) ring.Rotate(0, 20f * Time.deltaTime, 0, Space.Self); return; }
            for (int i = 0; i < 4; i++)
                if (symbols[i] && symbols[i].gameObject.activeSelf) symbols[i].Rotate(0, 60f * Time.deltaTime, 0, Space.World);
        }
    }
}
