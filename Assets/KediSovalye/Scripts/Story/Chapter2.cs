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

            // Meşale bulmacası (4 meşale; her biri komşularını da değiştirir)
            bool[] start = { false, true, false, false };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = Brazier.Spawn(transform, new Vector3(-6 + i * 4, 0, 14));
                b.SetLit(start[i], false);
                braziers.Add(b);
                Interactable.Add(b.gameObject, "Touch the Fire", 2f, () => ToggleFire(idx));
                // Yerde komşu ateşleri birbirine bağlayan oyma çizgi (hangi ateşlerin bağlı olduğu görünsün)
                if (i < 3) KS.Part(transform, KS.Cube, Mat.Lit(KS.Hex("ffb35a"), 0, 0.4f, KS.Hex("ff8a2a") * 0.6f), new Vector3(-4 + i * 4, 0.03f, 14), new Vector3(3.2f, 0.03f, 0.12f), shadows: false);
                b.GetComponent<Interactable>().available = false;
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
                new Line("aldric", "The second door opens only when all four sacred fires burn at once."),
                new Line("aldric", "But these fires are linked. Touch one, and it changes together with the fires right beside it."),
                new Line("aldric", "A burning fire goes out, a cold one catches flame. Watch the sparks jump, and think before you touch.")
            );
            foreach (var b in braziers) b.GetComponent<Interactable>().available = true;
            Objective("Light all four torches");
            guideTarget = new Vector3(0, 0, 11);
            while (!firesSolved) yield return null;
            guideTarget = null;
            foreach (var b in braziers) b.GetComponent<Interactable>().available = false;
            yield return new WaitForSeconds(0.5f);
            gate2.Open();
            yield return new WaitForSeconds(1.2f);

            // ---- BOSS: Bozulmuş Muhafız (Gnawrath'ın büyüsüyle canlanan taş kedi)
            Objective("Approach the altar");
            yield return WaitReach(new Vector3(0, 0, 23), 3f, false);
            yield return EnterArena("TempleArena", "Temple", new Color(0.6f, 0.75f, 1f), 30f, 10f, walkIn: new[] {
                new Line("hero", "The inner courtyard... the moonlight here feels wrong."),
                new Line("hero", "Gnawrath's magic has touched this place. Something old is waking.") });   // Tripo ay tapınağı (~29 m)   // koddan Ay Tapınağı avlusu
            // Muhafız avlunun kuzey kapısında belirir. Kamera kedinin omzunun arkasından Muhafız'a bakar (önden görünür),
            // yavaşça yaklaşır; nesneler gizlenmez.
            var gatePos = AP(new Vector3(0, 0, 9.5f), new Vector3(0, 0, 27));
            GameManager.I.Cutscene(true);
            var hp = hero.unit.Pos;
            hero.unit.FaceInstant(gatePos - hp);
            var toGate = (gatePos - hp).Flat().normalized; var side = Vector3.Cross(Vector3.up, toGate);
            // Kapının arkasında kalmasın: Muhafız kapıda belirir, sonra ağır adımlarla avlunun içine yürür
            var standPos = AP(new Vector3(0, 0, 3.5f), new Vector3(0, 0, 20));
            var look = standPos + Vector3.up * 2.6f;
            CameraRig.I.Shot(hp - toGate * 4.2f + side * 1.5f + Vector3.up * 2.4f, hp - toGate * 2.6f + side * 1.2f + Vector3.up * 2.0f, look, 7f, closeUp: true);
            yield return new WaitForSeconds(1.0f);
            var guard = GuardianAI.SpawnGuardian(gatePos, transform);
            guard.unit.FaceInstant(hp - gatePos);
            // Taş heykel yerin altından yükselir: önce zemin mor çatlar, toz ve sarsıntı, sonra gövde yavaşça çıkar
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
            yield return new WaitForSeconds(0.8f);
            for (float k = 0; k < 1f; k += Time.deltaTime / 2.4f)
            {
                guard.transform.position = Vector3.Lerp(gatePos, standPos, k);
                if (guard.unit.rig) guard.unit.rig.speed01 = 0.55f;
                if (Random.value < 0.04f) CameraRig.I.Shake(0.15f, 0.2f);   // ağır taş adımlar
                yield return null;
            }
            if (guard.unit.rig) guard.unit.rig.speed01 = 0f;
            AudioFX.Play("slam", 0.6f, 0);
            yield return new WaitForSeconds(0.5f);
            gatePos = standPos;   // karşı çekim artık avludaki Muhafız'ın arkasından
            yield return Say(
                new Line("guardian", "Who dares... walk into the Moon Temple... with a blade drawn?"),
                new Line("hero", "A stone cat... but its eyes burn purple."),
                new Line("aldric", "Beware! Gnawrath has awakened the temple guardian with dark magic!"),
                new Line("guardian", "The seal... must not... be touched. Leave, or be crushed!"),
                new Line("aldric", "Stay out of the purple circles on the ground. And strike when it tires!"));
            // Karşı çekim: Muhafız'ın arkasından kediye, kısa bir an
            CameraRig.I.Shot(gatePos + toGate * 3.5f - side * 2f + Vector3.up * 4.5f, gatePos + toGate * 4.5f - side * 1.5f + Vector3.up * 4f, hp + Vector3.up * 1f, 1.6f);
            yield return Say(new Line("hero", "Then I'll wake you up properly, stone head!"));
            CameraRig.I.EndOrbit();
            CameraRig.I.SnapTo(hero.transform.position);
            GameManager.I.Cutscene(false);
            yield return Story.BossFight(guard, "Defeat the Corrupted Guardian");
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
            yield return PlaceItemExit(new Vector3(0, 0, 16), ExitStyle.Portal, "Memory Crystal", "Place the Crystal on the altar of memory", KS.Hex("8fd0ff"),
                "A doorway of light... into the past. Lead the way, Sir Aldric.");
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
