using System;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Arena kaydı: hikâye kaydından tamamen ayrı (PlayerPrefs anahtarı "purrcival_arena_v1").
    /// Puan (rating), galibiyet/mağlubiyet, Ay Sikkesi, satın alınan efsanevi silahlar.
    /// </summary>
    [Serializable]
    public class ArenaData
    {
        public int rating = 1000, bestRating = 1000;
        public int wins, losses;
        public int moonCoins;
        public string champion = "rogue";            // "rogue" (Purrcival) | "warrior" (Aldric)
        public List<string> owned = new List<string>();
        public string rogueWeapon = "", warriorWeapon = "", hunterWeapon = "", warlockWeapon = "";
        public int lastMap = -1;
        public int winStreak, bestStreak;            // üst üste galibiyet (puan bonusu, kullanıcı 3.12)
    }

    public static class ArenaSave
    {
        static string Key => ArenaBot.Enabled ? "purrcival_arena_bot" : "purrcival_arena_v1";   // bot kendi kaydını kullanır (oyuncunun puanı bozulmasın)
        static ArenaData data;
        public static ArenaData Data { get { if (data == null) Load(); return data; } }

        public static void Load()
        {
            try
            {
                var json = PlayerPrefs.GetString(Key, "");
                data = string.IsNullOrEmpty(json) ? new ArenaData() : JsonUtility.FromJson<ArenaData>(json) ?? new ArenaData();
            }
            catch (Exception e) { Debug.LogWarning("Arena kaydı okunamadı: " + e.Message); data = new ArenaData(); }
            if (data.owned == null) data.owned = new List<string>();
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }
    }

    /// <summary>WoW arena unvanları (puan eşikleri).</summary>
    public class ArenaRank
    {
        public string name; public int min; public Color color;
    }

    public static class ArenaRanks
    {
        public static readonly ArenaRank[] All =
        {
            // WoW arena sezonları gibi (kullanıcı 4.12): ilk iki basamak, sonra Gladiator unvanları; en üstte Wrathful.
            // Elo K=32, maç başına ~±16: Wrathful'a çıkmak uzun, istikrarlı galibiyet ister.
            new ArenaRank { name = "Novice",                 min = 0,    color = KS.Hex("b9b3a6") },
            new ArenaRank { name = "Combatant",              min = 1200, color = KS.Hex("8fd16a") },
            new ArenaRank { name = "Gladiator",              min = 1450, color = KS.Hex("5aa8ff") },
            new ArenaRank { name = "Merciless Gladiator",    min = 1700, color = KS.Hex("4fd6c8") },
            new ArenaRank { name = "Vengeful Gladiator",     min = 1950, color = KS.Hex("b77bff") },
            new ArenaRank { name = "Relentless Gladiator",   min = 2200, color = KS.Hex("ff7a3c") },
            new ArenaRank { name = "Wrathful Gladiator",     min = 2450, color = KS.Hex("ff3a3a") },
        };

        public static int IndexOf(int rating)
        {
            int i = 0;
            for (int k = 0; k < All.Length; k++) if (rating >= All[k].min) i = k;
            return i;
        }
        public static ArenaRank Of(int rating) => All[IndexOf(rating)];
        public static ArenaRank Next(int rating) { int i = IndexOf(rating); return i + 1 < All.Length ? All[i + 1] : null; }
        /// <summary>Unvan en yüksek ulaşılan puana göre korunur (dükkân kilidi bunu kullanır).</summary>
        public static int BestIndex => IndexOf(ArenaSave.Data.bestRating);
    }

    /// <summary>Ay Sikkesiyle alınan efsanevi arena silahları (unvan şartlı). İlerde mağazaya (ücretli) taşınabilir.</summary>
    public class ArenaWeapon
    {
        public string id, name, champion, lore;
        public int rankIndex, price;
        public int minRating;          // Ranked Market (kullanıcı 3.12): efsanevi silahlar Wrathful Gladiator + 2800 puan ister
        public float dmgPct;
        public Color color;
        public bool Legendary => rankIndex >= ArenaRanks.All.Length - 1;
    }

    public static class ArenaShop
    {
        public static readonly ArenaWeapon[] Weapons =
        {
            new ArenaWeapon { id = "crescent_fangs", champion = "rogue", name = "Crescent Fangs", rankIndex = 2, price = 350, dmgPct = 0.04f, color = KS.Hex("8fd0ff"),
                lore = "Twin daggers forged under a waxing moon. Their edges glow when blood is near." },
            new ArenaWeapon { id = "venomstrike_fangs", champion = "rogue", name = "Venomstrike Fangs", rankIndex = 2, price = 500, dmgPct = 0.05f, color = KS.Hex("5dff3a"),
                lore = "Grown, not forged: the blades drip a green ichor that never dries." },
            new ArenaWeapon { id = "eclipse_fangs", champion = "rogue", name = "Eclipse Fangs", rankIndex = 3, price = 700, dmgPct = 0.07f, color = KS.Hex("ff4d7a"),
                lore = "When the moon swallowed the sun, a rogue stole its shadow and bound it in steel." },
            new ArenaWeapon { id = "emberclaw_fangs", champion = "rogue", name = "Emberclaw Fangs", rankIndex = 3, price = 1000, dmgPct = 0.08f, color = KS.Hex("ff6a1a"),
                lore = "Quenched in the forge-heart of the badger kings. They still smoulder after every kill." },
            // Efsanevi: her sınıfa tek silah (Rogue'da çift hançer), yalnız Ranked Market'te, Wrathful Gladiator + 2800 puan
            new ArenaWeapon { id = "gladiator_moonfangs", champion = "rogue", name = "Wrathful Gladiator's Moonfangs", rankIndex = 6, minRating = LegendaryRating, price = 2500, dmgPct = 0.10f, color = KS.Hex("ffd36b"),
                lore = "A matched pair, awarded only to those whose name is carved on the Moonfall wall." },
            new ArenaWeapon { id = "lunar_greatblade", champion = "warrior", name = "Lunar Greatblade", rankIndex = 2, price = 350, dmgPct = 0.04f, color = KS.Hex("8fd0ff"),
                lore = "A great sword quenched in the moon well of the old temple." },
            new ArenaWeapon { id = "eclipse_reaver", champion = "warrior", name = "Eclipse Reaver", rankIndex = 3, price = 700, dmgPct = 0.07f, color = KS.Hex("b77bff"),
                lore = "Its swing leaves a ring of darkness, like the moon crossing the sun." },
            new ArenaWeapon { id = "gladiator_moonbrand", champion = "warrior", name = "Wrathful Gladiator's Dawnbound", rankIndex = 6, minRating = LegendaryRating, price = 2500, dmgPct = 0.10f, color = KS.Hex("ffd36b"),
                lore = "Forged at first light and bound in golden roots. Lions bow to whoever lifts it." },
            new ArenaWeapon { id = "gladiator_thunderbore", champion = "hunter", name = "Wrathful Gladiator's Aethercoil", rankIndex = 6, minRating = LegendaryRating, price = 2500, dmgPct = 0.10f, color = KS.Hex("ff8ad8"),
                lore = "A scattergun wound around a humming aether coil. Every shot rolls across the arena like a storm." },
            new ArenaWeapon { id = "gladiator_grimscepter", champion = "warlock", name = "Wrathful Gladiator's Stormspear", rankIndex = 6, minRating = LegendaryRating, price = 2500, dmgPct = 0.10f, color = KS.Hex("8fd8ff"),
                lore = "A bolt of lightning caught mid-strike and bound in copper. The rat king leans on it like a cane." },
        };

        public const int LegendaryRating = 2800;

        public static ArenaWeapon Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var w in Weapons) if (w.id == id) return w;
            return null;
        }

        public static ArenaWeapon Equipped(string champion)
        {
            var d = ArenaSave.Data;
            return Get(champion == "rogue" ? d.rogueWeapon : champion == "warrior" ? d.warriorWeapon : champion == "hunter" ? d.hunterWeapon : d.warlockWeapon);
        }

        public static bool Owns(string id) => ArenaSave.Data.owned.Contains(id);
        /// <summary>Kullanıcı 4.12: şimdilik silahlar yalnız Ay Sikkesiyle alınır (unvan kilidi kapalı; rankIndex ileride).</summary>
        public static bool RankLocks = false;
        /// <summary>Wrathful silahları (efsanevi, en üst unvan) daima unvan ister; diğerleri yalnız sikke.</summary>
        public static bool RankGated(ArenaWeapon w) => RankLocks || w.Legendary;
        public static bool RankOk(ArenaWeapon w) => !RankGated(w) || ArenaRanks.BestIndex >= w.rankIndex;
        public static bool RatingOk(ArenaWeapon w) => ArenaSave.Data.rating >= w.minRating;
        public static bool Unlocked(ArenaWeapon w) => RankOk(w) && RatingOk(w);

        /// <summary>Satın al (unvan ve sikke yetmeli). Başarılıysa kuşanır.</summary>
        public static bool Buy(ArenaWeapon w, out string reason)
        {
            reason = null;
            var d = ArenaSave.Data;
            if (Owns(w.id)) { Equip(w); return true; }
            if (!RankOk(w)) { reason = "Requires rank: " + ArenaRanks.All[w.rankIndex].name; return false; }
            if (!RatingOk(w)) { reason = "Requires " + w.minRating + " arena rating"; return false; }
            if (d.moonCoins < w.price) { reason = "Not enough Moon Coins"; return false; }
            d.moonCoins -= w.price;
            d.owned.Add(w.id);
            Equip(w);
            return true;
        }

        /// <summary>Standart arena silahına dön (efsanevi silahı çıkar).</summary>
        public static void EquipDefault(string champion)
        {
            var d = ArenaSave.Data;
            Set(champion, "");
            ArenaSave.Save();
        }

        public static void Equip(ArenaWeapon w)
        {
            var d = ArenaSave.Data;
            var cur = Equipped(w.champion);
            Set(w.champion, cur != null && cur.id == w.id ? "" : w.id);   // tekrar basınca çıkar
        }

        static void Set(string champion, string id)
        {
            var d = ArenaSave.Data;
            switch (champion)
            {
                case "rogue": d.rogueWeapon = id; break;
                case "warrior": d.warriorWeapon = id; break;
                case "hunter": d.hunterWeapon = id; break;
                default: d.warlockWeapon = id; break;
            }
            ArenaSave.Save();
        }
    }

    /// <summary>Maç sonucu: Elo puan değişimi + Ay Sikkesi.</summary>
    public static class ArenaRewards
    {
        /// <summary>
        /// Kullanıcı (3.12): her maçta 13–19 puan (rakip güçlüyse çok, zayıfsa az); üst üste galibiyette artar, 5. galibiyetten
        /// itibaren 40. streak = bu galibiyetle birlikte üst üste kaçıncı (1 = seri yok). Mağlubiyet 13–19 düşürür, seriyi bozar.
        /// </summary>
        public const int MinGain = 13, MaxGain = 19, StreakGain = 40, StreakFull = 5;
        public static int BaseGain(int mine, int theirs, bool won)
        {
            float expected = 1f / (1f + Mathf.Pow(10f, (theirs - mine) / 400f));   // 0..1 (yüksek = ben favoriyim)
            float k = won ? 1f - expected : expected;                               // sürpriz sonuç → çok puan
            return Mathf.RoundToInt(Mathf.Lerp(MinGain, MaxGain, Mathf.Clamp01(0.5f + (k - 0.5f) * 3.5f)));   // eşit rakip → 16, ±70 puan farkı → ~13/19
        }
        public static int RatingDelta(int mine, int theirs, bool won, int streak = 1)
        {
            int b = BaseGain(mine, theirs, won);
            if (!won) return -b;
            if (streak >= StreakFull) return StreakGain;
            if (streak <= 1) return b;
            return Mathf.RoundToInt(Mathf.Lerp(b, StreakGain, (streak - 1) / (float)(StreakFull - 1)));
        }

        public static int Coins(bool won, int roundsWon) => won ? 40 + roundsWon * 10 : 12 + roundsWon * 6;
    }
}
