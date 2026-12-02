using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Ara Bölüm: Nyxmaw'ın yuvası, dağın içindeki ejder mağarası (koddan). Yüksek, içe eğik kaya duvarları,
    /// tavandan sarkan sarkıtlar, mor parlayan kristaller, tavandaki yarıktan inen ay ışığı (ejder oradan yükselir),
    /// kenarlarda kemik ve saman yuvalarında henüz çatlamamış ejder yumurtaları (uçuş evresinde çatlar: <see cref="Eggs"/>).
    /// Ortada Ay Taşı kaidesi (mühürleme sahnesi).
    /// </summary>
    public static class CaveArena
    {
        /// <summary>Son kurulan mağaradaki yumurtalar (AldricChapter.FlightPhase çatlatır).</summary>
        public static readonly List<Transform> Eggs = new List<Transform>();

        public static GameObject Build(Transform root, Vector3 c, float ringR, int seed)
        {
            Eggs.Clear();
            var go = new GameObject("EjderMagarasi");
            go.transform.SetParent(root, false);
            go.transform.position = Vector3.zero;   // KS.Part yerel konum alir: kok sifirda, parcalar dunya konumuyla
            var t = go.transform;
            var r = new KS.Rng(seed);
            Vector3 Dir(float ang) => new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0, Mathf.Cos(ang * Mathf.Deg2Rad));
            Vector3 P(float ang, float rad) => c + Dir(ang) * rad;

            var rock = Mat.Lit(Color.white, 0.05f, 0.15f, default, Tex.Stone(23, KS.Hex("2b2730"), KS.Hex("4a4452"), 0));
            var rockDark = Mat.Lit(Color.white, 0.05f, 0.1f, default, Tex.Stone(29, KS.Hex("1a171f"), KS.Hex("332d3a"), 0));
            var purple = new Color(0.62f, 0.3f, 1f);
            var moon = KS.Hex("9fdcff");

            // Mağara tabanı: dokulu koyu kaya döşeme (dağın gri zemini görünmesin)
            var floorM = Mat.Lit(Color.white, 0.05f, 0.3f, default, Tex.Stone(31, KS.Hex("3a3342"), KS.Hex("5e5568"), 3), new Vector2(9, 9));
            KS.Part(t, KS.Cylinder, floorM, c + Vector3.up * 0.015f, new Vector3((ringR + 7f) * 2f, 0.01f, (ringR + 7f) * 2f), shadows: false);
            // Zemin üstü: koyu kaya lekeleri ve mor parlayan çatlaklar (zemin dokusunu mağara tabanına çevirir)
            for (int i = 0; i < 26; i++)
            {
                var p = P(r.Range(0f, 360f), r.Range(1.5f, ringR + 2f));
                KS.Part(t, KS.Sphere, rockDark, p + Vector3.up * 0.01f, new Vector3(r.Range(1.5f, 3.5f), 0.06f, r.Range(1.2f, 3f)), new Vector3(0, r.Range(0f, 360f), 0), shadows: false);
            }
            var crackM = Mat.FxAdd(new Color(purple.r, purple.g, purple.b, 0.55f));
            for (int i = 0; i < 14; i++)
            {
                var p = P(r.Range(0f, 360f), r.Range(2.5f, ringR - 1f));
                KS.Part(t, KS.Cube, crackM, p + Vector3.up * 0.03f, new Vector3(r.Range(1.5f, 3.2f), 0.02f, 0.07f), new Vector3(0, r.Range(0f, 180f), 0), shadows: false);
            }

            // Duvarlar: iri kaya blokları (dokulu kaya modeli) iki kat üst üste, arkada yüksek sivri kaya perdesi
            for (int i = 0; i < 26; i++)
            {
                float a = i * (360f / 26f) + r.Range(-4f, 4f);
                var p = P(a, ringR + r.Range(1.8f, 3.2f));
                var g = Props.Fit("Rock", t, p, r.Range(0f, 360f), r.Range(3.4f, 5.5f));
                if (g == null) KS.Part(t, MeshGen.Cone(7, r.Range(1.8f, 2.8f), r.Range(7f, 11f)), rock, p, Vector3.one, new Vector3(-10f, Quaternion.LookRotation(-Dir(a)).eulerAngles.y, 0));
                else foreach (var rr in g.GetComponentsInChildren<Renderer>()) foreach (var m in rr.materials) if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.62f));
                var p2 = P(a + 7f, ringR + r.Range(4f, 6f)) + Vector3.up * r.Range(2.5f, 4f);
                var g2 = Props.Fit("Rock", t, p2, r.Range(0f, 360f), r.Range(4f, 6.5f));
                if (g2 != null) foreach (var rr in g2.GetComponentsInChildren<Renderer>()) foreach (var m in rr.materials) if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.42f, 0.38f, 0.5f));
            }
            for (int i = 0; i < 22; i++)
            {
                float a = i * (360f / 22f) + r.Range(-6f, 6f);
                var p = P(a, ringR + r.Range(5f, 8f));
                KS.Part(t, MeshGen.Cone(6, r.Range(3f, 4.5f), r.Range(14f, 20f)), rockDark, p, Vector3.one, new Vector3(-8f, Quaternion.LookRotation(-Dir(a)).eulerAngles.y, 0));
            }
            // Tavan çeperi: duvarların tepesinden içe sarkan sarkıtlar (kamera açısından "tavan altındayız" hissi)
            for (int i = 0; i < 36; i++)
            {
                float a = i * 10f + r.Range(-4f, 4f);
                var p = P(a, ringR + r.Range(-1f, 2.5f)) + Vector3.up * r.Range(9f, 12f);
                KS.Part(t, MeshGen.Cone(6, r.Range(0.35f, 0.8f), r.Range(1.8f, 4.5f)), rock, p, Vector3.one, new Vector3(180, r.Range(0f, 360f), 0));
            }
            // Yerden yükselen dikitler (halkanın hemen içinde, oyuncuyu engellemeyecek kadar kenarda)
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f + r.Range(-8f, 8f);
                if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 25f) continue;   // güney: giriş
                var p = P(a, ringR - 0.3f);
                KS.Part(t, MeshGen.Cone(6, r.Range(0.4f, 0.7f), r.Range(1.2f, 2.6f)), rock, p, Vector3.one, new Vector3(0, r.Range(0f, 360f), 0));
            }

            // Mor kristal öbekleri (duvar dibinde) + ışıkları
            var crystalM = Mat.Lit(purple, 0.2f, 0.9f, purple * 2.2f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + 20f + r.Range(-6f, 6f);
                var p = P(a, ringR + 0.8f);
                for (int k = 0; k < 4; k++)
                    KS.Part(t, MeshGen.Cone(5, r.Range(0.12f, 0.25f), r.Range(0.7f, 1.6f)), crystalM, p + new Vector3(r.Range(-0.4f, 0.4f), 0, r.Range(-0.4f, 0.4f)), Vector3.one,
                        new Vector3(r.Range(-25f, 25f), r.Range(0f, 360f), r.Range(-25f, 25f)), shadows: false);
                var l = new GameObject("kristalIsik").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = p + Vector3.up * 1.2f;
                l.type = LightType.Point; l.color = purple; l.range = 10f; l.intensity = 2.6f; l.shadows = LightShadows.None;
            }

            // Yuvalar ve yumurtalar: kenar boyunca 7 yuva, her birinde 2-3 çatlamamış kara yumurta (mor nabız)
            var straw = Mat.Lit(KS.Hex("9a7a48"), 0, 0.12f);
            var bone = Mat.Lit(KS.Hex("d8d0bc"), 0, 0.3f);
            var eggM = Mat.Lit(KS.Hex("5a3a7a"), 0.1f, 0.85f, KS.Hex("b06cff") * 0.9f);   // parlak mor kabuk (kara topak gibi durmasın)
            var eggGlow = Mat.FxAdd(new Color(0.6f, 0.25f, 1f, 0.45f), Tex.SoftDot());
            for (int i = 0; i < 7; i++)
            {
                float a = i * (360f / 7f) + 25f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 22f) a += 30f;   // giriş yolunu kapatma
                var np = P(a, ringR - 1.6f);
                KS.Part(t, MeshGen.Ring(0.5f, 1.3f, 16, true), straw, np + Vector3.up * 0.05f, new Vector3(1, 1, 1), Vector3.zero, shadows: false);
                for (int k = 0; k < 5; k++)
                    KS.Part(t, KS.Cylinder, bone, np + Quaternion.Euler(0, k * 72f, 0) * Vector3.forward * 1.15f + Vector3.up * 0.1f,
                        new Vector3(0.07f, 0.4f, 0.07f), new Vector3(80, k * 72f + 90f, 0));
                int n = 2 + (r.Next() < 0.5f ? 1 : 0);
                for (int k = 0; k < n; k++)
                {
                    var ep = np + Quaternion.Euler(0, k * (360f / n) + r.Range(0f, 40f), 0) * Vector3.forward * 0.45f;
                    var egg = KS.Node("Yumurta", t, ep);
                    egg.rotation = Quaternion.Euler(r.Range(-12f, 12f), r.Range(0f, 360f), r.Range(-12f, 12f));
                    var eggModel = Props.Fit("DragonEgg", egg, egg.position, egg.eulerAngles.y, 1.05f);   // Meshy obsidyen yumurta
                    if (eggModel != null) { eggModel.transform.rotation = egg.rotation; Props.Glow(eggModel, new Color(0.75f, 0.45f, 1f) * 1.3f); }
                    else KS.Part(egg, KS.Sphere, eggM, new Vector3(0, 0.5f, 0), new Vector3(0.66f, 0.95f, 0.66f));
                    KS.Part(egg, KS.Sphere, eggGlow, new Vector3(0, 0.45f, 0), Vector3.one * 1.1f, shadows: false);
                    egg.gameObject.AddComponent<EggPulse>();
                    Eggs.Add(egg);
                }
                World.Add(np, 1.1f);
            }

            // Ejderin hazinesi: kuzey duvarının dibinde altın yığını, sandıklar, kadehler, parıltı
            var goldM = Mat.Lit(Pal.Gold, 0.9f, 0.8f, KS.Hex("402800") * 1.5f);
            var hoard = P(0f, ringR - 2.2f);
            var toCenter = (c - hoard).Flat();
            // Meshy hazine yığını (taç, kadeh, kılıçlar, açık sandık); sandık yüzü mağaranın ortasına bakar. Yoksa eski koddan yığın.
            bool hoardModel = Props.Fit("TreasureHoard", t, hoard, Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg, 2.6f) != null;
            if (!hoardModel)
            {
            for (int k = 0; k < 18; k++)
            {
                var gp = hoard + new Vector3(r.Range(-3.2f, 3.2f), 0, r.Range(-1.2f, 1.2f));
                float hgt = 0.5f + (1f - Mathf.Abs(gp.x - hoard.x) / 3.2f) * 0.9f;
                KS.Part(t, KS.Sphere, goldM, gp + Vector3.up * 0.05f, new Vector3(r.Range(1.2f, 2.2f), hgt, r.Range(1f, 1.8f)), new Vector3(0, r.Range(0f, 360f), 0));
            }
            for (int k = 0; k < 3; k++)
            {
                var cp = hoard + new Vector3(-2.6f + k * 2.6f, 0.2f, r.Range(-0.6f, 0.6f));
                if (Props.Fit("Crate", t, cp, r.Range(-30f, 30f), 0.9f) == null)
                    KS.Part(t, KS.Cube, Mat.Lit(KS.Hex("6b4423"), 0, 0.3f), cp + Vector3.up * 0.35f, new Vector3(0.9f, 0.6f, 0.6f));
                KS.Part(t, KS.Cylinder, goldM, cp + new Vector3(0.6f, 0.9f, 0.3f), new Vector3(0.14f, 0.12f, 0.14f));   // kadeh
            }
            }
            Fx.Loop(t, hoard + Vector3.up * 0.8f, new Color(1f, 0.9f, 0.5f), 10, 0.15f, 0.06f, 1.2f, -0.1f, 2.5f, true);
            var hl = new GameObject("hazineIsik").AddComponent<Light>(); hl.transform.SetParent(t, false); hl.transform.position = hoard + Vector3.up * 2f;
            hl.type = LightType.Point; hl.color = new Color(1f, 0.8f, 0.45f); hl.range = 9f; hl.intensity = 2.2f; hl.shadows = LightShadows.None;
            World.Add(hoard, 2.4f);

            // Ortada Ay Taşı kaidesi (mühürleme bunu kullanır: AP(0, 2.2, 0))
            var stone = Mat.Lit(Color.white, 0.05f, 0.25f, default, Tex.Stone(11, KS.Hex("6f747c"), KS.Hex("a9afb8"), 4));
            var ped = Props.Fit("MoonPedestal", t, c, 180f, 1.45f);   // Meshy ay kaidesi: hilal yuvalı, pati rünleri parlar
            if (ped != null) Props.Glow(ped, new Color(0.45f, 0.7f, 1f) * 0.9f);
            else
            {
                KS.Part(t, KS.Cylinder, stone, c + Vector3.up * 0.35f, new Vector3(1.6f, 0.35f, 1.6f));
                KS.Part(t, KS.Cylinder, stone, c + Vector3.up * 0.95f, new Vector3(0.8f, 0.3f, 0.8f));
            }
            var gem = KS.Node("AyTasiKaide", t, c + Vector3.up * 1.75f);
            if (!Props.Moonstone(gem, 1.0f))
                KS.Part(t, KS.Sphere, Mat.Lit(moon, 0.4f, 0.95f, moon * 2.5f), c + Vector3.up * 1.7f, new Vector3(0.5f, 0.75f, 0.5f));
            else gem.gameObject.AddComponent<StoneFloat>();
            World.Add(c, 1.0f);

            // Tavandaki yarıktan inen soluk ay ışığı sütunu (ejder bu açıklığa doğru yükselir)
            KS.Part(t, MeshGen.Cone(24, 4.5f, 16f), Mat.FxAdd(new Color(moon.r, moon.g, moon.b, 0.07f)), c + new Vector3(0, 0.05f, 3f), Vector3.one, Vector3.zero, shadows: false);
            var ml = new GameObject("tavanIsigi").AddComponent<Light>(); ml.transform.SetParent(t, false); ml.transform.position = c + new Vector3(0, 10f, 2f);
            ml.type = LightType.Spot; ml.spotAngle = 70f; ml.color = moon; ml.range = 30f; ml.intensity = 5f; ml.shadows = LightShadows.Soft;
            ml.transform.rotation = Quaternion.Euler(90, 0, 0);
            // Havada süzülen toz ve mor kıvılcımlar
            Fx.Loop(t, c + Vector3.up * 3f, new Color(0.75f, 0.7f, 0.85f, 0.5f), 30, 0.05f, 0.05f, 6f, 0.05f, ringR, true);
            Fx.Loop(t, c + Vector3.up * 0.5f, new Color(purple.r, purple.g, purple.b, 0.8f), 12, 0.3f, 0.08f, 3f, -0.2f, ringR, true);
            return go;
        }
    }

    /// <summary>Çatlamamış yumurta: yavaş mor nabız (içinde bir şey kıpırdıyor).</summary>
    public class EggPulse : MonoBehaviour
    {
        float t;
        Vector3 s0;
        void Start() { t = Random.value * 5f; s0 = transform.localScale; }
        void Update()
        {
            t += Time.deltaTime;
            float k = 1f + 0.04f * Mathf.Sin(t * 2.2f) + (Mathf.Sin(t * 0.7f) > 0.95f ? 0.05f * Mathf.Sin(t * 30f) : 0f);
            transform.localScale = s0 * k;
        }
    }
}
