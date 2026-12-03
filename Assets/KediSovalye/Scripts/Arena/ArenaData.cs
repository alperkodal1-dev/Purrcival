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
        public string rogueWeapon = "", warriorWeapon = "";
        public int lastMap = -1;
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
        public float dmgPct;
        public Color color;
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
            new ArenaWeapon { id = "gladiator_moonfangs", champion = "rogue", name = "Wrathful Gladiator's Moonfangs", rankIndex = 6, price = 1500, dmgPct = 0.10f, color = KS.Hex("ffd36b"),
                lore = "Awarded only to those whose name is carved on the Moonfall wall." },
            new ArenaWeapon { id = "lunar_greatblade", champion = "warrior", name = "Lunar Greatblade", rankIndex = 2, price = 350, dmgPct = 0.04f, color = KS.Hex("8fd0ff"),
                lore = "A great sword quenched in the moon well of the old temple." },
            new ArenaWeapon { id = "eclipse_reaver", champion = "warrior", name = "Eclipse Reaver", rankIndex = 3, price = 700, dmgPct = 0.07f, color = KS.Hex("b77bff"),
                lore = "Its swing leaves a ring of darkness, like the moon crossing the sun." },
            new ArenaWeapon { id = "gladiator_moonbrand", champion = "warrior", name = "Wrathful Gladiator's Moonbrand", rankIndex = 6, price = 1500, dmgPct = 0.10f, color = KS.Hex("ffd36b"),
                lore = "The brand of the arena's champion. Lions bow to whoever lifts it." },
        };

        public static ArenaWeapon Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var w in Weapons) if (w.id == id) return w;
            return null;
        }

        public static ArenaWeapon Equipped(string champion)
        {
            var d = ArenaSave.Data;
            return Get(champion == "rogue" ? d.rogueWeapon : d.warriorWeapon);
        }

        public static bool Owns(string id) => ArenaSave.Data.owned.Contains(id);
        /// <summary>Kullanıcı 4.12: şimdilik silahlar yalnız Ay Sikkesiyle alınır (unvan kilidi kapalı; rankIndex ileride).</summary>
        public static bool RankLocks = false;
        /// <summary>Wrathful silahları (efsanevi, en üst unvan) daima unvan ister; diğerleri yalnız sikke.</summary>
        public static bool RankGated(ArenaWeapon w) => RankLocks || w.rankIndex >= ArenaRanks.All.Length - 1;
        public static bool Unlocked(ArenaWeapon w) => !RankGated(w) || ArenaRanks.BestIndex >= w.rankIndex;

        /// <summary>Satın al (unvan ve sikke yetmeli). Başarılıysa kuşanır.</summary>
        public static bool Buy(ArenaWeapon w, out string reason)
        {
            reason = null;
            var d = ArenaSave.Data;
            if (Owns(w.id)) { Equip(w); return true; }
            if (!Unlocked(w)) { reason = "Requires rank: " + ArenaRanks.All[w.rankIndex].name; return false; }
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
            if (champion == "rogue") d.rogueWeapon = ""; else d.warriorWeapon = "";
            ArenaSave.Save();
        }

        public static void Equip(ArenaWeapon w)
        {
            var d = ArenaSave.Data;
            if (w.champion == "rogue") d.rogueWeapon = d.rogueWeapon == w.id ? "" : w.id;   // tekrar basınca çıkar
            else d.warriorWeapon = d.warriorWeapon == w.id ? "" : w.id;
            ArenaSave.Save();
        }
    }

    /// <summary>Maç sonucu: Elo puan değişimi + Ay Sikkesi.</summary>
    public static class ArenaRewards
    {
        public static int RatingDelta(int mine, int theirs, bool won)
        {
            float expected = 1f / (1f + Mathf.Pow(10f, (theirs - mine) / 400f));
            const float K = 32f;
            int delta = Mathf.RoundToInt(K * ((won ? 1f : 0f) - expected));
            return won ? Mathf.Max(8, delta) : Mathf.Min(-6, delta);
        }

        public static int Coins(bool won, int roundsWon) => won ? 40 + roundsWon * 10 : 12 + roundsWon * 6;
    }
}
