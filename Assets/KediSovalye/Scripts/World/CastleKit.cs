using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Koddan detaylı kale duvarı ve kulesi (model yokken). Düz kutu duvar yerine:
    /// kaide + gerçek ölçekte taş blok dokusu + payandalar + üstte yürüme yolu ve mazgallar (iki yüzde) + ok mazgalları
    /// + dipte yosun + aralıklarla mor fare sancakları ve duvar meşaleleri. Kule: kaide, gövde, mazgallı taç, sivri çatı, pencereler.
    /// </summary>
    public static class CastleKit
    {
        static Material Stone(float len, float h, int seed, Color a, Color b) =>
            Mat.Lit(Color.white, 0, 0.18f, default, Tex.Stone(seed, a, b, 6), new Vector2(Mathf.Max(1f, Mathf.Round(len / 3.5f)), Mathf.Max(1f, Mathf.Round(h / 2.2f))));

        static readonly Color StoneA = KS.Hex("4a4552"), StoneB = KS.Hex("7c7584");
        static readonly Color DarkA = KS.Hex("2e2b33"), DarkB = KS.Hex("514c58");

        public static void Wall(Transform parent, Vector3 a, Vector3 b, float h, bool crenel)
        {
            float len = KS.FlatDist(a, b);
            var dir = (b - a).Flat().normalized;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            var t = KS.Node("KaleDuvari", parent, (a + b) * 0.5f);
            t.rotation = Quaternion.Euler(0, yaw, 0);
            int seed = Mathf.Abs(Mathf.RoundToInt(a.x * 7 + a.z * 13 + b.x * 3));
            var body = Stone(len, h, 41, StoneA, StoneB);
            var trim = Stone(len, 1f, 43, DarkA, DarkB);
            var moss = Mat.Lit(KS.Hex("2f4a2a"), 0, 0.05f);
            float L = len + 1f;

            // Kaide, gövde, üst kenar (yürüme yolu çıkıntısı)
            KS.Part(t, KS.Cube, trim, new Vector3(0, 0.35f, 0), new Vector3(1.75f, 0.7f, L + 0.3f));
            KS.Part(t, KS.Cube, body, new Vector3(0, h / 2f, 0), new Vector3(1.2f, h, L));
            KS.Part(t, KS.Cube, trim, new Vector3(0, h + 0.14f, 0), new Vector3(1.65f, 0.28f, L + 0.2f));
            KS.Part(t, KS.Cube, trim, new Vector3(0, h * 0.55f, 0), new Vector3(1.32f, 0.16f, L));   // ara silme

            // Mazgallar: iki yüzde (avludan da dışarıdan da kale gibi görünsün)
            if (crenel || h >= 3f)
                for (float z = -L / 2f + 0.5f; z <= L / 2f - 0.4f; z += 1.35f)
                    foreach (var sx in new[] { -0.6f, 0.6f })
                        KS.Part(t, KS.Cube, body, new Vector3(sx, h + 0.28f + 0.42f, z), new Vector3(0.42f, 0.84f, 0.72f));

            // Payandalar (her ~5 m), ok mazgalları aralarında, sancak ve meşaleler payandalarda
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 5f));
            var slit = Mat.Lit(KS.Hex("0b090d"), 0, 0.05f);
            var cloth = Mat.Lit(KS.Hex("4b1d6b"), 0, 0.12f);
            var gold = Mat.Lit(Pal.Gold, 0.9f, 0.65f);
            var iron = Mat.Lit(KS.Hex("2c2c32"), 0.8f, 0.4f);
            for (int i = 0; i <= n; i++)
            {
                float z = Mathf.Lerp(-len / 2f, len / 2f, i / (float)n);
                foreach (var sx in new[] { -1f, 1f })
                {
                    KS.Part(t, KS.Cube, trim, new Vector3(sx * 0.72f, (h + 0.1f) / 2f, z), new Vector3(0.42f, h + 0.1f, 0.95f));
                    KS.Part(t, KS.Cube, trim, new Vector3(sx * 0.82f, 0.5f, z), new Vector3(0.5f, 1f, 1.15f));   // payanda ayağı
                }
                if (i < n)
                {
                    float zm = z + len / n * 0.5f;
                    foreach (var sx in new[] { -1f, 1f })
                        KS.Part(t, KS.Cube, slit, new Vector3(sx * 0.605f, h * 0.72f, zm), new Vector3(0.03f, Mathf.Min(1.1f, h * 0.25f), 0.16f), shadows: false);
                }
                // Sancak (dönüşümlü yüz), her iki payandada bir
                if (i % 2 == 1 && h >= 3f)
                {
                    float sx = (i / 2) % 2 == 0 ? 1f : -1f;
                    KS.Part(t, KS.Cube, gold, new Vector3(sx * 0.98f, h - 0.15f, z), new Vector3(0.08f, 0.08f, 1.1f));
                    KS.Part(t, KS.Cube, cloth, new Vector3(sx * 0.97f, h - 1.25f, z), new Vector3(0.04f, 2.1f, 0.9f), shadows: false);
                    KS.Part(t, KS.Cube, gold, new Vector3(sx * 0.995f, h - 1.1f, z), new Vector3(0.02f, 0.45f, 0.45f), new Vector3(45, 0, 0), false);   // amblem
                    // Sancağın ucu üçgen kesik (iki eğik küp)
                    KS.Part(t, KS.Cube, cloth, new Vector3(sx * 0.97f, h - 2.35f, z - 0.22f), new Vector3(0.04f, 0.5f, 0.45f), new Vector3(35, 0, 0), false);
                    KS.Part(t, KS.Cube, cloth, new Vector3(sx * 0.97f, h - 2.35f, z + 0.22f), new Vector3(0.04f, 0.5f, 0.45f), new Vector3(-35, 0, 0), false);
                }
                // Duvar meşalesi: her 3 payandada bir, iki yüzde
                if (i % 3 == 0 && i > 0 && i < n)
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        var p = new Vector3(sx * 1.05f, h * 0.62f, z);
                        KS.Part(t, KS.Cube, iron, p + new Vector3(-sx * 0.12f, -0.15f, 0), new Vector3(0.3f, 0.08f, 0.08f));
                        KS.Part(t, MeshGen.Cone(6, 0.13f, 0.22f), iron, p + new Vector3(0, -0.05f, 0), Vector3.one, new Vector3(180, 0, 0));
                        var flamePos = t.TransformPoint(p + Vector3.up * 0.05f);
                        var holder = KS.Node("mesale", t, flamePos);
                        if (PackFx.Ambient("torch_flame", holder, Vector3.zero, 0.45f) == null)
                        {
                            KS.Part(holder, KS.Sphere, Mat.Lit(KS.Hex("ffb347"), 0, 0.5f, KS.Hex("ff7a1a") * 3f), Vector3.zero, Vector3.one * 0.18f, shadows: false);
                            Fx.Loop(holder, Vector3.up * 0.05f, new Color(1f, 0.55f, 0.15f), 14, 0.8f, 0.25f, 0.5f, -0.4f, 0.06f);
                        }
                        if (sx > 0)   // ışık sadece bir yüzde (performans)
                        {
                            var l = new GameObject("isik").AddComponent<Light>();
                            l.transform.SetParent(holder, false); l.transform.localPosition = new Vector3(0.4f, 0.3f, 0);
                            l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.3f); l.range = 6f; l.intensity = 1.5f; l.shadows = LightShadows.None;
                            l.gameObject.AddComponent<Flicker>();
                        }
                    }
            }
            // Dipte yosun lekeleri
            var r = new KS.Rng(seed);
            for (int i = 0; i < Mathf.RoundToInt(len / 3f); i++)
            {
                float z = r.Range(-len / 2f, len / 2f), sx = r.Next() < 0.5f ? -1f : 1f;
                KS.Part(t, KS.Cube, moss, new Vector3(sx * 0.885f, 0.72f, z), new Vector3(0.03f, r.Range(0.15f, 0.5f), r.Range(0.6f, 1.6f)), shadows: false);
            }
        }

        public static void Tower(Transform parent, Vector3 pos, float h, Color roof)
        {
            var t = KS.Node("KaleKulesi", parent, pos);
            var body = Stone(11f, h, 41, StoneA, StoneB);
            var trim = Stone(11f, 1f, 43, DarkA, DarkB);
            KS.Part(t, KS.Cylinder, trim, new Vector3(0, 0.6f, 0), new Vector3(4.4f, 0.6f, 4.4f));
            KS.Part(t, KS.Cylinder, body, new Vector3(0, h / 2f, 0), new Vector3(3.6f, h / 2f, 3.6f));
            KS.Part(t, KS.Cylinder, trim, new Vector3(0, h * 0.5f, 0), new Vector3(3.75f, 0.12f, 3.75f));
            KS.Part(t, KS.Cylinder, trim, new Vector3(0, h + 0.18f, 0), new Vector3(4.4f, 0.18f, 4.4f));   // taç çıkıntısı
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                KS.Part(t, KS.Cube, body, new Vector3(Mathf.Sin(a) * 2.05f, h + 0.75f, Mathf.Cos(a) * 2.05f), new Vector3(0.6f, 0.9f, 0.45f), new Vector3(0, i * 30f, 0));
            }
            KS.Part(t, MeshGen.Cone(14, 2.1f, 3.6f), Mat.Lit(roof, 0, 0.3f), new Vector3(0, h + 1.2f, 0), Vector3.one);
            KS.Part(t, KS.Sphere, Mat.Lit(Pal.Gold, 0.9f, 0.6f), new Vector3(0, h + 4.85f, 0), Vector3.one * 0.3f);
            // Pencereler: sıcak ışıklı dar açıklıklar
            var win = Mat.Lit(KS.Hex("ffb347"), 0, 0.5f, KS.Hex("ff7a1a") * 2f);
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                KS.Part(t, KS.Cube, win, new Vector3(Mathf.Sin(a) * 1.79f, h * (i % 2 == 0 ? 0.72f : 0.38f), Mathf.Cos(a) * 1.79f), new Vector3(0.32f, 0.8f, 0.08f), new Vector3(0, i * 90f + 45f, 0), false);
            }
            // Sancak direği
            KS.Part(t, KS.Cylinder, Mat.Lit(KS.Hex("2b2018"), 0, 0.2f), new Vector3(0, h + 5.6f, 0), new Vector3(0.06f, 0.8f, 0.06f));
            KS.Part(t, KS.Cube, Mat.Lit(KS.Hex("4b1d6b"), 0, 0.15f), new Vector3(0, h + 6.05f, 0.45f), new Vector3(0.04f, 0.55f, 0.85f), shadows: false);
        }
    }
}
