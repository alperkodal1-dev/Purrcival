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
            Story.Entrance(sw.unit, new Color(0.6f, 0.3f, 1f));
            yield return Say(new Line("", "Shadewing, Nyxmaw's guardian, descends from the sky!"),
                             new Line("aldric", "To reach your master, I must first break your wings."));
            yield return Story.BossFight(sw, "Defeat Shadewing");

            // ---- Zirve: Nyxmaw
            Objective("Climb to the summit");
            yield return WaitReach(new Vector3(0, 0, 22), 4f);
            yield return EnterArena("MountainArena", "Mountain", new Color(0.75f, 0.85f, 1f));
            var nyx = WyrmAI.SpawnWyrm(AP(new Vector3(0, 0, 9), new Vector3(0, 0, 30)), transform);
            nyx.unit.maxHp = 3600; nyx.unit.hp = 3600;
            Story.Entrance(nyx.unit, new Color(0.6f, 0.2f, 1f));
            yield return Say(new Line("", "NYXMAW, the dragon of darkness."),
                             new Line("aldric", "You will not touch the Moonstone, beast. This is my oath!"));
            nyx.alerted = true;
            UI.I.SetBoss(nyx.unit);
            UI.I.SetObjective("Weaken Nyxmaw");
            while (nyx != null && !nyx.unit.Dead && nyx.unit.hp / nyx.unit.maxHp > 0.35f) yield return null;
            nyx.unit.invulnerable = 999f;
            UI.I.SetBoss(null);

            // ---- Mühürleme sahnesi
            GameManager.I.Cutscene(true);
            yield return Say(
                new Line("aldric", "I cannot defeat it... but I can stop it."),
                new Line("aldric", "Moonstone! Take my soul, and seal this darkness within you!"));
            var center = AP(new Vector3(0, 0, 12), new Vector3(0, 0, 34));
            Fx.Pillar(center, KS.Hex("8fd0ff"), 30f, 3f, 4f);
            Fx.Pillar(hero.unit.Pos, KS.Hex("ffd56b"), 20f, 3f, 2f);
            CameraRig.I.Shake(0.5f, 3f);
            AudioFX.Play("summon", 1f, 0);
            PostFX.I?.Flash(2f);
            float t = 0;
            var model = nyx.unit.rig.model;
            var startPos = nyx.transform.position;
            while (t < 2.5f)
            {
                t += Time.deltaTime;
                float k = t / 2.5f;
                if (model) model.localScale = Vector3.one * Mathf.Lerp(1f, 0.05f, k * k);
                nyx.transform.position = Vector3.Lerp(startPos, center + Vector3.up, k);
                if (Random.value < 0.6f) Fx.Burst(nyx.transform.position + Vector3.up * 2f, new Color(0.6f, 0.2f, 1f), 6, 4f, 0.4f, 0.6f, 0, true, 1f);
                yield return null;
            }
            Destroy(nyx.gameObject);
            Fx.Shockwave(center, KS.Hex("8fd0ff"), 14f, 1f);
            hero.unit.rig.Play("cast", 2f);
            yield return new WaitForSeconds(1f);
            hero.unit.rig.Die();
            yield return Say(
                new Line("aldric", "The oath... is fulfilled. May the moon... keep shining..."),
                new Line("", "Aldric gave his life that night. But his spirit stayed bound to his oath: Aldric the Undying."));
            yield return UI.I.FadeTo(1f, 1.5f, Color.white);
            yield return UI.I.BigText("The present day...", 1.2f);
            yield return Say(
                new Line("hero", "So... what Gnawrath is really after is the dragon itself! If he breaks the seal, Nyxmaw returns!"),
                new Line("aldric", "That is why we must stop him, little knight. To his castle!"));
            yield return UI.I.FadeTo(0f, 0.6f);
            yield return PlaceItemExit(AP(new Vector3(0, 0, 3), new Vector3(0, 0, 24)), ExitStyle.Crumble, "Oath Ember", "Place the Ember in the old brazier", KS.Hex("ff8a3a"),
                "The ember remembers your oath, Aldric. The mountain makes way for us.");
            yield return BossTeaser(p => FleeingKing.Spawn(transform, p, 0), 8f, new Color(0.7f, 0.3f, 1f), "cast",
                new Line("king", "Hehehe! So you saw the past, did you? Then you know what's coming!"),
                new Line("king", "Come to my castle, kitty... if you dare! My traps are hungry!"),
                new Line("hero", "This time you won't escape, Gnawrath!"));
            Complete();
        }
    }
}
