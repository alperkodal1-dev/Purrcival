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
        public override string Music => "boss";
        List<Vector2[]> paths;

        public override void Build()
        {
            size = 70;
            heroSpawn = new Vector3(0, 0, -26);
            var th = LevelBuilder.Eclipse;
            LevelBuilder.ApplyTheme(th);
            paths = new List<Vector2[]> { new[] { new Vector2(0, -35), new Vector2(0, 35) } };
            LevelBuilder.Ground(transform, th, size, paths, 3f, 99);
            var stone = Mat.Lit(Color.white, 0, 0.22f, default, Tex.Stone(55, KS.Hex("2e2836"), KS.Hex("58506a"), 5), new Vector2(4, 2));
            // Tripo volkan arenası: varsa sütun halkası yerine o kullanılır
            const float S = 60f;
            var arena = Props.Decor("VolcanoArena", transform, new Vector3(0, -0.342f * S, 4), 0, S);
            if (arena != null)
            {
                // Zemini ölç ve kahramanın bastığı yüksekliğe (y=0) oturt (sabit ofset bazı modellerde zemini yukarıda bırakıyordu)
                Props.SnapFloor(arena, new Vector3(0, 0, 4), 12f, 0f);
                var g = transform.Find("Zemin"); if (g) g.gameObject.SetActive(false);
                for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2; World.Add(new Vector3(Mathf.Cos(a) * 21f, 0, Mathf.Sin(a) * 21f + 4), 1.2f); }
                heroSpawn = new Vector3(0, 0, -13);
                foreach (var p in new[] { new Vector3(-14, 0, 4), new Vector3(14, 0, 4), new Vector3(0, 0, 18) })
                {
                    var l = new GameObject("lavIsigi").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.position = p + Vector3.up * 2;
                    l.type = LightType.Point; l.color = new Color(1f, 0.45f, 0.1f); l.range = 16; l.intensity = 2.5f; l.shadows = LightShadows.None; l.gameObject.AddComponent<Flicker>();
                }
                var seal0 = KS.Node("Muhur", transform, new Vector3(0, 0, 6));
                KS.Part(seal0, MeshGen.Torus(3.6f, 0.08f), Mat.Lit(KS.Hex("b35cff"), 0, 1, KS.Hex("8a2be2") * 2.5f), new Vector3(0, 0.1f, 0), Vector3.one, shadows: false);
                LevelBuilder.Ambient(transform, new Color(1f, 0.5f, 0.15f, 0.8f), 40);
                LevelBuilder.Backdrop(transform, "Volcano", 60f, 40f);
                PostFX.I?.SetEclipse(true);
                return;
            }
            // Yıkık kale avlusu: kırık sütun halkası
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2;
                Props.Pillar(transform, new Vector3(Mathf.Cos(a) * 22, 0, Mathf.Sin(a) * 22 + 4), rng, rng.Range(3f, 6f), rng.Next() < 0.6f);
            }
            for (int i = 0; i < 16; i++)
            {
                var p = new Vector3(rng.Range(-30, 30), 0, rng.Range(-30, 30));
                if (p.magnitude < 26 || World.Blocked(p, 1.5f)) continue;
                Props.Rock(transform, p, rng, rng.Range(1.5f, 3f));
            }
            // Mühür taşı (ortada)
            var seal = KS.Node("Muhur", transform, new Vector3(0, 0, 6));
            KS.Part(seal, KS.Cylinder, stone, new Vector3(0, 0.15f, 0), new Vector3(8, 0.15f, 8));
            KS.Part(seal, MeshGen.Torus(3.6f, 0.08f), Mat.Lit(KS.Hex("b35cff"), 0, 1, KS.Hex("8a2be2") * 2.5f), new Vector3(0, 0.33f, 0), Vector3.one, shadows: false);
            LevelBuilder.Scatter(transform, th, size, rng, 140, paths, 3f);
            LevelBuilder.Ambient(transform, new Color(1f, 0.5f, 0.15f, 0.8f), size);
            LevelBuilder.Backdrop(transform, "Volcano", 60f, 40f);
            PostFX.I?.SetEclipse(true);
        }

        public override IEnumerator Run()
        {
            yield return Say(
                new Line("", "The moon has gone dark. A purple darkness rises from the broken seal."),
                new Line("aldric", "Purrcival. This time I will not wait to be called. My oath is with you, to the very end."));
            // Kalıcı Aldric + Yemin Bağı
            hero.GainRelic(Relics.Bond);
            while (GameManager.Paused) yield return null;
            var ald = ArslanAI.Spawn(hero.unit.Pos + hero.transform.right * 2.5f, hero.transform.eulerAngles.y, hero);
            ald.permanent = true;
            hero.summon = ald;
            ald.unit.Died += (u, k) => StartCoroutine(ReviveAldric());
            UI.I.Toast("New COMBO: Moon & Oath Strike (T)! R is now Aldric's Fury.");

            // ---- Shadewing
            var sw = ShadewingAI.SpawnShadewing(new Vector3(0, 0, 10), transform);
            Story.Entrance(sw.unit, new Color(0.6f, 0.3f, 1f));
            yield return Say(new Line("aldric", "Shadewing! Its master sent its sentinel before waking."),
                             new Line("hero", "The knight who beat you 300 years ago is not alone anymore!"));
            yield return Story.BossFight(sw, "Defeat Shadewing");

            // ---- Nyxmaw
            yield return new WaitForSeconds(0.6f);
            CameraRig.I.Shake(0.6f, 2.5f);
            AudioFX.Play("roar", 1f, 0);
            var nyx = WyrmAI.SpawnWyrm(new Vector3(0, 0, 8), transform);
            Story.Entrance(nyx.unit, new Color(0.6f, 0.2f, 1f));
            yield return Say(
                new Line("", "NYXMAW, the Eclipse Wyrm, freed from its 300-year seal."),
                new Line("aldric", "We meet again, beast. But this time I have a cat at my side."),
                new Line("hero", "And this cat's sword burns with moonlight!"));
            nyx.onPhase = ph =>
            {
                if (ph == 1) UI.I.Toast("Nyxmaw called its whelps!");
                if (ph == 2) PostFX.I?.SetEclipse(true);
            };
            yield return Story.BossFight(nyx, "Defeat Nyxmaw");

            // ---- Final
            PostFX.I?.SetEclipse(false);
            if (LevelBuilder.Sun) LevelBuilder.Sun.intensity = 1.2f;
            Fx.Pillar(new Vector3(0, 0, 6), KS.Hex("cfe8ff"), 40f, 3f, 5f);
            AudioFX.PlayMusic("title");
            yield return Say(
                new Line("", "The eclipse has ended. The Moonstone shines once more."),
                new Line("aldric", "My oath... is finally fulfilled. Now I can rest."),
                new Line("hero", "Don't go, Sir Aldric! We were going to return to Pawhaven together..."),
                new Line("aldric", "I will always be in the seal of your sword, little knight. One day you will call me again."),
                new Line("elder", "Purrcival! The Moonstone is back! All of Pawhaven is waiting for you!"),
                new Line("hero", "We're going home."));
            if (ald != null) Destroy(ald.gameObject, 0.1f);
            Complete();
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
}
