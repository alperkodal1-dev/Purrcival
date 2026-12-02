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
        protected override Line[] OutroLines => new[] {
            new Line("", "The last seal was broken. Above the castle towers, the moon slowly began to darken..."),
            new Line("", "Purrcival and Aldric's spirit crossed the moonstone bridge toward the burning mountain. The final battle was waiting.") };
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
            size = 86;   // kamp haritanın güney kenarındaydı: kamera kenar ormanının içine giriyor, ekran kararıyordu
            heroSpawn = new Vector3(0, 0, -31);
            var th = LevelBuilder.Castle;
            LevelBuilder.ApplyTheme(th);
            paths = new List<Vector2[]>
            {
                new[] { new Vector2(0, -38), new Vector2(0, -8), new Vector2(-14, 6), new Vector2(0, 14), new Vector2(14, 10), new Vector2(0, 26) }
            };
            LevelBuilder.Ground(transform, th, size, paths, 2.4f, 33);

            // ---- Porsuk Klanı kampı (kalenin güneyi, kahramanın başladığı yer): demirhane, maden ağzı, Kral Bromgar
            Props.Fit("BadgerForge", transform, new Vector3(-9f, 0, -33f), 35f, 3.6f); World.Add(new Vector3(-9f, 0, -33f), 2.2f);
            MineMouth(new Vector3(9.5f, 0, -34f));
            var bk = new GameObject("Bromgar"); bk.transform.SetParent(transform, false);
            bk.transform.position = new Vector3(3.2f, 0, -28.5f); bk.transform.rotation = Quaternion.Euler(0, 200f, 0);
            Folk.Model(bk.transform, "Badger_King"); World.Add(bk.transform.position, 0.6f);
            bromgar = bk.transform;
            // Gnawrath'ın şatosu kuzeyde, surların ardında yükselir
            Props.Fit("RatCastle", transform, new Vector3(0, 0, 50f), 180f, 26f);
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
            // Sur içi mancınıklar (mürettebatlı, yıkılabilir): avlulara taş yağdırır
            RatCatapult.Spawn(transform, new Vector3(-21f, 0, -12f), 90f, null);
            RatCatapult.Spawn(transform, new Vector3(21f, 0, -7f), 270f, null);
            RatCatapult.Spawn(transform, new Vector3(-20f, 0, 23f), 135f, null);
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

        Transform bromgar;

        /// <summary>Porsuk madeninin ağzı: kaya yığını + ahşap kemer + raylar + maden arabası (koddan).</summary>
        void MineMouth(Vector3 p)
        {
            var root = KS.Node("MadenAgzi", transform, p);
            root.rotation = Quaternion.Euler(0, -20f, 0);
            var rock = Mat.Lit(Color.white, 0.05f, 0.15f, default, Tex.Stone(61, KS.Hex("5a554f"), KS.Hex("8a837a"), 0));
            var wood = Mat.Lit(Color.white, 0, 0.25f, default, Tex.Wood());
            var iron = Mat.Lit(KS.Hex("3a3a40"), 0.8f, 0.45f);
            // Kemer: gerçek kaya modelleri (Tripo Rock); model yoksa eski küreler
            for (int i = 0; i < 7; i++)
            {
                float a = i / 6f * Mathf.PI;
                var lp = new Vector3(Mathf.Cos(a) * 2.7f, Mathf.Sin(a) * 2.5f + 0.2f, 0.6f);
                var wp = root.TransformPoint(lp);
                var rk = Props.Fit("Rock", root, wp, i * 47f, 1.7f + (i % 2) * 0.5f);
                if (rk != null) { rk.transform.position = wp + Vector3.down * 0.5f; continue; }
                KS.Part(root, KS.Sphere, rock, lp, Vector3.one * (1.6f + (i % 2) * 0.5f));
            }
            KS.Part(root, KS.Sphere, Mat.Lit(KS.Hex("0c0a0a"), 0, 0), new Vector3(0, 1.2f, 0.9f), new Vector3(2.8f, 2.6f, 0.6f), shadows: false);   // karanlık ağız
            foreach (var sx in new[] { -1.4f, 1.4f }) KS.Part(root, KS.Cube, wood, new Vector3(sx, 1.25f, 0.2f), new Vector3(0.28f, 2.5f, 0.28f));
            KS.Part(root, KS.Cube, wood, new Vector3(0, 2.55f, 0.2f), new Vector3(3.4f, 0.3f, 0.35f));
            foreach (var sx in new[] { -0.45f, 0.45f }) KS.Part(root, KS.Cube, iron, new Vector3(sx, 0.05f, -2.5f), new Vector3(0.06f, 0.06f, 6f));
            for (int i = 0; i < 9; i++) KS.Part(root, KS.Cube, wood, new Vector3(0, 0.02f, -5f + i * 0.65f), new Vector3(1.3f, 0.06f, 0.18f));
            var cart = KS.Node("araba", root, root.position + root.rotation * new Vector3(0, 0, -3.2f)); cart.rotation = root.rotation;
            KS.Part(cart, KS.Cube, wood, new Vector3(0, 0.55f, 0), new Vector3(1.1f, 0.6f, 1.4f));
            KS.Part(cart, KS.Sphere, Mat.Lit(KS.Hex("caa24a"), 0.7f, 0.6f), new Vector3(0, 0.95f, 0), new Vector3(0.9f, 0.35f, 1.1f));   // altın cevher
            var l = new GameObject("madenFeneri").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(1.6f, 2.2f, -0.4f);
            l.type = LightType.Point; l.color = new Color(1f, 0.7f, 0.35f); l.range = 7f; l.intensity = 1.8f; l.shadows = LightShadows.None; l.gameObject.AddComponent<Flicker>();
            World.Add(p, 2.6f);
        }

        public override IEnumerator Run()
        {
            // ---- Porsuk Klanı: Kral Bromgar karşılar, iki savaşçısını katar
            if (bromgar != null)
            {
                yield return new WaitForSeconds(0.5f);
                yield return UI.I.FadeTo(0f, 1f, Color.black);   // bölüm başlığı kararması kalkmadan konuşma siyah ekranda geçiyordu
                yield return Say(new Line("", "Beyond the mountain pass rose Gnawrath's castle. At its foot, smoke curled from a camp of armored badgers."));
                yield return CinematicSay(bromgar.position, 6f,
                    new Line("bromgar", "Hold, little cat! You carry the Moonstone's light. Aldric's light."),
                    new Line("bromgar", "I am Bromgar, King of the Badger Clan. Our forges made his blade, three hundred years ago."),
                    new Line("hero", "Then you know what Gnawrath is about to do. He wants to wake the wyrm."),
                    new Line("bromgar", "His rats took our mines and chained my kin to dig his tunnels. Today we take them back."),
                    new Line("bromgar", "Two of my best hammers will march with you. Break his gate, and the clan follows!"));
                for (int i = 0; i < 2; i++)
                    Folk.SpawnAlly(transform, "Badger_Warrior", World.Resolve(bromgar.position + new Vector3(i == 0 ? -1.6f : 1.6f, 0, 1.2f), 0.5f), 0f);
                UI.I.Toast("Two Badger Warriors join you!");
            }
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
                var guards = Camp(hp + new Vector3(0, 0, -2.5f), hp + new Vector3(0, 0, -12), false,
                                  i == 2 ? Models.RatKind.Iri : Models.RatKind.Asker, Models.RatKind.Asker, Models.RatKind.Asker, Models.RatKind.Sapanci, Models.RatKind.Buyucu);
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
            yield return EnterArena("ThroneArena", "Castle", new Color(0.75f, 0.45f, 1f), 30f, 11f, walkIn: new[] {
                new Line("hero", "The throne room. Every stolen thing in Pawhaven ends up here."),
                new Line("hero", "No more running, Gnawrath. Give back the Moonstone shard.") });   // Tripo taht salonu (~30 m)   // büyük ölçekte zemin plakaları kopuk görünüyordu
            var boss = (RatKingAI)EnemyAI.Spawn(Models.RatKind.Kral, AP(new Vector3(0, 0, 5.5f), new Vector3(0, 0, 23)), 0, transform);
            // Kral kahramana sırtı dönük: elindeki çalıntı Ay Taşı parçası mor parlıyor. Konuşurken yavaşça döner,
            // alayla güler, sonra asasını yere vurup mor büyü sütunu çağırır.
            GameManager.I.Cutscene(true);
            boss.enabled = false;
            boss.unit.FaceInstant(Vector3.forward);
            var shard = KS.Part(boss.transform, KS.Sphere, Mat.Lit(KS.Hex("9fdcff"), 0.2f, 0.9f, KS.Hex("8a5cff") * 2f), boss.unit.Pos + Vector3.forward * 1.4f + Vector3.up * (boss.unit.hpBarHeight * 0.55f), Vector3.one * 0.45f, name: "AyTasiParcasi").transform;
            var shardL = new GameObject("parcaIsigi").AddComponent<Light>(); shardL.transform.SetParent(shard, false);
            shardL.type = LightType.Point; shardL.color = new Color(0.65f, 0.45f, 1f); shardL.range = 9f; shardL.intensity = 3f;
            var kp = boss.unit.Pos; var hp3 = hero.unit.Pos;
            CameraRig.I.Shot(hp3 + Vector3.up * 3f + Vector3.right * 2.5f, hp3 + (kp - hp3) * 0.35f + Vector3.up * 3.2f + Vector3.right * 2f, kp + Vector3.up * 2.5f, 6f);
            yield return new WaitForSeconds(1.0f);
            yield return Say(new Line("king", "Hehehe... do you hear it, kitty? The Moonstone sings to me. Such a pretty, pretty song..."));
            yield return TurnUnit(boss.unit, hp3 - kp, 1.8f);
            yield return Say(
                new Line("king", "Fine! You've cornered me... but a cornered rat bites!"),
                new Line("hero", "Give back the Moonstone, Gnawrath. Last chance."));
            boss.unit.rig?.Play("victory", 2f);   // Taunt
            yield return new WaitForSeconds(1.6f);
            boss.unit.rig?.PlayState("Idle", 0.2f);
            yield return Say(new Line("king", "Never! SKREEEE!"));
            boss.unit.rig?.Play("cast", 1.4f);    // 2H Magic Area Attack: asayı yere vurur
            yield return new WaitForSeconds(0.7f);
            Fx.Pillar(boss.unit.Pos, new Color(0.6f, 0.25f, 1f), 18f, 2f, 1.5f);
            Fx.Shockwave(boss.unit.Pos, new Color(0.7f, 0.35f, 1f), 9f, 0.6f);
            AudioFX.Play("slam", 1f, 0); AudioFX.Play("roar", 0.7f, 0);
            CameraRig.I.Shake(0.5f, 0.6f);
            Destroy(shard.gameObject, 0.1f);
            Story.Entrance(boss.unit, new Color(0.7f, 0.3f, 1f));
            yield return new WaitForSeconds(0.8f);
            boss.enabled = true;
            CameraRig.I.EndOrbit(); CameraRig.I.SnapTo(hero.transform.position);
            GameManager.I.Cutscene(false);
            // Yarı canda zehir atıp kaçma: RatKingAI.PoisonFlee
            yield return Story.BossFight(boss, "Defeat King Gnawrath");

            // ---- Ödül: Moonstone Oathblade + mühür kırılıyor
            var deathPos = boss != null ? boss.unit.Pos : AP(new Vector3(0, 0, 6), new Vector3(0, 0, 22));
            // Kral taht platformunda / dairenin dışında ölürse kılıç oyuncunun giremediği yerde kalıyordu (bölüm kilitleniyordu)
            if (World.ArenaCenter.HasValue) { deathPos = World.ClampArena(deathPos, 2.5f); deathPos.y = World.ArenaCenter.Value.y; }
            yield return Say(
                new Line("king", "Hngh... you beat me, kitty... but I'll... have the last laugh..."),
                new Line("king", "One last piece... of the Moonstone's seal... BREAK!"));
            Fx.Pillar(deathPos, new Color(0.5f, 0.1f, 1f), 30f, 2f, 3f);
            CameraRig.I.Shake(0.5f, 2f);
            AudioFX.Play("roar", 1f, 0);
            PostFX.I?.SetEclipse(true);
            yield return new WaitForSeconds(1.2f);
            // Mühürden düşen kılıç: efsanevi boss sandığıyla üst üste düşmesin (sandık engeli kılıcı alınamaz yapıyordu)
            // Kılıç arenanın ortasında, sandıktan en az 4 m uzakta belirir (kenarda sandık/duvar arasında alınamıyordu)
            if (World.ArenaCenter.HasValue)
            {
                var ac = World.ArenaCenter.Value;
                deathPos = ac;
                if (BossChest.Last != null)
                {
                    var cp = BossChest.Last.transform.position;
                    var away = (ac - cp).Flat();
                    if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                    if (KS.FlatDist(cp, ac) < 4f) deathPos = cp + away.normalized * 4f;
                }
                deathPos = World.ClampArena(deathPos, 2.5f); deathPos.y = ac.y;
                deathPos = World.Resolve(deathPos, 1.2f);
            }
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
