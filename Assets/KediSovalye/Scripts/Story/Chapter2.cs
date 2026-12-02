using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Bölüm 2 — Whispering Woods Tapınağı (bulmaca ağırlıklı: rün sırası + meşale ışık bulmacası).</summary>
    public class Chapter2 : ChapterBase
    {
        public override string Title => "Chapter II";
        public override string Subtitle => "The Whispering Woods Temple";
        protected override Line[] OutroLines => new[] {
            new Line("", "With the Moonlight Blade in his paws, Purrcival heard the old knight's voice clearly for the first time."),
            new Line("aldric", "To understand what Gnawrath truly wants, you must see what I saw... three hundred years ago.") };
        public override string Music => "temple";
        public override string Ambience => "night";
        public override string Sky => "dusk";
        public override string Footsteps => "step_rock";

        List<Vector2[]> paths;
        readonly List<RunePlate> plates = new List<RunePlate>();
        readonly List<Brazier> braziers = new List<Brazier>();
        Gate gate1, gate2;
        int runeProgress;
        bool runesSolved, firesSolved, tabletRead;
        Interactable altarUse;
        bool swordTaken;
        Transform altarSword;

        static readonly string[] RuneNames = { "Moon", "Star", "Wind", "Sun" };
        static readonly Color[] RuneColors = { KS.Hex("bfe0ff"), KS.Hex("c79bff"), KS.Hex("8dffb0"), KS.Hex("ffd36b") };

        public override void Build()
        {
            Props.Season = "fall";
            size = 76;
            heroSpawn = new Vector3(0, 0, -32);
            var th = LevelBuilder.Forest;
            LevelBuilder.ApplyTheme(th);
            paths = new List<Vector2[]>
            {
                new[] { new Vector2(0, -38), new Vector2(0, -22), new Vector2(0, -2), new Vector2(0, 20), new Vector2(0, 38) },
                new[] { new Vector2(0, 8), new Vector2(-14, 9), new Vector2(-26, 12) },
            };
            LevelBuilder.Ground(transform, th, size, paths, 1.8f, 23);
            LevelBuilder.TreeBorder(transform, size, rng, true, 1.2f, new List<Vector2> { new Vector2(0, -36), new Vector2(0, 36) });

            var stoneM = Mat.Lit(Color.white, 0, 0.2f, default, Tex.Stone(31, KS.Hex("6f7268"), KS.Hex("9da093"), 5), new Vector2(4, 1));
            // Bölge 1 → 2 arası yıkık tapınak duvarı ve kapı
            gate1 = Gate.Spawn(transform, new Vector3(0, 0, -2), 3.4f, RuneColors[0]);
            Props.Wall(transform, new Vector3(-37, 0, -2), new Vector3(-3.3f, 0, -2), 2.2f, stoneM);
            Props.Wall(transform, new Vector3(3.3f, 0, -2), new Vector3(37, 0, -2), 2.2f, stoneM);
            // Bölge 2 → 3
            gate2 = Gate.Spawn(transform, new Vector3(0, 0, 20), 3.4f, new Color(1f, 0.55f, 0.2f));
            Props.Wall(transform, new Vector3(-37, 0, 20), new Vector3(-3.3f, 0, 20), 2.6f, stoneM);
            Props.Wall(transform, new Vector3(3.3f, 0, 20), new Vector3(37, 0, 20), 2.6f, stoneM);

            // Rün meydanı
            altar = RiddleAltar.Build(transform, new Vector3(-3.6f, 0, -20.5f), 180f);   // bilmece sunağı (simgeler sırayla yükselir)
            Props.CatStatue(transform, new Vector3(-9, 0, -12), 90, 1.6f);
            Props.CatStatue(transform, new Vector3(9, 0, -12), -90, 1.6f);
            var platePos = new[] { new Vector3(4.5f, 0, -15.5f), new Vector3(4.5f, 0, -8.5f), new Vector3(-4.5f, 0, -15.5f), new Vector3(-4.5f, 0, -8.5f) };
            // Konumlar sırayı ele vermesin: Ay sağ-alt, Yıldız sağ-üst, Rüzgâr sol-alt, Güneş sol-üst
            for (int i = 0; i < 4; i++)
            {
                var p = RunePlate.Spawn(transform, platePos[i], i, RuneNames[i], RuneColors[i]);
                p.onStep = OnPlate;
                plates.Add(p);
            }
            foreach (var p in new[] { new Vector3(-7, 0, -18), new Vector3(7, 0, -18), new Vector3(-7, 0, -6), new Vector3(7, 0, -6) })
                Props.Pillar(transform, p, rng, 3.5f, rng.Next() < 0.4f);

            // Meşale bulmacası (kullanıcı, 2.12 gece: "mantıklı durmuyor, oyuncu anlasın"): ortadaki sönmeyen Ay Alevi'ni
            // al, sönük dört meşaleye tek tek taşı. Her yanan meşale kapıdaki mühre ışık huzmesi gönderir (mühür 4 parça dolar).
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = Brazier.Spawn(transform, new Vector3(-6 + i * 4, 0, 14));
                b.SetLit(false, false);
                braziers.Add(b);
                Interactable.Add(b.gameObject, "Light with the Moon Flame", 2f, () => LightFire(idx));
                b.GetComponent<Interactable>().available = false;
            }
            // Sönmeyen Ay Alevi: kaide üstünde mavi alev (dokununca alev kedinin eline geçer)
            moonFlame = KS.Node("AyAlevi", transform, MoonFlamePos);
            if (Props.Fit("MoonPedestal", moonFlame, MoonFlamePos, 0, 1.2f) == null)
                KS.Part(moonFlame, KS.Cylinder, Mat.Lit(KS.Hex("8a8f99"), 0, 0.3f), new Vector3(0, 0.55f, 0), new Vector3(0.7f, 0.55f, 0.7f));
            Fx.Loop(moonFlame, new Vector3(0, 1.35f, 0), MoonBlue, 40, 1.1f, 0.4f, 0.8f, -0.6f, 0.22f, true);
            var mfl = new GameObject("ayAleviIsigi").AddComponent<Light>(); mfl.transform.SetParent(moonFlame, false); mfl.transform.localPosition = Vector3.up * 1.8f;
            mfl.type = LightType.Point; mfl.color = MoonBlue; mfl.range = 7f; mfl.intensity = 2.2f; mfl.shadows = LightShadows.None;
            World.Add(MoonFlamePos, 0.6f);
            flameUse = Interactable.Add(moonFlame.gameObject, "Take the Moon Flame", 2.2f, TakeFlame);
            flameUse.available = false;
            // Kapıdaki mühür: 4 sönük ay parçası (her meşaleyle biri yanar)
            for (int i = 0; i < 4; i++)
            {
                var m = Mat.LitUnique(KS.Hex("2a2f3a"), 0.2f, 0.5f);
                sealParts.Add(m);
                KS.Part(transform, KS.Sphere, m, new Vector3(-1.5f + i, 4.2f, 19.6f), Vector3.one * 0.45f, shadows: false);
            }

            // Sunak ve Moonlight Blade
            Props.Altar(transform, new Vector3(0, 0, 29));
            altarSword = KS.Node("sunakKilici", transform, new Vector3(0, 1.6f, 29));
            Models.BuildSword(altarSword, Items.Get("ayisigi"), 1.1f);
            altarSword.gameObject.AddComponent<FloatSpin>();
            Fx.Loop(transform, new Vector3(0, 1.5f, 29), KS.Hex("8fd0ff"), 14, 0.6f, 0.25f, 1.5f, -0.4f, 0.5f, true);
            bool owned = SaveSystem.Data.swords.Contains("ayisigi");
            altarUse = Interactable.Add(altarSword.gameObject, "Take the Sword", 2.6f, TakeSword);
            altarUse.available = false;
            if (owned) { swordTaken = true; altarSword.gameObject.SetActive(false); }
            foreach (var p in new[] { new Vector3(-5, 0, 26), new Vector3(5, 0, 26), new Vector3(-5, 0, 33), new Vector3(5, 0, 33) })
                Props.Pillar(transform, p, rng, 4.5f, false);

            // Gizli sandık: batıdaki yıkıntıların arkasında
            Chest.Spawn(transform, "c2_dragon", new Vector3(-31, 0, 15), 90, "ejder", 40, 1, true);
            Props.Pillar(transform, new Vector3(-28, 0, 12.5f), rng, 2f, true);
            Props.Pillar(transform, new Vector3(-28.5f, 0, 17), rng, 3f, true);
            Props.Wall(transform, new Vector3(-26.5f, 0, 11), new Vector3(-26.5f, 0, 18), 1.4f, stoneM);

            for (int i = 0; i < 40; i++)
            {
                var p = new Vector3(rng.Range(-33, 33), 0, rng.Range(-33, 33));
                if (LevelBuilder.NearPath(p, paths, 4.5f) || World.Blocked(p, 1.6f)) continue;
                if (Mathf.Abs(p.x) < 11 && p.z > -20 && p.z < -4) continue; // meydanı boş bırak
                if (Mathf.Abs(p.x) < 9 && p.z > 10 && p.z < 17) continue;   // meşaleler
                if (rng.Next() < 0.7f) Props.Tree(transform, p, rng, true);
                else Props.Pillar(transform, p, rng, rng.Range(1.5f, 3f), true);
            }
            LevelBuilder.Scatter(transform, th, size, rng, 380, paths, 2f);
            LevelBuilder.Ambient(transform, new Color(0.55f, 1f, 0.8f, 0.6f), size);
            LevelBuilder.Backdrop(transform, "Temple", 62f, 40f);
        }

        public override IEnumerator Run()
        {
            yield return Say(
                new Line("", "The Whispering Woods. A silence centuries old hangs between the trees."),
                new Line("hero", "The rat tracks lead into the temple... but the door is shut."),
                new Line("aldric", "...Little knight. You came far."),
                new Line("hero", "Aldric! You followed me from Pawhaven?"),
                new Line("aldric", "The seal on your sword binds my spirit to you now. And this temple... is where I swore my oath, three hundred years ago."),
                new Line("aldric", "These doors open to wisdom, not brute force. The old moon altar holds the answer. Read it.")
            );

            // Tablet
            var tabletGo = new GameObject("tabletEtkilesim");
            tabletGo.transform.SetParent(transform, false);
            tabletGo.transform.position = new Vector3(-3.6f, 0, -22.6f);   // tabletin önü (kameraya bakan yüz)
            Interactable.Add(tabletGo, "Read the Altar", 2.4f, () => StartCoroutine(ReadTablet()));
            Objective("Read the moon altar");
            var tb = Beacon(tabletGo.transform.position);
            guideTarget = tabletGo.transform.position;
            while (!tabletRead) yield return null;
            if (tb) Destroy(tb);

            Objective("Step on the rune plates in the right order (0/4)");
            guideTarget = NextPlate();   // ok sıradaki doğru plakayı gösterir
            while (!runesSolved) yield return null;
            guideTarget = null;
            yield return new WaitForSeconds(0.4f);
            gate1.Open();
            UI.I.Toast("The door is open!");
            yield return new WaitForSeconds(1.2f);

            // King Gnawrath yine kaçıyor
            GameManager.I.Cutscene(true);
            var king = FleeingKing.Spawn(transform, new Vector3(1, 0, 8), 180);
            yield return Say(new Line("king", "You solved my puzzles? What a clever kitty! But I'm already gone... hehehe!"),
                             new Line("hero", "You won't escape this time!"));
            GameManager.I.Cutscene(true);
            yield return king.Escape(new[] { new Vector3(-2, 0, 14), new Vector3(0, 0, 19) }, 9f, "Welcome to the ambush!");
            GameManager.I.Cutscene(false);

            // Pusu
            var amb = Group((Models.RatKind.Asker, new Vector3(-3, 0, 6)), (Models.RatKind.Asker, new Vector3(3, 0, 7)), (Models.RatKind.Sapanci, new Vector3(0, 0, 10)));
            foreach (var e in amb) e.alerted = true;
            yield return Say(new Line("rat", "Eeek! The knight is here! Warn the king!"), new Line("hero", "You'll have to deal with me first!"));
            yield return Fight(amb, "Fight off the ambush");

            yield return Say(
                new Line("aldric", "The second door answers only to the Moon Flame, the blue fire that never dies."),
                new Line("aldric", "Take it from the pedestal and carry it to each of the four torches. Every torch you light wakes a piece of the moon seal on the gate."));
            foreach (var b in braziers) b.GetComponent<Interactable>().available = true;
            flameUse.available = true;
            Objective("Carry the Moon Flame to the torches (0/4)");
            while (!firesSolved)
            {
                // Ok: el boşsa Ay Alevi'ne, alev eldeyse en yakın sönük meşaleye
                if (carrying) { Brazier best = null; float bd = 1e9f; foreach (var b in braziers) if (!b.lit) { float d = KS.FlatDist(hero.unit.Pos, b.transform.position); if (d < bd) { bd = d; best = b; } } guideTarget = best != null ? best.transform.position : (Vector3?)null; }
                else guideTarget = MoonFlamePos;
                yield return null;
            }
            guideTarget = null;
            flameUse.available = false;
            foreach (var b in braziers) b.GetComponent<Interactable>().available = false;
            yield return new WaitForSeconds(0.5f);

            // ---- BOSS: Bozulmuş Muhafız (kullanıcı, 2.12 gece): kapı açılmadan önce Muhafız kapının önünde yerden yükselir,
            // geçişe izin vermez; yere vurur, zemin sarsılıp çatlar ve çöker. Kahraman ile Muhafız aşağıdaki avluya (arena) düşer,
            // kahraman sersem başlar.
            GameManager.I.Cutscene(true);
            var gatePos = new Vector3(0, 0, 17.5f);
            var hp = hero.unit.Pos;
            hero.unit.FaceInstant(gatePos - hp);
            var toGate = (gatePos - hp).Flat().normalized; var side = Vector3.Cross(Vector3.up, toGate);
            CameraRig.I.Shot(hp - toGate * 5f + side * 2f + Vector3.up * 3f, hp - toGate * 3.5f + side * 1.6f + Vector3.up * 2.6f, gatePos + Vector3.up * 3f, 7f);
            yield return new WaitForSeconds(0.8f);
            var guard = GuardianAI.SpawnGuardian(gatePos, transform);
            guard.unit.FaceInstant(hp - gatePos);
            float gh = guard.unit.hpBarHeight + 0.5f;
            if (guard.unit.rig) guard.unit.rig.airY = -gh;
            var crackC = new Color(0.65f, 0.3f, 1f);
            for (int i = 0; i < 10; i++) { var d = Quaternion.Euler(0, i * 36f, 0) * Vector3.forward; Fx.Telegraph(gatePos + d * 2.2f, 1.2f, 2.6f, new Color(crackC.r, crackC.g, crackC.b, 0.5f)); }
            Fx.Shockwave(gatePos, crackC, 7f, 0.8f);
            AudioFX.Play("slam", 0.8f, 0);
            yield return new WaitForSeconds(0.6f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 2.6f)
            {
                if (guard.unit.rig) guard.unit.rig.airY = Mathf.Lerp(-gh, 0f, Mathf.SmoothStep(0, 1, k));
                CameraRig.I.Shake(0.12f, 0.15f);
                if (Random.value < 0.25f) Fx.Burst(gatePos + new Vector3(Random.Range(-2f, 2f), 0.2f, Random.Range(-2f, 2f)), new Color(0.55f, 0.5f, 0.6f, 0.7f), 6, 3f, 0.4f, 0.8f, -0.1f, false, 1f);
                yield return null;
            }
            if (guard.unit.rig) guard.unit.rig.airY = 0f;
            Story.Entrance(guard.unit, new Color(0.6f, 0.2f, 1f));   // gözleri mor yanar
            yield return new WaitForSeconds(0.6f);
            yield return Say(
                new Line("guardian", "Who dares... walk into the Moon Temple... with a blade drawn?"),
                new Line("hero", "A stone cat... but its eyes burn purple."),
                new Line("aldric", "Beware! Gnawrath has awakened the temple guardian with dark magic!"),
                new Line("guardian", "None... shall pass... this gate. The temple will swallow you!"));
            // Yere vuruş: zemin sarsılır, mor çatlaklar kahramana doğru yayılır, yer çöker
            guard.unit.rig?.Play("slam", 1.4f);
            AudioFX.Play("roar", 0.9f, 0);
            yield return new WaitForSeconds(0.55f);
            AudioFX.Play("slam", 1f, 0);
            Fx.Shockwave(gatePos, crackC, 10f, 0.9f);
            PostFX.I?.Flash(0.25f);
            var crackMat = Mat.Lit(KS.Hex("1a0f24"), 0, 0.4f, crackC * 2.2f);
            var cracks = new List<Transform>();
            for (float k = 0; k < 1f; k += Time.deltaTime / 1.6f)
            {
                CameraRig.I.Shake(0.25f, 0.12f);
                if (Random.value < 0.5f)
                {
                    // Çatlak parçaları Muhafız'dan kahramana ve yanlara doğru büyür
                    var a = Random.Range(-35f, 35f);
                    var dir = Quaternion.Euler(0, a, 0) * (-toGate);
                    var from = gatePos + dir * Random.Range(1.5f, 2f + 9f * k);
                    float len = Random.Range(0.8f, 2.2f);
                    cracks.Add(KS.Part(transform, KS.Cube, crackMat, from + Vector3.up * 0.03f, new Vector3(Random.Range(0.08f, 0.18f), 0.03f, len), new Vector3(0, Quaternion.LookRotation(dir).eulerAngles.y + Random.Range(-25f, 25f), 0), shadows: false).transform);
                    if (Random.value < 0.4f) Fx.Burst(from + Vector3.up * 0.2f, new Color(0.55f, 0.5f, 0.6f, 0.8f), 8, 3f, 0.4f, 0.9f, -0.2f, false, 1f);
                }
                yield return null;
            }
            yield return Say(new Line("hero", "The floor... it's giving way!"));
            // Çöküş: kahraman ve Muhafız aşağıdaki avluya düşer (kararma düşüşün kendisi)
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.5f)
            {
                hero.unit.rig.airY = -2.5f * k * k;
                if (guard.unit.rig) guard.unit.rig.airY = -3f * k * k;
                CameraRig.I.Shake(0.35f, 0.1f);
                yield return null;
            }
            yield return UI.I.FadeTo(1f, 0.35f, Color.black);
            hero.unit.rig.airY = 0f;
            foreach (var c in cracks) if (c) Destroy(c.gameObject);
            // Düştükleri yer: tapınağın altında gizli kalmış Göksel Ejder Mabedi (kullanıcının Meshy modeli); yoksa eski tapınak avlusu
            bool sanctum = Resources.Load<GameObject>("Props/DragonSanctum") != null;
            // Kullanıcı (2.12 gece): WoW raid boss alanı gibi geniş → platform yarıçapı ~21 m (ölçek 34 x ArenaGrow 1.3), halka kenara kadar
            if (sanctum) yield return EnterArena("DragonSanctum", "Temple", new Color(0.55f, 0.7f, 1f), 34f, 16f, true);
            else yield return EnterArena("TempleArena", "Temple", new Color(0.6f, 0.75f, 1f), 30f, 10f, true);   // Tripo ay tapınağı (~29 m)
            var standPos = AP(new Vector3(0, 0, 3.5f), new Vector3(0, 0, 20));
            guard.transform.position = standPos;
            guard.unit.FaceInstant(hero.unit.Pos - standPos);
            if (guard.unit.rig) guard.unit.rig.airY = 6f;   // havadan iner
            hero.unit.rig?.Play("hit", 1.2f);
            CameraRig.I.Shot(hero.unit.Pos - Vector3.forward * 6f + Vector3.right * 3f + Vector3.up * 4f, hero.unit.Pos - Vector3.forward * 5f + Vector3.right * 2.5f + Vector3.up * 3.6f, standPos + Vector3.up * 2.5f, 4f);
            Fx.Burst(hero.unit.Pos + Vector3.up * 0.3f, new Color(0.6f, 0.55f, 0.65f, 0.8f), 30, 4f, 0.5f, 1f, -0.2f, false, 1f);
            yield return UI.I.FadeTo(0f, 0.5f, Color.black);
            yield return new WaitForSeconds(0.4f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.45f)
            {
                if (guard.unit.rig) guard.unit.rig.airY = Mathf.Lerp(6f, 0f, k * k);
                yield return null;
            }
            if (guard.unit.rig) guard.unit.rig.airY = 0f;
            AudioFX.Play("slam", 1f, 0);
            Fx.Shockwave(standPos, crackC, 8f, 0.7f);
            Fx.Burst(standPos + Vector3.up * 0.4f, new Color(0.55f, 0.5f, 0.6f, 0.8f), 50, 6f, 0.5f, 1f, -0.1f, false, 1.4f);
            CameraRig.I.Shake(0.5f, 0.4f);
            yield return new WaitForSeconds(0.6f);
            if (sanctum)
                yield return Say(
                    new Line("hero", "Where... are we? Dragons of stone, holding the moon in their claws..."),
                    new Line("aldric", "The Celestial Sanctum, hidden beneath the temple. Once the moon dragons guarded the Moonstone here..."),
                    new Line("aldric", "...before Nyxmaw fell into darkness. Gnawrath's curse has reached even this sacred place."),
                    new Line("aldric", "Get up, Purrcival! Stay out of the purple circles, and strike when it tires!"));
            else yield return Say(new Line("aldric", "Get up, Purrcival! Stay out of the purple circles, and strike when it tires!"));
            CameraRig.I.EndOrbit();
            CameraRig.I.SnapTo(hero.transform.position);
            GameManager.I.Cutscene(false);
            hero.unit.Stun(2.5f);   // düşüşten sersem: dövüş kahraman sendelerken başlar
            yield return Story.BossFight(guard, "Defeat the Corrupted Guardian");
            gate2.Open();   // avludan çıkınca kapı açık: yol sunağa
            yield return LeaveArena(new Vector3(0, 0, 21));

            if (!swordTaken)
            {
                altarUse.available = true;
                Objective("Reach the sword on the altar");
                guideTarget = altarSword.position;
                var sb = Beacon(altarSword.position);
                while (!swordTaken) yield return null;
                guideTarget = null;
                if (sb) Destroy(sb);
                yield return Say(
                    new Line("aldric", "The Moonlight Blade... I carried it in my youth. Now it is yours."),
                    new Line("hero", "Thank you for this honour, Sir Aldric."),
                    new Line("aldric", "Save your thanks for later. Gnawrath is trying to awaken the Moonstone's power in his castle."),
                    new Line("aldric", "If he succeeds, the moon goes dark forever. His castle lies north of the temple. Hurry!")
                );
                UI.I.Toast("Equip your new sword from the Bag (top left)!");
            }
            // ---- Ödül: Aldric'in Mührü ve geçmişe yolculuk
            yield return Say(
                new Line("aldric", "The seal upon the altar... the seal of my oath. Take it, Purrcival."),
                new Line("aldric", "Now you can call on me. But first, there is something you must know..."));
            hero.GainRelic(Relics.OathSigil);
            while (GameManager.Paused) yield return null;
            yield return Say(
                new Line("aldric", "It is not the Moonstone Gnawrath truly seeks. It is what lies sealed within it..."),
                new Line("aldric", "Hold the seal and close your eyes. Let me show you what happened 300 years ago."));
            // (Kullanıcı, 2.12 gece: mühür/kristal yerleştirme adımı kaldırıldı; geçmişe yolculuk doğrudan)
            PostFX.I?.Flash(0.4f);
            Fx.Pillar(hero.unit.Pos, KS.Hex("8fd0ff"), 12f, 1.6f, 1.2f);
            yield return Say(new Line("hero", "A doorway of light... into the past. Lead the way, Sir Aldric."));
            yield return BossTeaser(p => ShadewingAI.SpawnShadewing(p, transform), 11f, new Color(0.5f, 0.2f, 0.9f), "roar",
                new Line("", "A shadow sweeps across the moon... wings of darkness, screeching through the centuries."),
                new Line("aldric", "Shadewing... Nyxmaw's sentinel. I faced it once before. You will see."));
            Complete();
        }

        public override void DevSkipPuzzle()
        {
            if (!tabletRead) { tabletRead = true; return; }
            if (!runesSolved) { runesSolved = true; return; }
            if (!firesSolved) { foreach (var b in braziers) b.SetLit(true, true); firesSolved = true; }
        }

        RiddleAltar altar;

        IEnumerator ReadTablet()
        {
            if (altar != null)
            {
                GameManager.I.Cutscene(true);
                var ap = altar.transform.position;
                CameraRig.I.Shot(ap + new Vector3(2.2f, 2.4f, -4.6f), ap + new Vector3(1.4f, 2.6f, -3.8f), ap + Vector3.up * 2.1f, 5f, closeUp: true);
                yield return altar.Reveal();
                CameraRig.I.EndOrbit();
                GameManager.I.Cutscene(false);
            }
            yield return Say(
                new Line("", "The rune ring flares, and four glowing symbols rise from the altar. Ancient words are carved beneath them:"),
                new Line("", "\"First the MOON climbs the sky of night,\""),
                new Line("", "\"Then the STARS awaken in her light,\""),
                new Line("", "\"The WIND then whispers as dawn draws near,\""),
                new Line("", "\"And the SUN is born as the dark grows clear.\""),
                new Line("hero", "Four plates in the square... each bears a symbol. I need to step on them in order.")
            );
            tabletRead = true;
        }

        Vector3? NextPlate()
        {
            foreach (var q in plates) if (q.index == runeProgress) return q.transform.position;
            return null;
        }

        void OnPlate(RunePlate p)
        {
            if (runesSolved || !tabletRead) return;
            if (p.lit) return;
            if (p.index == runeProgress)
            {
                p.SetLit(true);
                runeProgress++;
                guideTarget = runeProgress < 4 ? NextPlate() : (Vector3?)null;
                AudioFX.Play("correct", 0.7f, 0);
                UI.I.SetObjective($"Step on the rune plates in the right order ({runeProgress}/4)");
                if (runeProgress >= 4) { runesSolved = true; AudioFX.Play("levelup", 0.7f, 0); }
            }
            else
            {
                AudioFX.Play("wrong", 0.6f, 0);
                UI.I.Toast("Wrong order! The runes went dark. Remember the altar.");
                foreach (var q in plates) if (q.lit) q.SetLit(false);
                runeProgress = 0;
                guideTarget = NextPlate();
                UI.I.SetObjective("Step on the rune plates in the right order (0/4)");
                CameraRig.I.Shake(0.08f, 0.2f);
            }
        }

        int fireTouches; bool fireHint;

        /// <summary>Bu durumdan çözüme götüren ilk dokunuş (4 ateş: 16 olasılık denenir). Yoksa -1.</summary>
        int FireHint()
        {
            for (int m = 1; m < 16; m++)
            {
                var st = new bool[4]; for (int i = 0; i < 4; i++) st[i] = braziers[i].lit;
                for (int i = 0; i < 4; i++) if ((m & (1 << i)) != 0) for (int k = i - 1; k <= i + 1; k++) if (k >= 0 && k < 4) st[k] = !st[k];
                if (st[0] && st[1] && st[2] && st[3]) { for (int i = 0; i < 4; i++) if ((m & (1 << i)) != 0) return i; }
            }
            return -1;
        }

        /// <summary>Dokunulan ateşten yanındaki ateşlere kıvılcım sıçrar (neden-sonuç görünsün).</summary>
        IEnumerator FireJump(Vector3 from, Vector3 to)
        {
            var c = new Color(1f, 0.6f, 0.2f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.35f)
            {
                var p = Vector3.Lerp(from, to, k) + Vector3.up * (1.5f + Mathf.Sin(k * Mathf.PI) * 1.4f);
                Fx.Burst(p, c, 3, 0.6f, 0.18f, 0.3f, 0f, true);
                yield return null;
            }
        }

        static readonly Vector3 MoonFlamePos = new Vector3(0, 0, 9.5f);
        static readonly Color MoonBlue = new Color(0.45f, 0.75f, 1f);
        Transform moonFlame; Interactable flameUse; bool carrying; ParticleSystem carried; Light carriedL;
        readonly List<Material> sealParts = new List<Material>();

        void TakeFlame()
        {
            if (carrying || firesSolved) return;
            carrying = true;
            carried = Fx.Loop(hero.transform, new Vector3(0.35f, 1.15f, 0.45f), MoonBlue, 30, 0.7f, 0.18f, 0.6f, -0.5f, 0.08f, true);
            carriedL = new GameObject("tasinanAlev").AddComponent<Light>(); carriedL.transform.SetParent(hero.transform, false); carriedL.transform.localPosition = new Vector3(0.35f, 1.3f, 0.45f);
            carriedL.type = LightType.Point; carriedL.color = MoonBlue; carriedL.range = 4f; carriedL.intensity = 1.6f; carriedL.shadows = LightShadows.None;
            Fx.Burst(MoonFlamePos + Vector3.up * 1.3f, MoonBlue, 20, 2.5f, 0.2f, 0.6f, -0.3f, true);
            AudioFX.Play("magic", 0.5f);
            UI.I.Toast(Loc.T("You carry the Moon Flame. Bring it to a cold torch."));
        }

        void LightFire(int i)
        {
            if (firesSolved || braziers[i].lit) return;
            if (!carrying) { UI.I.Toast(Loc.T("The torch needs the Moon Flame. Take it from the blue fire.")); AudioFX.Play("wrong", 0.4f); return; }
            carrying = false;
            if (carried) { carried.Stop(); Destroy(carried.gameObject, 1.5f); }
            if (carriedL) Destroy(carriedL.gameObject);
            braziers[i].SetLit(true);
            StartCoroutine(SealBeam(braziers[i].transform.position + Vector3.up * 1.8f));
            int litCount = 0; foreach (var b in braziers) if (b.lit) litCount++;
            if (litCount - 1 < sealParts.Count) Mat.SetEmission(sealParts[litCount - 1], MoonBlue * 2.5f);
            UI.I.SetObjective(string.Format(Loc.T("Carry the Moon Flame to the torches ({0}/4)"), litCount));
            AudioFX.Play("magic", 0.6f);
            if (litCount >= 4) { firesSolved = true; AudioFX.Play("levelup", 0.7f, 0); }
        }

        /// <summary>Yanan meşaleden kapıdaki mühre giden ışık huzmesi (neden-sonuç görünsün).</summary>
        IEnumerator SealBeam(Vector3 from)
        {
            var to = new Vector3(0, 4.2f, 19.6f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.6f)
            {
                Fx.Burst(Vector3.Lerp(from, to, k), MoonBlue, 3, 0.4f, 0.15f, 0.4f, 0f, true);
                yield return null;
            }
            Fx.Burst(to, MoonBlue, 20, 2f, 0.2f, 0.6f, 0f, true);
        }

        void ToggleFire(int i)
        {
            if (firesSolved) return;
            for (int k = i - 1; k <= i + 1; k++)
                if (k >= 0 && k < braziers.Count)
                {
                    braziers[k].SetLit(!braziers[k].lit);
                    if (k != i) StartCoroutine(FireJump(braziers[i].transform.position, braziers[k].transform.position));
                }
            fireTouches++;
            // 5 denemeden sonra Aldric ipucu verir; ok sıradaki doğru ateşi gösterir
            if (!fireHint && fireTouches >= 5) { fireHint = true; UI.I.Toast("Aldric: Let me help. Follow the arrow, it shows which fire to touch next."); }
            AudioFX.Play("magic", 0.4f);
            bool all = true;
            foreach (var b in braziers) all &= b.lit;
            int litCount = 0;
            foreach (var b in braziers) if (b.lit) litCount++;
            UI.I.SetObjective($"Light all four torches ({litCount}/4)");
            if (all) { firesSolved = true; AudioFX.Play("levelup", 0.7f, 0); }
            else if (fireHint) { int h = FireHint(); guideTarget = h >= 0 ? braziers[h].transform.position : (Vector3?)new Vector3(0, 0, 11); }
        }

        void TakeSword()
        {
            if (swordTaken) return;
            swordTaken = true;
            altarUse.available = false;
            var d = SaveSystem.Data;
            if (!d.swords.Contains("ayisigi")) d.swords.Add("ayisigi");
            SaveSystem.Save();
            Fx.Pillar(altarSword.position, KS.Hex("8fd0ff"), 10, 1.2f, 1.5f);
            altarSword.gameObject.SetActive(false);
            UI.I.ShowLoot("ayisigi", 0, 0, true);
        }
    }

    public class FloatSpin : MonoBehaviour
    {
        Vector3 basePos;
        void Start() { basePos = transform.localPosition; }
        void Update()
        {
            transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * 1.6f) * 0.12f;
            transform.Rotate(0, 50 * Time.deltaTime, 0, Space.World);
        }
    }
}
