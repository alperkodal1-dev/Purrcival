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
        // Tripo modeli hizalama (Resources/Models/Sword_{id})
        public bool modelTipDown = true;    // Tripo kılıçları ucu aşağıda gelir
        public float modelGripFrac = 0.13f; // Kabza merkezi: kabza ucundan itibaren toplam boyun oranı
        public float modelHiltLength = 0.32f;

        public Color RarityColor => Items.RarityColor(rarity);
        public string RarityName => rarity switch
        {
            Rarity.Nadir => "Nadir",
            Rarity.Destansi => "Destansı",
            Rarity.Efsanevi => "Efsanevi",
            _ => "Sıradan"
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
            new RelicDef { id = MoonCloak, name = "Ay Pelerini", color = KS.Hex("3d6bff"),
                power = "Yeni yetenek: AY ADIMI (Shift). Hızla atılırsın ve atılırken hasar almazsın. +%15 hareket hızı, +60 can.",
                lore = "Pawhaven'ın ilk şövalyelerinden kalan, ay ışığıyla dokunmuş pelerin." },
            new RelicDef { id = OathSigil, name = "Aldric'in Mührü", color = KS.Hex("ffcf6b"),
                power = "ULTİ AÇILDI: Aldric'in Çağrısı (R). Kadim şövalye Aldric 25 saniye yanında savaşır. +%10 hasar.",
                lore = "Aldric'in ölümsüz yemininin mührü. Taşıyanın çağrısına ruhu cevap verir." },
            new RelicDef { id = Bond, name = "Kadim Yemin Bağı", color = KS.Hex("8fe9ff"),
                power = "Aldric artık kalıcı olarak yanında savaşır. Yeni KOMBO: Ay ve Yemin Darbesi (T) — ikiniz birlikte dev bir darbe indirir, düşmanları sersemletir. R tuşu: Aldric'in Öfkesi (Aldric'in hasarı 2 kat).",
                lore = "Bir kedinin cesareti ile ölümsüz bir şövalyenin yemini artık tek ruh." },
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
                lore = "Köyün demircisi Usta Tırmık'ın armağanı. Sade ama sadık.",
                bladeColor = KS.Hex("b9bec4"), glow = Color.black, guardColor = Pal.GuardBrown
            });
            Add(new SwordDef
            {
                id = "gumus", name = "Silver Claw", rarity = Rarity.Nadir, bonusDamage = 7, bonusCrit = 0.05f,
                lore = "Ağzı ay ışığında parlar; farelerin zırhını kâğıt gibi keser.",
                bladeColor = KS.Hex("e6edf5"), glow = KS.Hex("2a3440"), guardColor = KS.Hex("c7ccd4")
            });
            Add(new SwordDef
            {
                id = "ayisigi", name = "Moonlight Blade", rarity = Rarity.Destansi, bonusDamage = 13, bonusCrit = 0.08f, manaRegen = 2.5f,
                lore = "Aldric'in gençliğinde taşıdığı kılıç. Büyü gücünü besler.",
                bladeColor = KS.Hex("bfe0ff"), glow = KS.Hex("3d8cff") * 1.6f, guardColor = KS.Hex("d7e6ff"), bladeLength = 1.12f
            });
            Add(new SwordDef
            {
                id = "ejder", name = "Dragon's Fang", rarity = Rarity.Destansi, bonusDamage = 17, bonusCrit = 0.06f, burnDps = 9,
                lore = "Bir ejderin kırık dişinden dövülmüş. Vurduğunu yakar.",
                bladeColor = KS.Hex("ffcf9e"), glow = KS.Hex("ff5a14") * 1.8f, guardColor = KS.Hex("3a1a12"), bladeLength = 1.08f
            });
            Add(new SwordDef
            {
                id = "yildiz", name = "Starbreaker", rarity = Rarity.Efsanevi, bonusDamage = 28, bonusCrit = 0.15f, manaRegen = 3f, burnDps = 6,
                lore = "Gökten düşen bir yıldızın kalbi. Kadim şövalyelerin efsanevi kılıcı.",
                bladeColor = KS.Hex("f2e3ff"), glow = KS.Hex("b15cff") * 2.0f, guardColor = Pal.Gold, bladeLength = 1.2f
            });
            AddBossSword();
        }

        static void AddBossSword()
        {
            // King Gnawrath yenilince düşen, hikâyenin asıl ödülü
            Add(new SwordDef
            {
                id = "oathblade", name = "Moonstone Oathblade", rarity = Rarity.Efsanevi, bonusDamage = 35, bonusCrit = 0.18f, manaRegen = 4f,
                lore = "Ay Taşı'nın parçasıyla dövülmüş dev yemin kılıcı. Mavi ay alevleri vurduğunu yakar. Aldric'in yemini artık senin.",
                bladeColor = KS.Hex("eef6ff"), glow = KS.Hex("5fb4ff") * 2.6f, guardColor = KS.Hex("d9dde6"),
                bladeLength = 1.45f, bladeWidth = 0.13f, flame = KS.Hex("3d9bff"), backCarry = true, burnDps = 12
            });
        }

        static void Add(SwordDef d) => Swords[d.id] = d;

        public static SwordDef Get(string id) => id != null && Swords.TryGetValue(id, out var d) ? d : Swords["patikoy"];

        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Nadir => KS.Hex("4fa3ff"),
            Rarity.Destansi => KS.Hex("b46cff"),
            Rarity.Efsanevi => KS.Hex("ff9a2e"),
            _ => KS.Hex("c9c9c9")
        };
    }
}
