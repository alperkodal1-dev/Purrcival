using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Koddan üretilen ses efektleri ve basit ortaçağ müziği.
    /// Gerçek sesler eklemek için Resources/Audio/{isim} koyman yeterli (ör. Resources/Audio/swing.wav) —
    /// varsa otomatik onları kullanır.
    /// </summary>
    public class AudioFX : MonoBehaviour
    {
        public static AudioFX I;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource sfx, music;
        const int SR = 22050;

        public static void Create()
        {
            if (I != null) return;
            var go = new GameObject("Audio");
            DontDestroyOnLoad(go);
            I = go.AddComponent<AudioFX>();
            I.Build();
        }

        void Build()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true; music.volume = 0.32f; music.playOnAwake = false;
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.loop = true; ambience.playOnAwake = false;
            ApplyVolumes();

            Reg("swing", () => Noise(0.18f, 900, 3200, 0.5f, sweepDown: true));
            Reg("hit", () => Mix(Tone(0.12f, 120, 60, 0.9f, Wave.Sine), Noise(0.08f, 300, 1200, 0.5f)));
            Reg("crit", () => Mix(Tone(0.2f, 180, 70, 1f, Wave.Sine), Noise(0.12f, 800, 4000, 0.6f)));
            Reg("spin", () => Noise(0.6f, 500, 2500, 0.4f, wobble: 14));
            Reg("heal", () => Arp(new[] { 523f, 659f, 784f, 1046f }, 0.09f, 0.35f, Wave.Sine));
            Reg("summon", () => Mix(Arp(new[] { 196f, 247f, 294f, 392f, 494f, 587f, 784f }, 0.12f, 0.6f, Wave.Triangle), Tone(1.4f, 60, 40, 0.6f, Wave.Sine)));
            Reg("chest", () => Arp(new[] { 784f, 988f, 1175f, 1568f }, 0.07f, 0.4f, Wave.Triangle));
            Reg("coin", () => Arp(new[] { 1318f, 1760f }, 0.06f, 0.3f, Wave.Square, 0.25f));
            Reg("levelup", () => Arp(new[] { 392f, 523f, 659f, 784f, 1046f }, 0.1f, 0.5f, Wave.Triangle));
            Reg("correct", () => Arp(new[] { 659f, 988f }, 0.1f, 0.5f, Wave.Sine));
            Reg("wrong", () => Tone(0.35f, 140, 110, 0.5f, Wave.Square, 0.25f));
            Reg("gate", () => Mix(Noise(1.2f, 80, 300, 0.5f), Tone(1.2f, 55, 45, 0.6f, Wave.Sine)));
            Reg("click", () => Tone(0.04f, 1200, 900, 0.25f, Wave.Sine));
            Reg("die", () => Tone(0.4f, 300, 90, 0.4f, Wave.Triangle));
            Reg("roar", () => Mix(Noise(0.8f, 150, 700, 0.6f, wobble: 6), Tone(0.8f, 90, 60, 0.5f, Wave.Saw, 0.3f)));
            Reg("magic", () => Mix(Tone(0.4f, 900, 300, 0.4f, Wave.Sine), Noise(0.3f, 2000, 5000, 0.2f)));
            Reg("slam", () => Mix(Tone(0.5f, 70, 30, 1f, Wave.Sine), Noise(0.4f, 100, 600, 0.7f)));
        }

        void Reg(string id, System.Func<AudioClip> make)
        {
            var pack = PackLinks.Sound(id);
            var custom = pack != null ? pack : Resources.Load<AudioClip>("Audio/" + id);
            clips[id] = custom != null ? custom : make();
        }

        public static void Play(string id, float vol = 0.7f, float pitchVar = 0.08f)
        {
            if (I == null || !SaveSystem.Data.sound) return;
            var c = PackLinks.Sound(id);
            if (c == null) I.clips.TryGetValue(id, out c);
            if (c == null) { c = Resources.Load<AudioClip>("Audio/" + id); if (c != null) I.clips[id] = c; }   // Resources/Audio/{id}
            if (!logged.Contains(id)) { logged.Add(id); Debug.Log($"[Ses] {id} → {(c ? c.name : "YOK")}"); }
            if (c == null) return;
            I.sfx.pitch = 1f + Random.Range(-pitchVar, pitchVar);
            I.sfx.PlayOneShot(c, vol * SaveSystem.Data.sfxVol);
        }

        // ------------------------------------------------------------------ Müzik: sakin ↔ savaş geçişi
        // Bölüm teması sakinken huzurlu müzik; düşmanlar saldırıya geçince savaş müziğine yumuşak geçiş.
        string baseTheme = "", playing = "";
        AudioSource musicB;           // Geçiş için ikinci kaynak
        float fade = 1f, combatHold, checkT;
        static readonly HashSet<string> NoCombat = new HashSet<string> { "boss", "final", "title", "ending", "gameover", "farewell", "arena_trial", "arena_battle", "arena_war", "arena_drums" };
        /// <summary>Arena dövüş müzikleri (kullanıcı 3.12: "gerilimli ve davullu"): OpenGameArt CC0 — Epic Trial (Eldritch Grim),
        /// Massive Battle (Eldritch Grim), War Theme (Spring Spring). Atıf gerekmez.</summary>
        // Kullanıcı (3.12): "müzik çok kötü, sakin bir davul müziği olsun sadece, WoW'daki gibi" → yalnız davul döngüsü
        // (Tools/audio/arena_drums.py ile sentezlendi: ağır savaş davulu, tomlar, yumuşak el davulu, salon yankısı)
        public static readonly string[] ArenaThemes = { "arena_drums" };

        AudioClip Resolve(string theme)
        {
            // Huzurlu müzikler orkestral (Resources/Audio/music_calm_*) önce gelir
            if (theme.StartsWith("calm_")) { var oc = Resources.Load<AudioClip>("Audio/music_" + theme); if (oc != null) return oc; }
            var epic = PackLinks.Music("epic_" + theme);           // Free Epic Fantasy Music Pack (orkestral) varsa
            if (epic != null) return epic;
            if (theme == "title") { var tc = Resources.Load<AudioClip>("Audio/music_title"); if (tc != null) return tc; }
            var c = PackLinks.Music(theme);
            if (c == null) c = Resources.Load<AudioClip>("Audio/music_" + theme);
            if (c == null && (theme == "final" || theme == "fight")) c = PackLinks.Music("boss") ?? Resources.Load<AudioClip>("Audio/music_boss");
            if (c == null && theme.StartsWith("calm_")) return Resolve(theme.Substring(5));
            if (c == null && theme.StartsWith("fight_")) return Resolve("fight");
            return c != null ? c : MakeMusic(theme);
        }

        static readonly HashSet<string> logged = new HashSet<string>();

        /// <summary>Resources/Audio/{id}1..{count} arasından rastgele biri (perde hafif değişir).</summary>
        public static void PlayVariant(string id, int count, float vol = 0.6f)
        {
            if (I == null || !SaveSystem.Data.sound) return;
            var c = Resources.Load<AudioClip>("Audio/" + id + Random.Range(1, count + 1));
            if (c == null) return;
            I.sfx.pitch = Random.Range(0.92f, 1.15f);
            I.sfx.PlayOneShot(c, vol * SaveSystem.Data.sfxVol);
        }

        public static void PlayClip(AudioClip c, float vol = 0.8f)
        {
            if (I == null || c == null || !SaveSystem.Data.sound) return;
            I.sfx.pitch = 1f;
            I.sfx.PlayOneShot(c, vol * SaveSystem.Data.sfxVol);
        }

        /// <summary>Şu an çalan bölüm teması (boss sonrası geri dönmek için).</summary>
        public static string BaseTheme => I != null ? I.baseTheme : "";

        public static void PlayMusic(string theme)
        {
            if (I == null) return;
            I.baseTheme = theme;
            I.combatHold = 0;
            I.CrossTo(NoCombat.Contains(theme) ? theme : "calm_" + theme, theme == "boss" || theme == "final" ? 0.3f : 1.2f);
        }

        void CrossTo(string theme, float seconds)
        {
            if (theme == playing) return;
            playing = theme;
            if (musicB == null) { musicB = gameObject.AddComponent<AudioSource>(); musicB.loop = true; musicB.playOnAwake = false; }
            // Eski kaynak B'ye, yeni parça A'da başlar; A yükselirken B söner
            (music, musicB) = (musicB, music);
            music.clip = Resolve(theme);
            music.volume = 0;
            music.mute = musicB.mute = !SaveSystem.Data.music;
            music.Play();
            Debug.Log($"[Müzik] {theme} → {(music.clip ? music.clip.name : "YOK")} | müzik açık: {SaveSystem.Data.music}, seviye: {SaveSystem.Data.musicVol:0.00}, dinleyici: {(Object.FindAnyObjectByType<AudioListener>() != null ? "var" : "YOK")}");
            fadeSpeed = 1f / Mathf.Max(0.05f, seconds);
            fade = 0f;
        }
        float fadeSpeed = 1f;

        void Update()
        {
            float target = 0.6f * SaveSystem.Data.musicVol;
            if (fade < 1f)
            {
                fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime * fadeSpeed);
                if (music) music.volume = target * fade;
                if (musicB) { musicB.volume = target * (1f - fade); if (fade >= 1f) musicB.Stop(); }
            }
            else if (music) music.volume = target;

            // Savaş algılama: kahramana yakın, saldırıya geçmiş düşman var mı?
            checkT -= Time.unscaledDeltaTime;
            if (checkT > 0 || NoCombat.Contains(baseTheme) || baseTheme == "") return;
            checkT = 0.5f;
            bool fight = false;
            var h = Hero.I;
            if (h != null && !h.unit.Dead)
                foreach (var u in Unit.All)
                {
                    if (u == null || u.Dead || u.team != Team.Enemy) continue;
                    if (KS.FlatDist(u.Pos, h.unit.Pos) > 15f) continue;
                    var ai = u.GetComponent<EnemyAI>();
                    if (ai != null && ai.alerted) { fight = true; break; }
                }
            if (fight && SaveSystem.Data.combatMusic) combatHold = 5f; else combatHold -= 0.5f;
            CrossTo(combatHold > 0 ? "fight_" + baseTheme : "calm_" + baseTheme, combatHold > 0 ? 0.8f : 3f);
        }

        public static void RefreshMute()
        {
            if (I == null) return;
            I.music.mute = !SaveSystem.Data.music;
            if (I.musicB) I.musicB.mute = !SaveSystem.Data.music;
            I.ApplyVolumes();
        }

        AudioSource ambience;
        void ApplyVolumes()
        {
            var d = SaveSystem.Data;
            if (fade >= 1f) music.volume = 0.6f * d.musicVol;
            if (musicB) musicB.mute = !d.music;
            if (ambience) { ambience.volume = 0.22f * d.sfxVol; ambience.mute = !d.sound; }
        }

        /// <summary>Bölüm ortam sesi (Resources/Audio/amb_{ad}); null/boş = sustur.</summary>
        public static void PlayAmbience(string name)
        {
            if (I == null || I.ambience == null) return;
            var clip = string.IsNullOrEmpty(name) ? null : Resources.Load<AudioClip>("Audio/amb_" + name);
            if (clip == I.ambience.clip && I.ambience.isPlaying) return;
            I.ambience.clip = clip;
            I.ApplyVolumes();
            if (clip != null) I.ambience.Play(); else I.ambience.Stop();
        }

        /// <summary>Ayak sesi: zemin türü bölüme göre (paket yoksa sessiz).</summary>
        public static string StepKind = "step_grass";
        public static void Step() { }   // Ayak sesleri kaldırıldı

        // ------------------------------------------------------------------ Sentez
        enum Wave { Sine, Square, Triangle, Saw }

        static float Osc(Wave w, float ph)
        {
            ph -= Mathf.Floor(ph);
            switch (w)
            {
                case Wave.Square: return ph < 0.5f ? 1 : -1;
                case Wave.Triangle: return 4f * Mathf.Abs(ph - 0.5f) - 1f;
                case Wave.Saw: return 2f * ph - 1f;
                default: return Mathf.Sin(ph * Mathf.PI * 2f);
            }
        }

        static AudioClip ToClip(float[] data, string name)
        {
            var c = AudioClip.Create(name, data.Length, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }

        static float[] ToneData(float dur, float f0, float f1, float vol, Wave w, float shape = 1f)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = Mathf.Lerp(f0, f1, t);
                ph += f / SR;
                float env = Mathf.Min(1, t * 40f) * Mathf.Pow(1 - t, 1.6f);
                d[i] = Osc(w, ph) * env * vol * shape;
            }
            return d;
        }

        AudioClip Tone(float dur, float f0, float f1, float vol, Wave w, float shape = 1f) => ToClip(ToneData(dur, f0, f1, vol, w, shape), "tone");

        static float[] NoiseData(float dur, float lo, float hi, float vol, bool sweepDown = false, float wobble = 0)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            float lp = 0, hp = 0, prev = 0;
            var rnd = new System.Random(n);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float cutoff = sweepDown ? Mathf.Lerp(hi, lo, t) : Mathf.Lerp(lo, hi, 0.5f + 0.5f * Mathf.Sin(t * wobble * Mathf.PI * 2));
                float a = Mathf.Clamp01(cutoff * 2f * Mathf.PI / SR);
                float x = (float)rnd.NextDouble() * 2 - 1;
                lp += a * (x - lp);
                hp = lp - prev; prev = lp;
                float env = Mathf.Min(1, t * 30f) * Mathf.Pow(1 - t, 1.3f);
                d[i] = Mathf.Lerp(lp, hp * 3f, 0.3f) * env * vol * 2.2f;
            }
            return d;
        }

        AudioClip Noise(float dur, float lo, float hi, float vol, bool sweepDown = false, float wobble = 0) => ToClip(NoiseData(dur, lo, hi, vol, sweepDown, wobble), "noise");

        AudioClip Arp(float[] notes, float step, float vol, Wave w, float shape = 1f)
        {
            float dur = step * notes.Length + 0.35f;
            int n = (int)(dur * SR);
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                var tone = ToneData(0.4f, notes[k], notes[k], vol, w, shape);
                int off = (int)(k * step * SR);
                for (int i = 0; i < tone.Length && off + i < n; i++) d[off + i] += tone[i];
            }
            return ToClip(d, "arp");
        }

        AudioClip Mix(AudioClip a, AudioClip b)
        {
            int n = Mathf.Max(a.samples, b.samples);
            var da = new float[a.samples]; a.GetData(da, 0);
            var db = new float[b.samples]; b.GetData(db, 0);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = (i < da.Length ? da[i] : 0) + (i < db.Length ? db[i] : 0);
            return ToClip(d, "mix");
        }

        /// <summary>Dorian modda yumuşak arp + bas + davul: bölüm temasına göre tempo/ton değişir.</summary>
        AudioClip MakeMusic(string theme)
        {
            float bpm = theme == "boss" ? 132 : theme == "temple" ? 78 : theme == "title" ? 84 : 96;
            float root = theme == "boss" ? 110f : theme == "temple" ? 146.83f : 130.81f;
            int bars = 8;
            float beat = 60f / bpm;
            float dur = bars * 4 * beat;
            int n = (int)(dur * SR);
            var d = new float[n];
            int[] scale = theme == "boss" ? new[] { 0, 1, 3, 5, 7, 8, 10, 12 } : new[] { 0, 2, 3, 5, 7, 9, 10, 12 };
            int[][] chords = theme == "boss"
                ? new[] { new[] { 0, 3, 7 }, new[] { 1, 5, 8 }, new[] { 0, 3, 7 }, new[] { -2, 2, 5 } }
                : new[] { new[] { 0, 3, 7 }, new[] { 5, 9, 12 }, new[] { 3, 7, 10 }, new[] { -2, 2, 5 } };
            var rnd = new System.Random(theme.GetHashCode());
            for (int bar = 0; bar < bars; bar++)
            {
                var ch = chords[bar % chords.Length];
                // Pad
                for (int k = 0; k < ch.Length; k++)
                {
                    float f = root * Mathf.Pow(2, ch[k] / 12f);
                    AddNote(d, bar * 4 * beat, 4 * beat, f, 0.05f, Wave.Triangle, 0.4f);
                }
                // Bas
                float bf = root * 0.5f * Mathf.Pow(2, ch[0] / 12f);
                for (int b = 0; b < 4; b += (theme == "boss" ? 1 : 2))
                    AddNote(d, (bar * 4 + b) * beat, beat * 0.9f, bf, 0.11f, Wave.Sine, 0.05f);
                // Arp/melodi
                int steps = theme == "temple" ? 4 : 8;
                for (int s = 0; s < steps; s++)
                {
                    if (rnd.NextDouble() < 0.18) continue;
                    int deg = ch[rnd.Next(ch.Length)] + (rnd.NextDouble() < 0.3 ? 12 : 0);
                    if (rnd.NextDouble() < 0.25) deg = scale[rnd.Next(scale.Length)];
                    float f = root * 2 * Mathf.Pow(2, deg / 12f);
                    AddNote(d, bar * 4 * beat + s * (4f * beat / steps), 4f * beat / steps * 1.6f, f, 0.045f, theme == "boss" ? Wave.Saw : Wave.Sine, 0.01f);
                }
                // Davul (savaş temalarında)
                if (theme != "temple" && theme != "title")
                    for (int b = 0; b < 4; b++)
                    {
                        AddDrum(d, (bar * 4 + b) * beat, b % 2 == 0 ? 0.16f : 0.07f, b % 2 == 0 ? 70f : 180f);
                        if (theme == "boss") AddDrum(d, (bar * 4 + b + 0.5f) * beat, 0.05f, 220f);
                    }
            }
            // Basit yankı
            int delay = (int)(beat * 0.75f * SR);
            for (int i = delay; i < n; i++) d[i] += d[i - delay] * 0.25f;
            // Döngü sınırında yumuşak geçiş
            for (int i = 0; i < 400 && i < n; i++) { float k = i / 400f; d[i] *= k; d[n - 1 - i] *= k; }
            return ToClip(d, "music_" + theme);
        }

        static void AddNote(float[] d, float start, float dur, float f, float vol, Wave w, float attack)
        {
            int s0 = (int)(start * SR), len = (int)(dur * SR);
            float ph = 0;
            for (int i = 0; i < len && s0 + i < d.Length; i++)
            {
                float t = (float)i / SR;
                ph += f / SR;
                float env = Mathf.Min(1, t / Mathf.Max(0.005f, attack)) * Mathf.Exp(-t * 1.8f / Mathf.Max(0.1f, dur));
                d[s0 + i] += (Osc(w, ph) + 0.3f * Osc(Wave.Sine, ph * 2)) * env * vol;
            }
        }

        static void AddDrum(float[] d, float start, float vol, float f)
        {
            int s0 = (int)(start * SR), len = (int)(0.18f * SR);
            float ph = 0;
            var rnd = new System.Random(s0);
            for (int i = 0; i < len && s0 + i < d.Length; i++)
            {
                float t = (float)i / len;
                ph += Mathf.Lerp(f * 1.8f, f, t) / SR;
                float env = Mathf.Pow(1 - t, 3);
                d[s0 + i] += (Mathf.Sin(ph * Mathf.PI * 2) * 0.8f + ((float)rnd.NextDouble() * 2 - 1) * 0.2f) * env * vol;
            }
        }
    }
}
