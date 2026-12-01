using System.Collections;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Prosedürel iskelet + animasyon. Modeller koddan kurulur, Rig onları canlandırır:
    /// bekleme (nefes), koşma, saldırı, dönme, büyü, darbe alma, ölüm.
    /// İleride gerçek FBX + Animator kullanılırsa bu sınıf devre dışı bırakılabilir.
    /// </summary>
    public class Rig : MonoBehaviour
    {
        public Transform model, hips, torso, head, armL, armR, legL, legR, weapon, gripTarget;
        public Transform[] tail;
        public Cape cape;
        public bool aimL = true, aimR = true;
        public Animator animator;        // Gerçek model (Mixamo vb.) kullanılırsa
        public bool externalWeapon;
        public Transform backSocket;
        public MeshRenderer crownGem;   // Mühür kazanılınca parlar     // Büyük kılıçlar savaş dışında sırtta taşınır
        public bool sheathed;
        System.Collections.Generic.HashSet<string> animParams;
        public float scale = 1f;
        public float armLength = 0.42f;

        public Vector3 weaponIdlePos = new Vector3(0, 0.3f, 0.3f);
        public Vector3 weaponIdleEuler = Vector3.zero;

        // Durum
        [HideInInspector] public float speed01;
        public string action = "";
        float actionT, actionDur;
        bool dead;
        float deadT;
        float hitT = 1f;
        float phase;
        // Gerçek (animatörlü) modeller için gövde dinamiği: virajda eğilme, hızlanma/durmada öne-arkaya yaslanma
        float lastYaw, yawVel, lastSpeed, accel, bank, pitchLean;
        bool dynInit;
        /// <summary>Koşu klibinin doğal hızına karşılık gelen speed01 (ayak kaymasın diye animasyon hızı buna göre ölçeklenir).</summary>
        public float strideRef = 0.9f;
        /// <summary>Sinematik için gövdeyi aşağı indirme (ör. diz çökmüşten kalkarken 0.55 → 0).</summary>
        public float poseDrop;
        float idleSeed;

        Vector3 hipsBase, torsoBase, headBase;

        void Awake()
        {
            idleSeed = Random.value * 10f;
        }

        public void CaptureBase()
        {
            if (hips) hipsBase = hips.localPosition;
            if (torso) torsoBase = torso.localPosition;
            if (head) headBase = head.localPosition;
        }

        public void Play(string act, float dur)
        {
            if (dead) return;
            action = act; actionT = 0; actionDur = dur;
            if (animator)
            {
                string trig = act == "cast" ? "Cast" : act == "spin" ? "Spin" : act == "dash" ? "Dash" : act == "victory" ? "Victory" : act == "interact" ? "Interact" : "Attack";
                Trigger(trig);
            }
        }

        void Trigger(string name)
        {
            if (!animator) return;
            if (animParams == null)
            {
                animParams = new System.Collections.Generic.HashSet<string>();
                foreach (var p in animator.parameters) animParams.Add(p.name);
            }
            if (animParams.Contains(name)) animator.SetTrigger(name);
        }

        public bool Busy => action != "" && actionT < actionDur;

        /// <summary>
        /// Kılıcı sırta tak (true) ya da ele al (false). Animasyonlu: kılıç omzun üstünden yay çizerek sırta oturur / sırttan çekilir.
        /// instant: anında (bölüm başı, ara sahne).
        /// </summary>
        public void SetSheathed(bool s, bool instant = false)
        {
            if (backSocket == null || weapon == null || sheathed == s) return;
            sheathed = s;
            // İkinci el silahı (kedinin sol hançeri): sol kalçaya / sol ele
            if (offhand != null && offhandBack != null)
            {
                var oPos = offhand.position; var oRot = offhand.rotation;
                offhand.SetParent(s ? offhandBack : offhandHome, false);
                offhand.localPosition = s ? Vector3.zero : offhandHomePos; offhand.localRotation = s ? Quaternion.identity : offhandHomeRot;
                if (!instant && gameObject.activeInHierarchy) StartCoroutine(SlideTo(offhand, oPos, oRot, s ? 0.4f : 0.28f));
            }
            if (sheathCo != null) { StopCoroutine(sheathCo); sheathCo = null; }
            var startW = weapon.position; var startR = weapon.rotation;
            var root = transform;
            var localStart = root.InverseTransformPoint(startW); var localStartR = Quaternion.Inverse(root.rotation) * startR;
            weapon.SetParent(s ? backSocket : (weaponHome != null ? weaponHome : torso), false);
            if (s) { weapon.localPosition = Vector3.zero; weapon.localRotation = Quaternion.identity; }
            else if (weaponHome != null) { weapon.localPosition = weaponHomePos; weapon.localRotation = weaponHomeRot; }
            else { weapon.localPosition = weaponIdlePos; weapon.localRotation = Quaternion.Euler(weaponIdleEuler); }
            if (!instant && gameObject.activeInHierarchy)
                sheathCo = StartCoroutine(offhand != null ? SlideTo(weapon, startW, startR, s ? 0.4f : 0.28f)   // hançer: kalçaya kısa hareket
                                                          : SheathMove(localStart, localStartR, s ? 0.5f : 0.32f));   // kılıç: omuz üstünden sırta
        }

        Coroutine sheathCo;
        /// <summary>İkinci el silahı (iki hançer): sol el yuvası, savaş dışında sol kalça yuvası.</summary>
        public Transform offhand, offhandBack;
        Transform offhandHome; Vector3 offhandHomePos; Quaternion offhandHomeRot;
        public void SetOffhand(Transform socket, Transform back)
        {
            offhand = socket; offhandBack = back; offhandHome = socket.parent;
            offhandHomePos = socket.localPosition; offhandHomeRot = socket.localRotation;
        }

        /// <summary>Silahı eski dünya pozundan yeni yuvasına kısa yayla kaydırır (kalçaya takma / çekme).</summary>
        IEnumerator SlideTo(Transform w, Vector3 fromW, Quaternion fromR, float dur)
        {
            var endP = w.localPosition; var endR = w.localRotation;
            var root = transform;
            var lp = root.InverseTransformPoint(fromW); var lr = Quaternion.Inverse(root.rotation) * fromR;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (w == null) yield break;
                float e = t / dur; e = e * e * (3f - 2f * e);
                var par = w.parent;
                w.position = Vector3.Lerp(root.TransformPoint(lp), par.TransformPoint(endP), e) + root.up * Mathf.Sin(e * Mathf.PI) * 0.12f * scale;
                w.rotation = Quaternion.Slerp(root.rotation * lr, par.rotation * endR, e);
                yield return null;
            }
            if (w != null) { w.localPosition = endP; w.localRotation = endR; }
        }

        /// <summary>Kılıcın eski yerinden (karaktere göre) yeni yuvasına, omuz üstünden geçen yayla geçişi.</summary>
        IEnumerator SheathMove(Vector3 localStart, Quaternion localStartR, float dur)
        {
            var root = transform;
            var endLocalPos = weapon.localPosition; var endLocalRot = weapon.localRotation;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (weapon == null) yield break;
                float k = t / dur, e = k * k * (3f - 2f * k);
                var from = root.TransformPoint(localStart); var fromR = root.rotation * localStartR;
                // Hedef: yuvadaki gerçek yer (kemikler oynasa da doğru)
                var par = weapon.parent;
                var to = par.TransformPoint(endLocalPos); var toR = par.rotation * endLocalRot;
                // Omuz üstü kontrol noktası: kabzanın sağ omuzdan geçtiği an kılıç dik durur
                var shoulder = root.position + root.up * (1.25f * scale) + root.right * (0.25f * scale) - root.forward * (0.05f * scale);
                var a = Vector3.Lerp(from, shoulder, e); var b = Vector3.Lerp(shoulder, to, e);
                weapon.position = Vector3.Lerp(a, b, e);
                var upR = Quaternion.LookRotation(-root.forward, root.up);   // kılıç ekseni (+Y) yukarıda: uç gökyüzüne
                weapon.rotation = e < 0.5f ? Quaternion.Slerp(fromR, upR, e * 2f) : Quaternion.Slerp(upR, toR, (e - 0.5f) * 2f);
                yield return null;
            }
            if (weapon != null) { weapon.localPosition = endLocalPos; weapon.localRotation = endLocalRot; }
            sheathCo = null;
        }

        Transform weaponHome;
        Vector3 weaponHomePos;
        Quaternion weaponHomeRot;

        /// <summary>Gerçek modellerde kılıcın ana yuvası (el kemiği) — sırttan çekince oraya döner.</summary>
        public void SetWeaponHome(Transform home)
        {
            weaponHome = home;
            if (weapon != null) { weaponHomePos = weapon.localPosition; weaponHomeRot = weapon.localRotation; }
        }

        public void Hit() { hitT = 0f; Trigger("Hit"); }

        public void Die() { dead = true; deadT = 0f; action = ""; Trigger("Die"); }

        /// <summary>Yere düşüp (Die klibi) sonra kalkma: animatörü baştan başlatır.</summary>
        public void GetUp() { Revive(); if (animator) { animator.Rebind(); animator.Update(0f); } }

        public void Revive() { dead = false; model.localRotation = Quaternion.identity; model.localPosition = Vector3.zero; }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            phase += dt * Mathf.Lerp(2f, 11f, speed01);
            hitT += dt;

            if (animator)
            {
                if (animParams == null) Trigger("_");
                if (animParams.Contains("Speed")) animator.SetFloat("Speed", speed01);
                if (action != "") { actionT += dt; if (actionT >= actionDur) action = ""; }
                float sp = action == "spin" ? KS.EaseInOut(Mathf.Clamp01(actionT / actionDur)) * 720f : 0f;

                // Ayak kaymasın: koşarken animasyon hızı gerçek hıza bağlı (yavaş yürürken adım da yavaş);
                // vuruş/büyü gibi eylemlerde normal hız
                if (!dead)
                    animator.speed = action == "" && speed01 > 0.3f ? Mathf.Clamp(speed01 / strideRef, 0.7f, 1.25f) : 1f;

                // Gövde dinamiği: dönüş hızına göre viraja eğilme, ivmeye göre öne/arkaya yaslanma (yaylı, yumuşak)
                float yaw = transform.eulerAngles.y;
                if (!dynInit) { lastYaw = yaw; lastSpeed = speed01; dynInit = true; }
                float yv = Mathf.DeltaAngle(lastYaw, yaw) / dt; lastYaw = yaw;
                yawVel = Mathf.Lerp(yawVel, yv, dt * 8f);
                float av = (speed01 - lastSpeed) / dt; lastSpeed = speed01;
                accel = Mathf.Lerp(accel, av, dt * 6f);
                float wantBank = dead || action != "" ? 0f : Mathf.Clamp(-yawVel * 0.035f * speed01, -11f, 11f);
                float wantPitch = dead || action != "" ? 0f : Mathf.Clamp(accel * 3.5f, -6f, 7f) + speed01 * 3f;
                bank = Mathf.Lerp(bank, wantBank, dt * 7f);
                pitchLean = Mathf.Lerp(pitchLean, wantPitch, dt * 6f);
                if (model)
                {
                    model.localRotation = Quaternion.Euler(pitchLean, sp, bank);
                    // Adım ritminde çok hafif inip kalkma (animasyonun üstüne ağırlık hissi)
                    if (!dead) model.localPosition = new Vector3(0, -Mathf.Abs(Mathf.Sin(phase)) * 0.015f * scale * speed01 - poseDrop, 0);
                }
                if (dead && !animParams.Contains("Die"))
                {
                    deadT += dt;
                    model.localRotation = Quaternion.Euler(0, 0, 85f * KS.EaseInOut(Mathf.Clamp01(deadT / 0.6f)));
                }
                return;
            }

            if (dead)
            {
                deadT += dt;
                float k = KS.EaseInOut(Mathf.Clamp01(deadT / 0.6f));
                model.localRotation = Quaternion.Euler(0, 0, 85f * k);
                model.localPosition = new Vector3(-0.25f * k * scale, -Mathf.Max(0, deadT - 1.6f) * 0.4f, 0);
                return;
            }

            if (action != "")
            {
                actionT += dt;
                if (actionT >= actionDur) action = "";
            }
            float at = action != "" ? Mathf.Clamp01(actionT / actionDur) : 0f;

            // --- Gövde: nefes alma + koşu sallanması ---
            float t = Time.time + idleSeed;
            float breathe = Mathf.Sin(t * 2.2f) * 0.012f * scale;
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.06f * scale * speed01;
            float squash = 1f + Mathf.Sin(t * 2.2f) * 0.012f - Mathf.Abs(Mathf.Sin(phase)) * 0.03f * speed01;
            if (hips)
            {
                hips.localPosition = hipsBase + new Vector3(0, breathe + bob, 0);
                hips.localScale = new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash));
            }
            float lean = 8f * speed01;
            float twist = Mathf.Sin(phase) * 6f * speed01;
            float flinch = hitT < 0.25f ? Mathf.Sin(hitT / 0.25f * Mathf.PI) * -14f : 0f;

            Vector3 torsoEuler = new Vector3(lean + flinch, twist, 0);
            Vector3 wPos = weaponIdlePos;
            Vector3 wEuler = weaponIdleEuler + new Vector3(speed01 * 25f, 0, 0);
            float modelYaw = 0;

            switch (action)
            {
                case "attack":
                case "attack2":
                {
                    bool alt = action == "attack2";
                    float s = alt ? -1f : 1f;
                    // 0-0.4 kaldır, 0.4-0.65 vur, sonrası toparlan
                    if (at < 0.4f)
                    {
                        float k = KS.EaseInOut(at / 0.4f);
                        wPos = Vector3.Lerp(weaponIdlePos, weaponIdlePos + new Vector3(0.18f * s, 0.25f, -0.15f) * scale, k);
                        wEuler = Vector3.Lerp(weaponIdleEuler, new Vector3(-50, 0, 35 * s), k);
                        torsoEuler += new Vector3(-8 * k, -25 * s * k, 0);
                    }
                    else if (at < 0.65f)
                    {
                        float k = KS.EaseInOut((at - 0.4f) / 0.25f);
                        wPos = Vector3.Lerp(weaponIdlePos + new Vector3(0.18f * s, 0.25f, -0.15f) * scale, weaponIdlePos + new Vector3(-0.15f * s, -0.12f, 0.25f) * scale, k);
                        wEuler = Vector3.Lerp(new Vector3(-50, 0, 35 * s), new Vector3(105, 0, -30 * s), k);
                        torsoEuler += new Vector3(Mathf.Lerp(-8, 14, k), Mathf.Lerp(-25, 30, k) * s, 0);
                    }
                    else
                    {
                        float k = KS.EaseInOut((at - 0.65f) / 0.35f);
                        wPos = Vector3.Lerp(weaponIdlePos + new Vector3(-0.15f * s, -0.12f, 0.25f) * scale, weaponIdlePos, k);
                        wEuler = Vector3.Lerp(new Vector3(105, 0, -30 * s), weaponIdleEuler, k);
                        torsoEuler += new Vector3(Mathf.Lerp(14, 0, k), Mathf.Lerp(30, 0, k) * s, 0);
                    }
                    break;
                }
                case "cleave":
                {
                    // Geniş yatay savuruş
                    float k1 = KS.EaseInOut(Mathf.Clamp01(at / 0.35f));
                    float k2 = KS.EaseInOut(KS.Smooth01(0.35f, 0.6f, at));
                    float k3 = KS.EaseInOut(KS.Smooth01(0.6f, 1f, at));
                    float yaw = Mathf.Lerp(Mathf.Lerp(0, -70, k1), 80, k2);
                    yaw = Mathf.Lerp(yaw, 0, k3);
                    float side = Mathf.Lerp(Mathf.Lerp(0, 1, k1), 0.3f, k3);
                    wPos = weaponIdlePos + new Vector3(0, 0.05f, 0.1f) * scale * side;
                    wEuler = Vector3.Lerp(weaponIdleEuler, new Vector3(88, yaw, 0), Mathf.Max(k1 * (1 - k3), 0));
                    torsoEuler += new Vector3(6 * k2 * (1 - k3), yaw * 0.45f, 0);
                    break;
                }
                case "spin":
                {
                    modelYaw = KS.EaseInOut(at) * 720f;
                    wPos = weaponIdlePos + new Vector3(0.25f, 0.0f, 0.15f) * scale;
                    wEuler = new Vector3(90, 70, 0);
                    torsoEuler += new Vector3(10, 0, 0);
                    break;
                }
                case "cast":
                {
                    float up = Mathf.Sin(Mathf.Clamp01(at * 1.4f) * Mathf.PI * 0.5f) * (1 - KS.Smooth01(0.8f, 1f, at));
                    wPos = Vector3.Lerp(weaponIdlePos, weaponIdlePos + new Vector3(0, 0.45f, -0.05f) * scale, up);
                    wEuler = Vector3.Lerp(weaponIdleEuler, new Vector3(-8, 0, 0), up);
                    torsoEuler += new Vector3(-14 * up, 0, 0);
                    break;
                }
                case "slam":
                {
                    float k1 = KS.EaseInOut(Mathf.Clamp01(at / 0.55f));
                    float k2 = KS.EaseInOut(KS.Smooth01(0.55f, 0.7f, at));
                    float k3 = KS.EaseInOut(KS.Smooth01(0.75f, 1f, at));
                    wPos = weaponIdlePos + new Vector3(0, 0.5f * k1 - 0.6f * k2, -0.2f * k1 + 0.45f * k2) * scale * (1 - k3);
                    wEuler = Vector3.Lerp(Vector3.Lerp(weaponIdleEuler, new Vector3(-60, 0, 0), k1), new Vector3(115, 0, 0), k2);
                    wEuler = Vector3.Lerp(wEuler, weaponIdleEuler, k3);
                    torsoEuler += new Vector3(-15 * k1 + 30 * k2, 0, 0) * (1 - k3);
                    break;
                }
            }

            if (torso)
            {
                torso.localPosition = torsoBase;
                torso.localRotation = Quaternion.Euler(torsoEuler);
            }
            if (head)
            {
                float look = Mathf.Sin(t * 0.7f) * 6f * (1 - speed01);
                float tilt = Mathf.Sin(t * 0.45f) * 4f * (1 - speed01);
                head.localPosition = headBase;
                head.localRotation = Quaternion.Euler(-torsoEuler.x * 0.4f + Mathf.Sin(phase * 2) * 2f * speed01, look, tilt);
            }
            if (model) model.localRotation = Quaternion.Euler(0, modelYaw, 0);

            // Bacaklar
            float swing = Mathf.Sin(phase) * 38f * speed01;
            if (legL) legL.localRotation = Quaternion.Euler(swing, 0, 0);
            if (legR) legR.localRotation = Quaternion.Euler(-swing, 0, 0);

            // Silah
            if (weapon && !sheathed)
            {
                weapon.localPosition = wPos;
                weapon.localRotation = Quaternion.Euler(wEuler);
            }

            // Kollar
            float armSwing = Mathf.Sin(phase) * 30f * speed01;
            if (aimL && gripTarget && !sheathed) AimArm(armL, gripTarget.position + gripTarget.up * 0.03f * scale);
            else if (armL) { armL.localRotation = Quaternion.Euler(-armSwing + 10, 0, -14); armL.localScale = Vector3.one; }
            if (aimR && gripTarget && !sheathed) AimArm(armR, gripTarget.position - gripTarget.up * 0.05f * scale);
            else if (armR) { armR.localRotation = Quaternion.Euler(armSwing + 10, 0, 14); armR.localScale = Vector3.one; }

            // Kuyruk
            if (tail != null)
                for (int i = 0; i < tail.Length; i++)
                    if (tail[i])
                        tail[i].localRotation = Quaternion.Euler(-12f - i * 4f, Mathf.Sin(t * 3f - i * 0.6f) * (14f + 16f * speed01), 0);
        }

        void AimArm(Transform arm, Vector3 target)
        {
            if (!arm) return;
            var dir = target - arm.position;
            if (dir.sqrMagnitude < 1e-6f) return;
            var parentRot = arm.parent ? arm.parent.rotation : Quaternion.identity;
            // Kolun yerel "aşağı" ekseni hedefe baksın; omuz yönü gövdeyi takip etsin
            var world = Quaternion.LookRotation(dir.normalized, parentRot * Vector3.right) * Quaternion.Euler(-90, 0, 0);
            arm.rotation = world;
            // Kolu mesafeye göre hafifçe uzat/kısalt (el kabzaya yetişsin)
            float parentScale = arm.parent ? Mathf.Max(0.0001f, arm.parent.lossyScale.y) : 1f;
            float len = dir.magnitude / Mathf.Max(0.01f, armLength * parentScale);
            arm.localScale = new Vector3(1, Mathf.Clamp(len, 0.7f, 1.3f), 1);
        }
    }
}
