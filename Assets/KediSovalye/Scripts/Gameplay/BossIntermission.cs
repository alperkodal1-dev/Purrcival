using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// WoW raid mekanikleri (BossAI'nin devamı):
    /// - PhaseBanner: evre geçişinde büyük raid uyarısı.
    /// - Intermission: boss arenanın ortasına çekilir, kalkan açılır (vurulamaz), yardımcılarını çağırır;
    ///   yardımcılar ölünce (en çok 25 sn) kalkan kırılır ve boss kısa süre sersemler (vurma fırsatı).
    /// Oyun mantığı (dokunulmazlık, çağrılanlar, süre) görselden ayrı tutulur: ileride ağ üzerinden eşlemek kolay olsun.
    /// </summary>
    public abstract partial class BossAI
    {
        protected void PhaseBanner(int ph)
        {
            UI.I?.RaidWarning(string.Format(Loc.T("PHASE {0}"), ph + 1));
        }

        protected IEnumerator Intermission(params Models.RatKind[] kinds)
        {
            busy = true;
            var purple = new Color(0.65f, 0.35f, 1f);
            UI.I?.RaidWarning(string.Format(Loc.T("{0} is shielded! Defeat the adds!"), Loc.T(unit.displayName)), purple, 3f);
            // Ortaya çekil (arena varsa)
            if (World.ArenaCenter.HasValue)
            {
                var c = World.ArenaCenter.Value; var from = unit.Pos;
                unit.FaceInstant(c - from);
                for (float k = 0; k < 1f; k += Time.deltaTime / 0.8f)
                {
                    transform.position = World.Resolve(Vector3.Lerp(from, c, KS.EaseInOut(k)), unit.radius);
                    if (unit.rig) unit.rig.speed01 = 1f;
                    yield return null;
                }
            }
            unit.invulnerable = 999f;
            var bubble = MakeBubble(purple);
            unit.rig.Play("cast", 1.2f);
            AudioFX.Play("roar", 0.9f, 0);
            yield return new WaitForSeconds(0.7f);
            var adds = new List<EnemyAI>();
            for (int i = 0; i < kinds.Length; i++)
            {
                float a = i * Mathf.PI * 2 / kinds.Length + Random.value * 0.5f;
                var p = World.Resolve(unit.Pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (unit.radius + 4f), 0.4f);
                var e = Spawn(kinds[i], p, 180, transform.parent);
                e.alerted = true; adds.Add(e);
                Fx.Burst(p + Vector3.up * 0.5f, purple, 20, 3f, 0.3f, 0.6f, 0, true);
            }
            float t0 = Time.time;
            while (Time.time - t0 < 25f && !unit.Dead)
            {
                bool any = false;
                foreach (var e in adds) if (e != null && !e.unit.Dead) { any = true; break; }
                if (!any) break;
                if (unit.rig) unit.rig.lookTarget = Target != null ? Target.transform : null;
                yield return null;
            }
            // Kalkan kırılır: kısa sersemleme (vurma fırsatı)
            unit.invulnerable = 0f;
            if (bubble) Destroy(bubble);
            Fx.Shockwave(unit.Pos, purple, unit.radius + 3f, 0.5f);
            Fx.Burst(unit.Pos + Vector3.up * unit.hpBarHeight * 0.5f, purple, 50, 5f, 0.3f, 0.9f, 0.5f, true, unit.radius);
            AudioFX.Play("crit", 0.9f, 0);
            CameraRig.I?.Shake(0.25f, 0.4f);
            UI.I?.RaidWarning(Loc.T("Shield broken! Strike now!"), new Color(1f, 0.85f, 0.3f), 2f);
            unit.Stun(3f);
            busy = false;
        }

        GameObject MakeBubble(Color c)
        {
            var go = new GameObject("bossKalkan");
            go.transform.SetParent(transform, false);
            float h = Mathf.Max(2f, unit.hpBarHeight);
            go.transform.localPosition = Vector3.up * h * 0.45f;
            go.transform.localScale = new Vector3(unit.radius * 2.6f + 1f, h * 1.05f, unit.radius * 2.6f + 1f) / Mathf.Max(0.01f, transform.lossyScale.x);
            go.AddComponent<MeshFilter>().sharedMesh = KS.Sphere;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAdd(c * 0.45f, Tex.SoftDot());
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<SpinSlow>();
            return go;
        }
    }

    public class SpinSlow : MonoBehaviour { void Update() => transform.Rotate(0, 35f * Time.deltaTime, 0); }
}
