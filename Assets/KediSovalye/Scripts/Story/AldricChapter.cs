using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Ara bölüm — Aldric'in Yemini (300 yıl önce). Oyuncu genç Aldric'i yönetir:
    /// dağ geçidinde ejderha yavruları → Shadewing → zirvede Nyxmaw. Sonunda Aldric ejderhayı Ay Taşı'na mühürler ve canını verir.
    /// </summary>
    public class AldricChapter : ChapterBase
    {
        public override string Title => "Interlude";
        public override string Subtitle => "Aldric's Oath";
        protected override Line[] OutroLines => new[] {
            new Line("", "The memory faded like mist. Aldric's spirit fell silent, and the long road to Gnawrath's castle opened before them.") };
        public override string Music => "mountain";
        public override string Ambience => "wind";
        public override string Sky => "day";
        public override string Footsteps => "step_rock";
        List<Vector2[]> paths;

        public override void Build()
        {
            Props.Season = "snowy";
            size = 80;
            heroSpawn = new Vector3(0, 0, -34);
            var th = LevelBuilder.Mountain;
            LevelBuilder.ApplyTheme(th);
            paths = new List<Vector2[]> { new[] { new Vector2(0, -40), new Vector2(-4, -18), new Vector2(3, 0), new Vector2(0, 18), new Vector2(0, 40) } };
            LevelBuilder.Ground(transform, th, size, paths, 2.6f, 71);
            // Dağ geçidi: iki yanda kaya duvarları
            for (float z = -38; z <= 38; z += 3.2f)
                foreach (var sx in new[] { -1f, 1f })
                {
                    float x = sx * (12 + Mathf.Sin(z * 0.2f) * 3 + rng.Range(0, 3));
                    Props.Rock(transform, new Vector3(x, 0, z), rng, rng.Range(2.2f, 3.4f));
                    if (rng.Next() < 0.5f) Props.Rock(transform, new Vector3(x + sx * 3, 0, z + 1), rng, rng.Range(2.5f, 4f));
                    if (rng.Next() < 0.25f) Props.Tree(transform, new Vector3(x + sx * 5, 0, z), rng, true, KS.Hex("3d5a44"));
                }
            for (int i = 0; i < 20; i++)
            {
                var p = new Vector3(rng.Range(-9, 9), 0, rng.Range(-30, 30));
                if (!LevelBuilder.NearPath(p, paths, 3.5f)) Props.Rock(transform, p, rng, rng.Range(0.6f, 1.2f));
            }
            // ---- Aldric'in tarikatının geçidi: yol boyu yıkık sütun çiftleri, mavi sancaklar, yanan meşaleler,
            // kar öbekleri, savaş kalıntıları (kırık araba, kalkan, ok), dışarıda sık çam ormanı
            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var snowSoft = new[] { Mat.FxAlpha(new Color(0.86f, 0.9f, 0.97f, 0.35f), Tex.SoftDot()), Mat.FxAlpha(new Color(0.9f, 0.93f, 1f, 0.45f), Tex.SoftDot()), Mat.FxAlpha(new Color(0.95f, 0.97f, 1f, 0.5f), Tex.SoftDot()) };
            for (float z = -28; z <= 26; z += 9f)
            {
                float px = Mathf.Lerp(-4f, 3f, Mathf.InverseLerp(-18, 0, z)) * (z < 0 ? 1 : 0) + (z >= 0 ? Mathf.Lerp(3f, 0f, Mathf.InverseLerp(0, 18, z)) : 0);
                foreach (var sx in new[] { -1f, 1f })
                {
                    var pp = new Vector3(px + sx * 5.2f, 0, z);
                    if (World.Blocked(pp, 0.8f)) continue;
                    Props.Pillar(transform, pp, rng, rng.Range(3.8f, 5.2f), rng.Next() < 0.45f);
                    if (rng.Next() < 0.6f) Props.Torch(transform, pp + new Vector3(-sx * 1.2f, 0, 1.2f));
                    else Props.Banner(transform, pp + new Vector3(-sx * 1.1f, 0, -1.2f), sx > 0 ? -90f : 90f, KS.Hex("2c5aa0"));
                }
            }
            for (int i = 0; i < 40; i++)
            {
                var p = new Vector3(rng.Range(-30f, 30f), 0, rng.Range(-38f, 38f));
                if (LevelBuilder.NearPath(p, paths, 3f)) continue;
                // Yumuşak kenarlı kar yaması (iç içe 3 yarı saydam leke): düz beyaz yassı küreler kâğıt gibi duruyordu
                float sz = rng.Range(1.6f, 3.8f), yaw = rng.Range(0f, 360f);
                for (int k = 0; k < 3; k++)
                {
                    var off = new Vector3(rng.Range(-0.5f, 0.5f), 0.02f + k * 0.004f, rng.Range(-0.5f, 0.5f)) * sz * 0.5f;
                    float s2 = sz * (1f - k * 0.25f);
                    KS.Part(transform, quad, snowSoft[k], p + off, new Vector3(s2, s2 * rng.Range(0.6f, 0.9f), 1f), new Vector3(90f, yaw + k * 40f, 0), shadows: false);
                }
            }
            // Savaş kalıntıları: kırık araba, saplı oklar, düşmüş kalkanlar (geçidi kral şövalyeleri tutmaya çalışmış)
            foreach (var bz in new[] { -10f, 8f })
            {
                var bp = new Vector3(rng.Range(-6f, 6f), 0, bz);
                if (World.Blocked(bp, 1.2f) || LevelBuilder.NearPath(bp, paths, 2.2f)) bp.x += 6f;
                var cart = Props.Fit("Cart", transform, bp, rng.Range(0f, 360f), 1.4f);
                if (cart != null) { cart.transform.rotation *= Quaternion.Euler(0, 0, 18f); World.Add(bp, 1f); }
                for (int k = 0; k < 5; k++)
                    KS.Part(transform, KS.Cylinder, Mat.Lit(KS.Hex("5a3a22"), 0, 0.3f), bp + new Vector3(rng.Range(-2f, 2f), 0.3f, rng.Range(-2f, 2f)), new Vector3(0.025f, 0.35f, 0.025f), new Vector3(rng.Range(-25f, 25f), 0, rng.Range(-25f, 25f)));
                KS.Part(transform, KS.Cylinder, Mat.Lit(KS.Hex("2c5aa0"), 0.3f, 0.5f), bp + new Vector3(1.4f, 0.05f, -0.8f), new Vector3(0.6f, 0.04f, 0.6f), new Vector3(8, 0, 0));
            }
            for (int i = 0; i < 60; i++)
            {
                float side = rng.Next() < 0.5f ? -1f : 1f;
                var p = new Vector3(side * rng.Range(19f, 34f), 0, rng.Range(-38f, 38f));
                if (!World.Blocked(p, 1.5f)) Props.Tree(transform, p, rng, true, KS.Hex("2f4f45"));
            }

            // Zirve: yıkık sunak ve Ay Taşı
            Props.Altar(transform, new Vector3(0, 0, 34));
            foreach (var p in new[] { new Vector3(-7, 0, 30), new Vector3(7, 0, 30), new Vector3(-6, 0, 38), new Vector3(6, 0, 38) })
                Props.Pillar(transform, p, rng, 5f, rng.Next() < 0.5f);
            var stone = KS.Node("AyTasi", transform, new Vector3(0, 1.6f, 34));
            KS.Part(stone, KS.Sphere, Mat.Lit(KS.Hex("cfe8ff"), 0.2f, 1f, KS.Hex("4fa8ff") * 3f), Vector3.zero, new Vector3(0.6f, 0.8f, 0.6f), shadows: false);
            stone.gameObject.AddComponent<FloatSpin>();
            Fx.Loop(stone, Vector3.zero, KS.Hex("8fd0ff"), 20, 0.8f, 0.3f, 1.2f, -0.4f, 0.4f, true);
            LevelBuilder.Scatter(transform, th, size, rng, 200, paths, 2.8f);
            LevelBuilder.Ambient(transform, new Color(1f, 0.9f, 0.7f, 0.5f), size);
            LevelBuilder.Backdrop(transform, "Mountain", 66f, 40f);
        }

        EnemyAI Whelp(Vector3 p) => EnemyAI.SpawnCustom("Dragon Whelp", p, transform, Models.Whelp, 140, 16, 4.2f, 1.5f, 0.6f, 0, 1.6f);

        public override IEnumerator Run()
        {
            yield return UI.I.BigText("300 years ago...", 1.6f);
            yield return Say(
                new Line("", "The shadow dragon Nyxmaw was descending on the mountain peak to devour the Moonstone. If the moon went dark, the world would fall into endless night."),
                new Line("aldric", "The king's knights have fled. Only I remain. So be it... one oath, one sword is enough."),
                new Line("", "You control young Aldric. Your abilities: Lion Strike (Q), Shield Charge (E), Holy Grace (C) and ULTIMATE: Lion's Flame (R).")
            );

            var g1 = new List<EnemyAI> { Whelp(new Vector3(-3, 0, -20)), Whelp(new Vector3(2, 0, -18)), Whelp(new Vector3(0, 0, -15)) };
            yield return Fight(g1, "Drive the dragon whelps from the pass");
            var g2 = new List<EnemyAI> { Whelp(new Vector3(-4, 0, -2)), Whelp(new Vector3(4, 0, 0)), Whelp(new Vector3(0, 0, 3)), Whelp(new Vector3(2, 0, -4)) };
            yield return Fight(g2, "Clear the path");

            // ---- Shadewing
            yield return WaitReach(new Vector3(0, 0, 8), 4f);
            var sw = ShadewingAI.SpawnShadewing(new Vector3(0, 0, 16), transform);
            GameManager.I.Cutscene(true);
            sw.enabled = false;
            sw.unit.FaceInstant(hero.unit.Pos - sw.unit.Pos);
            CameraRig.I.Shot(hero.unit.Pos + new Vector3(-3f, 2f, -5f), hero.unit.Pos + new Vector3(-2f, 2.5f, -3f), new Vector3(0, 9f, 16f), 5f);
            yield return Say(new Line("", "A shadow passes over the moon. Wings beat like war drums above the pass..."));
            yield return SkyLanding(sw.unit, 14f, 3.2f, 6);   // kanat çırparak dikine iner
            sw.unit.rig?.Play("cast", 1.6f);                  // kükreme
            Story.Entrance(sw.unit, new Color(0.6f, 0.3f, 1f));
            yield return Say(new Line("", "Shadewing, Nyxmaw's guardian, descends from the sky!"),
                             new Line("aldric", "To reach your master, I must first break your wings."));
            sw.enabled = true;
            CameraRig.I.EndOrbit(); CameraRig.I.SnapTo(hero.transform.position);
            GameManager.I.Cutscene(false);
            yield return Story.BossFight(sw, "Defeat Shadewing");

            // ---- Zirve: Nyxmaw
            Objective("Enter Nyxmaw's lair");
            yield return WaitReach(new Vector3(0, 0, 22), 4f);
            yield return EnterArena("DragonCave", "", new Color(0.55f, 0.45f, 0.85f), 30f, 12f, walkIn: new[] {
                new Line("aldric", "The lair... I can feel the Moonstone's light fading."),
                new Line("aldric", "It is feeding on it. Steady, Aldric. For Pawhaven.") });   // Nyxmaw'in yuvasi: dagin icindeki ejder magarasi (koddan)   // Tripo dağ zirvesi (~29 m), ortada Ay Taşı   // koddan dağ zirvesi (Tripo MountainArena büyütülünce bulanık/köşeliydi)
            // Genç Nyxmaw, Ay Taşı kaidesinin başında sırtı dönük: taşa pençe atıp ışığını emiyor. Aldric seslenince döner ve kükrer.
            var nyx = WyrmAI.SpawnWyrm(AP(new Vector3(0, 0, -3.5f), new Vector3(0, 0, 30)), transform, 1.8f);   // genç ejder: dev ama final kadar değil (kullanıcı: ejderler büyüsün)
            nyx.unit.maxHp = 3600; nyx.unit.hp = 3600; nyx.skipTier = true;
            nyx.unit.displayName = "Nyxmaw, the Young Wyrm";   // 300 yıl önce: henüz Tutulma Ejderi değil
            nyx.transform.localScale = Vector3.one * 0.8f;   // geçmiş sahnesi: final zorluğu değil
            GameManager.I.Cutscene(true);
            nyx.enabled = false; nyx.unit.invulnerable = 999f;
            var lairStone = arena ?? nyx.unit.Pos + Vector3.forward * 3.5f;
            nyx.unit.FaceInstant(lairStone - nyx.unit.Pos);
            Speakers.Register("nyxmaw", nyx.transform, nyx.unit.hpBarHeight * 0.8f);
            CameraRig.I.Shot(hero.unit.Pos + new Vector3(3f, 3f, -4f), hero.unit.Pos + new Vector3(2.5f, 4f, -1f), lairStone + Vector3.up * 3f, 7f);
            for (int i = 0; i < 3; i++)
            {
                nyx.unit.rig?.Play("attack", 1.1f);   // taşa pençe
                yield return new WaitForSeconds(0.55f);
                Fx.Burst(lairStone + Vector3.up * 1.5f, new Color(0.6f, 0.85f, 1f, 0.8f), 16, 4f, 0.4f, 0.8f, 0.3f, true, 1f);
                Fx.Pillar(lairStone, new Color(0.55f, 0.3f, 1f), 8f, 0.6f, 0.6f);
                AudioFX.Play("crit", 0.5f, 0.1f);
                CameraRig.I.Shake(0.2f, 0.25f);
                yield return new WaitForSeconds(0.6f);
            }
            yield return Say(new Line("aldric", "NYXMAW! Step away from the Moonstone!"));
            yield return TurnUnit(nyx.unit, hero.unit.Pos - nyx.unit.Pos, 1.4f);
            nyx.unit.rig?.Play("cast", 1.8f);   // kükreme
            AudioFX.Play("roar", 1f, 0);
            Story.Entrance(nyx.unit, new Color(0.6f, 0.2f, 1f));
            yield return Say(new Line("", "NYXMAW, the dragon of darkness."),
                             new Line("nyxmaw", "A lone knight? The king sends me a snack... how thoughtful."),
                             new Line("aldric", "You will not touch the Moonstone, beast. This is my oath!"));
            nyx.unit.invulnerable = 0f; nyx.enabled = true;
            CameraRig.I.EndOrbit(); CameraRig.I.SnapTo(hero.transform.position);
            GameManager.I.Cutscene(false);
            nyx.alerted = true;
            UI.I.SetBoss(nyx.unit);
            UI.I.SetObjective("Weaken Nyxmaw");
            // ---- Evre 1 (100% → 50%): yerde; yetenek sırası WyrmAI'de, her yetenek boss çerçevesinde duyurulur
            while (nyx != null && !nyx.unit.Dead && nyx.unit.hp / nyx.unit.maxHp > 0.5f) yield return null;
            // ---- Evre 2 (%50): Nyxmaw havalanır, arenaya yumurtalar bırakır; yumurtalar dalga dalga çatlar, 100 yavru Aldric'e saldırır.
            // Bu sırada gökten ateş topları atar. Bütün yavrular ölünce yere iner (öfkeli Evre 3).
            yield return FlightPhase(nyx);
            // ---- Evre 3 (%50 → %35): öfkeli, daha sık yetenek
            while (nyx != null && !nyx.unit.Dead && nyx.unit.hp / nyx.unit.maxHp > 0.36f) yield return null;
            nyx.unit.invulnerable = 999f;
            UI.I.SetBoss(null);

            // ---- Mühürleme sahnesi
            GameManager.I.Cutscene(true);
            yield return Say(
                new Line("aldric", "I cannot defeat it... but I can stop it."),
                new Line("aldric", "Moonstone! Take my soul, and seal this darkness within you!"));
            // Mühürleme: zirvedeki Ay Taşı sunağından ışık zincirleri ejderhaya uzanır, ejderha çırpınır, mor bir duman
            // girdabına dönüşüp zincirler boyunca taşa çekilir; taş içine hapsolan karanlıkla mor parlar, sonra maviye döner.
            var stoneP = AP(new Vector3(0, 2.2f, 0f), new Vector3(0, 1.9f, 40));   // arenanın ortasındaki Ay Taşı kaidesi
            var moon = KS.Hex("8fd0ff"); var dark = new Color(0.6f, 0.2f, 1f);
            var nyxP = nyx.transform.position + Vector3.up * 2.5f;
            var mid = (stoneP + nyxP) / 2f; var across = Vector3.Cross(Vector3.up, (stoneP - nyxP).Flat().normalized);
            CameraRig.I.Shot(mid + across * 14f + Vector3.up * 5f, mid + across * 12f + Vector3.up * 4.5f, mid, 9f);
            Fx.Pillar(stoneP, moon, 30f, 2f, 3f);
            Fx.Pillar(hero.unit.Pos, KS.Hex("ffd56b"), 20f, 3f, 2f);
            AudioFX.Play("summon", 1f, 0);
            PostFX.I?.Flash(1f);
            // Işık zincirleri
            var chains = new List<Transform>();
            var chainM = Mat.FxAdd(new Color(moon.r, moon.g, moon.b, 0.9f));
            for (int i = 0; i < 5; i++)
            {
                var ch = KS.Part(transform, KS.Cube, chainM, Vector3.zero, Vector3.one, shadows: false, name: "IsikZinciri").transform;
                chains.Add(ch);
            }
            var model = nyx.unit.rig.model;
            var startPos = nyx.transform.position;
            float t = 0;
            // 1) Zincirler sarar, ejderha çırpınır
            while (t < 2f)
            {
                t += Time.deltaTime;
                var np = nyx.transform.position + Vector3.up * 2.5f;
                nyx.transform.position = startPos + new Vector3(Mathf.Sin(t * 23f), 0, Mathf.Cos(t * 19f)) * 0.15f;
                for (int i = 0; i < chains.Count; i++)
                {
                    var off = Quaternion.Euler(0, i * 72f, 0) * Vector3.forward * 1.2f + Vector3.up * (i % 2) * 0.8f;
                    var end = Vector3.Lerp(stoneP, np + off, Mathf.Clamp01(t / 0.6f));
                    chains[i].position = (stoneP + end) / 2f;
                    chains[i].rotation = Quaternion.LookRotation(end - stoneP);
                    chains[i].localScale = new Vector3(0.12f, 0.12f, Vector3.Distance(stoneP, end));
                }
                if (Random.value < 0.08f) { AudioFX.Play("roar", 0.7f, 0.2f); CameraRig.I.Shake(0.3f, 0.3f); }
                yield return null;
            }
            // 2) Ejderha mor duman girdabına dönüşür ve zincirler boyunca taşa çekilir
            t = 0;
            AudioFX.Play("roar", 1f, 0);
            while (t < 2.6f)
            {
                t += Time.deltaTime;
                float k = t / 2.6f, e = k * k;
                if (model) model.localScale = Vector3.one * Mathf.Lerp(1f, 0.02f, e);
                nyx.transform.position = Vector3.Lerp(startPos, stoneP - Vector3.up * 1.5f, e);
                var np = nyx.transform.position + Vector3.up * 2.5f * (1f - e);
                for (int i = 0; i < chains.Count; i++)
                {
                    chains[i].position = (stoneP + np) / 2f;
                    chains[i].rotation = Quaternion.LookRotation(np - stoneP + Vector3.up * 0.001f);
                    chains[i].localScale = new Vector3(0.12f, 0.12f, Vector3.Distance(stoneP, np));
                }
                // girdap: ejderhanın etrafında dönen mor duman
                float ang = t * 720f * Mathf.Deg2Rad;
                Fx.Burst(np + new Vector3(Mathf.Cos(ang), 0.5f, Mathf.Sin(ang)) * (2f * (1f - k) + 0.3f), dark, 4, 1.5f, 0.35f, 0.6f, -0.2f, true, 0.6f);
                if (Random.value < 0.3f) Fx.Burst(Vector3.Lerp(np, stoneP, Random.value), dark, 3, 1f, 0.25f, 0.4f, 0, true);
                yield return null;
            }
            Destroy(nyx.gameObject);
            foreach (var ch in chains) Destroy(ch.gameObject);
            // 3) Taş karanlığı yutar: mor parlama, şok dalgası, sonra mavi ışığa döner
            Fx.Burst(stoneP, dark, 80, 6f, 0.4f, 1f, 0, true, 0.6f);
            Fx.Shockwave(stoneP - Vector3.up * 1.8f, moon, 16f, 1f);
            Fx.Pillar(stoneP - Vector3.up * 1.9f, dark, 25f, 1.6f, 1.2f);
            PostFX.I?.Flash(1.5f);
            CameraRig.I.Shake(0.7f, 1f);
            AudioFX.Play("slam", 1f, 0);
            yield return new WaitForSeconds(0.6f);
            Fx.Pillar(stoneP - Vector3.up * 1.9f, moon, 30f, 2f, 2.5f);
            var center = stoneP;
            Fx.Shockwave(center, KS.Hex("8fd0ff"), 14f, 1f);
            CameraRig.I.Shot(hero.unit.Pos + new Vector3(3.5f, 2.2f, -3.5f), hero.unit.Pos + new Vector3(2.6f, 1.8f, -2.6f), hero.unit.Pos + Vector3.up * 0.8f, 5f, closeUp: true);   // Aldric'in son anı yakın çekim
            hero.unit.rig.Play("cast", 2f);
            yield return new WaitForSeconds(1f);
            hero.unit.rig.Die();
            yield return Say(
                new Line("aldric", "The oath... is fulfilled. May the moon... keep shining..."),
                new Line("", "Aldric gave his life that night. But his spirit stayed bound to his oath: Aldric the Undying."));
            yield return UI.I.FadeTo(1f, 1.5f, Color.white);
            yield return UI.I.BigText("The present day...", 1.2f);
            yield return UI.I.FadeTo(1f, 0.8f, Color.black);   // beyaz parlama → karanlık: konuşma boş beyaz ekranda değil, siyah zeminde iç ses gibi
            yield return Say(
                new Line("hero", "So... what Gnawrath is really after is the dragon itself! If he breaks the seal, Nyxmaw returns!"),
                new Line("aldric", "That is why we must stop him, little knight. To his castle!"));
            yield return UI.I.FadeTo(0f, 0.6f);
            // Geçmiş sahnesi burada biter: genç Aldric öldü (yerde yatıyor), oynanacak bir adım kalmadı.
            // Eskiden burada Yemin Közü bulmacası vardı; ölü kahramanla oynatılıyor ve takılıyordu.
            yield return new WaitForSeconds(0.8f);
            Complete();
        }
    
        /// <summary>Nyxmaw'ın uçuş evresi: havalanma, yumurtalar, 5 dalga x 20 yavru (toplam 100), gökten ateş topları, iniş.</summary>
        IEnumerator FlightPhase(WyrmAI nyx)
        {
            if (nyx == null) yield break;
            var u = nyx.unit;
            nyx.enabled = false; u.invulnerable = 9999f;
            nyx.Announce("Takes Flight");
            UI.I.Toast("Nyxmaw takes to the sky! Its eggs are hatching!");
            AudioFX.Play("roar", 1f, 0);
            CameraRig.I.Shake(0.5f, 1f);
            var c = arena ?? u.Pos;
            // Havalanma: kanat çırparak yavaşça yükselir (WingSpread 1 m üstünde kendiliğinden çırpar), tavandaki ay yarığına doğru
            var from = nyx.transform.position; var sky = c + new Vector3(0, 9f, 5f);
            u.rig?.Play("cast", 4f);
            // Kanat çırparak yavaş yavaş havalanır: her aşağı vuruşta yükselir, yerden toz kalkar
            var wings = nyx.GetComponent<WingSpread>() ?? nyx.gameObject.AddComponent<WingSpread>();
            yield return wings.Fly(nyx.transform, from, sky, 3.6f, 5, false, true);
            // Yumurtalar: mağaranın kenarındaki yuvalarda bekleyenler; mağara yoksa arenaya bırakılır
            var eggs = new List<Transform>();
            foreach (var ce in CaveArena.Eggs) if (ce) eggs.Add(ce);
            if (eggs.Count == 0)
            for (int i = 0; i < 14; i++)
            {
                float ang = i * (360f / 14f) + Random.Range(-10f, 10f);
                var ep = World.Resolve(c + Quaternion.Euler(0, ang, 0) * Vector3.forward * Random.Range(3.5f, 9f), 0.5f);
                var egg = KS.Node("Yumurta", transform, ep);
                if (Props.Fit("DragonEgg", egg, ep, Random.Range(0f, 360f), 1.05f) == null)   // kullanıcının Meshy yumurtası; yoksa küre
                    KS.Part(egg, KS.Sphere, Mat.Lit(KS.Hex("2a1f33"), 0.2f, 0.7f, KS.Hex("8a3cff") * 0.4f), new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.85f, 0.6f));
                KS.Part(egg, KS.Sphere, Mat.FxAdd(new Color(0.6f, 0.25f, 1f, 0.5f), Tex.SoftDot()), new Vector3(0, 0.45f, 0), Vector3.one * 1.1f, shadows: false);
                Fx.Burst(ep + Vector3.up, new Color(0.6f, 0.3f, 1f), 10, 3f, 0.3f, 0.5f, 0, true);
                eggs.Add(egg);
                yield return new WaitForSeconds(0.08f);
            }
            // 5 dalga x 20 yavru = 100. Aynı anda en fazla ~25 yavru: önceki dalga azalınca yenisi çatlar.
            var alive = new List<EnemyAI>();
            int spawned = 0, total = 100;
            float fireT = 2.5f, waveT = 1f, flightT = 0f;
            while (spawned < total || alive.Exists(e => e != null && !e.unit.Dead))
            {
                // Üst süre: yumurta/yavru yığının arasına sıkışıp evre bitmiyordu (bölüm kilitleniyordu)
                flightT += Time.deltaTime;
                if (flightT > 75f)
                {
                    foreach (var e in alive) if (e != null && !e.unit.Dead) { Fx.Burst(e.unit.Pos + Vector3.up * 0.4f, new Color(0.55f, 0.25f, 0.9f), 8, 2f, 0.2f, 0.4f, 0.3f, true); Destroy(e.gameObject); }
                    UI.I.Toast("The hatchlings scatter into the dark!");
                    break;
                }
                alive.RemoveAll(e => e == null || e.unit.Dead);
                waveT -= Time.deltaTime; fireT -= Time.deltaTime;
                if (spawned < total && waveT <= 0 && alive.Count < 25)
                {
                    waveT = 5f;
                    int n = Mathf.Min(20, total - spawned);
                    UI.I.Toast(string.Format(Loc.T("The eggs are cracking! ({0}/{1})"), spawned + n, total));
                    AudioFX.Play("roar", 0.5f, 0.3f);
                    eggs.RemoveAll(x => x == null);
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 ep;
                        if (eggs.Count > 0)
                        {
                            var egg = eggs[Random.Range(0, eggs.Count)];
                            if (i % 5 == 0) StartCoroutine(CrackEgg(egg));
                            ep = egg.position;
                        }
                        else ep = World.ArenaCenter.HasValue ? World.ClampArena(World.ArenaCenter.Value + Random.insideUnitSphere.Flat() * 8f, 1f) : hero.unit.Pos + Random.insideUnitSphere.Flat() * 6f;   // yumurta kalmadı: sayaç yine ilerlesin
                        Fx.Burst(ep + Vector3.up * 0.5f, new Color(0.55f, 0.25f, 0.9f), 8, 3f, 0.2f, 0.5f, 0.3f, true);
                        var w = EnemyAI.SpawnCustom("Nyxmaw Hatchling", World.Resolve(ep + new Vector3(Random.Range(-0.8f, 0.8f), 0, Random.Range(-0.8f, 0.8f)), 0.3f), transform, Models.Whelp, 26f, 3.5f, 4.6f, 1.1f, 0.35f, 6, 1.0f);
                        w.transform.localScale = Vector3.one * 0.55f;   // küçük yavru
                        w.alerted = true;
                        alive.Add(w); spawned++;
                    }
                }
                // Gökten ateş topu: Aldric'in olduğu yere uyarı + patlama
                if (fireT <= 0 && hero != null && !hero.unit.Dead)
                {
                    fireT = 3.2f;
                    nyx.Announce("Fireballs");
                    var tp = hero.unit.Pos + new Vector3(Random.Range(-1.5f, 1.5f), 0, Random.Range(-1.5f, 1.5f));
                    if (Random.value < 0.5f) StartCoroutine(SkyFireball(nyx.transform.position + Vector3.down * 1f, tp));
                    else { fireT = 4.5f; nyx.Announce("Flame Breath"); StartCoroutine(SkyBreath(nyx, hero.unit.Pos)); }
                }
                // Havada süzülme
                nyx.transform.position = sky + new Vector3(Mathf.Sin(Time.time * 0.6f) * 5f, Mathf.Sin(Time.time * 1.3f) * 0.6f, 0);
                nyx.transform.rotation = Quaternion.Slerp(nyx.transform.rotation, Quaternion.LookRotation((hero.unit.Pos - nyx.transform.position).Flat()), Time.deltaTime * 2f);
                yield return null;
            }
            foreach (var e in eggs) if (e) { Fx.Burst(e.position + Vector3.up * 0.4f, new Color(0.4f, 0.3f, 0.5f), 10, 2f, 0.2f, 0.5f, 0.3f, false); Destroy(e.gameObject); }
            // İniş: öfkeli
            UI.I.Toast("Nyxmaw lands, furious!");
            var land = c + new Vector3(0, 0, 5f);
            from = nyx.transform.position;
            yield return wings.Fly(nyx.transform, from, land + Vector3.up * 1.2f, 1.8f, 3, false, false);   // çırparak alçalır
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.15f) { nyx.transform.position = Vector3.Lerp(land + Vector3.up * 1.2f, land, k); yield return null; }   // son metre: çakılır
            nyx.transform.position = land;
            if (nyx.unit.rig) { nyx.unit.rig.airY = 0; nyx.unit.rig.airBob = 0; nyx.unit.rig.airPitch = 0; }   // havada asılı kalıp vurulamaz oluyordu
            CameraRig.I.Shake(0.6f, 0.8f);
            Fx.Shockwave(land, new Color(0.6f, 0.2f, 1f), 10f, 0.7f);
            foreach (var pl in Unit.InRadius(land, 4f, Team.Player)) pl.TakeDamage(40, u);
            AudioFX.Play("slam", 1f, 0);
            u.invulnerable = 0; nyx.enabled = true;
            u.damage *= 1.2f; u.attackCooldown *= 0.8f;
        }

        /// <summary>Yumurta çatlar: sallanır, mor çatlak ışığı, kabuk parçaları; çoğu zaman tamamen kırılır.</summary>
        IEnumerator CrackEgg(Transform egg)
        {
            if (egg == null) yield break;
            var pulse = egg.GetComponent<EggPulse>(); if (pulse) pulse.enabled = false;
            var p = egg.position; var rot = egg.rotation;
            for (float k = 0; k < 0.6f && egg; k += Time.deltaTime)
            {
                egg.rotation = rot * Quaternion.Euler(Mathf.Sin(k * 45f) * 12f, 0, Mathf.Cos(k * 38f) * 12f);
                yield return null;
            }
            Fx.Burst(p + Vector3.up * 0.5f, new Color(0.65f, 0.3f, 1f), 18, 3.5f, 0.2f, 0.6f, 0.5f, true, 0.3f);
            Fx.Burst(p + Vector3.up * 0.5f, new Color(0.18f, 0.14f, 0.22f), 10, 3f, 0.25f, 0.8f, 2.5f, false, 0.2f);   // kabuk parçaları
            if (egg && Random.value < 0.6f) { CaveArena.Eggs.Remove(egg); Destroy(egg.gameObject); }
        }

        /// <summary>
        /// Yukarıdan alev nefesi: Nyxmaw havada süzülürken Aldric'in üzerinden geçen bir hat boyunca sırayla alev üfler.
        /// Önce hattın her noktası belirgin hasar alanıyla işaretlenir, sonra ağzından yere uzanan alev sütunu noktaları tek tek yakar.
        /// </summary>
        IEnumerator SkyBreath(WyrmAI nyx, Vector3 target)
        {
            var c = new Color(0.75f, 0.3f, 1f);   // Nyxmaw'ın mor alevi
            var dir = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
            var pts = new List<Vector3>();
            for (int i = -3; i <= 3; i++) pts.Add(World.Resolve(target + dir * (i * 2.2f), 0.1f));
            for (int i = 0; i < pts.Count; i++) Fx.Telegraph(pts[i], 1.7f, 1.4f + i * 0.18f, new Color(c.r, c.g, c.b, 0.85f));
            yield return new WaitForSeconds(1.4f);
            AudioFX.Play("roar", 0.6f, 0.2f);
            var beamM = Mat.FxAdd(new Color(c.r, c.g, c.b, 0.85f));
            var beam = KS.Part(transform, KS.Cylinder, beamM, Vector3.zero, Vector3.one, shadows: false, name: "AlevNefesi").transform;
            foreach (var p in pts)
            {
                if (nyx == null) break;
                var mouth = nyx.transform.position + nyx.transform.forward * 2f + Vector3.up * 1.5f;
                beam.position = (mouth + p) / 2f;
                beam.rotation = Quaternion.FromToRotation(Vector3.up, mouth - p);
                beam.localScale = new Vector3(0.6f, Vector3.Distance(mouth, p) / 2f, 0.6f);
                Fx.Burst(p + Vector3.up * 0.3f, c, 24, 4f, 0.3f, 0.6f, 1.2f, true, 0.6f);
                foreach (var pl in Unit.InRadius(p, 1.7f, Team.Player)) pl.TakeDamage(18, nyx.unit);
                yield return new WaitForSeconds(0.18f);
            }
            Destroy(beam.gameObject);
        }

        IEnumerator SkyFireball(Vector3 from, Vector3 to)
        {
            var c = new Color(1f, 0.45f, 0.15f);
            Fx.Telegraph(to, 2.2f, 1.1f, new Color(c.r, c.g, c.b, 0.7f));
            var ball = KS.Node("AtesTopu", transform, from);
            KS.Part(ball, KS.Sphere, Mat.Lit(c, 0, 0.8f, c * 3f), Vector3.zero, Vector3.one * 0.7f, shadows: false);
            for (float k = 0; k < 1f; k += Time.deltaTime / 1.1f)
            {
                ball.position = Vector3.Lerp(from, to, k);
                if (Random.value < 0.5f) Fx.Burst(ball.position, c, 3, 1f, 0.2f, 0.3f, 0f, true);
                yield return null;
            }
            Destroy(ball.gameObject);
            Fx.Burst(to + Vector3.up * 0.3f, c, 30, 4f, 0.3f, 0.6f, 1f, true, 0.4f);
            AudioFX.Play("slam", 0.6f, 0.1f);
            foreach (var pl in Unit.InRadius(to, 2.2f, Team.Player)) pl.TakeDamage(28, null);
        }
}
}
