using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Bölüm 1 — Pawhaven Kuşatması (savaş + eğitim + 2 gizli sandık).</summary>
    public class Chapter1 : ChapterBase
    {
        public override string Title => "Chapter I";
        public override string Subtitle => "The Siege of Pawhaven";
        protected override Line[] OutroLines => new[] {
            new Line("", "Pawhaven was saved. But the Moonstone was gone, and with it the light that had guarded the village for centuries."),
            new Line("", "That night, for the first time in his life, Purrcival left home, following the rats' trail north into the Whispering Woods...") };
        public override string Music => "village";

        List<Vector2[]> paths;
        Transform elder;

        public override void Build()
        {
            Props.Season = "";
            size = 72;
            heroSpawn = new Vector3(0, 0, -27);
            heroYaw = 0;
            var th = LevelBuilder.Village;
            LevelBuilder.ApplyTheme(th);
            paths = new List<Vector2[]>
            {
                new[] { new Vector2(0, -36), new Vector2(0, -20), new Vector2(-2, -6), new Vector2(0, 4), new Vector2(1, 18), new Vector2(0, 36) },
                new[] { new Vector2(-2, -6), new Vector2(-14, -4), new Vector2(-24, -10) },
                new[] { new Vector2(0, 4), new Vector2(12, 6), new Vector2(22, 14) },
            };
            LevelBuilder.Ground(transform, th, size, paths, 1.6f, 11);

            // Köy meydanı
            Props.Well(transform, new Vector3(3.5f, 0, -1));
            var roofs = new[] { KS.Hex("a3402f"), KS.Hex("7a4a2e"), KS.Hex("8f5a2a"), KS.Hex("5d6b8a") };
            var houses = new[]
            {
                (new Vector3(-9, 0, 4), 90f), (new Vector3(-10, 0, -12), 80f), (new Vector3(9, 0, -8), -90f),
                (new Vector3(10, 0, 14), -100f), (new Vector3(-9, 0, 17), 95f), (new Vector3(18, 0, -2), -80f),
                (new Vector3(-20, 0, 6), 120f), (new Vector3(21, 0, 24), 200f), (new Vector3(16, 0, 27), 180f)
            };
            int hi = 0;
            foreach (var (p, yaw) in houses) Props.House(transform, p, yaw, rng, roofs[hi++ % roofs.Length]);

            Props.Fence(transform, new Vector3(-5, 0, -16), new Vector3(-5, 0, -24));
            Props.Fence(transform, new Vector3(5, 0, -16), new Vector3(5, 0, -24));
            Props.Fence(transform, new Vector3(5, 0, -16), new Vector3(13, 0, -16));
            for (int i = 0; i < 4; i++) Props.Barrel(transform, new Vector3(6.5f + i * 0.9f, 0, -18.5f + (i % 2) * 0.8f), rng);
            Props.Crate(transform, new Vector3(-6.5f, 0, -2), rng);
            Props.Crate(transform, new Vector3(-6.8f, 0, -0.9f), rng, 0.8f);
            Props.Crate(transform, new Vector3(12.5f, 0, 9), rng);
            Props.Torch(transform, new Vector3(-2.5f, 0, -14));
            Props.Torch(transform, new Vector3(2.5f, 0, -14), false);
            Props.Torch(transform, new Vector3(-2.2f, 0, 28));
            Props.Torch(transform, new Vector3(2.2f, 0, 28), false);
            Props.Banner(transform, new Vector3(-3, 0, 8), 0, KS.Hex("2c5aa0"));
            Props.Banner(transform, new Vector3(4, 0, 8), 0, KS.Hex("2c5aa0"));
            Props.CatStatue(transform, new Vector3(-3.5f, 0, -1.5f), 140f, 1.4f);
            // Tripo köy seti (ev + ağaç + sandıklar + kayalar): köyün kenarlarında
            Props.Decor("VillageSet", transform, new Vector3(-23, 0, -26), 35, 9f, 3.8f);
            Props.Decor("VillageSet", transform, new Vector3(23, 0, -20), -60, 8.5f, 3.6f);
            Props.Decor("VillageSet", transform, new Vector3(-25, 0, 24), 160, 9f, 3.8f);

            // Kuzey kapısı (çıkış) ve orman sınırı
            LevelBuilder.TreeBorder(transform, size, rng, false, 1f, new List<Vector2> { new Vector2(0, 34), new Vector2(0, -34) });
            for (int i = 0; i < 26; i++)
            {
                var p = new Vector3(rng.Range(-30, 30), 0, rng.Range(-30, 30));
                if (LevelBuilder.NearPath(p, paths, 4f) || World.Blocked(p, 1.5f) || p.magnitude < 7) continue;
                if (rng.Next() < 0.65f) Props.Tree(transform, p, rng, rng.Next() < 0.25f);
                else Props.Rock(transform, p, rng, 1.1f);
            }
            LevelBuilder.Scatter(transform, th, size, rng, 420, paths, 1.8f);
            LevelBuilder.Ambient(transform, new Color(1f, 0.85f, 0.5f, 0.5f), size);
            LevelBuilder.Backdrop(transform, "Pawhaven", 60f, 40f);

            // Gizli sandıklar (yoldan uzak, evlerin/ağaçların arkasında)
            Chest.Spawn(transform, "c1_silver", new Vector3(26, 0, 29), 200, "gumus", 25, 0, true);
            Props.Tree(transform, new Vector3(23.5f, 0, 26.5f), rng);
            Props.Rock(transform, new Vector3(28.5f, 0, 26), rng, 1.2f);
            Chest.Spawn(transform, "c1_gold", new Vector3(-28, 0, -20), 60, null, 60, 2, true);
            Props.Tree(transform, new Vector3(-25, 0, -18), rng, true);

            // Yaşlı bilge
            var eg = new GameObject("Elder_Moonwhisker");
            eg.transform.SetParent(transform, false);
            eg.transform.position = new Vector3(-2.5f, 0, -21.5f);
            eg.transform.rotation = Quaternion.Euler(0, 160, 0);
            Models.CatKnight(eg.transform, new Models.CatOpts { elder = true, fur = KS.Hex("c9c4bd") });
            World.Add(eg.transform.position, 0.5f);
            elder = eg.transform;
            Speakers.Register("elder", elder);   // konuşma balonu / kamera
            // Yaşlının çevresinde saklanan köylüler (fareler köyü bastı): birbirine yakın, tedirgin dolaşırlar
            for (int i = 0; i < Folk.VillagerKinds.Length; i++)
                Folk.SpawnVillager(transform, Folk.VillagerKinds[i], new Vector3(-5.5f + i * 1.8f, 0, -24.5f + (i % 2) * 1.2f), 1.8f);
        }

        public override IEnumerator Run()
        {
            yield return Say(
                new Line("", "Pawhaven... a little cat village, guarded for centuries by the light of the Moonstone."),
                new Line("", "Until tonight. King Gnawrath's rat army stole the stone and began to plunder the village.")
            );
            // Zehirli dere köyü boydan boya keser: ana yolda büyük köprü, batıda kuyunun yanında eski yaya köprüsü
            var creek = PoisonCreek.Create(transform, new Vector3(-38, 0, -1), new Vector3(38, 0, -1), 3.2f, 3.4f, 1.5f, -28f);
            var bridge = CreekBridge.Create(transform, creek, new Vector3(1.5f, 0, -1), 6f, 3f);
            var footBridge = CreekBridge.Create(transform, creek, new Vector3(-28f, 0, -1), 5f, 1.8f, true);
            footBridge.AddBarricade();
            creek.NarrowGap(-28f, 1.5f);
            if (hero.GetComponent<BridgeWalker>() == null) hero.gameObject.AddComponent<BridgeWalker>();
            // King Gnawrath sahnede: alay eder, kaçar, dumanla kaybolur
            GameManager.I.Cutscene(true);
            var king = FleeingKing.Spawn(transform, new Vector3(3, 0, -16), 180);
            yield return Say(new Line("king", "Hehehe! The Moonstone belongs to King Gnawrath now! Let the kitties sit in the dark!"),
                             new Line("hero", "Stop right there, you sneaky rat!"));
            GameManager.I.Cutscene(true);
            // Kral köprüden geçer, karşı kıyıda dönüp zehir şişesini köprüye fırlatır: köprü çöker, dereye düşer
            yield return king.RunTo(new[] { new Vector3(2, 0, -6), new Vector3(1.5f, 0, -1), new Vector3(1, 0, 5) }, 8f);
            king.transform.rotation = Quaternion.LookRotation(Vector3.back);
            CameraRig.I.target = king.transform;
            yield return Say(new Line("king", "Want to follow me, kitty? Then swim through THIS! Hehehe!"));
            yield return king.ThrowFlask(new Vector3(1.5f, 0.3f, -1), new Color(0.45f, 0.95f, 0.25f));
            CameraRig.I.target = bridge.transform;
            yield return bridge.Collapse();
            CameraRig.I.target = king.transform;
            yield return new WaitForSeconds(0.4f);
            yield return king.Escape(new[] { new Vector3(1, 0, 22) }, 8f, "Hehehe! Find another way, furball!");
            CameraRig.I.target = hero.transform;
            GameManager.I.Cutscene(false);
            yield return Say(new Line("hero", "He broke the bridge! And the creek is pure poison... I can't swim through that."));
            yield return Say(new Line("elder", "Take the old west lane, past the well. The little footbridge there is the only way across!"));
            yield return Say(
                new Line("elder", "Purrcival! At last you're here. The Gnawlings grabbed the Moonstone, and now they're tearing our village apart!"),
                new Line("hero", "My sword is ready, Elder Moonwhisker. Not a single rat will leave with its tail intact."),
                new Line("elder", "Listen well: tap the ground to walk there, tap an enemy to attack it. You can also move with the stick at the bottom left."),
                new Line("elder", "Your abilities are on the bar at the bottom. Sword Sweep first; Storm Spin and Moon Step will awaken as you grow stronger... And most important of all..."),
                new Line("elder", "The ancient seal on your sword. It sleeps for now, but one day it may summon the spirit of Aldric the Undying."),
                new Line("hero", "Aldric... the deathless knight of legend? I thought he was just a fairy tale."),
                new Line("elder", "Every tale is born somewhere, child. Now go! And keep your eyes open, old treasures are hidden in the village.")
            );

            // WC3 tarzı fare kampları: ateş + çadırlar, oyuncunun geleceği yöne bakan düzenli bölükler
            var g1 = Camp(new Vector3(-7, 0, -7), heroSpawn, true, Models.RatKind.Asker, Models.RatKind.Asker, Models.RatKind.Asker);
            var g2 = Camp(new Vector3(12, 0, 4), new Vector3(0, 0, 0), true, Models.RatKind.Asker, Models.RatKind.Asker, Models.RatKind.Okcu, Models.RatKind.Buyucu);
            var g3 = Camp(new Vector3(-14, 0, 15), new Vector3(-2, 0, 12), true,   // batıda, kuzey kapısının yolundan uzak
                 Models.RatKind.Iri, Models.RatKind.Kalkan, Models.RatKind.Asker, Models.RatKind.Okcu, Models.RatKind.Buyucu);
            var all = new List<EnemyAI>(); all.AddRange(g1); all.AddRange(g2); all.AddRange(g3);
            // (Kullanıcı, 2.12 gece: yanımda savaşan muhafız askerleri olmasın — iki Pawhaven muhafızı kaldırıldı)
            // Kuzey kampını koruyan fare mancınığı: mürettebat ölünce susar ve yanar
            // Kampın önünde açık alanda (eskiden -19,21: kampın kazık çitinin arkasında kalıyordu, mürettebata ulaşılamayınca görev kilitleniyordu)
            RatCatapult.Spawn(transform, new Vector3(-8, 0, 22), 165f, all);

            // Batı sokağından dolaşma: işaretli adımlar
            Objective("Take the west lane around the poison");
            yield return WaitReachPath(new[] { new Vector3(-18, 0, -8), new Vector3(-27, 0, -4.5f) }, 3.5f);
            // Fareler yaya köprüsünü de barikatla kapatmış: mühürdeki Aldric çağrılır, sinematik bir darbeyle kırar
            yield return Say(new Line("hero", "A barricade! The rats blocked this bridge too..."),
                             new Line("hero", "The seal on my sword... it's glowing. Is someone... answering?"));
            bool called = false;
            var callIt = Interactable.Add(KS.Node("AldricCagir", transform, new Vector3(-28, 0, -3.6f)).gameObject, "Call Aldric", 3.5f, () => called = true);
            Objective("Call Aldric to break the barricade");
            guideTarget = new Vector3(-28, 0, -3.6f);
            while (!called) yield return null;
            guideTarget = null;
            callIt.available = false; Destroy(callIt.gameObject);
            yield return AldricBreaksBarricade(footBridge);
            Objective("Cross the footbridge");
            yield return WaitReachPath(new[] { new Vector3(-28, 0, 2), new Vector3(-20, 0, 8) }, 3.5f);
            UI.I.Toast("You made it past the poison!");
            Objective("Clear the rats from the village");
            yield return Fight(all, "Clear the rats from the village");   // görev oku en yakın kalan fareyi gösterir

            // ---- BOSS GİRİŞİ (köy haritasında): Kral kahramanın karşısına çıkar, yüz yüze konuşurlar,
            // zehir şişesiyle kediyi sersemletir: kedi yıldızlarla yere düşer, kral dumanla kaçar. Sonra Gnasher arenası.
            yield return new WaitForSeconds(0.8f);
            GameManager.I.Cutscene(true);
            var hp = hero.unit.Pos;
            var kp = World.Resolve(hp + Vector3.forward * 5.5f, 0.6f);
            var kingA = FleeingKing.Spawn(transform, kp, 180);
            kingA.transform.rotation = Quaternion.LookRotation((hp - kp).Flat());
            hero.unit.FaceInstant(kp - hp);
            Fx.Pillar(kp, new Color(0.7f, 0.3f, 1f), 10f, 0.8f, 1.2f);
            FleeingKing.SmokeBomb(kp);
            // Kamera ikisini yandan kadrajlar
            var mid = (hp + kp) / 2f; var across = Vector3.Cross(Vector3.up, (kp - hp).Flat().normalized);
            var camSide = World.Blocked(mid + across * 6f, 1f) ? -across : across;   // engelsiz taraftan çek
            CameraRig.I.Shot(mid + camSide * 7f + Vector3.up * 3.5f, mid + camSide * 6f + Vector3.up * 3f, mid + Vector3.up * 0.9f, 10f);
            yield return new WaitForSeconds(0.8f);
            yield return Say(
                new Line("king", "Hehehe! You got past my poison, kitty? Impressive... but not impressive enough!"),
                new Line("hero", "Gnawrath! Give back the Moonstone!"),
                new Line("king", "Come and take it... if you can still stand!"));
            yield return kingA.ThrowFlask(hero.unit.Pos + Vector3.up * 0.5f, new Color(0.45f, 0.95f, 0.25f));
            // Sersemletme: kedi yere düşer, başının üstünde yıldızlar döner, ekran sarsılır ve bulanıklaşır
            hero.unit.rig?.Die();
            var stars = StunStars.Attach(hero.transform, 1.1f);
            // Yakın çekim: kamera yerdeki kediye, yandan ve hafif yukarıdan (kral arka planda)
            // Yerdeki kedi ve tepesindeki kral birlikte kadrajda (yandan, biraz yukarıdan)
            ShotTwo(hp, kp, 0.6f, 5f, 0.5f);
            FloatingText.Show(hero.unit.Pos + Vector3.up * 2.4f, "STUNNED", new Color(1f, 0.95f, 0.5f), 1.1f);
            PostFX.I?.Flash(0.6f);
            CameraRig.I.Shake(0.4f, 0.6f);
            yield return new WaitForSeconds(0.9f);
            yield return Say(
                new Line("hero", "Ugh... my head... the ground is spinning..."),
                new Line("king", "Sleep tight, kitty! My captain Gnasher is waiting for you in the square. Hehehe!"));
            // Kral kediyi yerde bırakıp kuzeye kaçar, dumanla kaybolur
            yield return kingA.Escape(new[] { kp + Vector3.forward * 6f }, 8f, "Bye-bye, furball!");
            // Zehir etkisini gösterir: görüntü yavaşça kararır, kedi bayılır; fareler onu meydana sürükler
            yield return new WaitForSeconds(0.6f);
            yield return Say(new Line("hero", "I can't... keep my eyes... open..."));
            yield return UI.I.FadeTo(1f, 1.6f, Color.black);
            yield return Say(new Line("", "The dazed knight collapses. Laughing rats drag him through the streets to the village square..."));
            if (stars) Destroy(stars.gameObject);
            CameraRig.I.EndOrbit();

            // Gnasher arenası
            // Tripo zehir arenası (~25 m çapında; 48 m'de zemin taşları dev ve bulanık görünüyordu)
            if (Resources.Load<GameObject>("Props/GnasherArena") != null) yield return EnterArena("GnasherArena", "Pawhaven", new Color(0.7f, 1f, 0.55f), 30f, 10f, true);
            else yield return EnterArena("VillageSquare", "Pawhaven", new Color(1f, 0.8f, 0.55f), 60f, 15f, true);
            // Meydanda uyanış: kedi yerde, başında yıldızlar; Gnasher tepesinde dikilir, sonra kedi doğrulur
            hero.unit.rig?.Die();
            var stars2 = StunStars.Attach(hero.transform, 1.1f);
            var cap = (BossAI)EnemyAI.Spawn(Models.RatKind.Kaptan, World.Resolve(hero.unit.Pos + Vector3.forward * 4.5f, 1f), 180, transform);
            cap.unit.FaceInstant(hero.unit.Pos - cap.unit.Pos);
            GameManager.I.Cutscene(true);
            ShotTwo(hero.unit.Pos, cap.unit.Pos, 1f, 6f, 0.45f);   // yerdeki kedi + tepesinde dikilen Gnasher
            yield return UI.I.FadeTo(0f, 1.4f, Color.black);
            yield return Say(new Line("gnasher", "Wakey wakey, kitty! Welcome to MY square!"));
            hero.unit.rig?.GetUp();
            yield return new WaitForSeconds(0.6f);
            if (stars2) Destroy(stars2.gameObject);
            Story.Entrance(cap.unit, new Color(1f, 0.4f, 0.2f));
            yield return new WaitForSeconds(0.8f);
            // Gnasher'ın gösterisi: tayfasına bağırır, kaslarını şişirir, kükreyip yere vurur (her boss girişi farklı)
            cap.unit.rig?.Play("interact", 1.6f);   // Yelling Out
            yield return CinematicSay(cap.transform.position, 9f,
                new Line("gnasher", "Hehehe... still dizzy, kitty? The king told me to finish you off!"),
                new Line("gnasher", "Crew! Gather 'round! Watch yer captain crush the village hero!"));
            foreach (var u in Unit.InRadius(cap.unit.Pos, 30f, Team.Enemy)) if (u != cap.unit) u.rig?.Play("cast", 1.2f);
            UI.I.Toast(Loc.T("The rat crew cheers: GNASHER! GNASHER!"));
            cap.unit.rig?.Play("victory", 2.2f);    // Flexing
            CameraRig.I.Shake(0.2f, 0.5f);
            yield return new WaitForSeconds(2.0f);
            cap.unit.rig?.PlayState("Idle", 0.25f);
            yield return CinematicSay(cap.transform.position, 9f,
                new Line("hero", "You first, captain. I'll tie a knot in your tail!"));
            cap.unit.rig?.Play("cast", 1.6f);       // Mutant Roaring + yere vuruş
            AudioFX.Play("roar", 1f, 0);
            yield return new WaitForSeconds(0.9f);
            Fx.Shockwave(cap.unit.Pos, new Color(1f, 0.5f, 0.2f), 8f, 0.5f);
            Fx.Burst(cap.unit.Pos + Vector3.up * 0.3f, new Color(0.6f, 0.5f, 0.4f, 0.8f), 30, 5f, 0.6f, 1f, -0.2f, false, 1.5f);
            AudioFX.Play("slam", 0.9f, 0);
            CameraRig.I.Shake(0.45f, 0.5f);
            yield return new WaitForSeconds(0.7f);
            CameraRig.I.target = hero.transform;
            CameraRig.I.SnapTo(hero.transform.position);
            GameManager.I.Cutscene(false);
            UI.I.Toast("Tip: the Captain marks a red line on the ground before he charges. Step aside!");
            cap.onPhase = ph => UI.I.Toast("Gnasher called his crew!");
            yield return Story.BossFight(cap, "Defeat Captain Gnasher");
            yield return LeaveArena(new Vector3(0, 0, 18));

            // ---- Ödül: Ay Pelerini
            yield return Say(
                new Line("elder", "You did it! Here, take the Moon Cloak, left by Pawhaven's first knights. It will make you as swift as moonlight."));
            hero.GainRelic(Relics.MoonCloak);
            while (GameManager.Paused) yield return null;
            UI.I.Toast("New ability: Moon Step (Shift). You take no damage while dashing!");
            yield return Say(
                new Line("hero", "Pawhaven is safe again. But they still have the Moonstone."),
                new Line("elder", "The fleeing rats headed north to the Whispering Woods, toward the old temple."),
                new Line("elder", "The temple is where Aldric swore his oath. Its doors open to wisdom, not to the sword. Safe travels, Purrcival.")
            );
            Objective("Leave the village through the north gate");
            yield return WaitReach(new Vector3(0, 0, 22), 3f);
            yield return PlaceItemExit(new Vector3(0, 0, 25), ExitStyle.Doors, "Pawhaven Seal", "Place the Seal in the gate lock", KS.Hex("ffcf6b"),
                "The north gate is open. Whispering Woods... here I come.");
            yield return BossTeaser(p => GuardianAI.SpawnGuardian(p, transform), 10f, new Color(0.6f, 0.2f, 1f), "slam",
                new Line("", "Far to the north, deep in the Whispering Woods... a stone guardian opens its purple eyes."),
                new Line("hero", "What... is that thing? It's blocking the road to the temple!"),
                new Line("king", "Hehehe! My new pet will be waiting for you, kitty! Enjoy the temple!"));
            Complete();
        }

        /// <summary>
        /// Sinematik: Aldric'in ruhu mavi ışıkla belirir, kılıcını kaldırır, Aslan Darbesi ile barikatı paramparça eder,
        /// küçük şövalyeye seslenir ve kaybolur. Oyuncu Aldric'i ilk kez burada görür.
        /// </summary>
        /// <summary>Aldric'in etrafında kutsal ışık: yerde altın halka + yumuşak hale, yükselen altın zerreler, sıcak ışık.</summary>
        static void HolyAura(Transform t)
        {
            var gold = new Color(1f, 0.85f, 0.45f);
            var aura = new GameObject("KutsalIsik").transform; aura.SetParent(t, false);
            KS.Part(aura, MeshGen.Ring(1.4f, 1.6f, 48), Mat.FxAdd(new Color(gold.r, gold.g, gold.b, 0.8f)), Vector3.up * 0.05f, Vector3.one, new Vector3(90, 0, 0), shadows: false);
            KS.Part(aura, KS.Quad, Mat.FxAdd(new Color(gold.r, gold.g, gold.b, 0.45f), Tex.SoftDot()), Vector3.up * 0.06f, Vector3.one * 4f, new Vector3(90, 0, 0), shadows: false);
            Fx.Loop(aura, Vector3.up * 0.2f, gold, 24, 1.2f, 0.12f, 1.6f, -1f, 1.3f, true);
            var l = aura.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = gold; l.range = 6f; l.intensity = 2.2f; l.shadows = LightShadows.None;
        }

        IEnumerator AldricBreaksBarricade(CreekBridge br)
        {
            GameManager.I.Cutscene(true);
            var bp = br.transform.position;
            var spot = World.Resolve(bp + new Vector3(-2.2f, 0, -5.4f), 0.7f);   // dereden geri (kullanıcı: çok yakındı, detayları görünsün)
            var aFwd = (bp - spot).Flat().normalized; var aSide = Vector3.Cross(Vector3.up, aFwd);
            if (World.Blocked(spot + aFwd * 2.2f + aSide * 1.2f, 0.5f)) aSide = -aSide;
            // Önce Aldric'in belireceği yere, önden ve hafif yandan yakın çekim (diz çökmüş hali kadrajın ortasında)
            CameraRig.I.Shot(spot + aFwd * 2.6f + aSide * 1.3f + Vector3.up * 1.2f, spot + aFwd * 2.1f + aSide * 1.0f + Vector3.up * 1.05f, spot + Vector3.up * 0.85f, 5f, closeUp: true);
            Fx.Pillar(spot, new Color(0.45f, 0.8f, 1f, 0.5f), 9f, 2f, 0.7f);   // ince, yumuşak ışık huzmesi (beliriş SpawnRise ile)
            AudioFX.Play("summon", 0.7f, 0);
            var al = ArslanAI.Spawn(spot, 0, hero);
            al.enabled = false;
            al.unit.FaceInstant(bp - spot);
            // Diz çökmüş halde belirir (havada süzülmez: dizler/ayaklar zemine oturtulur), etrafında kutsal ışık
            var kneel = al.gameObject.AddComponent<TitleKnight>(); kneel.kneel = true;
            al.gameObject.AddComponent<GroundSnap>();
            HolyAura(al.transform);
            yield return new WaitForSeconds(1.3f);
            yield return Say(new Line("aldric", "Rats and their poison... This path was blessed long ago. Let me remind it."));
            // Geniş açı: diz çökmüş Aldric ve barikatlı köprü birlikte (kutsal ışık köprüye yayılırken)
            ShotTwo(spot, bp, 0.8f, 5f, 0.45f);
            AudioFX.Play("magic", 0.8f, 0);
            yield return new WaitForSeconds(0.9f);
            // Kutsal ışık: altın sütun, yere yayılan halka, dere köprü çevresinde altına döner, barikat ışıkta erir
            var gold = new Color(1f, 0.85f, 0.4f);
            Fx.Pillar(spot, gold, 16f, 1.4f, 2.4f);
            Fx.Shockwave(spot, gold, 9f, 1f);
            PostFX.I?.Flash(0.35f);
            yield return new WaitForSeconds(0.6f);
            br.Purify(4.2f);
            Fx.Pillar(bp, gold, 10f, 1.6f, 2f);
            Fx.Burst(bp + Vector3.up * 0.8f, gold, 70, 4f, 0.25f, 1.6f, -1f, true, 0.8f);
            AudioFX.Play("heal", 0.9f, 0);
            br.DissolveBarricade();
            yield return new WaitForSeconds(1.6f);
            // Dua biter: ayağa kalkar, kılıcını iki eliyle önüne yere saplar, Purrcival'a döner (giriş ekranı duruşu)
            // Ayağa kalkış: yakın çekimde diz çökmüş halden kalkar (gövde yükselir, altın ışık söner)
            CameraRig.I.Shot(spot + aFwd * 2.8f + aSide * 1.6f + Vector3.up * 1.6f, spot + aFwd * 2.5f + aSide * 1.4f + Vector3.up * 1.8f, spot + Vector3.up * 1.4f, 3f, closeUp: true);
            yield return new WaitForSeconds(0.4f);
            // Kullanıcı (2.12 gece): diz çöküşten Mixamo "Standing" klibiyle ayağa kalkar; kılıç bu sırada yerde saplı kalır,
            // kalkınca nöbet duruşu (kılıç önünde, eller topuzda) — omuz/kılıç bozulması olmadan
            al.unit.FaceInstant(hero.unit.Pos - al.unit.Pos);   // kalkarken kahramana döner (saplı kılıç da onunla döner)
            yield return kneel.StandUp(true);
            Fx.Burst(al.unit.Pos + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.4f), 24, 2.5f, 0.2f, 0.7f, -0.6f, true, 0.4f);
            // Konuşma: ikisi birlikte yandan
            ShotTwo(al.unit.Pos, hero.unit.Pos, 1.2f, 8f);
            yield return new WaitForSeconds(0.8f);
            yield return Say(new Line("aldric", "The way is open, Purrcival. I have watched over this village for three hundred years."),
                             new Line("hero", "Aldric... the Undying. So the legends are true!"),
                             new Line("aldric", "Legends are only knights who refused to give up. Be one of them, little knight."),
                             new Line("aldric", "When the darkness grows too strong, call on the seal. My oath still stands."));
            // Aldric kaybolmaz: köprünün başında kılıcı önünde yere saplı, iki eli topuzda nöbet tutar (bölüm boyunca orada)
            var tk = al.GetComponent<TitleKnight>(); if (tk != null) Destroy(tk);
            al.unit.invulnerable = 99999f; al.unit.showHpBar = false;
            al.unit.team = Team.Neutral;   // düşmanlar onu hedef almasın
            al.transform.SetParent(transform, true);   // bölüm bitince onunla birlikte kalkar
            CameraRig.I.EndOrbit();
            GameManager.I.Cutscene(false);
            yield return null; yield return null;
            // Oyun kamerasına dönük durur (kullanıcı, 2.12 gece: yüzü ekrana dönük, detayları görünsün), sonra nöbet duruşu kurulur
            if (CameraRig.I != null && CameraRig.I.cam != null)
            {
                var toCam = -CameraRig.I.cam.transform.forward; toCam.y = 0;
                if (toCam.sqrMagnitude > 0.01f) al.unit.FaceInstant(toCam.normalized);
            }
            al.gameObject.AddComponent<SentinelPose>();
        }
    }
}
