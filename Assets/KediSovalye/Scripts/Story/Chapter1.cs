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
        }

        public override IEnumerator Run()
        {
            yield return Say(
                new Line("", "Pawhaven... a little cat village, guarded for centuries by the light of the Moonstone."),
                new Line("", "Until tonight. King Gnawrath's rat army stole the stone and began to plunder the village.")
            );
            // King Gnawrath sahnede: alay eder, kaçar, dumanla kaybolur
            GameManager.I.Cutscene(true);
            var king = FleeingKing.Spawn(transform, new Vector3(3, 0, -16), 180);
            yield return Say(new Line("king", "Hehehe! The Moonstone belongs to King Gnawrath now! Let the kitties sit in the dark!"),
                             new Line("hero", "Stop right there, you sneaky rat!"));
            GameManager.I.Cutscene(true);
            // Kral ana yolda durur, dönüp zehir şişesi fırlatır: yol zehirli bataklığa döner
            yield return king.RunTo(new[] { new Vector3(4, 0, -9), new Vector3(1, 0, 5) }, 8f);
            king.transform.rotation = Quaternion.LookRotation(Vector3.back);
            var poisonAt = new Vector3(0, 0, -1);
            CameraRig.I.target = king.transform;
            yield return Say(new Line("king", "Want to follow me, kitty? Then swim through THIS! Hehehe!"));
            yield return king.ThrowFlask(poisonAt, new Color(0.45f, 0.95f, 0.25f));
            // Zehir haritayı boydan boya keser; tek geçiş batı sokağında (x ≈ -28)
            PoisonField.Create(transform, new Vector3(-23f, 0, -1), new Vector3(36, 0, -1));
            PoisonField.Create(transform, new Vector3(-36, 0, -1), new Vector3(-33f, 0, -1));
            CameraRig.I.Shake(0.25f, 0.5f);
            yield return new WaitForSeconds(1.2f);
            yield return king.Escape(new[] { new Vector3(1, 0, 22) }, 8f, "Hehehe! Find another way, furball!");
            CameraRig.I.target = hero.transform;
            GameManager.I.Cutscene(false);
            yield return Say(new Line("hero", "Poison! The main road is blocked... I'll have to go around through the side lanes."));
            yield return Say(new Line("elder", "The whole square is poisoned! Take the old west lane, past the well. It's the only way through!"));
            yield return Say(
                new Line("elder", "Purrcival! At last you're here. The Gnawlings grabbed the Moonstone, and now they're tearing our village apart!"),
                new Line("hero", "My sword is ready, Elder Moonwhisker. Not a single rat will leave with its tail intact."),
                new Line("elder", "Listen well: tap the ground to walk there, tap an enemy to attack it. You can also move with the stick at the bottom left."),
                new Line("elder", "Your abilities are at the bottom right. Sword Sweep, Storm Spin, Holy Light... And most important of all..."),
                new Line("elder", "The ancient seal on your sword. It sleeps for now, but one day it may summon the spirit of Aldric the Undying."),
                new Line("hero", "Aldric... the deathless knight of legend? I thought he was just a fairy tale."),
                new Line("elder", "Every tale is born somewhere, child. Now go! And keep your eyes open, old treasures are hidden in the village.")
            );

            var g1 = Group((Models.RatKind.Asker, new Vector3(-7, 0, -6)), (Models.RatKind.Asker, new Vector3(-5, 0, -8)), (Models.RatKind.Asker, new Vector3(-8, 0, -9)));
            var g2 = Group((Models.RatKind.Asker, new Vector3(11, 0, 4)), (Models.RatKind.Asker, new Vector3(13, 0, 6)), (Models.RatKind.Sapanci, new Vector3(14, 0, 2)));
            var g3 = Group((Models.RatKind.Asker, new Vector3(-1, 0, 17)), (Models.RatKind.Asker, new Vector3(2, 0, 19)), (Models.RatKind.Sapanci, new Vector3(4, 0, 21)), (Models.RatKind.Iri, new Vector3(0, 0, 21)));
            var all = new List<EnemyAI>(); all.AddRange(g1); all.AddRange(g2); all.AddRange(g3);

            // Batı sokağından dolaşma: işaretli adımlar
            Objective("Take the west lane around the poison");
            yield return WaitReachPath(new[] { new Vector3(-18, 0, -8), new Vector3(-28, 0, -1), new Vector3(-20, 0, 8) }, 3.5f);
            UI.I.Toast("You made it past the poison!");
            Objective("Clear the rats from the village");
            yield return Fight(all, "Clear the rats from the village");   // görev oku en yakın kalan fareyi gösterir

            // ---- BOSS: Captain Gnasher kuzey kapısını tutuyor
            yield return new WaitForSeconds(0.8f);
            // Tripo zehir arenası varsa o (Resources/Props/GnasherArena), yoksa koddan köy meydanı
            if (Resources.Load<GameObject>("Props/GnasherArena") != null) yield return EnterArena("GnasherArena", "Pawhaven", new Color(0.7f, 1f, 0.55f), 48f, 15f);
            else yield return EnterArena("VillageSquare", "Pawhaven", new Color(1f, 0.8f, 0.55f), 60f, 15f);
            // Kral meydanda bekliyor: zehir şişesiyle kahramanı sersemletir, Gnasher'ı üstümüze salıp kaçar
            GameManager.I.Cutscene(true);
            var kingA = FleeingKing.Spawn(transform, AP(new Vector3(0, 0, 6), new Vector3(0, 0, 22)), 180);
            Fx.Pillar(kingA.transform.position, new Color(0.7f, 0.3f, 1f), 10f, 0.8f, 1.2f);
            yield return CineSay(kingA.transform, 1.4f, 7f,
                new Line("king", "Hehehe! You got past my poison, kitty? Impressive... but not impressive enough!"),
                new Line("hero", "Gnawrath! Give back the Moonstone!"));
            CameraRig.I.target = hero.transform;
            yield return kingA.ThrowFlask(hero.unit.Pos, new Color(0.45f, 0.95f, 0.25f));
            hero.unit.rig?.Play("hit", 1f);
            FloatingText.Show(hero.unit.Pos + Vector3.up * 2.4f, "STUNNED", new Color(1f, 0.95f, 0.5f), 1.1f);
            var dizzy = Fx.Loop(hero.transform, Vector3.up * 2.1f, new Color(1f, 0.95f, 0.5f), 12, 0.5f, 0.12f, 0.8f, 0f, 0.35f, true);   // başın üstünde dönen yıldızlar
            PostFX.I?.Flash(0.6f);
            yield return new WaitForSeconds(0.6f);
            yield return Say(
                new Line("hero", "Ugh... my head... the ground is spinning..."),
                new Line("king", "Sleep tight, kitty! GNASHER! Take care of our guest while I carry the Moonstone home!"));
            var cap = (BossAI)EnemyAI.Spawn(Models.RatKind.Kaptan, AP(new Vector3(0, 0, 9), new Vector3(0, 0, 24)), 180, transform);
            Story.Entrance(cap.unit, new Color(1f, 0.4f, 0.2f));
            yield return new WaitForSeconds(0.8f);
            FleeingKing.SmokeBomb(kingA.transform.position);
            Destroy(kingA.gameObject);
            yield return CineSay(cap.transform, 1.8f, 8f,
                new Line("gnasher", "With pleasure, my king! Hehehe... wake up, kitty. Time to lose!"),
                new Line("hero", "You first, captain. I'll tie a knot in your tail!"));
            CameraRig.I.target = hero.transform;
            CameraRig.I.SnapTo(hero.transform.position);
            GameManager.I.Cutscene(false);
            hero.unit.Stun(1.5f);   // dövüş sersem başlar: ilk saniyeler kaç ya da dayan
            if (dizzy != null) Destroy(dizzy.gameObject, 1.6f);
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
    }
}
