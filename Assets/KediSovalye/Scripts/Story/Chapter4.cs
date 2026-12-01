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
            // Final dövüşleri volkan kraterinde (Tripo VolcanoArena, ~30 m); Aldric kahramanla birlikte gelir
            // Not: Tripo VolcanoArena derin bir krater; zemini yanlış seviyeye oturuyor ve kamera duvarın içinde kalıyor.
            // Final dövüşleri bölümün kendi lav sahnesinde kalır.
            var sw = ShadewingAI.SpawnShadewing(AP(new Vector3(0, 0, 6), new Vector3(0, 0, 10)), transform);
            Story.Entrance(sw.unit, new Color(0.6f, 0.3f, 1f));
            yield return Say(new Line("aldric", "Shadewing! Its master sent its sentinel before waking."),
                             new Line("hero", "The knight who beat you 300 years ago is not alone anymore!"));
            yield return Story.BossFight(sw, "Defeat Shadewing");

            // ---- Nyxmaw
            yield return new WaitForSeconds(0.6f);
            CameraRig.I.Shake(0.6f, 2.5f);
            AudioFX.Play("roar", 1f, 0);
            var nyx = WyrmAI.SpawnWyrm(AP(new Vector3(0, 0, 5), new Vector3(0, 0, 8)), transform);
            nyx.home = arena ?? nyx.home;   // Cehennem Girdabı krater ortasında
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
            Time.timeScale = 1f;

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
            KS.Part(transform, KS.Cylinder, stoneM, altarPos + Vector3.up * 0.15f, new Vector3(1.8f, 0.15f, 1.8f));
            KS.Part(transform, KS.Cylinder, stoneM, altarPos + Vector3.up * 0.65f, new Vector3(1.0f, 0.5f, 1.0f));
            KS.Part(transform, KS.Cylinder, goldM, altarPos + Vector3.up * 1.12f, new Vector3(1.25f, 0.06f, 1.25f));
            KS.Part(transform, KS.Cylinder, goldM, altarPos + Vector3.up * 0.32f, new Vector3(1.9f, 0.04f, 1.9f));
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
                var rig = Models.CatKnight(go.transform, new Models.CatOpts { elder = i == 4, fur = i == 4 ? KS.Hex("c9c4bd") : furs[i % furs.Length] });
                if (rig != null && rig.weapon != null && i != 4) rig.weapon.gameObject.SetActive(false);   // köylüler silahsız
                if (i != 4) go.transform.localScale = Vector3.one * Random.Range(0.8f, 0.95f);
                go.transform.rotation = Quaternion.LookRotation((hero.transform.position - p).Flat());
                go.AddComponent<Cheer>().delay = Random.Range(0f, 0.6f);
                villagers.Add(go.transform);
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
            KS.Part(t, KS.Cylinder, glass, new Vector3(0, 0.28f, 0), new Vector3(0.36f, 0.28f, 0.36f), new Vector3(0, 45, 0));
            var top = KS.Part(t, KS.Sphere, glass, new Vector3(0, 0.62f, 0), new Vector3(0.36f, 0.5f, 0.36f));
            var bot = KS.Part(t, KS.Sphere, glass, new Vector3(0, -0.02f, 0), new Vector3(0.3f, 0.42f, 0.3f));
            KS.Part(t, KS.Quad, Mat.FxAdd(new Color(0.55f, 0.85f, 1f, 0.7f), Tex.SoftDot()), new Vector3(0, 0.3f, 0), Vector3.one * 2.6f, shadows: false).AddComponent<Billboard>();
            for (int i = 0; i < 3; i++)
            {
                var sh = KS.Part(t, KS.Sphere, glass, new Vector3(Mathf.Cos(i * 2.1f) * 0.6f, 0.3f + i * 0.12f, Mathf.Sin(i * 2.1f) * 0.6f), new Vector3(0.08f, 0.14f, 0.08f));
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
