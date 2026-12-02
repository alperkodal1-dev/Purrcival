using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Savaş replikleri: fareler sinsi sinsi kıkırdar, şövalye yetenek atarken sert bir replik bağırır.
    /// Şimdilik yazı + (fareler için) kahkaha sesi. Seslendirme gelince her repliğe ses dosyası eklenir:
    /// Resources/Audio/vo_{anahtar}.ogg varsa yazıyla birlikte çalınır.
    /// </summary>
    public static class Barks
    {
        static float nextRat, nextHero;

        static readonly string[] RatLines =
        {
            "Hihihi!", "Too slow, kitty!", "Eeek-hehehe!", "Sneak attack!", "Got your tail!",
            "The king will reward me!", "Hehehe... over here!", "Squeak squeak, hahaha!"
        };

        /// <summary>Fare kıkırdaması (genel bekleme süreli; aynı anda hepsi gülmesin).</summary>
        public static void Rat(Unit u, float chance = 0.25f)
        {
            if (u == null || Time.time < nextRat || Random.value > chance) return;
            var nm = u.displayName ?? ""; if (nm.Contains("Whelp") || nm.Contains("Hatchling") || nm.Contains("Dragon")) return;   // ejderha yavruları fare gibi konuşmasın
            nextRat = Time.time + Random.Range(2.5f, 4.5f);
            AudioFX.PlayVariant("rat_laugh", 5, 0.55f);
            FloatingText.Show(u.Pos + Vector3.up * (u.hpBarHeight + 0.5f), RatLines[Random.Range(0, RatLines.Length)], KS.Hex("cfa6ff"), 0.85f);
        }

        // Yetenek → sert replikler
        static string[] HeroLines(string ability) => ability switch
        {
            "cleave" => new[] { "For Pawhaven!", "Feel my blade!", "Back, vermin!" },
            "spin" => new[] { "Stand back!", "Storm, rise!", "Surround me? Big mistake!" },
            "light" => new[] { "Light, guide me!", "I will not fall!" },
            "dash" => new[] { "Too slow!", "Moonlight, carry me!" },
            "ulti" => new[] { "Aldric, to my side!", "By the ancient oath!" },
            "combo" => new[] { "Together, Aldric!", "Moon and Oath!" },
            "lion_cleave" => new[] { "By the Lion!", "Kneel, beast!" },
            "shield_charge" => new[] { "Make way!", "Nothing stops me!" },
            "lion_onslaught" => new[] { "For Pawhaven!", "Stand and fall!" },
            "holy" => new[] { "Light, mend me!" },
            "fire_nova" => new[] { "BURN!", "Feel the Lion's flame!" },
            _ => null
        };

        /// <summary>Şövalye yetenek repliği (her seferinde değil, bekleme süreli).</summary>
        public static void Hero(Unit u, string ability)
        {
            if (u == null || Time.time < nextHero) return;
            var lines = HeroLines(ability);
            if (lines == null) return;
            bool big = ability == "ulti" || ability == "combo" || ability == "fire_nova";
            if (!big && Random.value > 0.6f) return;
            nextHero = Time.time + (big ? 1.5f : 3.5f);
            var line = lines[Random.Range(0, lines.Length)];
            // Yetenek repliği ekrana yazılmaz (amatör duruyordu); seslendirme varsa çalar
            var vo = Resources.Load<AudioClip>("Audio/vo_" + ability);
            if (vo != null) AudioFX.PlayClip(vo, 0.9f);
        }
    }
}
