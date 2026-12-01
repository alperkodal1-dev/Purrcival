using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Bölüm III — Gnawrath'ın Kalesi. Sinsi kral kalede saklambaç oynar: duman bombası, tuzaklar, asker dalgaları.
    /// Sonunda taht odasında köşeye sıkışır; yenilince Moonstone Oathblade düşer ve ölürken mührü kırar.
    /// </summary>
    public class Chapter3 : ChapterBase
    {
        public override string Title => "Chapter III";
        public override string Subtitle => "Gnawrath's Castle";
        public override string Music => "castle";
        public override string Ambience => "castle";
        public override string Sky => "dark";
        public override string Footsteps => "step_rock";
        List<Vector2[]> paths;
        Material castleStone;
        Transform swordPickup;
        bool swordTaken;

        static readonly Vector3[] HidePoints = { new Vector3(0, 0, -8), new Vector3(-14, 0, 6), new Vector3(14, 0, 10) };

        public override void Build()
        {
            Props.Season = "";
            size = 74;
            heroSpawn = new Vector3(0, 0, -31);
            var th = LevelBuilder.Castle;
            LevelBuilder.ApplyTheme(th);
            paths = new List<Vector2[]>
            {
                new[] { new Vector2(0, -38), new Vector2(0, -8), new Vector2(-14, 6), new Vector2(0, 14), new Vector2(14, 10), new Vector2(0, 26) }
            };
            LevelBuilder.Ground(transform, th, size, paths, 2.4f, 33);
            castleStone = Mat.Lit(Color.white, 0, 0.22f, default, Tex.Stone(41, KS.Hex("3e3a44"), KS.Hex("6a6472"), 6), new Vector2(4, 2));
            // Dış surlar ve kuleler
            float h = 30;
            Props.Wall(transform, new Vector3(-h, 0, -h), new Vector3(-3, 0, -h), 4f, castleStone, true);
            Props.Wall(transform, new Vector3(3, 0, -h), new Vector3(h, 0, -h), 4f, castleStone, true);
            Props.Wall(transform, new Vector3(-h, 0, -h), new Vector3(-h, 0, h), 4f, castleStone, true);
            Props.Wall(transform, new Vector3(h, 0, -h), new Vector3(h, 0, h), 4f, castleStone, true);
            Props.Wall(transform, new Vector3(-h, 0, h), new Vector3(h, 0, h), 4f, castleStone, true);
            foreach (var p in new[] { new Vector3(-h, 0, -h), new Vector3(h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h) })
                Props.Tower(transform, p, 9f, castleStone, KS.Hex("4b1d6b"));
            // İç avlu duvarları (kovalamaca koridorları)
            Props.Wall(transform, new Vector3(-24, 0, 0), new Vector3(-6, 0, 0), 3f, castleStone);
            Props.Wall(transform, new Vector3(6, 0, 2), new Vector3(24, 0, 2), 3f, castleStone);
            Props.Wall(transform, new Vector3(-10, 0, 18), new Vector3(10, 0, 18), 3f, castleStone);
            for (int i = 0; i < 10; i++)
            {
                var p = new Vector3(rng.Range(-26, 26), 0, rng.Range(-26, 26));
                if (LevelBuilder.NearPath(p, paths, 4f) || World.Blocked(p, 1.5f)) continue;
                if (rng.Next() < 0.5f) Props.Barrel(transform, p, rng); else Props.Crate(transform, p, rng);
            }
            foreach (var p in new[] { new Vector3(-4, 0, -26), new Vector3(4, 0, -26), new Vector3(-8, 0, 22), new Vector3(8, 0, 22), new Vector3(-20, 0, 8), new Vector3(20, 0, 12) })
                Props.Torch(transform, p, rng.Next() < 0.5f);
            foreach (var x in new[] { -6f, -2f, 2f, 6f }) Props.Banner(transform, new Vector3(x, 0, 28), 180, KS.Hex("4b1d6b"), "RatBanner");
            // Taht
            var throne = KS.Node("Taht", transform, new Vector3(0, 0, 26));
            var gold = Mat.Lit(Pal.Gold, 0.95f, 0.7f, KS.Hex("2a1800"));
            KS.Part(throne, KS.Cube, castleStone, new Vector3(0, 0.3f, 0), new Vector3(6, 0.6f, 4));
            KS.Part(throne, KS.Cube, gold, new Vector3(0, 1.6f, 0.8f), new Vector3(2.2f, 2.6f, 0.5f));
            KS.Part(throne, KS.Cube, Mat.Lit(KS.Hex("4b1d6b"), 0, 0.3f), new Vector3(0, 0.95f, 0.3f), new Vector3(1.8f, 0.3f, 1.4f));
            World.Add(throne.position, 2.5f);
            // Gizli sandık: Starbreaker (doğu kulesinin arkasındaki kırık duvarda)
            Chest.Spawn(transform, "c3_star", new Vector3(26, 0, -22), 270, "yildiz", 80, 2, true);
            Props.Crate(transform, new Vector3(24, 0, -20), rng, 1.3f);
            Props.Crate(transform, new Vector3(24.5f, 0, -24), rng, 1.1f);
            LevelBuilder.Scatter(transform, th, size, rng, 160, paths, 2.6f);
            LevelBuilder.Ambient(transform, new Color(0.7f, 0.5f, 1f, 0.5f), size);
            LevelBuilder.Backdrop(transform, "Castle", 62f, 40f);
        }

        public override IEnumerator Run()
        {
            yield return Say(
                new Line("", "King Gnawrath's castle. Purple banners, rusty cages, and a rat's eye in every corner."),
                new Line("hero", "No more running, Gnawrath. I will find you in this castle."),
                new Line("king", "Find me if you can, kitty! My castle is my playground... hehehe!"));

            // ---- Kovalamaca: kral üç noktada saklanır
            for (int i = 0; i < HidePoints.Length; i++)
            {
                var hp = HidePoints[i];
                var king = FleeingKing.Spawn(transform, hp, 180);
                Objective("Catch King Gnawrath!");
                var guards = Group((Models.RatKind.Asker, hp + new Vector3(-3, 0, -3)), (Models.RatKind.Asker, hp + new Vector3(3, 0, -3)),
                                   (i == 2 ? Models.RatKind.Iri : Models.RatKind.Sapanci, hp + new Vector3(0, 0, 3)));
                foreach (var g in guards) g.alerted = false;
                guideTarget = hp; guideEnemies = null;   // görev oku kralın saklandığı yeri gösterir
                // Yaklaşırken tuzaklar
                float trapT = 0;
                while (hero != null && KS.FlatDist(hero.unit.Pos, hp) > 6f)
                {
                    trapT -= Time.deltaTime;
                    if (trapT <= 0 && KS.FlatDist(hero.unit.Pos, hp) < 18f)
                    {
                        trapT = 2.5f;
                        StartCoroutine(Trap(hero.unit.Pos + hero.transform.forward * 2f));
                    }
                    yield return null;
                }
                guideTarget = null;
                GameManager.I.Cutscene(true);
                var next = i + 1 < HidePoints.Length ? HidePoints[i + 1] : new Vector3(0, 0, 24);
                yield return king.Escape(new[] { hp + (next - hp).normalized * 4f }, 9f, i == 2 ? "Come to my throne room, I have a surprise for you!" : null);
                GameManager.I.Cutscene(false);
                yield return Fight(guards, "Defeat the guards");
            }

            // ---- Taht odası: final
            Objective("Enter the throne room");
            yield return WaitReach(new Vector3(0, 0, 18), 4f);
            yield return EnterArena("ThroneArena", "Castle", new Color(0.75f, 0.45f, 1f), 46f, 16f);   // büyük ölçekte zemin plakaları kopuk görünüyordu
            var boss = (RatKingAI)EnemyAI.Spawn(Models.RatKind.Kral, AP(new Vector3(0, 0, 8), new Vector3(0, 0, 23)), 180, transform);
            Story.Entrance(boss.unit, new Color(0.7f, 0.3f, 1f));
            yield return Say(
                new Line("king", "Fine! You've cornered me... but a cornered rat bites!"),
                new Line("hero", "Give back the Moonstone, Gnawrath. Last chance."),
                new Line("king", "Never! SKREEEE!"));
            bool fled = false;
            boss.onPhase = ph =>
            {
                if (!fled && ph >= 1)
                {
                    fled = true;
                    // Sinsi numara: duman bombası atıp taht odasının diğer ucunda belirir
                    FleeingKing.SmokeBomb(boss.unit.Pos);
                    boss.transform.position = World.Resolve(AP(new Vector3(Random.value < 0.5f ? -10 : 10, 0, 6), new Vector3(Random.value < 0.5f ? -10 : 10, 0, 22)), boss.unit.radius);
                    FleeingKing.SmokeBomb(boss.unit.Pos);
                    FloatingText.Show(boss.unit.Pos + Vector3.up * 3.6f, "Not over here! Hehehe!", KS.Hex("d59cff"), 1.1f);
                }
            };
            yield return Story.BossFight(boss, "Defeat King Gnawrath");

            // ---- Ödül: Moonstone Oathblade + mühür kırılıyor
            var deathPos = boss != null ? boss.unit.Pos : AP(new Vector3(0, 0, 6), new Vector3(0, 0, 22));
            yield return Say(
                new Line("king", "Hngh... you beat me, kitty... but I'll... have the last laugh..."),
                new Line("king", "One last piece... of the Moonstone's seal... BREAK!"));
            Fx.Pillar(deathPos, new Color(0.5f, 0.1f, 1f), 30f, 2f, 3f);
            CameraRig.I.Shake(0.5f, 2f);
            AudioFX.Play("roar", 1f, 0);
            PostFX.I?.SetEclipse(true);
            yield return new WaitForSeconds(1.2f);
            // Mühürden düşen kılıç
            swordPickup = KS.Node("Oathblade", transform, deathPos + Vector3.up * 1.4f);
            Models.BuildSword(swordPickup, Items.Get("oathblade"), 1.2f);
            swordPickup.gameObject.AddComponent<FloatSpin>();
            Interactable.Add(swordPickup.gameObject, "Take the Sword", 2.6f, TakeSword);
            yield return Say(
                new Line("aldric", "The seal is broken! But look: a sword was born from its heart. The Moonstone Oathblade."),
                new Line("aldric", "Take it, Purrcival. Nyxmaw is waking..."));
            Objective("Take the Moonstone Oathblade");
            guideTarget = swordPickup.position;
            while (!swordTaken) yield return null;
            guideTarget = null;
            while (GameManager.Paused) yield return null;
            yield return Say(new Line("hero", "Blue flame... it burns in my hands, yet it doesn't hurt."),
                             new Line("aldric", "Look at the sky. The eclipse has begun. The final battle is coming."));
            yield return PlaceItemExit(AP(new Vector3(0, 0, 0), new Vector3(0, 0, 18)), ExitStyle.Bridge, "Eclipse Shard", "Set the Shard in the moon mirror", KS.Hex("b35cff"),
                "A bridge of moonstone... straight to the volcano. No turning back now.");
            yield return BossTeaser(p => WyrmAI.SpawnWyrm(p, transform), 15f, new Color(0.6f, 0.15f, 1f), "roar",
                new Line("", "The ground shakes. From the broken seal rises a shadow larger than the castle itself..."),
                new Line("", "NYXMAW, THE ECLIPSE WYRM, IS FREE."),
                new Line("aldric", "It remembers me, Purrcival. And it will want revenge. To the volcano!"));
            Complete();
        }

        IEnumerator Trap(Vector3 p)
        {
            Fx.Telegraph(p, 1.6f, 1f, new Color(1f, 0.3f, 0.1f, 0.7f));
            yield return new WaitForSeconds(1f);
            Fx.Burst(p + Vector3.up * 0.3f, new Color(0.7f, 0.7f, 0.75f), 18, 4f, 0.3f, 0.5f, 1.5f, true, 0.6f);
            AudioFX.Play("hit", 0.6f);
            foreach (var u in Unit.InRadius(p, 1.6f, Team.Player)) u.TakeDamage(22, null);
        }

        void TakeSword()
        {
            if (swordTaken) return;
            swordTaken = true;
            var d = SaveSystem.Data;
            bool isNew = !d.swords.Contains("oathblade");
            if (isNew) d.swords.Add("oathblade");
            SaveSystem.Save();
            Fx.Pillar(swordPickup.position, KS.Hex("5fb4ff"), 14f, 1.4f, 2f);
            swordPickup.gameObject.SetActive(false);
            UI.I.ShowLoot("oathblade", 0, 0, true);
        }
    }
}
