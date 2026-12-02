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

        /// <summary>Kalkan açıkken saniyede bir tüm arenaya verilen hasar (0 = yok) ve her saniye eklenen artış.
        /// Muhafız: minyonlar hızlı ölmezse dalgalar giderek ağırlaşır.</summary>
        protected float pulseDamage, pulseGrow;

        protected IEnumerator Intermission(params Models.RatKind[] kinds)
        {
            busy = true;
            var purple = new Color(0.65f, 0.35f, 1f);
            UI.I?.RaidWarning(string.Format(Loc.T(pulseDamage > 0f ? "{0}'s barrier pulses through the arena! Kill the adds fast!" : "{0} is shielded! Defeat the adds!"), Loc.T(unit.displayName)), purple, 3f);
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
            float t0 = Time.time, nextPulse = Time.time + 1.5f;
            while (Time.time - t0 < 25f && !unit.Dead)
            {
                if (pulseDamage > 0f && Time.time >= nextPulse)
                {
                    nextPulse += 1f;
                    float el = Time.time - t0, dmg = pulseDamage + pulseGrow * el;
                    var pc = World.ArenaCenter ?? unit.Pos;
                    Fx.Shockwave(unit.Pos, purple, World.ArenaCenter.HasValue ? World.ArenaRadius + 2f : 14f, 0.7f);
                    if (bubble) Fx.Burst(unit.Pos + Vector3.up * unit.hpBarHeight * 0.5f, purple, 12, 3f, 0.2f, 0.5f, 0, true, unit.radius);
                    AudioFX.Play("magic", 0.35f + Mathf.Min(0.4f, el * 0.02f), 0.1f);
                    CameraRig.I?.Shake(0.05f + Mathf.Min(0.15f, el * 0.008f), 0.2f);
                    foreach (var u in Unit.InRadius(pc, 60f, Team.Player)) u.TakeDamage(dmg, unit, false, true, true);
                }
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

        /// <summary>
        /// Gnasher ara evresi (kalkan yerine): arena kenarındaki komuta platformuna sıçrar, iki mancınık kahramanın
        /// altına uyarı daireli gülle yağdırır, aynı anda askerler gelir. Askerler ölünce ya da 20 sn sonra
        /// kahramanın yanına sert iner ve kısa sersemler (vurma fırsatı). Platformdayken vurulamaz.
        /// </summary>
        protected IEnumerator PlatformBarrage(params Models.RatKind[] kinds)
        {
            busy = true;
            var red = new Color(1f, 0.45f, 0.2f);
            var c = World.ArenaCenter ?? unit.Pos;
            float R = World.ArenaCenter.HasValue ? World.ArenaRadius : 12f;
            // Platform: kahramandan uzak taraf, kenara yakın
            var hp0 = Target != null ? Target.Pos : c + Vector3.back * 4f;
            var away = (c - hp0).Flat(); if (away.sqrMagnitude < 0.5f) away = Vector3.forward;
            away.Normalize();
            var standPos = World.ClampArena(c + away * Mathf.Max(3f, R - 2.6f), 1.5f); standPos.y = c.y;
            const float deck = 3.2f;
            UI.I?.RaidWarning(Loc.T("Gnasher leaps to his command platform! Dodge the catapults!"), red, 3.5f);
            var stand = BuildCommandStand(standPos, Quaternion.LookRotation(-away).eulerAngles.y, deck);

            // Sıçrayış (yay): kök konum platformun dibine, model deck yüksekliğine çıkar
            unit.invulnerable = 999f;
            unit.rig.Play("attack", 1f);
            AudioFX.Play("roar", 0.9f, 0);
            var from = unit.Pos;
            unit.FaceInstant(standPos - from);
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.9f)
            {
                transform.position = Vector3.Lerp(from, standPos, k);
                if (unit.rig) unit.rig.airY = Mathf.Lerp(0f, deck, k) + Mathf.Sin(k * Mathf.PI) * 3.5f;
                yield return null;
            }
            if (unit.rig) unit.rig.airY = deck;
            Fx.Burst(standPos + Vector3.up * deck, new Color(0.55f, 0.45f, 0.35f, 0.9f), 24, 3f, 0.3f, 0.6f, -0.3f, false, 1f);
            AudioFX.Play("slam", 0.7f, 0.1f);
            CameraRig.I?.Shake(0.15f, 0.25f);

            // İki mancınık arena kenarında (platformun iki yanında), askerler kenardan koşar
            var side = Vector3.Cross(Vector3.up, away).normalized;
            var cats = new List<Vector3>();
            foreach (var sx in new[] { -1f, 1f })
            {
                var cp = World.ClampArena(c + away * (R * 0.55f) + side * sx * (R * 0.75f), 1.5f); cp.y = c.y;
                var root = KS.Node("ArenaMancinik", stand.transform, cp);
                root.rotation = Quaternion.LookRotation((c - cp).Flat());
                if (Props.Fit("Catapult", root, cp, root.eulerAngles.y, 2.8f) == null)
                    KS.Part(root, KS.Cube, Mat.Lit(Color.white, 0, 0.25f, default, Tex.Wood()), new Vector3(0, 0.6f, 0), new Vector3(1.6f, 0.4f, 2.4f));
                Fx.Burst(cp + Vector3.up, new Color(0.6f, 0.5f, 0.4f, 0.8f), 18, 3f, 0.4f, 0.8f, -0.3f, false, 1f);
                cats.Add(cp + Vector3.up * 2.4f);
            }
            var adds = new List<EnemyAI>();
            for (int i = 0; i < kinds.Length; i++)
            {
                float a = i * Mathf.PI * 2 / kinds.Length + Random.value * 0.6f;
                var p = World.ClampArena(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R - 1.5f), 1f);
                var e = Spawn(kinds[i], World.Resolve(p, 0.4f), 180, transform.parent);
                e.alerted = true; adds.Add(e);
                Fx.Burst(p + Vector3.up * 0.5f, red, 18, 3f, 0.3f, 0.6f, 0, true);
            }

            // Gülle yağmuru: biri kahramanın altına (biraz önüne nişan), biri rastgele; askerler ölene dek ya da 20 sn
            float t0 = Time.time, nextShot = Time.time + 1.2f; int shot = 0;
            float dmg = 26f;
            while (Time.time - t0 < 20f && !unit.Dead)
            {
                bool any = false;
                foreach (var e in adds) if (e != null && !e.unit.Dead) { any = true; break; }
                if (!any && Time.time - t0 > 8f) break;   // askerler öldüyse en az 8 sn gülle (kaçma bölümü kısa kalmasın)
                if (Target != null) { unit.FaceInstant((Target.Pos - unit.Pos).Flat()); if (unit.rig) unit.rig.lookTarget = Target.transform; }
                if (Time.time >= nextShot && Target != null)
                {
                    nextShot = Time.time + 1.7f;
                    var tp = Target.Pos + Target.transform.forward * Random.Range(0.5f, 2f);
                    StartCoroutine(Cannonball(cats[shot % 2], World.ClampArena(tp, 1f), 2.4f, dmg));
                    if (shot % 2 == 1)
                    {
                        var rp = c + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)).normalized * Random.Range(1f, R - 2f);
                        StartCoroutine(Cannonball(cats[(shot + 1) % 2], World.ClampArena(rp, 1f), 2.4f, dmg));
                    }
                    // Platformdan mancınıklara emir: kolunu kaldırıp bağırır (Mixamo "Yelling Out" = interact), dokunulmazken konuşur
                    unit.rig.Play("interact", 1.4f);
                    AudioFX.Play("roar", 0.35f, 0.25f);
                    if (shot % 2 == 0) UI.I?.Toast(Loc.T(Speakers.Name("gnasher")) + ": " + Loc.T(FireOrders[(shot / 2) % FireOrders.Length]));
                    shot++;
                }
                yield return null;
            }

            // İniş: kahramanın yanına sert iniş (uyarılı), sonra sersem
            var land = Target != null ? World.ClampArena(Target.Pos + (unit.Pos - Target.Pos).Flat().normalized * 2.5f, unit.radius) : c;
            land.y = c.y;
            Fx.Telegraph(land, 3.5f, 1.1f * TelegraphMul, new Color(1f, 0.4f, 0.15f, 0.8f));
            yield return new WaitForSeconds(0.5f);
            unit.rig.Play("attack", 1f);
            var top = unit.Pos;
            float dur = 1.1f * TelegraphMul - 0.5f;
            for (float k = 0; k < 1f; k += Time.deltaTime / Mathf.Max(0.3f, dur))
            {
                transform.position = Vector3.Lerp(top, land, k);
                if (unit.rig) unit.rig.airY = Mathf.Lerp(deck, 0f, k) + Mathf.Sin(k * Mathf.PI) * 3f;
                yield return null;
            }
            if (unit.rig) unit.rig.airY = 0f;
            transform.position = World.Resolve(land, unit.radius);
            unit.invulnerable = 0f;
            Strike(land, 3.5f, 38, new Color(1f, 0.45f, 0.15f));
            CameraRig.I?.Shake(0.3f, 0.45f);
            foreach (var cp in cats) Fx.Burst(cp, new Color(1f, 0.55f, 0.15f), 30, 4f, 0.3f, 0.8f, -1f, true, 0.8f);
            if (stand) Destroy(stand, 0.2f);
            UI.I?.RaidWarning(Loc.T("Gnasher is dazed! Strike now!"), new Color(1f, 0.85f, 0.3f), 2f);
            unit.Stun(3f);
            busy = false;
        }

        static readonly string[] FireOrders = { "FIRE! Flatten that kitty!", "Load the stones! FIRE again!", "Hahaha! Dance, kitty, dance!", "Aim lower, you fools! FIRE!", "Nobody touches the captain! FIRE!" };

        /// <summary>Mancınık güllesi: yerde uyarı dairesi, yay çizen taş gülle, çarpınca toz + hasar.</summary>
        IEnumerator Cannonball(Vector3 from, Vector3 to, float r, float dmg)
        {
            float warn = 1.6f * TelegraphMul;
            Fx.Telegraph(to, r, warn, new Color(1f, 0.45f, 0.2f, 0.85f));
            yield return new WaitForSeconds(Mathf.Max(0f, warn - 1.1f));
            AudioFX.Play("swing", 0.6f, 0.15f);
            var rock = KS.Node("Gulle", transform.parent, from);
            KS.Part(rock, KS.Sphere, Mat.Lit(KS.Hex("4a4644"), 0.3f, 0.3f), Vector3.zero, Vector3.one * 0.7f);
            Fx.Loop(rock, Vector3.zero, new Color(1f, 0.55f, 0.2f, 0.7f), 14, 0.25f, 0.08f, 0.4f, 0f, 0.2f, true);
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                float k = t / 1.1f;
                rock.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 9f;
                rock.Rotate(300f * Time.deltaTime, 150f * Time.deltaTime, 0);
                yield return null;
            }
            Destroy(rock.gameObject);
            Fx.Burst(to + Vector3.up * 0.3f, new Color(0.55f, 0.48f, 0.4f, 0.9f), 28, 4f, 0.45f, 0.9f, -0.3f, false, 0.5f);
            Fx.Burst(to + Vector3.up * 0.3f, new Color(1f, 0.6f, 0.25f), 16, 5f, 0.18f, 0.6f, 2.5f, true, 0.3f);
            Fx.Shockwave(to, new Color(1f, 0.6f, 0.3f), r + 0.3f, 0.4f);
            AudioFX.Play("slam", 0.8f, 0.1f);
            if (Hero.I != null && KS.FlatDist(Hero.I.unit.Pos, to) < 6f) CameraRig.I?.Shake(0.2f, 0.3f);
            if (!unit.Dead) foreach (var u in Unit.InRadius(to, r, Team.Player)) u.TakeDamage(dmg, unit);
        }

        /// <summary>Koddan tahta komuta platformu: dört direk, güverte, korkuluk, merdiven, mor fare sancağı.</summary>
        GameObject BuildCommandStand(Vector3 pos, float yaw, float h)
        {
            var root = KS.Node("KomutaPlatformu", transform.parent, pos);
            root.rotation = Quaternion.Euler(0, yaw, 0);
            var wood = Mat.Lit(Color.white, 0, 0.25f, default, Tex.Wood());
            var dark = Mat.Lit(KS.Hex("3b2a1c"), 0, 0.2f);
            const float w = 4.2f;
            KS.Part(root, KS.Cube, wood, new Vector3(0, h - 0.15f, 0), new Vector3(w, 0.3f, w));
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                {
                    KS.Part(root, KS.Cube, dark, new Vector3(sx * (w / 2 - 0.25f), h / 2, sz * (w / 2 - 0.25f)), new Vector3(0.35f, h, 0.35f));
                    KS.Part(root, KS.Cube, dark, new Vector3(sx * (w / 2 - 0.25f), h + 0.5f, sz * (w / 2 - 0.25f)), new Vector3(0.18f, 1f, 0.18f));
                }
            // Çapraz destekler + korkuluk (arka ve yanlar; ön açık)
            foreach (var sx in new[] { -1f, 1f })
                KS.Part(root, KS.Cube, dark, new Vector3(sx * (w / 2 - 0.25f), h * 0.45f, 0), new Vector3(0.12f, 0.2f, w * 1.05f), new Vector3(28f, 0, 0));
            KS.Part(root, KS.Cube, dark, new Vector3(0, h + 0.85f, -(w / 2 - 0.25f)), new Vector3(w, 0.14f, 0.14f));
            foreach (var sx in new[] { -1f, 1f }) KS.Part(root, KS.Cube, dark, new Vector3(sx * (w / 2 - 0.25f), h + 0.85f, 0), new Vector3(0.14f, 0.14f, w));
            // Sancak direği + mor bez
            KS.Part(root, KS.Cylinder, dark, new Vector3(w / 2 - 0.3f, h + 2f, -(w / 2 - 0.3f)), new Vector3(0.1f, 2f, 0.1f));
            KS.Part(root, KS.Cube, Mat.Lit(KS.Hex("5b2a7a"), 0, 0.2f), new Vector3(w / 2 - 0.85f, h + 3.1f, -(w / 2 - 0.3f)), new Vector3(1f, 1.3f, 0.04f));
            // Ön merdiven
            for (int i = 0; i < 6; i++)
                KS.Part(root, KS.Cube, wood, new Vector3(0, (i + 0.5f) * h / 6f, w / 2 + 0.3f + (5 - i) * 0.45f), new Vector3(1.4f, 0.12f, 0.45f));
            Fx.Burst(pos + Vector3.up * h * 0.5f, new Color(0.6f, 0.5f, 0.4f, 0.8f), 30, 3f, 0.5f, 1f, -0.3f, false, 2f);
            World.Add(pos, w * 0.5f);
            return root.gameObject;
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
