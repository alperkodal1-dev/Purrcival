using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// King Gnawrath'ın sinsi kaçışları: sahneye girer, alay eder, koşarak kaçar, duman bombasıyla kaybolur.
    /// Savaşılamaz (Unit değildir); sadece hikâye sahnelerinde görünür.
    /// </summary>
    public class FleeingKing : MonoBehaviour
    {
        Rig rig;
        static readonly string[] Taunts =
        {
            "Hehehe! You can't catch me, kitty!",
            "The Moonstone is mine now!",
            "Run faster, furball!",
            "The king is never caught! Eeek!"
        };

        public static FleeingKing Spawn(Transform parent, Vector3 pos, float yaw)
        {
            var go = new GameObject("KacanKral");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var k = go.AddComponent<FleeingKing>();
            k.rig = Models.Rat(go.transform, Models.RatKind.Kral);
            Fx.Loop(go.transform, new Vector3(0, 2f, 0), new Color(0.75f, 0.4f, 1f), 10, 0.3f, 0.2f, 1f, -0.2f, 0.3f, true);
            return k;
        }

        /// <summary>Alay et, yol noktalarından koş, sonunda duman bombasıyla kaybol.</summary>
        public IEnumerator Escape(Vector3[] path, float speed = 7f, string taunt = null)
        {
            FloatingText.Show(transform.position + Vector3.up * 3.4f, taunt ?? Taunts[Random.Range(0, Taunts.Length)], KS.Hex("d59cff"), 1.1f);
            AudioFX.Play("roar", 0.5f, 0.2f);
            rig.Play("cast", 0.8f);
            yield return new WaitForSeconds(0.8f);
            foreach (var p in path)
            {
                while (KS.FlatDist(transform.position, p) > 0.3f)
                {
                    var dir = (p - transform.position).Flat().normalized;
                    transform.position += dir * speed * Time.deltaTime;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);
                    rig.speed01 = 1f;
                    yield return null;
                }
            }
            SmokeBomb(transform.position);
            Destroy(gameObject);
        }

        /// <summary>Yol noktalarından koş (kaybolmadan).</summary>
        public IEnumerator RunTo(Vector3[] path, float speed = 7f)
        {
            foreach (var p in path)
                while (KS.FlatDist(transform.position, p) > 0.3f)
                {
                    var dir = (p - transform.position).Flat().normalized;
                    transform.position += dir * speed * Time.deltaTime;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);
                    rig.speed01 = 1f;
                    yield return null;
                }
            rig.speed01 = 0f;
        }

        /// <summary>Kavisli uçuşla zehir şişesi fırlat; düştüğü yerde patlar.</summary>
        public IEnumerator ThrowFlask(Vector3 target, Color c)
        {
            rig.Play("attack", 0.6f);
            AudioFX.Play("swing", 0.6f);
            yield return new WaitForSeconds(0.25f);
            var flask = KS.Node("ZehirSisesi", transform.parent, transform.position + Vector3.up * 1.6f);
            KS.Part(flask, KS.Sphere, Mat.Lit(c, 0.2f, 0.8f, c * 1.5f), Vector3.zero, Vector3.one * 0.35f);
            KS.Part(flask, KS.Cylinder, Mat.Lit(KS.Hex("7a5a3a"), 0, 0.3f), new Vector3(0, 0.22f, 0), new Vector3(0.12f, 0.08f, 0.12f));
            var from = flask.position; float t = 0, dur = 0.8f;
            while (t < 1f)
            {
                t += Time.deltaTime / dur;
                flask.position = Vector3.Lerp(from, target, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 4f;
                flask.Rotate(400 * Time.deltaTime, 200 * Time.deltaTime, 0);
                yield return null;
            }
            Destroy(flask.gameObject);
            Fx.Burst(target + Vector3.up * 0.3f, c, 50, 6f, 0.35f, 0.9f, 2f, true, 0.4f);
            Fx.Shockwave(target, c, 6f, 0.6f);
            AudioFX.Play("slam", 0.7f);
        }

        public static void SmokeBomb(Vector3 p)
        {
            PackFx.Spawn("smoke_bomb", p + Vector3.up * 0.5f, 1.0f, 2.5f);
            PackFx.Spawn("poof", p + Vector3.up * 0.8f, 1.2f, 2f);
            Fx.Burst(p + Vector3.up * 0.8f, new Color(0.55f, 0.5f, 0.6f, 0.8f), 50, 3.5f, 1.2f, 1.6f, -0.3f, false, 0.8f);
            Fx.Burst(p + Vector3.up * 0.8f, new Color(0.7f, 0.3f, 1f), 25, 5f, 0.4f, 0.7f, 0, true, 0.3f);
            AudioFX.Play("slam", 0.5f, 0.2f);
        }
    }

    /// <summary>Boss savaşlarını ve sahne geçişlerini kolaylaştıran yardımcılar.</summary>
    public static class Story
    {
        /// <summary>Boss'u sahneye getirir, can barını açar, ölene kadar bekler.</summary>
        public static IEnumerator BossFight(BossAI boss, string objective)
        {
            boss.alerted = true;
            if (GameManager.I.state != GameManager.State.Cutscene) { UI.I.Letterbox(false); PostFX.I?.SetCinematic(false); }   // dövüşte sinema bantları asla kalmasın
            UI.I.SetBoss(boss.unit);
            CameraRig.BossFocus = boss.unit;   // arena: geniş açı serbest kamera
            // WoW raid tarzı: ilk evre geçişinde 20 sn bire bir düello (Aldric kenara çekilir)
            System.Action<int> duel = ph => { if (ph == 1) ArslanAI.StartDuel(boss.unit, 20f); };
            boss.onPhase += duel;
            UI.I.SetObjective(objective);
            string prevMusic = AudioFX.BaseTheme;
            AudioFX.PlayMusic(GameManager.I != null && GameManager.I.Chapter >= GameManager.ChapterNames.Length - 1 ? "final" : "boss");
            while (boss != null && !boss.unit.Dead) yield return null;
            CameraRig.BossFocus = null; BossAI.SafeSpots.Clear(); BossAI.MarkOn = false;   // yarıda kalan mekanik kalmasın
            if (boss != null) boss.onPhase -= duel;
            ArslanAI.EndDuel();
            if (boss != null) DispelAdds(boss.unit.Pos);
            UI.I.SetBoss(null);
            CameraRig.I.HitStop(0.2f);
            PostFX.I?.Flash(1.5f);
            Time.timeScale = 0.35f;
            yield return new WaitForSecondsRealtime(1.2f);
            Time.timeScale = GameManager.Speed;
            // Boss'un son sözleri
            var dl = boss != null ? boss.DefeatLines() : null;
            if (dl != null && UI.I != null) { bool dd = false; UI.I.Dialogue(dl, () => dd = true); while (!dd) yield return null; }
            // Hazine sandığı: açılıp ganimet alınana kadar bekle (yön oku sandığı gösterir)
            var chest = BossChest.Last;
            if (chest != null && !chest.taken)
            {
                UI.I.SetObjective("Open the treasure chest");
                GameManager.I.current?.SetGuide(chest.transform.position);
                // Kilitlenmesin: yaklaşınca (4.5 m) ya da 30 sn sonra sandık kendiliğinden açılır
                float tw = 0f;
                while (chest != null && !chest.taken)
                {
                    tw += Time.deltaTime;
                    if (!chest.opened && (tw > 30f || (Hero.I != null && KS.FlatDist(Hero.I.unit.Pos, chest.transform.position) < 4.5f))) chest.ForceOpen();
                    yield return null;
                }
                GameManager.I.current?.SetGuide(null);
                BossChest.Last = null;
            }
            // Zafer: boss müziği söner, bölümün kendi müziğine dönülür (son bölümün finali kendi müziğini seçer)
            if (!string.IsNullOrEmpty(prevMusic) && prevMusic != "boss" && prevMusic != "final") AudioFX.PlayMusic(prevMusic);
        }

        /// <summary>Boss ölünce çevresindeki yardımcılar duman içinde dağılır (WoW: efendisi düşen yardımcılar kaçar).</summary>
        public static void DispelAdds(Vector3 bossPos)
        {
            foreach (var u in Unit.All.ToArray())
            {
                if (u == null || u.Dead || u.team != Team.Enemy || u.immovable || u.isBoss) continue;
                bool near = World.ArenaCenter.HasValue ? KS.FlatDist(u.Pos, World.ArenaCenter.Value) < World.ArenaRadius + 14f : KS.FlatDist(u.Pos, bossPos) < 26f;
                if (!near) continue;
                Fx.Burst(u.Pos + Vector3.up * 0.6f, new Color(0.35f, 0.32f, 0.38f, 0.85f), 22, 2.5f, 0.6f, 0.9f, -0.4f, false, 0.5f);
                FloatingText.Show(u.Pos + Vector3.up * (u.hpBarHeight + 0.2f), "Flees!", new Color(0.85f, 0.85f, 0.85f), 0.8f);
                Object.Destroy(u.gameObject);
            }
        }

        /// <summary>Boss'un gelişi: ışık sütunu + kükreme + kısa sarsıntı.</summary>
        public static void Entrance(Unit u, Color c)
        {
            Fx.Pillar(u.Pos, c, 14f, 1.2f, 2.5f);
            PackFx.Spawn("boss_enter", u.Pos, 0.55f, 4f);
            PackFx.Spawn("ground_hit", u.Pos, 2f, 3f);
            AudioFX.Play("encounter", 0.8f, 0);
            Fx.Shockwave(u.Pos, c, 6f, 0.6f);
            CameraRig.I.Shake(0.35f, 0.8f);
            AudioFX.Play("roar", 1f, 0);
        }
    }
}
