using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Bölüm 2 — Whispering Woods Tapınağı (bulmaca ağırlıklı: rün sırası + meşale ışık bulmacası).</summary>
    public class Chapter2 : ChapterBase
    {
        public override string Title => "Bölüm II";
        public override string Subtitle => "Fısıldayan Orman Tapınağı";
        public override string Music => "temple";

        List<Vector2[]> paths;
        readonly List<RunePlate> plates = new List<RunePlate>();
        readonly List<Brazier> braziers = new List<Brazier>();
        Gate gate1, gate2;
        int runeProgress;
        bool runesSolved, firesSolved, tabletRead;
        Interactable altarUse;
        bool swordTaken;
        Transform altarSword;

        static readonly string[] RuneNames = { "Ay", "Yıldız", "Rüzgâr", "Güneş" };
        static readonly Color[] RuneColors = { KS.Hex("bfe0ff"), KS.Hex("c79bff"), KS.Hex("8dffb0"), KS.Hex("ffd36b") };

        public override void Build()
        {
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
            Props.Tablet(transform, new Vector3(-3.6f, 0, -21), 25);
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
                Interactable.Add(b.gameObject, "Meşaleye Dokun", 2f, () => ToggleFire(idx));
                b.GetComponent<Interactable>().available = false;
            }

            // Sunak ve Moonlight Blade
            Props.Altar(transform, new Vector3(0, 0, 29));
            altarSword = KS.Node("sunakKilici", transform, new Vector3(0, 1.6f, 29));
            Models.BuildSword(altarSword, Items.Get("ayisigi"), 1.1f);
            altarSword.gameObject.AddComponent<FloatSpin>();
            Fx.Loop(transform, new Vector3(0, 1.5f, 29), KS.Hex("8fd0ff"), 14, 0.6f, 0.25f, 1.5f, -0.4f, 0.5f, true);
            bool owned = SaveSystem.Data.swords.Contains("ayisigi");
            altarUse = Interactable.Add(altarSword.gameObject, "Kılıcı Al", 2.6f, TakeSword);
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
                new Line("", "Whispering Woods. Ağaçların arasında yüzyıllık bir sessizlik var."),
                new Line("hero", "Fare izleri tapınağın içine doğru gidiyor... ama kapı kapalı."),
                new Line("aldric", "...Genç şövalye..."),
                new Line("hero", "Kim var orada?!"),
                new Line("aldric", "Korkma. Ben Aldric. Kılıcındaki mühür beni sana bağladı. Bu tapınak benim yemin ettiğim yerdir."),
                new Line("aldric", "Kapılar kaba kuvvete değil, bilgeliğe açılır. Taş tabletteki sözleri oku.")
            );

            // Tablet
            var tabletGo = new GameObject("tabletEtkilesim");
            tabletGo.transform.SetParent(transform, false);
            tabletGo.transform.position = new Vector3(-3.6f, 0, -20);
            Interactable.Add(tabletGo, "Tableti Oku", 2.4f, () => StartCoroutine(ReadTablet()));
            Objective("Taş tableti oku");
            while (!tabletRead) yield return null;

            Objective("Rün plakalarına doğru sırayla bas (0/4)");
            while (!runesSolved) yield return null;
            yield return new WaitForSeconds(0.4f);
            gate1.Open();
            UI.I.Toast("Kapı açıldı!");
            yield return new WaitForSeconds(1.2f);

            // King Gnawrath yine kaçıyor
            GameManager.I.Cutscene(true);
            var king = FleeingKing.Spawn(transform, new Vector3(1, 0, 8), 180);
            yield return Say(new Line("king", "Bulmacaları çözdün mü? Ne zeki kedicik! Ama ben çoktan gidiyorum... hihihi!"),
                             new Line("hero", "Bu sefer kaçamayacaksın!"));
            GameManager.I.Cutscene(true);
            yield return king.Escape(new[] { new Vector3(-2, 0, 14), new Vector3(0, 0, 19) }, 9f, "Pusuya hoş geldin!");
            GameManager.I.Cutscene(false);

            // Pusu
            var amb = Group((Models.RatKind.Asker, new Vector3(-3, 0, 6)), (Models.RatKind.Asker, new Vector3(3, 0, 7)), (Models.RatKind.Sapanci, new Vector3(0, 0, 10)));
            foreach (var e in amb) e.alerted = true;
            yield return Say(new Line("rat", "Kiii! Şövalye geldi! Kral'a haber verin!"), new Line("hero", "Önce benimle hesaplaşın!"));
            yield return Fight(amb, "Pusuyu püskürt");

            yield return Say(
                new Line("aldric", "İkinci kapı dört kutsal ateşle açılır. Ama dikkat et..."),
                new Line("aldric", "Her ateş, komşularını da uyandırır ya da söndürür. Dördü birden yanmalı.")
            );
            foreach (var b in braziers) b.GetComponent<Interactable>().available = true;
            Objective("Dört meşalenin hepsini yak");
            while (!firesSolved) yield return null;
            foreach (var b in braziers) b.GetComponent<Interactable>().available = false;
            yield return new WaitForSeconds(0.5f);
            gate2.Open();
            yield return new WaitForSeconds(1.2f);

            // ---- BOSS: Bozulmuş Muhafız (Gnawrath'ın büyüsüyle canlanan taş kedi)
            Objective("Sunağa yaklaş");
            yield return WaitReach(new Vector3(0, 0, 23), 3f, false);
            yield return EnterArena("TempleArena", "Temple", new Color(0.6f, 0.75f, 1f));
            var guard = GuardianAI.SpawnGuardian(AP(new Vector3(0, 0, 8), new Vector3(0, 0, 27)), transform);
            Story.Entrance(guard.unit, new Color(0.6f, 0.2f, 1f));
            yield return Say(
                new Line("aldric", "Dikkat! Gnawrath tapınağın muhafızını karanlık büyüyle uyandırmış!"),
                new Line("hero", "Taş bir kedi... ama gözleri mor yanıyor."),
                new Line("aldric", "Yerdeki mor dairelerden uzak dur. Ve yorulduğunda vur!"));
            yield return Story.BossFight(guard, "Bozulmuş Muhafız'ı yen");
            yield return LeaveArena(new Vector3(0, 0, 21));

            if (!swordTaken)
            {
                altarUse.available = true;
                Objective("Sunaktaki kılıca ulaş");
                while (!swordTaken) yield return null;
                yield return Say(
                    new Line("aldric", "Moonlight Blade... Gençliğimde onu taşırdım. Artık senin."),
                    new Line("hero", "Bu onur için teşekkürler, Sir Aldric."),
                    new Line("aldric", "Teşekkürü sonraya sakla. Gnawrath, Ay Taşı'nın gücünü kendi kalesinde uyandırmaya çalışıyor."),
                    new Line("aldric", "Eğer başarırsa ay sonsuza dek kararır. Kalesi tapınağın kuzeyinde. Acele et!")
                );
                UI.I.Toast("Envanter'den (sol üstteki çanta) kılıcını kuşanabilirsin!");
            }
            // ---- Ödül: Aldric'in Mührü ve geçmişe yolculuk
            yield return Say(
                new Line("aldric", "Sunağın üstündeki mühür... benim yeminimin mührü. Al onu, Purrcival."),
                new Line("aldric", "Artık beni çağırabilirsin. Ama önce bilmen gereken bir şey var..."));
            hero.GainRelic(Relics.OathSigil);
            while (GameManager.Paused) yield return null;
            yield return Say(
                new Line("aldric", "Gnawrath'ın asıl peşinde olduğu şey Ay Taşı değil. Taşın içinde mühürlü olan..."),
                new Line("aldric", "Mührü tut ve gözlerini kapat. Sana 300 yıl önce olanları göstereyim."));
            Complete();
        }

        IEnumerator ReadTablet()
        {
            yield return Say(
                new Line("", "Taş tablette ışıldayan eski harfler yazıyor:"),
                new Line("", "\"Önce AY yükselir gecenin göğünde,\""),
                new Line("", "\"Sonra YILDIZLAR uyanır onun peşinde,\""),
                new Line("", "\"RÜZGÂR fısıldar şafak sökerken,\""),
                new Line("", "\"Ve GÜNEŞ doğar, karanlık giderken.\""),
                new Line("hero", "Meydandaki dört plaka... Her birinde bir sembol var. Sırayla basmam gerekiyor.")
            );
            tabletRead = true;
        }

        void OnPlate(RunePlate p)
        {
            if (runesSolved || !tabletRead) return;
            if (p.lit) return;
            if (p.index == runeProgress)
            {
                p.SetLit(true);
                runeProgress++;
                AudioFX.Play("correct", 0.7f, 0);
                UI.I.SetObjective($"Rün plakalarına doğru sırayla bas ({runeProgress}/4)");
                if (runeProgress >= 4) { runesSolved = true; AudioFX.Play("levelup", 0.7f, 0); }
            }
            else
            {
                AudioFX.Play("wrong", 0.6f, 0);
                UI.I.Toast("Yanlış sıra! Rünler söndü. Tableti hatırla.");
                foreach (var q in plates) if (q.lit) q.SetLit(false);
                runeProgress = 0;
                UI.I.SetObjective("Rün plakalarına doğru sırayla bas (0/4)");
                CameraRig.I.Shake(0.08f, 0.2f);
            }
        }

        void ToggleFire(int i)
        {
            if (firesSolved) return;
            for (int k = i - 1; k <= i + 1; k++)
                if (k >= 0 && k < braziers.Count) braziers[k].SetLit(!braziers[k].lit);
            AudioFX.Play("magic", 0.4f);
            bool all = true;
            foreach (var b in braziers) all &= b.lit;
            int litCount = 0;
            foreach (var b in braziers) if (b.lit) litCount++;
            UI.I.SetObjective($"Dört meşalenin hepsini yak ({litCount}/4)");
            if (all) { firesSolved = true; AudioFX.Play("levelup", 0.7f, 0); }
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
