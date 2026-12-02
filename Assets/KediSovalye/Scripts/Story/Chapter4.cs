using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Bölüm IV — Tutulma. Aldric kalıcı olarak yanında. Önce Shadewing, sonra 3 evreli Nyxmaw.
    /// Yeni kombo: Ay ve Yemin Darbesi (T).
    /// </summary>
    public class Chapter4 : ChapterBase
    {
        public override string Title => "Chapter IV";
        public override string Subtitle => "The Eclipse";
        public override string Music => "eclipse";
        public override string Ambience => "volcano";
        public override string Sky => "dark";
        public override string Footsteps => "step_rock";
        List<Vector2[]> paths;

        public override void Build()
        {
            Props.Season = "";
            // Volkanik kraterde, kırık mührün başında son savaş. Diğer bölümlerle aynı yöntem:
            // dokulu Terrain zemin + Tripo kayalar + ışık. (Eski VolcanoArena modeli zemini karanlık/görünmez bırakıyordu.)
            size = 64;
            heroSpawn = new Vector3(0, 0, -18);
            heroYaw = 0;
            var th = LevelBuilder.Eclipse;
            LevelBuilder.ApplyTheme(th);
            var c = new Vector3(0, 0, 4);   // savaş alanının merkezi (bosslar burada doğar)
            paths = new List<Vector2[]>
            {
                new[] { new Vector2(0, -32), new Vector2(0, -12), new Vector2(0, 4) },
                // mührün etrafında halka yol
                Ring(new Vector2(c.x, c.z), 7.5f, 16),
            };
            LevelBuilder.Ground(transform, th, size, paths, 2.2f, 99);

            // Arena sınırı: iri volkanik kaya halkası, güneyde giriş açıklığı
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270f)) < 16f) continue;   // giriş (güney)
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f)) < 24f) continue;    // kuzey: mağara girişi görünsün
                float r = 21f + rng.Range(-1.2f, 1.5f);
                Props.Rock(transform, c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), rng, rng.Range(2.4f, 3.8f));
            }
            // Arenanın dışı: dağınık büyük kayalar
            for (int i = 0; i < 18; i++)
            {
                var p = new Vector3(rng.Range(-29, 29), 0, rng.Range(-29, 29));
                if ((p - c).magnitude < 25f || World.Blocked(p, 2f)) continue;
                Props.Rock(transform, p, rng, rng.Range(2f, 3.5f));
            }

            // Yerde parlayan lav çatlakları (arena içinde, mührün etrafında ışınsal)
            var lava = Mat.Lit(KS.Hex("ff7a1a"), 0, 0.6f, KS.Hex("ff4a0a") * 3.2f);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * 360f + rng.Range(-8f, 8f);
                float r0 = rng.Range(9.5f, 12f), len = rng.Range(3f, 6.5f);
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                var p = c + dir * (r0 + len / 2);
                KS.Part(transform, KS.Cube, lava, p + Vector3.up * 0.02f, new Vector3(rng.Range(0.12f, 0.25f), 0.03f, len), new Vector3(0, a + rng.Range(-10f, 10f), 0), false);
                if (i % 3 == 0) Fx.Loop(transform, p, new Color(1f, 0.5f, 0.15f, 0.8f), 5, 0.5f, 0.12f, 1.4f, -0.4f, 1.2f, true);
            }
            // Lav ışıkları: arenayı sıcak turuncu ışıkla çevreler
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2 + 0.3f;
                var l = new GameObject("lavIsigi").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.position = c + new Vector3(Mathf.Cos(a) * 15f, 2.5f, Mathf.Sin(a) * 15f);
                l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.18f); l.range = 14f; l.intensity = 1.6f; l.shadows = LightShadows.None;
                l.gameObject.AddComponent<Flicker>();
            }

            // Kırık mühür (ortada): taş kaide + mor parlayan halka + yükselen mor duman
            var stone = Mat.Lit(Color.white, 0, 0.22f, default, Tex.Stone(55, KS.Hex("5a5064"), KS.Hex("8a7f96"), 5), new Vector2(4, 2));
            var seal = KS.Node("Muhur", transform, c + new Vector3(0, 0, 2));
            KS.Part(seal, KS.Cylinder, stone, new Vector3(0, 0.12f, 0), new Vector3(7, 0.12f, 7));
            KS.Part(seal, MeshGen.Torus(3.2f, 0.09f), Mat.Lit(KS.Hex("c08aff"), 0, 1, KS.Hex("8a2be2") * 2.6f), new Vector3(0, 0.27f, 0), Vector3.one, shadows: false);
            Fx.Loop(seal, new Vector3(0, 0.4f, 0), new Color(0.6f, 0.3f, 1f, 0.5f), 8, 0.6f, 0.5f, 2.5f, -0.3f, 2.5f, false);
            var sl = new GameObject("muhurIsigi").AddComponent<Light>();
            sl.transform.SetParent(seal, false); sl.transform.localPosition = new Vector3(0, 2f, 0);
            sl.type = LightType.Point; sl.color = new Color(0.7f, 0.45f, 1f); sl.range = 10f; sl.intensity = 1.4f; sl.shadows = LightShadows.None;

            // ---- Shadewing'in yuvası: kuzeyde Nyxmaw'ın inine açılan dev mağara ağzı, önünde kemik yığınları ve mor kristaller
            var cave = new Vector3(0, 0, 27.5f);
            if (Props.Fit("CaveEntrance", transform, cave, 180f, 15f) != null) World.AddLine(cave + new Vector3(-8, 0, 0), cave + new Vector3(8, 0, 0), 2f);
            // Mağara ağzının iki yanında kapüşonlu dev taş heykeller: kararmış taş, kapüşonun içinde mor yanan gözler, dipte mor sis
            foreach (var sx in new[] { -1f, 1f })
            {
                var sp = cave + new Vector3(sx * 9.5f, 0, -3.5f);
                var statue = Props.Fit("HoodedStatue", transform, sp, 180f - sx * 18f, 7.5f);
                if (statue == null) continue;
                World.Add(sp, 1.6f);
                foreach (var r in statue.GetComponentsInChildren<Renderer>())
                    foreach (var m in r.materials) if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.42f, 0.38f, 0.48f));
                var fwd = Quaternion.Euler(0, 180f - sx * 18f, 0) * Vector3.forward;
                var eye = sp + Vector3.up * 6.55f + fwd * 0.55f;
                var eyeM = Mat.Lit(new Color(0.75f, 0.35f, 1f), 0, 0.9f, new Color(0.75f, 0.35f, 1f) * 4f);
                var right = Vector3.Cross(Vector3.up, fwd);
                foreach (var ex in new[] { -0.17f, 0.17f })
                    KS.Part(transform, KS.Sphere, eyeM, eye + right * ex, new Vector3(0.12f, 0.06f, 0.06f), shadows: false);
                var el = new GameObject("heykelGoz").AddComponent<Light>();
                el.transform.SetParent(transform, false); el.transform.position = eye + fwd * 0.6f;
                el.type = LightType.Point; el.color = new Color(0.7f, 0.3f, 1f); el.range = 5f; el.intensity = 1.8f; el.shadows = LightShadows.None;
                el.gameObject.AddComponent<Flicker>();
                Fx.Loop(transform, sp + Vector3.up * 0.3f, new Color(0.5f, 0.25f, 0.8f, 0.45f), 10, 0.3f, 1.2f, 3f, -0.05f, 1.8f, false);
            }
            var boneM = Mat.Lit(KS.Hex("d8d0bc"), 0, 0.3f);
            var crystalM = Mat.Lit(new Color(0.62f, 0.3f, 1f), 0.2f, 0.9f, new Color(0.62f, 0.3f, 1f) * 2.2f);
            for (int i = 0; i < 9; i++)
            {
                float a = -60f + i * 15f + rng.Range(-5f, 5f);
                var bp = c + Quaternion.Euler(0, a, 0) * Vector3.forward * rng.Range(12f, 16f);
                for (int k = 0; k < 5; k++)
                    KS.Part(transform, KS.Cylinder, boneM, bp + new Vector3(rng.Range(-0.8f, 0.8f), 0.12f, rng.Range(-0.8f, 0.8f)), new Vector3(0.1f, rng.Range(0.3f, 0.6f), 0.1f), new Vector3(85, rng.Range(0f, 360f), 0));
                if (i % 2 == 0)
                    for (int k = 0; k < 3; k++)
                        KS.Part(transform, MeshGen.Cone(5, rng.Range(0.2f, 0.4f), rng.Range(1.2f, 2.6f)), crystalM, bp + new Vector3(rng.Range(-1f, 1f), 0, rng.Range(-1f, 1f)), Vector3.one, new Vector3(rng.Range(-20f, 20f), rng.Range(0f, 360f), rng.Range(-20f, 20f)), shadows: false);
            }
            LevelBuilder.Scatter(transform, th, size, rng, 70, paths, 2.2f);   // küçük kayalar (dokulu zeminde çim külahı çizilmez)
            LevelBuilder.Ambient(transform, new Color(1f, 0.5f, 0.15f, 0.8f), size);   // uçuşan közler
            LevelBuilder.Backdrop(transform, "Volcano", 60f, 40f);
        }

        IEnumerator Collapse()
        {
            GameManager.I.Cutscene(true);
            var hp = hero.unit.Pos;
            var purple = new Color(0.6f, 0.3f, 1f);
            yield return Say(new Line("aldric", "Its death shook the mountain... The ground! It's giving way!"));
            AudioFX.Play("roar", 0.8f, 0); AudioFX.Play("slam", 1f, 0);
            // Zeminde kahramanın etrafından yayılan mor çatlaklar
            var crackM = Mat.FxAdd(new Color(purple.r, purple.g, purple.b, 0.9f));
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * 360f;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                StartCoroutine(GrowCrack(hp, dir, Random.Range(4f, 9f), crackM));
            }
            // Gökten kayalar düşer, sarsıntı artar
            for (float t = 0; t < 2.4f; t += 0.15f)
            {
                CameraRig.I.Shake(0.25f + t * 0.2f, 0.3f);
                var rp = hp + new Vector3(Random.Range(-9f, 9f), 0, Random.Range(-9f, 9f));
                StartCoroutine(FallingRock(rp));
                yield return new WaitForSeconds(0.15f);
            }
            Fx.Burst(hp + Vector3.up * 0.5f, new Color(0.35f, 0.3f, 0.35f, 0.9f), 80, 6f, 1.2f, 1.6f, -0.3f, false, 3f);
            hero.unit.rig?.Play("hit", 1f);
            // Düşüş: ekran kararır, aşağıda dev mağara
            yield return UI.I.FadeTo(1f, 0.5f, Color.black);
            yield return EnterArena("DragonCave", "", new Color(0.55f, 0.45f, 0.85f), 30f, 17f);   // aşağıdaki dev mağara
            var land = hero.unit.Pos;
            Fx.Burst(land + Vector3.up * 0.3f, new Color(0.45f, 0.4f, 0.45f, 0.9f), 50, 5f, 0.8f, 1.2f, -0.2f, false, 2f);
            Fx.Shockwave(land, purple, 6f, 0.5f);
            AudioFX.Play("slam", 0.9f, 0);
            CameraRig.I.Shake(0.5f, 0.6f);
            yield return Say(new Line("", "They fall into the heart of the mountain: Nyxmaw's true lair."),
                             new Line("hero", "Ugh... Aldric? Are you alright?"),
                             new Line("aldric", "An undying knight does not break so easily. Look, little knight... it is awake."));
            GameManager.I.Cutscene(false);
        }

        /// <summary>Nyxmaw'ın tahtı: dev kara taş oturak + yüksek arkalık + kolçaklar, ay kristalleri ve mor parlayan oymalar.
        /// Mixamo oturma klibinde kalça boyun ~%25'inde: oturak yüksekliği ejder boyuna göre.</summary>
        void BuildThrone(Vector3 seat, float H)
        {
            var root = KS.Node("NyxmawTahti", transform, Vector3.zero);
            var stone = Mat.Lit(KS.Hex("3a3346"), 0.1f, 0.35f);
            var trim = Mat.Lit(KS.Hex("2c2338"), 0.3f, 0.5f, KS.Hex("7a35ff") * 0.8f);
            var glow = Mat.FxAdd(new Color(0.65f, 0.35f, 1f, 0.7f));
            var crystal = Mat.Lit(KS.Hex("9fdcff"), 0.2f, 0.9f, KS.Hex("6fb8ff") * 1.6f);
            var back = Vector3.forward;   // taht kuzeyde, ejder güneye bakar
            float sw = H * 0.5f, sd = H * 0.32f, sh = H * 0.24f;
            var sc = seat + back * H * 0.14f;   // oturak merkezi kalçanın arkasında
            // Basamaklı kaide
            KS.Part(root, KS.Cube, stone, sc + Vector3.up * 0.25f + back * 0.5f, new Vector3(sw * 1.5f, 0.5f, sd * 1.9f), name: "kaide");
            KS.Part(root, KS.Cube, trim, sc + Vector3.up * 0.52f - back * (sd * 0.95f - 0.4f), new Vector3(sw * 1.5f, 0.06f, 0.25f), shadows: false, name: "kaideSiri");
            // Oturak
            KS.Part(root, KS.Cube, stone, sc + Vector3.up * sh * 0.5f, new Vector3(sw, sh, sd), name: "oturak");
            KS.Part(root, KS.Cube, trim, sc + Vector3.up * sh, new Vector3(sw * 1.04f, H * 0.012f, sd * 1.04f), name: "oturakSiri");
            // Kolçaklar
            foreach (float sgn in new[] { -1f, 1f })
            {
                var ap = sc + Vector3.right * sgn * sw * 0.55f;
                KS.Part(root, KS.Cube, stone, ap + Vector3.up * sh * 0.75f, new Vector3(sw * 0.12f, sh * 1.5f, sd * 1.05f), name: "kolcak");
                KS.Part(root, KS.Sphere, crystal, ap + Vector3.up * sh * 1.6f - back * sd * 0.45f, Vector3.one * H * 0.05f, name: "kolcakKristal");
            }
            // Arkalık: yüksek, sivri uçlu, oymalı
            var bp = sc + back * sd * 0.55f;
            KS.Part(root, KS.Cube, stone, bp + Vector3.up * H * 0.45f, new Vector3(sw * 1.05f, H * 0.9f, H * 0.06f), name: "arkalik");
            KS.Part(root, MeshGen.Cone(4, sw * 0.42f, H * 0.35f), stone, bp + Vector3.up * H * 0.9f, Vector3.one, new Vector3(0, 45f, 0), name: "arkalikUcu");
            foreach (float sgn in new[] { -1f, 1f })
            {
                KS.Part(root, MeshGen.Cone(4, sw * 0.14f, H * 0.3f), stone, bp + Vector3.right * sgn * sw * 0.48f + Vector3.up * H * 0.9f, Vector3.one, new Vector3(0, 45f, sgn * -8f), name: "yanSivri");
                KS.Part(root, KS.Cube, glow, bp - back * H * 0.032f + Vector3.right * sgn * sw * 0.3f + Vector3.up * H * 0.5f, new Vector3(H * 0.012f, H * 0.6f, 0.02f), shadows: false, name: "oyma");
            }
            // Arkalıkta ay kristali + tutulma halkası
            var moonP = bp - back * H * 0.04f + Vector3.up * H * 0.68f;
            KS.Part(root, KS.Sphere, crystal, moonP, new Vector3(H * 0.16f, H * 0.16f, H * 0.04f), name: "ayKristali");
            KS.Part(root, KS.Cylinder, glow, moonP - back * 0.05f, new Vector3(H * 0.24f, 0.02f, H * 0.24f), new Vector3(90f, 0, 0), shadows: false, name: "tutulmaHalkasi");
            // Işıklar
            var l = new GameObject("tahtIsigi").AddComponent<Light>(); l.transform.SetParent(root.transform, false);
            l.transform.position = sc + Vector3.up * H * 0.6f - back * H * 0.35f;
            l.type = LightType.Point; l.color = new Color(0.75f, 0.55f, 1f); l.range = H * 2.2f; l.intensity = 6f; l.shadows = LightShadows.None;
            var l2 = new GameObject("ayKristaliIsigi").AddComponent<Light>(); l2.transform.SetParent(root.transform, false);
            l2.transform.position = moonP - back * 1.5f;
            l2.type = LightType.Point; l2.color = new Color(0.6f, 0.85f, 1f); l2.range = H * 1.2f; l2.intensity = 4f;
            // Tepeden soluk ay ışığı huzmesi: tahttaki ejder karanlıkta kaybolmasın (kullanıcı karanlık sahneleri fark ediyor)
            var sp = new GameObject("tahtAyHuzmesi").AddComponent<Light>(); sp.transform.SetParent(root.transform, false);
            sp.transform.position = seat + Vector3.up * H * 1.6f - back * H * 0.5f;
            sp.transform.rotation = Quaternion.LookRotation((seat + Vector3.up * H * 0.3f) - sp.transform.position);
            sp.type = LightType.Spot; sp.spotAngle = 70f; sp.color = new Color(0.7f, 0.8f, 1f); sp.range = H * 3f; sp.intensity = 8f; sp.shadows = LightShadows.None; l2.shadows = LightShadows.None;
            // Yanlarda iki sütun + kristal uç
            foreach (float sgn in new[] { -1f, 1f })
            {
                var cp = sc + Vector3.right * sgn * sw * 1.1f + back * sd * 0.2f;
                if (Props.Fit("Pillar", root.transform, cp, 0f, H * 0.7f) == null)
                    KS.Part(root, KS.Cylinder, stone, cp + Vector3.up * H * 0.35f, new Vector3(H * 0.08f, H * 0.35f, H * 0.08f), name: "sutun");
                KS.Part(root, MeshGen.Cone(6, H * 0.05f, H * 0.18f), crystal, cp + Vector3.up * H * 0.7f, Vector3.one, name: "sutunKristali");
            }
            // Kullanıcının modelleri (2.12 gece): tahtın iki yanında hazine yığını ve mor parlayan ejder yumurtaları
            foreach (var sx in new[] { -1f, 1f })
            {
                var hp = sc + Vector3.right * (sx * sw * 1.15f) - back * H * 0.05f;
                if (Props.Fit("TreasureHoard", root, hp, sx * 30f, H * 0.16f) != null) World.Add(hp, H * 0.12f);
                for (int i = 0; i < 2; i++)
                {
                    var ep = hp - back * H * (0.14f + i * 0.08f) + Vector3.right * (sx * H * 0.06f * (i == 0 ? 1 : -1));
                    var egg = Props.Fit("DragonEgg", root, ep, Random.Range(0f, 360f), H * 0.075f);
                    if (egg != null) { Props.Glow(egg, new Color(0.6f, 0.3f, 1f) * 0.8f); World.Add(ep, H * 0.03f); }
                }
            }
        }

        /// <summary>Nyxmaw tahtından yavaşça (Mixamo Walk klibi) hedefe yürür.</summary>
        IEnumerator NyxWalk(WyrmAI nyx, Vector3 to, float dur, System.Action done)
        {
            var from = nyx.transform.position;
            nyx.unit.rig?.PlayState("Walk", 0.35f);
            for (float k = 0; k < 1f && nyx != null; k += Time.deltaTime / dur)
            {
                var p = Vector3.Lerp(from, to, k); p.y = 0f;
                nyx.transform.position = p;
                if (Random.value < 0.04f) CameraRig.I.Shake(0.15f, 0.2f);   // ağır adımlar
                yield return null;
            }
            if (nyx != null) nyx.transform.position = new Vector3(to.x, 0, to.z);
            done?.Invoke();
        }

        IEnumerator GrowCrack(Vector3 from, Vector3 dir, float len, Material m)
        {
            var t = KS.Part(transform, KS.Cube, m, from + Vector3.up * 0.04f, new Vector3(0.12f, 0.02f, 0.01f), new Vector3(0, Quaternion.LookRotation(dir).eulerAngles.y, 0), shadows: false).transform;
            for (float k = 0; k < 1f; k += Time.deltaTime / 1.6f)
            {
                float l = len * k;
                t.position = from + dir * (l / 2f) + Vector3.up * 0.04f;
                t.localScale = new Vector3(0.12f + k * 0.18f, 0.02f, l);
                yield return null;
            }
        }

        IEnumerator FallingRock(Vector3 at)
        {
            var rock = KS.Part(transform, KS.Sphere, Mat.Lit(KS.Hex("3a333f"), 0, 0.2f), at + Vector3.up * 16f, Vector3.one * Random.Range(0.5f, 1.2f)).transform;
            Fx.Telegraph(at, 1.2f, 0.9f, new Color(1f, 0.4f, 0.3f, 0.8f));
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.9f) { rock.position = Vector3.Lerp(at + Vector3.up * 16f, at, k * k); yield return null; }
            Fx.Burst(at + Vector3.up * 0.3f, new Color(0.4f, 0.35f, 0.4f, 0.9f), 14, 3f, 0.4f, 0.8f, -0.2f, false, 0.6f);
            Destroy(rock.gameObject, 0.1f);
        }

        static Vector2[] Ring(Vector2 c, float r, int n)
        {
            var pts = new Vector2[n + 1];
            for (int i = 0; i <= n; i++) { float a = i / (float)n * Mathf.PI * 2; pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
            return pts;
        }

        public override IEnumerator Run()
        {
            yield return Say(
                new Line("", "Across the moonstone bridge, the crater of the burning mountain opened beneath them."),
                new Line("", "The moon has gone dark. A purple darkness rises from the broken seal."),
                new Line("aldric", "Purrcival. This time I will not wait to be called. My oath is with you, to the very end."));
            // Kalıcı Aldric + Yemin Bağı
            hero.GainRelic(Relics.Bond);
            while (GameManager.Paused) yield return null;
            var ald = ArslanAI.Spawn(hero.unit.Pos + hero.transform.right * 2.5f, hero.transform.eulerAngles.y, hero);
            ald.permanent = true;
            hero.summon = ald;
            ald.unit.Died += (u, k) => StartCoroutine(ReviveAldric());
            UI.I.Toast("Aldric fights at your side for good. R is now Aldric's Fury.");

            // ---- Shadewing
            // Final dövüşleri volkan kraterinde (Tripo VolcanoArena, ~30 m); Aldric kahramanla birlikte gelir
            // Not: Tripo VolcanoArena derin bir krater; zemini yanlış seviyeye oturuyor ve kamera duvarın içinde kalıyor.
            // Final dövüşleri bölümün kendi lav sahnesinde kalır.
            var sw = ShadewingAI.SpawnShadewing(AP(new Vector3(0, 0, 6), new Vector3(0, 0, 10)), transform);
            // Shadewing kraterin üstünde geniş daireler çizer (kanat çırpar), sonra kahramanın önüne dalışla konar
            GameManager.I.Cutscene(true);
            sw.enabled = false;
            var swLand = sw.unit.Pos;
            var swW = sw.GetComponent<WingSpread>() ?? sw.gameObject.AddComponent<WingSpread>();
            swW.forceFly = true;
            if (sw.unit.rig) sw.unit.rig.airY = 12f;
            CameraRig.I.Shot(hero.unit.Pos + new Vector3(-4f, 2.5f, -5f), hero.unit.Pos + new Vector3(4f, 3f, -5f), swLand + Vector3.up * 8f, 5f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 4.2f)
            {
                float ang = k * Mathf.PI * 2.4f;
                var p = swLand + new Vector3(Mathf.Cos(ang) * 9f, 0, Mathf.Sin(ang) * 9f);
                var tan = new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang));
                sw.transform.position = p; sw.transform.rotation = Quaternion.LookRotation(tan);
                if (sw.unit.rig) sw.unit.rig.airY = 12f + Mathf.Sin(k * Mathf.PI * 3f) * 1.2f;
                yield return null;
            }
            sw.transform.position = swLand;
            sw.unit.FaceInstant(hero.unit.Pos - swLand);
            yield return SkyLanding(sw.unit, 12f, 1.4f, 2);   // dalış
            sw.unit.rig?.Play("cast", 1.6f);
            Story.Entrance(sw.unit, new Color(0.6f, 0.3f, 1f));
            sw.enabled = true;
            CameraRig.I.EndOrbit(); CameraRig.I.SnapTo(hero.transform.position);
            GameManager.I.Cutscene(false);
            yield return Say(new Line("aldric", "Shadewing! Its master sent its sentinel before waking."),
                             new Line("hero", "The knight who beat you 300 years ago is not alone anymore!"));
            yield return Story.BossFight(sw, "Defeat Shadewing");

            // ---- Çöküş: Shadewing'in ölümüyle yuvanın zemini yarılır, aşağıdaki dev mağaraya (Nyxmaw'ın asıl ini) düşülür
            yield return Collapse();

            // ---- Nyxmaw: salonun kuzeyindeki tahtında oturur (kullanıcı 2.12 akşam). Salona düşünce diyalog başlar,
            // ilk sözlerinden sonra tahtından kalkar, konuşmaya devam ederken yavaşça yürüyerek iner; diyalog bitince savaş başlar
            // (ilk yeteneği havalanıp kanatla vuruş: WyrmAI.AirGale).
            yield return new WaitForSeconds(0.4f);
            GameManager.I.Cutscene(true);
            var c0 = arena ?? hero.unit.Pos;
            float R = World.ArenaCenter.HasValue ? World.ArenaRadius : 18f;
            var seat = c0 + new Vector3(0, 0, R * 0.55f);
            var nyx = WyrmAI.SpawnWyrm(seat, transform);
            nyx.home = arena ?? nyx.home;   // Cehennem Girdabı krater ortasında
            nyx.enabled = false; nyx.unit.invulnerable = 999f;
            nyx.transform.position = seat; nyx.unit.FaceInstant(Vector3.back);
            float H = 7.5f * Models.DragonGrow * nyx.size;   // ejder boyu (Models.Wyrm ile aynı)
            BuildThrone(seat, H);
            nyx.unit.rig?.PlayState("Sit", 0f);
            Speakers.Register("nyxmaw", nyx.transform, H * 0.75f);   // konuşurken kamera/balon ejderin başında
            // Salonun ortasından, yüksekten tahta geniş çekim (ejder ~20 m)
            CameraRig.I.Shot(c0 + new Vector3(-H * 0.35f, H * 0.45f, -R * 0.25f), c0 + new Vector3(-H * 0.2f, H * 0.5f, R * 0.05f), seat + Vector3.up * H * 0.4f, 7f);
            yield return new WaitForSeconds(1.2f);
            yield return Say(
                new Line("", "At the far end of the hall, upon a throne of black stone and moon-crystal, something vast was waiting."),
                new Line("nyxmaw", "So... the little cat crawls into my hall. And the knight who sealed me, still walking."),
                new Line("nyxmaw", "Three hundred years I sat in this darkness, counting the moons I would devour."));
            // Tahtından kalkar
            AudioFX.Play("roar", 0.9f, 0);
            CameraRig.I.Shake(0.4f, 1.6f);
            nyx.unit.rig?.PlayState("StandUp", 0.3f);
            CameraRig.I.Shot(c0 + new Vector3(H * 0.4f, H * 0.35f, -R * 0.1f), c0 + new Vector3(H * 0.3f, H * 0.4f, R * 0.1f), seat + Vector3.up * H * 0.55f, 4f);
            yield return new WaitForSeconds(2.8f);
            Story.Entrance(nyx.unit, new Color(0.6f, 0.2f, 1f));
            // Yavaşça yürür; diyalog yürürken sürer
            var walkTo = c0 + new Vector3(0, 0, R * 0.18f);
            bool walking = true;
            StartCoroutine(NyxWalk(nyx, walkTo, 6f, () => walking = false));
            yield return Say(
                new Line("", "NYXMAW, the Eclipse Wyrm, freed from its 300-year seal."),
                new Line("nyxmaw", "Your moon is already mine. Tonight I swallow what is left of it... and you with it."),
                new Line("aldric", "We meet again, beast. But this time I have a cat at my side."),
                new Line("hero", "And this cat's sword burns with moonlight!"));
            while (walking) yield return null;
            World.Add(seat + Vector3.forward * H * 0.18f, H * 0.2f);   // taht engeli (ejder indikten sonra)
            nyx.unit.rig?.PlayState("Idle", 0.3f);
            nyx.unit.invulnerable = 0f; nyx.enabled = true;
            GameManager.I.Cutscene(false);
            CameraRig.I.Shake(0.6f, 1.5f);
            AudioFX.Play("roar", 1f, 0);
            nyx.onPhase = ph =>
            {
                if (ph == 1) UI.I.Toast("Nyxmaw called its whelps!");
                if (ph == 2) PostFX.I?.SetEclipse(true);
            };
            // Nyxmaw ölmez: son nefesinde çöker ve konuşur (Warcraft tarzı final sinematiği)
            nyx.alerted = true;
            UI.I.SetBoss(nyx.unit);
            UI.I.SetObjective("Defeat Nyxmaw");
            AudioFX.PlayMusic("final");
            while (nyx != null && !nyx.unit.Dead && nyx.unit.hp / nyx.unit.maxHp > 0.04f) yield return null;
            UI.I.SetBoss(null);
            var nyxT = nyx != null ? nyx.transform : null;
            var nyxPos = nyxT != null ? nyxT.position : new Vector3(0, 0, 8);
            if (nyx != null) { nyx.unit.invulnerable = 999f; nyx.enabled = false; nyx.unit.rig?.Play("hit", 2f); }
            foreach (var u in new List<Unit>(Unit.All)) if (u != null && u.team == Team.Enemy && !u.Dead && (nyx == null || u != nyx.unit)) u.TakeDamage(99999f, hero.unit);

            // ---- Final sinematiği: son konuşma → ortak son darbe (ağır çekim) → Nyxmaw ışık çatlaklarıyla parçalanır,
            // küle dönüp aya savrulur → Ay Taşı yükselir, tutulma biter → Aldric'in vedası → Pawhaven'da kurtuluş kutlaması
            GameManager.I.Cutscene(true);
            AudioFX.PlayMusic("farewell");
            CameraRig.I.Shake(0.5f, 1.5f);
            AudioFX.Play("roar", 0.8f, 0);
            Fx.Burst(nyxPos + Vector3.up, new Color(0.3f, 0.25f, 0.3f, 0.8f), 60, 4f, 1f, 1.5f, -0.2f, false, 2f);
            var hp = hero.unit.Pos;
            var toNyx = (nyxPos - hp).Flat().normalized; var side = Vector3.Cross(Vector3.up, toNyx);
            hero.unit.FaceInstant(toNyx);
            if (ald != null) { ald.enabled = false; ald.transform.position = World.Resolve(hp + side * 2.2f - toNyx * 0.5f, 0.8f); ald.unit.FaceInstant(toNyx); }
            var aldT = ald != null ? ald.transform : hero.transform;
            // Omuz üstünden ejderhaya (yavaş yaklaşma)
            CameraRig.I.Shot(hp - toNyx * 5f - side * 1.5f + Vector3.up * 2.6f, hp - toNyx * 3.5f - side * 1.2f + Vector3.up * 2.2f, nyxPos + Vector3.up * 3.5f, 8f);
            yield return new WaitForSeconds(1.2f);
            yield return Say(
                new Line("nyxmaw", "Little cat... and the undying knight. Three hundred years I waited in the dark..."),
                new Line("nyxmaw", "...and you STILL stand against me."));
            // Karşı çekim: ejderhanın gözünden ikiliye
            CameraRig.I.Shot(nyxPos + toNyx * 1.5f + side * 3f + Vector3.up * 5f, nyxPos - toNyx * 1f + side * 3.5f + Vector3.up * 4.5f, (hp + aldT.position) / 2f + Vector3.up * 1.2f, 6f);
            yield return Say(
                new Line("aldric", "And I always will. Your darkness ends tonight, Nyxmaw."),
                new Line("hero", "Together, Sir Aldric. Moon and Oath!"));

            // Ortak son darbe: ikisi koşar, ağır çekim, altın + mavi çapraz kesik, beyaz parlama
            CameraRig.I.Shot(hp + side * 6f + Vector3.up * 2f - toNyx * 1f, hp + side * 5f + toNyx * 3f + Vector3.up * 2.4f, nyxPos + Vector3.up * 2f, 2.2f);
            AudioFX.Play("swing", 1f, 0);
            hero.unit.rig?.Play("attack", 0.6f); if (ald != null) ald.unit.rig?.Play("slam", 0.8f);
            var hFrom = hero.transform.position; var aFrom = aldT.position;
            var hTo = World.Resolve(nyxPos - toNyx * 3f - side * 0.8f, 0.5f); var aTo = World.Resolve(nyxPos - toNyx * 3f + side * 1.2f, 0.8f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.55f)
            {
                float e = k * k;
                hero.transform.position = Vector3.Lerp(hFrom, hTo, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.2f;
                if (ald != null) aldT.position = Vector3.Lerp(aFrom, aTo, e);
                if (Random.value < 0.6f) Fx.Burst(hero.transform.position + Vector3.up, new Color(1f, 0.85f, 0.4f), 4, 1f, 0.15f, 0.4f, 0f, true);
                yield return null;
            }
            Time.timeScale = 0.25f;   // ağır çekim
            Fx.Shockwave(nyxPos, new Color(1f, 0.85f, 0.4f), 12f, 0.8f);
            Fx.Shockwave(nyxPos + Vector3.up * 0.2f, new Color(0.45f, 0.85f, 1f), 10f, 0.8f);
            Fx.Pillar(nyxPos, new Color(1f, 0.9f, 0.55f), 30f, 2.5f, 1.5f);
            Fx.Pillar(nyxPos, new Color(0.5f, 0.9f, 1f), 30f, 1.6f, 1.5f);
            PostFX.I?.Flash(1f);
            AudioFX.Play("crit", 1f, 0); AudioFX.Play("slam", 1f, 0);
            CameraRig.I.Shake(0.9f, 1.4f);
            yield return new WaitForSecondsRealtime(1.6f);
            Time.timeScale = GameManager.Speed;

            // Nyxmaw parçalanır: gövdesinden ışık çatlakları fışkırır, kükrer, çöker, küle dönüp göğe savrulur
            CameraRig.I.Shot(nyxPos - toNyx * 9f + side * 4f + Vector3.up * 3f, nyxPos - toNyx * 8f + side * 3f + Vector3.up * 4.5f, nyxPos + Vector3.up * 3f, 5f);
            if (nyx != null) nyx.unit.rig?.Play("hit", 2f);
            for (int i = 0; i < 8; i++)
            {
                var c = nyxPos + new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 4.5f), Random.Range(-2f, 2f));
                Fx.Pillar(c, i % 2 == 0 ? new Color(1f, 0.95f, 0.8f) : new Color(0.7f, 0.5f, 1f), 6f, 0.25f, 1.2f);
                Fx.Burst(c, new Color(1f, 0.9f, 0.7f), 20, 4f, 0.2f, 0.6f, 0f, true, 0.3f);
                AudioFX.Play("magic", 0.5f, 0.15f);
                CameraRig.I.Shake(0.2f + i * 0.05f, 0.3f);
                yield return new WaitForSeconds(0.22f);
            }
            AudioFX.Play("roar", 1f, 0);
            yield return Say(new Line("nyxmaw", "Hah... hahaha... Wherever a moon rises, a shadow follows... Guard your moon well... little knight..."));
            if (nyx != null) nyx.unit.rig?.Die();
            CameraRig.I.Shake(0.8f, 1.2f);
            Fx.Shockwave(nyxPos, new Color(0.5f, 0.25f, 0.8f), 14f, 0.8f);
            yield return new WaitForSeconds(1.2f);
            // Kül: gövde yere gömülürken mor kül zerreleri yükselip dağılır
            if (nyxT != null)
            {
                var ash = Fx.Loop(nyxT, Vector3.up * 1.5f, new Color(0.45f, 0.3f, 0.6f), 40, 3f, 0.25f, 2.5f, -1.6f, 2f, false);
                var p0 = nyxT.position; var s0 = nyxT.localScale;
                for (float k = 0; k < 1f; k += Time.deltaTime / 3f)
                {
                    nyxT.position = p0 + Vector3.down * 2.5f * k * k;
                    nyxT.localScale = s0 * Mathf.Lerp(1f, 0.6f, k);
                    if (Random.value < 0.35f) Fx.Burst(p0 + new Vector3(Random.Range(-3f, 3f), Random.Range(0.5f, 4f), Random.Range(-3f, 3f)), new Color(0.5f, 0.35f, 0.7f, 0.7f), 6, 2f, 0.25f, 1.5f, -1.5f, false);
                    yield return null;
                }
            }
            if (nyx != null) Destroy(nyx.gameObject);

            var caveCenter = arena ?? nyxPos;   // oyunun son sahnesi (izleyici) bu mağaranın tavan yarığında geçer

            // Ay Taşı yükselir, tutulma biter: gökten ay ışığı iner
            var stone = KS.Node("AyTasi", transform, nyxPos + Vector3.up * 0.5f);
            MoonCrystal(stone);
            CameraRig.I.Shot(nyxPos - toNyx * 6f + Vector3.up * 1.5f, nyxPos - toNyx * 4.5f + Vector3.up * 1.2f, nyxPos + Vector3.up * 2.5f, 4f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 2.5f) { stone.position = nyxPos + Vector3.up * Mathf.Lerp(0.5f, 2.6f, k * (2 - k)); stone.Rotate(0, 90 * Time.deltaTime, 0); yield return null; }
            PostFX.I?.SetEclipse(false);
            if (LevelBuilder.Sun) LevelBuilder.Sun.intensity = 1.2f;
            Fx.Pillar(nyxPos, KS.Hex("cfe8ff"), 40f, 3f, 5f);
            Fx.Shockwave(nyxPos, KS.Hex("cfe8ff"), 18f, 1.2f);
            AudioFX.Play("levelup", 0.9f, 0);
            yield return Say(new Line("", "The eclipse has ended. The Moonstone shines once more."));

            // Aldric'in vedası
            hero.transform.position = World.Resolve(nyxPos - toNyx * 4f - side * 1f, 0.5f);
            hero.unit.FaceInstant(side);
            if (ald != null) { aldT.position = World.Resolve(nyxPos - toNyx * 4f + side * 1.5f, 0.8f); ald.unit.FaceInstant(-side); }
            CameraRig.I.Shot(nyxPos - toNyx * 9.5f + Vector3.up * 2.2f, nyxPos - toNyx * 8f + Vector3.up * 2f, nyxPos - toNyx * 4f + Vector3.up * 1.3f, 9f);
            yield return Say(
                new Line("aldric", "My oath... is finally fulfilled. Now I can rest."),
                new Line("hero", "Don't go, Sir Aldric! We were going to return to Pawhaven together..."));
            if (ald != null) Fx.Loop(aldT, new Vector3(0, 1.5f, 0), KS.Hex("bfe8ff"), 30, 1f, 0.2f, 1.5f, -0.8f, 1f, true);
            yield return Say(new Line("aldric", "I will always be in the seal of your sword, little knight. One day you will call me again."));
            if (ald != null) yield return ald.Vanish();
            yield return new WaitForSeconds(0.8f);
            yield return Say(new Line("hero", "Thank you... Aldric the Undying."));

            // ---- Pawhaven'da kurtuluş kutlaması
            yield return UI.I.FadeTo(1f, 1.2f, Color.black);
            yield return Celebration(stone);
            // ---- Oyunun son sahnesi: mağara tavanındaki yarıktan izleyen figür, yavaşça döner ve kendinden emin uzaklaşır
            yield return WatcherFinale(caveCenter);
            CameraRig.I.EndOrbit();
            CameraRig.I.SnapTo(hero.unit.Pos);
            CameraRig.I.target = hero.transform;
            GameManager.I.Cutscene(false);
            Complete();
        }

        /// <summary>
        /// Final: sabah güneşinde Pawhaven meydanı. Ay Taşı kedi heykelinin üstündeki yerine konur, köylü kediler zıplayarak sevinir,
        /// havai fişekler ve konfeti, kahraman kılıcını kaldırır, kamera meydanın etrafında süzülür; Yaşlı Moonwhisker ve köylüler konuşur.
        /// </summary>
        /// <summary>
        /// Nyxmaw'ın ölümünü yukarıdaki sivri kayadan izleyen ejder zırhlı figür (Resources/Props/Watcher).
        /// Kim olduğu söylenmez: devam oyununa küçük bir ipucu.
        /// </summary>
        IEnumerator WatcherTease(Vector3 nyxPos, Vector3 toNyx, Vector3 side)
        {
            var rockPos = nyxPos + toNyx * 15f - side * 7f;
            var root = KS.Node("Izleyici", transform, rockPos);
            var rockM = Mat.Lit(Color.white, 0.05f, 0.15f, default, Tex.Stone(41, KS.Hex("1f1b22"), KS.Hex("3a333f"), 0));
            KS.Part(root, MeshGen.Cone(7, 2.6f, 11f), rockM, Vector3.zero, Vector3.one, new Vector3(0, 20, 0));
            KS.Part(root, KS.Cylinder, rockM, new Vector3(0, 9.6f, 0), new Vector3(1.6f, 0.3f, 1.6f));
            var top = rockPos + Vector3.up * 9.9f;
            var fig = Props.Fit("Watcher", root, top, 0f, 3.2f);
            if (fig == null) yield break;
            fig.transform.rotation = Quaternion.LookRotation((nyxPos - top).Flat());
            var blue = new Color(0.35f, 0.65f, 1f);
            var l = new GameObject("izleyiciIsik").AddComponent<Light>();
            l.transform.SetParent(root, false); l.transform.position = top + Vector3.up * 2f - (nyxPos - top).Flat().normalized * 1.5f;
            l.type = LightType.Point; l.color = blue; l.range = 6f; l.intensity = 2f; l.shadows = LightShadows.None;
            // Kamera aşağıdan yukarıya, kayanın tepesindeki siluete
            var look = top + Vector3.up * 1.8f;
            var from = Vector3.Lerp(nyxPos, top, 0.45f) - side * 4f + Vector3.up * 1f;
            CameraRig.I.Shot(from, from + Vector3.up * 2.5f, look, 5f);
            yield return new WaitForSeconds(1.2f);
            yield return Say(
                new Line("", "High above the crater, unseen by all, a figure in dragon-forged armor watches the wyrm turn to ash."),
                new Line("", "\"So the little moon-knight has claws... The Dragonlord will want to hear of this.\""));
            // Kanat açar, mavi parıltıyla göğe süzülür ve kaybolur
            AudioFX.Play("roar", 0.5f, 0.2f);
            Fx.Burst(top + Vector3.up * 1.5f, blue, 40, 4f, 0.25f, 0.8f, -1f, true, 0.6f);
            var p0 = fig.transform.position;
            for (float k = 0; k < 1f; k += Time.deltaTime / 1.6f)
            {
                fig.transform.position = p0 + Vector3.up * k * k * 14f - (nyxPos - top).Flat().normalized * k * 6f;
                if (Random.value < 0.4f) Fx.Burst(fig.transform.position + Vector3.up * 1.5f, blue, 6, 2f, 0.2f, 0.5f, 0.5f, true);
                yield return null;
            }
            Fx.Burst(fig.transform.position + Vector3.up * 1.5f, blue, 30, 5f, 0.3f, 0.6f, 0f, true, 0.6f);
            Destroy(fig);
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>
        /// Oyunun son sahnesi (devam oyununa ipucu): gece, Nyxmaw'ın boşalmış ini. Tavandaki yarığın kenarında ejder zırhlı figür
        /// aşağıya bakar; kamera mağara tabanından yukarı, ay ışığına karşı siluete yaklaşır. Figür yavaşça arkasını döner ve
        /// ağır, kendinden emin adımlarla uzaklaşır (yarığın kenarı bacaklarını örter); ekran kararır, oyun biter.
        /// </summary>
        public IEnumerator WatcherFinale(Vector3 c)
        {
            var hole = c + new Vector3(0, 16f, 3f);
            var root = KS.Node("SonSahne", transform, hole);
            // Gece: ay ışığı, koyu mavi ortam (kutlamanın gündüz teması değil)
            LevelBuilder.ApplyTheme(LevelBuilder.TitleNight);
            PostFX.I?.SetEclipse(false);
            if (LevelBuilder.Sun) { LevelBuilder.Sun.intensity = 0.35f; LevelBuilder.Sun.color = KS.Hex("8fb4ff"); }
            RenderSettings.ambientLight = KS.Hex("2a3650");
            // Yarıktan görünen gök: koyu gece mavisi (prosedürel gökyüzü sarı/soluk görünüyordu)
            RenderSettings.fog = true; RenderSettings.fogColor = KS.Hex("1c2c46");
            var camC = CameraRig.I.GetComponentInChildren<Camera>(); if (camC) { camC.clearFlags = CameraClearFlags.SolidColor; camC.backgroundColor = KS.Hex("4a6c9e"); }
            // Yarığın kenarı: yarığı çevreleyen kaya halkası (aşağıdan bakınca tavanın kenarı, figürün bacaklarını örter)
            var rockM = Mat.Lit(Color.white, 0.05f, 0.12f, default, Tex.Stone(77, KS.Hex("2a2836"), KS.Hex("4a4660"), 0));
            var rng = new KS.Rng(7);
            for (int i = 0; i < 26; i++)
            {
                float a = i * Mathf.PI * 2f / 26f, r = 4.6f + rng.Range(0f, 0.6f);
                var p = hole + new Vector3(Mathf.Cos(a) * r, rng.Range(-0.3f, 0.2f), Mathf.Sin(a) * r);
                KS.Part(root, KS.Sphere, rockM, root.InverseTransformPoint(p), new Vector3(rng.Range(2.2f, 3.2f), rng.Range(1.1f, 1.7f), rng.Range(1.6f, 2.4f)), new Vector3(0, -a * Mathf.Rad2Deg, 0));
                // dış tavan plakaları (gökyüzüne karşı koyu çerçeve)
                var q = hole + new Vector3(Mathf.Cos(a) * (r + 3.5f), 0.4f, Mathf.Sin(a) * (r + 3.5f));
                KS.Part(root, KS.Cube, rockM, root.InverseTransformPoint(q), new Vector3(4.5f, 1.2f, 3.2f), new Vector3(0, -a * Mathf.Rad2Deg + 90f, 0));
            }
            // Figür: kenarda, mağaraya (aşağıya) bakar — kameraya göre yarığın uzak kenarında
            var outDir = new Vector3(0, 0, 1f);
            var edge = hole + outDir * 4.9f + Vector3.up * 0.55f;
            var fig = Props.Fit("Watcher", root, edge, 0f, 3.2f);
            var blue = new Color(0.35f, 0.65f, 1f);
            var rim = new GameObject("izleyiciKontur").AddComponent<Light>();
            rim.transform.SetParent(root, false); rim.transform.position = edge + outDir * 2.5f + Vector3.up * 3f;
            rim.type = LightType.Point; rim.color = blue; rim.range = 9f; rim.intensity = 3.2f; rim.shadows = LightShadows.None;
            var moonL = new GameObject("yarikAyIsigi").AddComponent<Light>();
            moonL.transform.SetParent(root, false); moonL.transform.position = hole + Vector3.up * 12f;
            moonL.transform.rotation = Quaternion.LookRotation(Vector3.down);
            moonL.type = LightType.Spot; moonL.spotAngle = 60f; moonL.color = KS.Hex("bfe0ff"); moonL.range = 40f; moonL.intensity = 4f; moonL.shadows = LightShadows.Soft;
            // Yarıktan süzülen toz / kar taneleri
            var motes = Fx.Loop(root, Vector3.down * 1f, new Color(0.75f, 0.85f, 1f, 0.6f), 30, 0.12f, 0.06f, 6f, 0.25f, 3.5f, true);
            if (fig != null)
            {
                fig.transform.rotation = Quaternion.LookRotation(-outDir) * Quaternion.Euler(8f, 0, 0);   // hafifçe aşağı eğilmiş, mağaraya bakar
                foreach (var r in fig.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // Kamera: mağara tabanından, yarığın yakın kenarının altından yukarı; yavaşça yaklaşır
            var look = edge + Vector3.up * 1.7f;
            var camFrom = c + new Vector3(0, 2.2f, -5f);
            var camTo = c + new Vector3(0, 4.5f, -1.5f);
            CameraRig.I.Shot(camFrom, camTo, look, 9f);
            yield return UI.I.FadeTo(0f, 1.6f, Color.black);
            yield return new WaitForSeconds(1.2f);
            yield return Say(new Line("", "Far below the celebrations, in the empty lair of the wyrm, someone has been watching all along."));
            if (fig != null)
            {
                // Kamera ona döner: yakın, alçak açı; tek kelime, küçümseyerek
                CameraRig.I.Shot(camTo, look - outDir * 6f + Vector3.down * 2.2f, look, 2.2f, true);
                yield return new WaitForSeconds(2f);
                yield return Say(new Line("watcher", "Pathetic."));
                yield return new WaitForSeconds(0.4f);
                // Yavaşça arkasını döner (2.4 sn, başta ve sonda yavaş)
                var q0 = fig.transform.rotation; var q1 = Quaternion.LookRotation(outDir);
                var basePos = fig.transform.position;
                for (float k = 0; k < 1f; k += Time.deltaTime / 2.4f)
                {
                    float e = k * k * (3f - 2f * k);
                    fig.transform.rotation = Quaternion.Slerp(q0, q1, e);
                    fig.transform.position = basePos + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.04f;   // ağırlık aktarımı
                    yield return null;
                }
                yield return new WaitForSeconds(0.5f);
                // Kendinden emin, ağır ve sabit yürüyüş: düzenli adım ritmi, hafif iniş-çıkış ve omuz salınımı, acele yok
                float walk = 0f, speed = 1.05f, stepHz = 1.7f;
                CameraRig.I.Shot(camTo, camTo + new Vector3(0, 1.2f, 1.2f), look + outDir * 2.5f, 6f);
                for (float t = 0; t < 6f; t += Time.deltaTime)
                {
                    walk += speed * Time.deltaTime;
                    float ph = t * stepHz * Mathf.PI * 2f;
                    fig.transform.position = basePos + outDir * walk + Vector3.up * (Mathf.Abs(Mathf.Sin(ph * 0.5f)) * 0.07f);
                    fig.transform.rotation = q1 * Quaternion.Euler(0, Mathf.Sin(ph * 0.5f) * 2.2f, Mathf.Sin(ph * 0.5f) * 1.6f);
                    if (t > 4.2f && t - Time.deltaTime <= 4.2f) StartCoroutine(UI.I.FadeTo(1f, 1.8f, Color.black));
                    yield return null;
                }
            }
            else yield return UI.I.FadeTo(1f, 1.8f, Color.black);
            if (motes) motes.Stop();
            yield return new WaitForSeconds(1.2f);
        }

        IEnumerator Celebration(Transform stone)
        {
            AudioFX.PlayMusic("ending");
            // Tutulma bölgesinin lav zemini/kızıl ışığı değil: Pawhaven'ın gündüz teması
            LevelBuilder.ApplyTheme(LevelBuilder.Village);
            if (hero.GetComponentInChildren<Light>() is Light hl && hl.name.Contains("Kahraman")) hl.enabled = false;
            yield return EnterArena("VillageSquare", "Pawhaven", new Color(1f, 0.9f, 0.7f), 60f, 15f, true, new Vector3(-600f, 0, 0));   // kraterden ayrı yerde
            var c = arena ?? Vector3.zero;
            PostFX.I?.SetEclipse(false);
            if (LevelBuilder.Sun) { LevelBuilder.Sun.intensity = 1.35f; LevelBuilder.Sun.color = KS.Hex("ffe2b8"); }
            RenderSettings.ambientLight = KS.Hex("8a8070");
            // Ay Taşı meydanın ortasında, kaide üstünde
            var altarPos = c + new Vector3(0, 0, 4f);
            var stoneM = Mat.Lit(KS.Hex("bdb3a3"), 0f, 0.2f); var goldM = Mat.Lit(Pal.Gold, 0.9f, 0.7f, KS.Hex("2a1800"));
            var ped = Props.Fit("MoonPedestal", transform, altarPos, 180f, 1.25f);   // Meshy ay kaidesi
            if (ped != null) Props.Glow(ped, new Color(0.45f, 0.7f, 1f) * 0.9f);
            else
            {
                KS.Part(transform, KS.Cylinder, stoneM, altarPos + Vector3.up * 0.15f, new Vector3(1.8f, 0.15f, 1.8f));
                KS.Part(transform, KS.Cylinder, stoneM, altarPos + Vector3.up * 0.65f, new Vector3(1.0f, 0.5f, 1.0f));
                KS.Part(transform, KS.Cylinder, goldM, altarPos + Vector3.up * 1.12f, new Vector3(1.25f, 0.06f, 1.25f));
                KS.Part(transform, KS.Cylinder, goldM, altarPos + Vector3.up * 0.32f, new Vector3(1.9f, 0.04f, 1.9f));
            }
            if (stone != null) stone.position = altarPos + Vector3.up * 1.5f; else { stone = KS.Node("AyTasi", transform, altarPos + Vector3.up * 1.5f); MoonCrystal(stone); }
            stone.gameObject.AddComponent<StoneFloat>();
            // Kahraman meydanın ortasında
            hero.transform.position = c + new Vector3(0, 0, 0.5f);
            hero.unit.FaceInstant(Vector3.back);
            // Köylüler: Yaşlı Moonwhisker + farklı tüy renklerinde kediler, kahramanın etrafında yarım halka
            var villagers = new List<Transform>();
            Color[] furs = { KS.Hex("e08a3c"), KS.Hex("8a8a8a"), KS.Hex("f2e6cc"), KS.Hex("3a3a3a"), KS.Hex("c96a2a"), KS.Hex("d9b48a"), KS.Hex("6b5a4a") };
            for (int i = 0; i < 9; i++)
            {
                float ang = Mathf.Lerp(-150f, -30f, i / 8f) * Mathf.Deg2Rad;
                var p = c + new Vector3(Mathf.Cos(ang) * 4.5f, 0, Mathf.Sin(ang) * 4.5f + 0.5f);
                var go = new GameObject(i == 4 ? "Yasli" : "Koylu" + i); go.transform.SetParent(transform, false); go.transform.position = p;
                // Yaşlı Moonwhisker ortada; uçlarda Pawhaven muhafızları, arada köylü kediler (fırıncı, balıkçı, demirci, çocuk)
                if (i == 4) { Models.CatKnight(go.transform, new Models.CatOpts { elder = true, fur = KS.Hex("c9c4bd") }); Speakers.Register("elder", go.transform); }
                else Folk.Model(go.transform, i == 0 || i == 8 ? "CatGuard" : Folk.VillagerKinds[i % Folk.VillagerKinds.Length]);
                go.transform.rotation = Quaternion.LookRotation((hero.transform.position - p).Flat());
                go.AddComponent<Cheer>().delay = Random.Range(0f, 0.6f);
                villagers.Add(go.transform);
            }
            // Porsuk Klanı da kutlamada: Kral Bromgar ve iki savaşçı kalabalığın arkasında
            for (int i = 0; i < 3; i++)
            {
                var p = c + new Vector3(-2.2f + i * 2.2f, 0, -7.5f);
                var go = new GameObject("Porsuk" + i); go.transform.SetParent(transform, false); go.transform.position = p;
                Folk.Model(go.transform, i == 1 ? "Badger_King" : "Badger_Warrior");
                go.transform.rotation = Quaternion.LookRotation((hero.transform.position - p).Flat());
                go.AddComponent<Cheer>().delay = Random.Range(0.2f, 0.8f);
            }
            // Sabah: kamera önce Ay Taşı'na, sonra kalabalığa
            CameraRig.I.Shot(altarPos + new Vector3(3f, 2.5f, 5f), altarPos + new Vector3(2f, 2.2f, 3.5f), stone.position, 5f);
            yield return UI.I.FadeTo(0f, 1.6f, Color.black);
            Fx.Pillar(altarPos, KS.Hex("cfe8ff"), 25f, 1.6f, 3f);
            AudioFX.Play("levelup", 0.9f, 0);
            yield return Say(new Line("", "Morning in Pawhaven. The Moonstone is back where it belongs."));
            // Havai fişek + konfeti başlar
            var fw = gameObject.AddComponent<Fireworks>(); fw.center = c + Vector3.up * 8f;
            CameraRig.I.Shot(c + new Vector3(-7f, 3f, -7f), c + new Vector3(7f, 3.5f, -7f), hero.transform.position + Vector3.up * 1.2f, 10f);
            hero.unit.rig?.Play("victory", 3f);
            yield return Say(
                new Line("elder", "Purrcival! You brought back the Moonstone, and the light with it!"),
                new Line("hero", "I didn't do it alone, Elder. Aldric stood with me until the very end."),
                new Line("elder", "Then Pawhaven will sing of both of you. The knight who never died, and the cat who never gave up!"));
            CameraRig.I.Shot(hero.transform.position + new Vector3(0, 1.4f, -3.2f), hero.transform.position + new Vector3(0, 1.3f, -2.4f), hero.transform.position + Vector3.up * 1.1f, 6f, closeUp: true);
            hero.unit.rig?.Play("victory", 3f);
            yield return Say(
                new Line("hero", "Pawhaven is safe. And wherever a shadow rises..."),
                new Line("hero", "...this cat's sword will be there!"));
            Fx.Burst(hero.transform.position + Vector3.up * 2f, new Color(1f, 0.85f, 0.4f), 80, 6f, 0.3f, 1.2f, -0.5f, true, 1f);
            CameraRig.I.Shot(c + new Vector3(0, 6f, -12f), c + new Vector3(0, 12f, -16f), c + Vector3.up * 1f, 7f);
            yield return new WaitForSeconds(4f);
            yield return BigTitle("PAWHAVEN IS SAVED", 3f);
            yield return UI.I.FadeTo(1f, 1.5f, Color.black);
            Destroy(fw);
        }

        IEnumerator BigTitle(string text, float dur)
        {
            yield return UI.I.BigText(Loc.T(text), dur);
        }

        /// <summary>Ay Taşı: iki uçlu, içten parlayan mavi kristal + yumuşak hale + çevresinde dönen küçük parçalar.</summary>
        static void MoonCrystal(Transform t)
        {
            var glass = Mat.Lit(KS.Hex("7fc8ff"), 0.4f, 0.97f, KS.Hex("5fb8ff") * 4f);
            var core = KS.Node("cekirdek", t, new Vector3(0, 0.3f, 0));
            bool model = Props.Moonstone(core, 1.25f);   // Meshy hilal Ay Taşı
            if (!model)
            {
                // Köşeli kristal (altıgen çift piramit); eskiden silindir + iki küre → mavi hap gibi görünüyordu
                KS.Part(t, MeshGen.Cone(6, 0.34f, 0.85f), glass, new Vector3(0, 0.3f, 0), Vector3.one, new Vector3(0, 15, 0));
                KS.Part(t, MeshGen.Cone(6, 0.34f, 0.5f), glass, new Vector3(0, 0.3f, 0), Vector3.one, new Vector3(180, 15, 0));
                KS.Part(t, MeshGen.Cone(5, 0.13f, 0.42f), glass, new Vector3(0.24f, 0.12f, 0.05f), Vector3.one, new Vector3(0, 0, -28));
                KS.Part(t, MeshGen.Cone(5, 0.11f, 0.36f), glass, new Vector3(-0.2f, 0.1f, -0.12f), Vector3.one, new Vector3(18, 0, 24));
            }
            KS.Part(t, KS.Quad, Mat.FxAdd(new Color(0.55f, 0.85f, 1f, 0.7f), Tex.SoftDot()), new Vector3(0, 0.3f, 0), Vector3.one * 2.6f, shadows: false).AddComponent<Billboard>();
            if (!model)
            {
                for (int i = 0; i < 3; i++)
                {
                    var sh = KS.Part(t, MeshGen.Cone(4, 0.07f, 0.2f), glass, new Vector3(Mathf.Cos(i * 2.1f) * 0.6f, 0.3f + i * 0.12f, Mathf.Sin(i * 2.1f) * 0.6f), Vector3.one, new Vector3(i * 40f, i * 70f, 0));
                }
            }
            var l = t.GetComponent<Light>(); if (l == null) l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.color = KS.Hex("9fdcff"); l.range = 12f; l.intensity = 3.2f; l.shadows = LightShadows.None;
            Fx.Loop(t, new Vector3(0, 0.3f, 0), KS.Hex("bfe8ff"), 10, 0.5f, 0.08f, 1.4f, -0.4f, 0.6f, true);
        }

        IEnumerator ReviveAldric()
        {
            UI.I.Toast("Aldric has fallen... but his oath will raise him again (12 s).");
            yield return new WaitForSeconds(12f);
            if (hero == null || hero.unit.Dead) yield break;
            var ald = ArslanAI.Spawn(hero.unit.Pos + hero.transform.right * 2.5f, hero.transform.eulerAngles.y, hero);
            ald.permanent = true;
            hero.summon = ald;
            ald.unit.Died += (u, k) => StartCoroutine(ReviveAldric());
        }
    }

    /// <summary>Köylü sevinci: farklı zamanlarda zıplar, kollarını kaldırır (victory), hafifçe sallanır.</summary>
    public class Cheer : MonoBehaviour
    {
        public float delay;
        float t; Vector3 home; Transform model; Rig rig; float nextV;
        void Start() { home = transform.position; rig = GetComponentInChildren<Rig>(); model = transform.childCount > 0 ? transform.GetChild(0) : transform; }
        void Update()
        {
            t += Time.deltaTime;
            if (t < delay) return;
            float ph = (t - delay) * 3.2f;
            float jump = Mathf.Max(0f, Mathf.Sin(ph)) * 0.45f;
            transform.position = home + Vector3.up * jump;
            transform.rotation *= Quaternion.Euler(0, Mathf.Sin(ph * 0.5f) * 20f * Time.deltaTime, 0);
            if (rig != null && Time.time > nextV) { rig.Play("victory", 2.5f); nextV = Time.time + Random.Range(2.5f, 4f); }
        }
    }

    /// <summary>Ay Taşı kaidesinin üstünde süzülüp döner.</summary>
    public class StoneFloat : MonoBehaviour
    {
        Vector3 home; float t;
        void Start() { home = transform.position; }
        void Update() { t += Time.deltaTime; transform.position = home + Vector3.up * Mathf.Sin(t * 1.5f) * 0.15f; transform.Rotate(0, 40 * Time.deltaTime, 0); }
    }

    /// <summary>Kutlama: rastgele renkli havai fişekler (yükselen iz + patlama) ve yere süzülen konfeti.</summary>
    public class Fireworks : MonoBehaviour
    {
        public Vector3 center;
        float next, conf;
        static readonly Color[] Cols = { new Color(1f, 0.85f, 0.35f), new Color(0.45f, 0.85f, 1f), new Color(1f, 0.4f, 0.4f), new Color(0.6f, 1f, 0.5f), new Color(0.9f, 0.5f, 1f) };
        void Update()
        {
            if (Time.time > next)
            {
                next = Time.time + Random.Range(0.35f, 0.9f);
                StartCoroutine(Shell(center + new Vector3(Random.Range(-10f, 10f), Random.Range(2f, 6f), Random.Range(-4f, 10f)), Cols[Random.Range(0, Cols.Length)]));
            }
            conf -= Time.deltaTime;
            if (conf <= 0)
            {
                conf = 0.12f;
                Fx.Burst(center + new Vector3(Random.Range(-8f, 8f), Random.Range(-1f, 3f), Random.Range(-6f, 6f)), Cols[Random.Range(0, Cols.Length)], 6, 1.2f, 0.12f, 2.2f, 1.2f, false);
            }
        }
        System.Collections.IEnumerator Shell(Vector3 top, Color c)
        {
            var from = new Vector3(top.x, 0.5f, top.z);
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.7f)
            {
                var p = Vector3.Lerp(from, top, k * (2 - k));
                Fx.Burst(p, new Color(1f, 0.9f, 0.7f, 0.8f), 1, 0.2f, 0.08f, 0.35f, 0f, true);
                yield return null;
            }
            Fx.Burst(top, c, 60, 7f, 0.22f, 1.3f, 0.6f, true, 0.4f);
            Fx.Burst(top, Color.white, 15, 3f, 0.15f, 0.5f, 0f, true);
            AudioFX.Play("crit", 0.25f, 0.2f);
        }
    }

    /// <summary>Hep kameraya dönük düzlem (hale, parıltı).</summary>
    public class Billboard : MonoBehaviour
    {
        void LateUpdate() { if (CameraRig.I) transform.rotation = CameraRig.I.transform.rotation; }
    }
}
