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

        public static void SmokeBomb(Vector3 p)
        {
            PackFx.Spawn("smoke_bomb", p + Vector3.up * 0.5f, 1.5f, 3f);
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
            UI.I.SetBoss(boss.unit);
            UI.I.SetObjective(objective);
            AudioFX.PlayMusic(GameManager.I != null && GameManager.I.Chapter >= GameManager.ChapterNames.Length - 1 ? "final" : "boss");
            while (boss != null && !boss.unit.Dead) yield return null;
            UI.I.SetBoss(null);
            CameraRig.I.HitStop(0.2f);
            PostFX.I?.Flash(1.5f);
            Time.timeScale = 0.35f;
            yield return new WaitForSecondsRealtime(1.2f);
            Time.timeScale = 1f;
        }

        /// <summary>Boss'un gelişi: ışık sütunu + kükreme + kısa sarsıntı.</summary>
        public static void Entrance(Unit u, Color c)
        {
            Fx.Pillar(u.Pos, c, 14f, 1.2f, 2.5f);
            PackFx.Spawn("boss_enter", u.Pos, 1.5f, 4f);
            PackFx.Spawn("ground_hit", u.Pos, 2f, 3f);
            AudioFX.Play("encounter", 0.8f, 0);
            Fx.Shockwave(u.Pos, c, 6f, 0.6f);
            CameraRig.I.Shake(0.35f, 0.8f);
            AudioFX.Play("roar", 1f, 0);
        }
    }
}
