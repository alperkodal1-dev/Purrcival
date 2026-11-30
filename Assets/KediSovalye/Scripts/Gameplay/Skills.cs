using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Birden fazla karakterin kullandığı güçlü yetenekler.</summary>
    public static class Skills
    {
        /// <summary>
        /// Aldric'in ultisi — "Aslan'ın Alevi": kılıcı yere saplar, etrafına 3 dalga halinde yayılan alev halkası çıkarır.
        /// Çok yüksek hasar + yanma + geri itme. Hem oynanabilir Aldric hem çağrılan Aldric kullanır.
        /// </summary>
        public static IEnumerator FireNova(Unit caster, float baseDamage, Team targetTeam, float radius = 7f)
        {
            if (caster == null || caster.Dead) yield break;
            caster.rig.Play("slam", 1.6f);
            AudioFX.Play("roar", 0.8f, 0);
            // Kılıcı kaldırma anı: etrafında alev toplanır
            var gather = Fx.Loop(caster.transform, new Vector3(0, 1.5f, 0), new Color(1f, 0.55f, 0.15f), 60, 2.5f, 0.35f, 0.5f, 0.6f, 2.2f);
            yield return new WaitForSeconds(0.75f);
            if (gather) gather.Stop();
            if (caster == null || caster.Dead) yield break;

            // Kılıç yere saplanır
            var center = caster.Pos + caster.transform.forward * 0.8f;
            CameraRig.I.Shake(0.5f, 0.6f);
            AudioFX.Play("slam", 1f, 0);
            AudioFX.Play("fire", 0.9f, 0);
            PackFx.Spawn("fire_nova", center, 2f, 4f);
            Fx.FlashLight(center + Vector3.up, new Color(1f, 0.6f, 0.2f), 10f, 16f, 1.5f);
            Fx.Pillar(center, new Color(1f, 0.5f, 0.15f), 10f, 1f, 1.8f);
            var hit = new HashSet<Unit>();
            float[] rings = { radius * 0.45f, radius * 0.75f, radius };
            float[] mult = { 1.6f, 1.3f, 1.1f };
            for (int i = 0; i < rings.Length; i++)
            {
                float r = rings[i];
                Fx.Shockwave(center, new Color(1f, 0.45f, 0.1f), r, 0.55f);
                Fx.Shockwave(center, new Color(1f, 0.85f, 0.4f), r * 0.85f, 0.45f);
                // Halka boyunca yükselen alevler
                int n = Mathf.RoundToInt(10 + r * 4);
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2 / n;
                    var p = center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r;
                    Fx.Burst(p + Vector3.up * 0.3f, new Color(1f, 0.5f + Random.value * 0.3f, 0.1f), 6, 2.5f, 0.55f, 0.7f, -1.2f, false, 0.3f);
                }
                foreach (var u in Unit.InRadius(center, r, targetTeam))
                {
                    float dmg = baseDamage * mult[i] * (hit.Contains(u) ? 0.5f : 1f);
                    u.TakeDamage(dmg, caster, !hit.Contains(u));
                    u.SetBurn(baseDamage * 0.25f, 4f, caster);
                    if (!u.isBoss)
                    {
                        var push = (u.Pos - center).Flat().normalized * 1.6f;
                        u.transform.position = World.Resolve(u.Pos + push, u.radius);
                    }
                    hit.Add(u);
                }
                CameraRig.I.Shake(0.25f, 0.25f);
                yield return new WaitForSeconds(0.18f);
            }
            // Yerde birkaç saniye yanan alev izi
            for (int k = 0; k < 8; k++)
            {
                float a = Random.value * Mathf.PI * 2, d = Random.Range(1f, radius);
                var p = center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d;
                var go = new GameObject("yerAlevi");
                go.transform.position = p;
                Fx.Loop(go.transform, Vector3.zero, new Color(1f, 0.5f, 0.12f), 14, 1.2f, 0.4f, 0.8f, -0.6f, 0.4f);
                Object.Destroy(go, 3f);
            }
        }

        /// <summary>
        /// Aldric'in "Kutsal Lütuf"u: gökten altın ışık huzmesi iner, müttefiki iyileştirir ve kısa süre korur.
        /// </summary>
        public static IEnumerator HolyHeal(Unit caster, Unit ally, float healPct, bool emergency)
        {
            if (caster == null || ally == null || ally.Dead || caster.Dead) yield break;
            caster.FaceInstant(ally.Pos - caster.Pos);
            caster.rig.Play("cast", 1f);
            AudioFX.Play("heal", 0.9f, 0);
            // Aldric'ten müttefike uzanan altın ışık şeridi
            for (int i = 0; i < 8; i++)
            {
                var p = Vector3.Lerp(caster.Pos + Vector3.up * 2.4f, ally.Pos + Vector3.up * 1f, i / 7f);
                Fx.Burst(p, KS.Hex("ffe08a"), 6, 0.8f, 0.35f, 0.6f, -0.3f, true, 0.1f);
            }
            yield return new WaitForSeconds(0.35f);
            if (ally == null || ally.Dead) yield break;
            Fx.Pillar(ally.Pos, KS.Hex("fff1a8"), 12f, 1.2f, emergency ? 2.2f : 1.5f);
            Fx.Burst(ally.Pos + Vector3.up, KS.Hex("ffe08a"), emergency ? 60 : 35, 2.5f, 0.3f, 1.3f, -0.6f, true, 0.6f);
            Fx.Shockwave(ally.Pos, KS.Hex("ffd56b"), emergency ? 4f : 2.5f, 0.5f);
            PackFx.Spawn("heal_aura", ally.Pos, 1f, 3f, ally.transform);
            PackFx.Spawn("heal_circle", ally.Pos + Vector3.up * 0.05f, 1f, 3f);
            ally.Heal(ally.maxHp * healPct);
            ally.shieldTime = Mathf.Max(ally.shieldTime, emergency ? 4f : 2f);
            ShieldBubble.Attach(ally, emergency ? 4f : 2f, KS.Hex("ffe48a"));
            FloatingText.Show(caster.Pos + Vector3.up * 3.6f, emergency ? "Hold on, little knight!" : "The light is with you!", KS.Hex("ffe08a"), 1f);
        }

        /// <summary>
        /// Ejderha nefesi: önüne konik alev, belirtilen süre boyunca. Hedefi yavaşça takip eder (kaçılabilir).
        /// </summary>
        public static IEnumerator FlameBreath(Unit caster, Transform mouth, Team targetTeam, float duration, float range, float angle,
            float tickDamage, Color fire, float turnSpeedDeg = 25f, float spinDegPerSec = 0f)
        {
            if (caster == null || caster.Dead) yield break;
            var t0 = Unit.Nearest(caster.Pos, targetTeam, 60f);
            if (t0 != null) caster.FaceInstant(t0.Pos - caster.Pos);

            // Uyarı konisi (1.2 sn): oyuncuya kaçma fırsatı
            var tele = new GameObject("nefesUyari");
            tele.transform.position = caster.Pos + Vector3.up * 0.06f;
            tele.transform.rotation = Quaternion.LookRotation(caster.transform.forward);
            tele.AddComponent<MeshFilter>().sharedMesh = MeshGen.Arc(1.5f, range, -angle / 2, angle / 2);
            var mr = tele.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAlpha(new Color(1f, 0.3f, 0.1f, 0.55f));
            tele.AddComponent<TelegraphFx>().Init(mr.sharedMaterial, new Color(1f, 0.3f, 0.1f, 0.55f), 1.2f, 1f);
            caster.rig.Play("cast", duration + 1.4f);
            AudioFX.Play("roar", 1f, 0);
            yield return new WaitForSeconds(1.2f);

            // Alev akışı
            var stream = new GameObject("alevNefesi");
            stream.transform.SetParent(caster.transform, false);
            stream.transform.localPosition = mouth != null ? caster.transform.InverseTransformPoint(mouth.position) : new Vector3(0, 2.5f, 1.5f);
            var ps = stream.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = range / 14f;
            main.startSpeed = 14f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startColor = new ParticleSystem.MinMaxGradient(fire, Color.Lerp(fire, Color.white, 0.6f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 800;
            var em = ps.emission; em.rateOverTime = 160;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = angle * 0.42f; sh.radius = 0.3f;
            stream.transform.localRotation = Quaternion.Euler(12, 0, 0);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2.2f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(fire, 0.3f), new GradientColorKey(fire * 0.4f, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            stream.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat.FxAdd(Color.white, Tex.SoftDot());
            ps.Play();
            var light = new GameObject("nefesIsik").AddComponent<Light>();
            light.transform.SetParent(stream.transform, false);
            light.transform.localPosition = Vector3.forward * range * 0.4f;
            light.type = LightType.Point; light.color = fire; light.range = range; light.intensity = 4f; light.shadows = LightShadows.None;

            float t = 0, tick = 0;
            while (t < duration && caster != null && !caster.Dead)
            {
                float dt = Time.deltaTime;
                t += dt; tick -= dt;
                // Dönerek püskürtme (spin): hedef takip edilmez, sabit hızla etrafında döner
                if (spinDegPerSec != 0f) { caster.transform.Rotate(0, spinDegPerSec * dt, 0, Space.World); }
                // Hedefe yavaşça dön (oyuncu yana kaçarak kurtulabilir)
                var target = spinDegPerSec != 0f ? null : Unit.Nearest(caster.Pos, targetTeam, 60f);
                if (target != null)
                {
                    var want = Quaternion.LookRotation((target.Pos - caster.Pos).Flat());
                    caster.transform.rotation = Quaternion.RotateTowards(caster.transform.rotation, want, turnSpeedDeg * dt);
                }
                light.intensity = 3.5f + Mathf.Sin(t * 30f) * 0.8f;
                if (tick <= 0)
                {
                    tick = 0.2f;
                    foreach (var u in Unit.InCone(caster.Pos, caster.transform.forward, range, angle, targetTeam))
                    {
                        u.TakeDamage(tickDamage, caster, false);
                        u.SetBurn(tickDamage * 0.6f, 2.5f, caster);
                    }
                    CameraRig.I.Shake(0.06f, 0.2f);
                }
                yield return null;
            }
            if (ps) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Object.Destroy(stream, 2f);
        }
    }
}
