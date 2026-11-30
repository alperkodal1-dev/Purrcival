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

            LevelBuilder.Scatter(transform, th, size, rng, 70, paths, 2.2f);   // küçük kayalar (dokulu zeminde çim külahı çizilmez)
            LevelBuilder.Ambient(transform, new Color(1f, 0.5f, 0.15f, 0.8f), size);   // uçuşan közler
            LevelBuilder.Backdrop(transform, "Volcano", 60f, 40f);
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

            // ---- Final sinematiği
            GameManager.I.Cutscene(true);
            UI.I.Letterbox(true);
            AudioFX.PlayMusic("farewell");
            CameraRig.I.Shake(0.5f, 1.5f);
            AudioFX.Play("roar", 0.8f, 0);
            Fx.Burst(nyxPos + Vector3.up, new Color(0.3f, 0.25f, 0.3f, 0.8f), 60, 4f, 1f, 1.5f, -0.2f, false, 2f);
            yield return new WaitForSeconds(1.5f);
            var aldT = ald != null ? ald.transform : hero.transform;
            yield return CineSay(nyxT, 3.5f, 9f,
                new Line("nyxmaw", "Little cat... and the undying knight. Three hundred years I waited in the dark..."),
                new Line("nyxmaw", "...and you STILL stand against me."));
            yield return CineSay(aldT, 2.2f, 5f,
                new Line("aldric", "And I always will. Your darkness ends tonight, Nyxmaw."));
            yield return CineSay(nyxT, 3.5f, 8f,
                new Line("nyxmaw", "Fools... the eclipse is not mine alone. Wherever a moon rises, a shadow follows."));
            yield return CineSay(hero.transform, 1.3f, 4f,
                new Line("hero", "Then wherever the shadow rises, I'll be there. Sword in paw."));
            yield return CineSay(nyxT, 3.5f, 9f,
                new Line("nyxmaw", "Hah... hahaha... Then guard your moon well... little knight..."));
            // Nyxmaw karanlık bir girdap halinde Ay Taşı'na çekilir
            AudioFX.Play("roar", 1f, 0);
            for (int i = 0; i < 6; i++) { Fx.Burst(nyxPos + Vector3.up * (1 + i * 0.6f), new Color(0.55f, 0.2f, 1f), 40, 5f, 0.4f, 1f, -1f, true, 1.2f); yield return new WaitForSeconds(0.2f); }
            Fx.Pillar(nyxPos, new Color(0.6f, 0.25f, 1f), 30f, 3f, 2f);
            CameraRig.I.Shake(0.7f, 1.2f);
            if (nyx != null) Destroy(nyx.gameObject);
            yield return new WaitForSeconds(1.0f);

            // ---- Tutulma biter
            PostFX.I?.SetEclipse(false);
            if (LevelBuilder.Sun) LevelBuilder.Sun.intensity = 1.2f;
            Fx.Pillar(new Vector3(0, 0, 6), KS.Hex("cfe8ff"), 40f, 3f, 5f);
            yield return CineSay(hero.transform, 1.5f, 7f,
                new Line("", "The eclipse has ended. The Moonstone shines once more."));
            yield return CineSay(aldT, 2.2f, 5f,
                new Line("aldric", "My oath... is finally fulfilled. Now I can rest."));
            yield return CineSay(hero.transform, 1.3f, 4f,
                new Line("hero", "Don't go, Sir Aldric! We were going to return to Pawhaven together..."));
            if (ald != null) Fx.Loop(ald.transform, new Vector3(0, 1.5f, 0), KS.Hex("bfe8ff"), 30, 1f, 0.2f, 1.5f, -0.8f, 1f, true);
            yield return CineSay(aldT, 2.2f, 5f,
                new Line("aldric", "I will always be in the seal of your sword, little knight. One day you will call me again."));
            if (ald != null) { Fx.Pillar(ald.transform.position, KS.Hex("bfe8ff"), 25f, 1.5f, 2f); Destroy(ald.gameObject, 0.1f); }
            yield return new WaitForSeconds(1.2f);
            yield return CineSay(hero.transform, 1.3f, 6f,
                new Line("elder", "Purrcival! The Moonstone is back! All of Pawhaven is waiting for you!"),
                new Line("hero", "We're going home."));
            UI.I.Letterbox(false);
            CameraRig.I.SnapTo(hero.unit.Pos);
            CameraRig.I.target = hero.transform;
            GameManager.I.Cutscene(false);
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
