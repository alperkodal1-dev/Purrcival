using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    public enum Rarity { Siradan, Nadir, Destansi, Efsanevi }

    public class SwordDef
    {
        public string id, name, lore;
        public Rarity rarity;
        public int bonusDamage;
        public float bonusCrit;
        public float manaRegen;
        public float burnDps;
        public Color bladeColor, glow, guardColor;
        public float bladeLength = 1.05f;
        public float bladeWidth = 0.085f;
        public Color flame = Color.clear;   // Ağızdan yükselen büyülü alev (ör. mavi)
        public bool backCarry;              // Savaş dışında sırtta taşınır
        public bool droppable;              // Düşmanlardan ganimet olarak düşebilir
        public int dropTier;                // Hangi bölümden itibaren
        // Tripo modeli hizalama (Resources/Models/Sword_{id})
        public bool modelTipDown = true;    // Tripo kılıçları ucu aşağıda gelir
        public float modelGripFrac = 0.13f; // Kabza merkezi: kabza ucundan itibaren toplam boyun oranı
        public float modelHiltLength = 0.32f;
        // Alev efekti ağız boyunca: modelde ağız kısaysa/balçak iriyse (ör. Aldric'in lav kılıcı) alev balçağa taşmasın
        public float fxShift = 0f, fxLen = 1f;

        public Color RarityColor => Items.RarityColor(rarity);
        public string RarityName => rarity switch
        {
            Rarity.Nadir => "Rare",
            Rarity.Destansi => "Epic",
            Rarity.Efsanevi => "Legendary",
            _ => "Common"
        };
    }

    /// <summary>Bölüm sonu eşyaları: her biri yeni bir güç ve görünüş kazandırır.</summary>
    public class RelicDef
    {
        public string id, name, power, lore;
        public Color color;
    }

    public static class Relics
    {
        public const string MoonCloak = "aypelerini";
        public const string OathSigil = "muhur";
        public const string Bond = "yemin";

        public static readonly RelicDef[] All =
        {
            new RelicDef { id = MoonCloak, name = "Moon Cloak", color = KS.Hex("3d6bff"),
                power = "New ability: MOON STEP (Shift). Dash swiftly and take no damage while dashing. +15% move speed, +60 health.",
                lore = "A cloak woven from moonlight, left behind by the first knights of Pawhaven." },
            new RelicDef { id = OathSigil, name = "Aldric's Seal", color = KS.Hex("ffcf6b"),
                power = "ULTIMATE UNLOCKED: Aldric's Call (R). The ancient knight Aldric fights by your side for 25 seconds. +10% damage.",
                lore = "The seal of Aldric's undying oath. His spirit answers the call of whoever bears it." },
            new RelicDef { id = Bond, name = "Bond of the Ancient Oath", color = KS.Hex("8fe9ff"),
                power = "Aldric now fights at your side for good. R: Aldric's Fury (Aldric deals 2x damage).",
                lore = "A cat's courage and a deathless knight's oath, now one soul." },
        };

        public static RelicDef Get(string id)
        {
            foreach (var r in All) if (r.id == id) return r;
            return null;
        }

        public static bool Has(string id) => SaveSystem.Data.relics.Contains(id);
    }

    public static class Items
    {
        public static readonly Dictionary<string, SwordDef> Swords = new Dictionary<string, SwordDef>();

        static Items()
        {
            Add(new SwordDef
            {
                id = "patikoy", name = "Pawhaven Longsword", rarity = Rarity.Siradan,
                lore = "A gift from Master Scratch, the village smith. Simple but loyal.",
                bladeColor = KS.Hex("b9bec4"), glow = Color.black, guardColor = Pal.GuardBrown
            });
            Add(new SwordDef
            {
                id = "gumus", name = "Silver Claw", rarity = Rarity.Nadir, bonusDamage = 7, bonusCrit = 0.05f,
                lore = "Its edge gleams in moonlight and cuts rat armour like paper.",
                bladeColor = KS.Hex("e6edf5"), glow = KS.Hex("2a3440"), guardColor = KS.Hex("c7ccd4")
            });
            Add(new SwordDef
            {
                id = "ayisigi", name = "Moonlight Blade", rarity = Rarity.Destansi, bonusDamage = 13, bonusCrit = 0.08f, manaRegen = 2.5f,
                lore = "The sword Aldric carried in his youth. It feeds your magic.",
                bladeColor = KS.Hex("bfe0ff"), glow = KS.Hex("3d8cff") * 1.6f, guardColor = KS.Hex("d7e6ff"), bladeLength = 1.12f
            });
            Add(new SwordDef
            {
                id = "ejder", name = "Dragon's Fang", rarity = Rarity.Destansi, bonusDamage = 17, bonusCrit = 0.06f, burnDps = 9,
                lore = "Forged from a dragon's broken fang. It burns whatever it strikes.",
                bladeColor = KS.Hex("ffcf9e"), glow = KS.Hex("ff5a14") * 1.8f, guardColor = KS.Hex("3a1a12"), bladeLength = 1.08f
            });
            Add(new SwordDef
            {
                id = "yildiz", name = "Starbreaker", rarity = Rarity.Efsanevi, bonusDamage = 28, bonusCrit = 0.15f, manaRegen = 3f, burnDps = 6,
                lore = "The heart of a fallen star. The legendary blade of the ancient knights.",
                bladeColor = KS.Hex("f2e3ff"), glow = KS.Hex("b15cff") * 2.0f, guardColor = Pal.Gold, bladeLength = 1.2f
            });
            // ---- Ganimet kılıçları (elit düşmanlar ve bosslardan düşer)
            Add(new SwordDef
            {
                id = "dis", name = "Gnawbone Cleaver", rarity = Rarity.Siradan, bonusDamage = 4, bonusCrit = 0.02f, droppable = true, dropTier = 0,
                lore = "Carved from a giant rat's jawbone. Crude, heavy, surprisingly sharp.",
                bladeColor = KS.Hex("e8dcc0"), glow = Color.black, guardColor = KS.Hex("5a3b22"), bladeWidth = 0.11f
            });
            Add(new SwordDef
            {
                id = "kaptan", name = "Captain's Cutlass", rarity = Rarity.Nadir, bonusDamage = 9, bonusCrit = 0.07f, droppable = true, dropTier = 0,
                lore = "Gnasher's favourite blade. It still smells of stolen cheese.",
                bladeColor = KS.Hex("d6d9de"), glow = KS.Hex("402010"), guardColor = Pal.Gold, bladeLength = 0.95f
            });
            Add(new SwordDef
            {
                id = "orman", name = "Thornwood Saber", rarity = Rarity.Nadir, bonusDamage = 10, bonusCrit = 0.04f, manaRegen = 1.5f, droppable = true, dropTier = 1,
                lore = "Grown, not forged, from the oldest tree of the Whispering Woods.",
                bladeColor = KS.Hex("b8e6a0"), glow = KS.Hex("2f8a3a") * 1.4f, guardColor = KS.Hex("4a3320")
            });
            Add(new SwordDef
            {
                id = "golge", name = "Shadowfang", rarity = Rarity.Destansi, bonusDamage = 19, bonusCrit = 0.12f, droppable = true, dropTier = 2,
                lore = "Taken from Gnawrath's own guard. It strikes from where you least expect.",
                bladeColor = KS.Hex("3a3448"), glow = KS.Hex("8a4bff") * 1.6f, guardColor = KS.Hex("1c1824"), bladeLength = 1.1f
            });
            Add(new SwordDef
            {
                id = "volkan", name = "Emberheart", rarity = Rarity.Efsanevi, bonusDamage = 16, bonusCrit = 0.08f, burnDps = 8, droppable = false,
                lore = "Captain Gnasher's prize, stolen from a forgotten dwarven forge. Lava still flows through its cracked blade, and it burns all it touches.",
                bladeColor = KS.Hex("ffb070"), glow = KS.Hex("ff3a00") * 2.2f, guardColor = KS.Hex("2a1208"), bladeLength = 1.18f, flame = KS.Hex("ff5a14")
            });
            AddBossSword();
        }

        static void AddBossSword()
        {
            // King Gnawrath yenilince düşen, hikâyenin asıl ödülü
            Add(new SwordDef
            {
                id = "oathblade", name = "Moonstone Oathblade", rarity = Rarity.Efsanevi, bonusDamage = 35, bonusCrit = 0.18f, manaRegen = 4f,
                lore = "A great oath-sword forged with a shard of the Moonstone. Blue moonfire burns whatever it strikes. Aldric's oath is now yours.",
                bladeColor = KS.Hex("eef6ff"), glow = KS.Hex("5fb4ff") * 2.6f, guardColor = KS.Hex("d9dde6"),
                bladeLength = 1.45f, bladeWidth = 0.13f, flame = KS.Hex("3d9bff"), backCarry = true, burnDps = 12
            });
        }

        static void Add(SwordDef d) => Swords[d.id] = d;

        public static SwordDef Get(string id) => id != null && Swords.TryGetValue(id, out var d) ? d : Swords["patikoy"];

        public static string RarityName(Rarity r) => r switch { Rarity.Nadir => "Rare", Rarity.Destansi => "Epic", Rarity.Efsanevi => "Legendary", _ => "Common" };
        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Nadir => KS.Hex("4fa3ff"),
            Rarity.Destansi => KS.Hex("b46cff"),
            Rarity.Efsanevi => KS.Hex("ff9a2e"),
            _ => KS.Hex("c9c9c9")
        };
    }
}
