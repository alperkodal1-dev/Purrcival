using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KediSovalye
{
    public enum GearSlot { Helm, Armor, Amulet, Ring, Boots }

    /// <summary>Kılıç dışındaki ekipman: miğfer, zırh, kolye, yüzük. Her biri küçük ama hissedilir statlar verir.</summary>
    public class GearDef
    {
        public string id, name, lore;
        public GearSlot slot;
        public Rarity rarity;
        public int tier;            // Hangi bölümden itibaren düşebilir (0-4)
        public float hp, armor, dmgPct, crit, speedPct, manaRegen, lifesteal;
        public Color RarityColor => Items.RarityColor(rarity);
        public string SlotName => slot switch { GearSlot.Helm => "Helm", GearSlot.Armor => "Armor", GearSlot.Amulet => "Amulet", GearSlot.Boots => "Boots", _ => "Ring" };

        public string StatLine()
        {
            var l = new List<string>();
            if (hp > 0) l.Add($"+{hp:0} " + Loc.T("health"));
            if (armor > 0) l.Add($"+{armor:0} " + Loc.T("armor"));
            if (dmgPct > 0) l.Add($"+{dmgPct * 100:0}% " + Loc.T("damage"));
            if (crit > 0) l.Add($"+{crit * 100:0}% " + Loc.T("crit"));
            if (speedPct > 0) l.Add($"+{speedPct * 100:0}% " + Loc.T("speed"));
            if (manaRegen > 0) l.Add($"+{manaRegen:0.#} " + Loc.T("mana/s"));
            if (lifesteal > 0) l.Add($"{lifesteal * 100:0}% " + Loc.T("lifesteal"));
            return string.Join(", ", l);
        }
    }

    public static class Gear
    {
        public static readonly Dictionary<string, GearDef> All = new Dictionary<string, GearDef>();
        static void A(GearDef g) => All[g.id] = g;

        static Gear()
        {
            // ---- Miğferler
            A(new GearDef { id = "h_leather", name = "Leather Cap", slot = GearSlot.Helm, rarity = Rarity.Siradan, tier = 0, hp = 25, armor = 1, lore = "Smells of hay and courage." });
            A(new GearDef { id = "h_guard", name = "Village Guard Helm", slot = GearSlot.Helm, rarity = Rarity.Nadir, tier = 0, hp = 45, armor = 3, lore = "Dented, but it has stopped many a rat club." });
            A(new GearDef { id = "h_moon", name = "Moonsilver Helm", slot = GearSlot.Helm, rarity = Rarity.Destansi, tier = 1, hp = 70, armor = 4, manaRegen = 1f, lore = "The temple's light still lingers in its silver." });
            A(new GearDef { id = "h_lion", name = "Lionmane Crown", slot = GearSlot.Helm, rarity = Rarity.Efsanevi, tier = 3, hp = 110, armor = 6, dmgPct = 0.08f, lore = "Worn by the knights who stood beside Aldric." });
            A(new GearDef { id = "h_horned", name = "Horned Warhelm", slot = GearSlot.Helm, rarity = Rarity.Efsanevi, tier = 3, hp = 120, armor = 7, crit = 0.06f, lore = "Its great horns were carved from Nyxmaw's shed crown. Enemies flee at the sight of it." });
            // ---- Çizme (destansı)
            A(new GearDef { id = "b_moonstride", name = "Moonstride Boots", slot = GearSlot.Boots, rarity = Rarity.Destansi, tier = 1, speedPct = 0.12f, armor = 3, hp = 30, lore = "Light as moonlight; every step leaves a faint silver glow." });
            A(new GearDef { id = "h_whisker", name = "Whisker Visor", slot = GearSlot.Helm, rarity = Rarity.Nadir, tier = 2, hp = 40, crit = 0.04f, lore = "Lets a cat's whiskers feel the wind of every blow." });
            // ---- Zırhlar
            A(new GearDef { id = "a_padded", name = "Padded Vest", slot = GearSlot.Armor, rarity = Rarity.Siradan, tier = 0, hp = 30, armor = 2, lore = "Stitched by Elder Moonwhisker herself." });
            A(new GearDef { id = "a_chain", name = "Pawhaven Chainmail", slot = GearSlot.Armor, rarity = Rarity.Nadir, tier = 0, hp = 55, armor = 5, lore = "Every ring was forged by Master Scratch." });
            A(new GearDef { id = "a_temple", name = "Temple Warden Plate", slot = GearSlot.Armor, rarity = Rarity.Destansi, tier = 1, hp = 90, armor = 8, lore = "Taken from the guardian's own stone heart." });
            A(new GearDef { id = "a_scale", name = "Dragonscale Mail", slot = GearSlot.Armor, rarity = Rarity.Destansi, tier = 2, hp = 80, armor = 7, lifesteal = 0.03f, lore = "Warm to the touch, as if it still breathes." });
            A(new GearDef { id = "a_oath", name = "Oathkeeper Plate", slot = GearSlot.Armor, rarity = Rarity.Efsanevi, tier = 3, hp = 150, armor = 11, lore = "Aldric's oath is engraved on every plate." });
            // ---- Kolyeler
            A(new GearDef { id = "m_fang", name = "Rat Fang Necklace", slot = GearSlot.Amulet, rarity = Rarity.Siradan, tier = 0, dmgPct = 0.04f, lore = "A trophy from the first rat you ever beat." });
            A(new GearDef { id = "m_moon", name = "Moonbead Amulet", slot = GearSlot.Amulet, rarity = Rarity.Nadir, tier = 0, manaRegen = 1.5f, hp = 20, lore = "Hums softly whenever the moon is out." });
            A(new GearDef { id = "m_star", name = "Starlight Pendant", slot = GearSlot.Amulet, rarity = Rarity.Destansi, tier = 1, dmgPct = 0.08f, crit = 0.04f, lore = "A sliver of a fallen star, set in silver." });
            A(new GearDef { id = "m_heart", name = "Heart of the Wyrm", slot = GearSlot.Amulet, rarity = Rarity.Efsanevi, tier = 3, dmgPct = 0.12f, lifesteal = 0.05f, lore = "It beats once for every enemy you fell." });
            A(new GearDef { id = "m_bell", name = "Silver Collar Bell", slot = GearSlot.Amulet, rarity = Rarity.Nadir, tier = 1, speedPct = 0.08f, hp = 25, lore = "Its chime is the last thing a rat hears." });
            // ---- Yüzükler
            A(new GearDef { id = "r_copper", name = "Copper Paw Ring", slot = GearSlot.Ring, rarity = Rarity.Siradan, tier = 0, crit = 0.03f, lore = "Fits a paw perfectly. Mostly." });
            A(new GearDef { id = "r_swift", name = "Ring of Swift Paws", slot = GearSlot.Ring, rarity = Rarity.Nadir, tier = 0, speedPct = 0.08f, crit = 0.02f, lore = "Light as a whisker, quick as a pounce." });
            A(new GearDef { id = "r_blood", name = "Bloodmoon Ring", slot = GearSlot.Ring, rarity = Rarity.Destansi, tier = 2, lifesteal = 0.05f, dmgPct = 0.05f, lore = "Glows red when the eclipse is near." });
            A(new GearDef { id = "r_sage", name = "Sage's Signet", slot = GearSlot.Ring, rarity = Rarity.Destansi, tier = 1, manaRegen = 2.5f, crit = 0.03f, lore = "Elder Moonwhisker wore it in her adventuring days." });
            A(new GearDef { id = "r_eclipse", name = "Eclipse Band", slot = GearSlot.Ring, rarity = Rarity.Efsanevi, tier = 3, crit = 0.1f, dmgPct = 0.06f, speedPct = 0.05f, lore = "Half light, half shadow. Wholly deadly." });
        }

        public static GearDef Get(string id) => id != null && All.TryGetValue(id, out var g) ? g : null;

        /// <summary>Kuşanılan ekipman (her yuvada en fazla bir).</summary>
        public static IEnumerable<GearDef> Equipped()
        {
            foreach (var id in SaveSystem.Data.equippedGear) { var g = Get(id); if (g != null) yield return g; }
        }

        public static void Equip(string id)
        {
            var g = Get(id); if (g == null) return;
            var eq = SaveSystem.Data.equippedGear;
            eq.RemoveAll(x => Get(x) == null || Get(x).slot == g.slot);
            eq.Add(id);
            SaveSystem.Save();
            AudioFX.Play("equip", 0.7f);
            Hero.I?.RecalcStats();
            PortraitStudio.I?.RefreshHeroSword();
        }

        /// <summary>Kabaca eşya gücü (karşılaştırma oku için).</summary>
        public static float Score(GearDef g) => g == null ? 0 : g.hp * 0.5f + g.armor * 6f + g.dmgPct * 300f + g.crit * 250f + g.speedPct * 200f + g.manaRegen * 8f + g.lifesteal * 400f;
        public static float Score(SwordDef s) => s == null ? 0 : s.bonusDamage * 3f + s.bonusCrit * 250f + s.manaRegen * 8f + s.burnDps * 2f;
        public static GearDef EquippedIn(GearSlot slot) { foreach (var g in Equipped()) if (g.slot == slot) return g; return null; }

        /// <summary>Eşya kuşanılandan iyi mi? +1 daha iyi, -1 daha kötü, 0 aynı/kuşanılı.</summary>
        public static int Compare(string id)
        {
            var g = Get(id);
            if (g != null)
            {
                if (IsEquipped(id)) return 0;
                float d = Score(g) - Score(EquippedIn(g.slot));
                return d > 0.5f ? 1 : d < -0.5f ? -1 : 0;
            }
            if (id == SaveSystem.Data.equipped) return 0;
            float ds = Score(Items.Get(id)) - Score(Items.Get(SaveSystem.Data.equipped));
            return ds > 0.5f ? 1 : ds < -0.5f ? -1 : 0;
        }

        /// <summary>Kuşanılı eşyaya göre stat farkları: yeşil artış, kırmızı düşüş.</summary>
        public static string DiffLine(string id)
        {
            var parts = new List<string>();
            void D(float now, float cur, string label, float mul = 1f, string unit = "")
            {
                float d = (now - cur) * mul;
                if (Mathf.Abs(d) < 0.05f) return;
                parts.Add($"<color={(d > 0 ? "#5dff6a" : "#ff6a5d")}>{(d > 0 ? "▲ +" : "▼ ")}{d:0.#}{unit} {Loc.T(label)}</color>");
            }
            var g = Get(id);
            if (g != null)
            {
                var c = EquippedIn(g.slot) ?? new GearDef();
                if (IsEquipped(id)) return "";
                D(g.hp, c.hp, "health"); D(g.armor, c.armor, "armor"); D(g.dmgPct, c.dmgPct, "damage", 100, "%");
                D(g.crit, c.crit, "crit", 100, "%"); D(g.speedPct, c.speedPct, "speed", 100, "%"); D(g.manaRegen, c.manaRegen, "mana/s"); D(g.lifesteal, c.lifesteal, "lifesteal", 100, "%");
            }
            else
            {
                if (id == SaveSystem.Data.equipped) return "";
                var s = Items.Get(id); var c = Items.Get(SaveSystem.Data.equipped);
                D(s.bonusDamage, c.bonusDamage, "damage"); D(s.bonusCrit, c.bonusCrit, "crit", 100, "%"); D(s.manaRegen, c.manaRegen, "mana/s"); D(s.burnDps, c.burnDps, "burn");
            }
            return string.Join("   ", parts);
        }

        public static void Unequip(string id) { SaveSystem.Data.equippedGear.Remove(id); SaveSystem.Save(); Hero.I?.RecalcStats(); PortraitStudio.I?.RefreshHeroSword(); }
        public static bool IsEquipped(string id) => SaveSystem.Data.equippedGear.Contains(id);
    }

    /// <summary>Düşman ölünce ganimet: elitler sık, bosslar her zaman (nadir ve üstü), sıradanlar nadiren.</summary>
    public static class Loot
    {
        public static void OnEnemyDied(Unit u)
        {
            if (Hero.I == null || u.team != Team.Enemy) return;
            int tier = GameManager.I != null ? Mathf.Clamp(GameManager.I.Chapter, 0, 4) : 0;
            // Bölüm başına üst sınır: başlarda az eşya (Bölüm I: sadece 2 silah), sonra biraz artar
            if (GameManager.I != null && GameManager.I.Chapter != dropChapter) { dropChapter = GameManager.I.Chapter; dropsThisChapter = 0; }
            int cap = tier == 0 ? 2 : tier == 1 ? 3 : 4;
            if (dropsThisChapter >= cap) return;
            float chance = u.isBoss ? 1f : u.isElite ? 0.18f : 0.012f;
            if (Random.value > chance) return;
            Rarity min = u.isBoss ? (tier >= 2 ? Rarity.Destansi : Rarity.Nadir) : Rarity.Siradan;
            var id = Roll(tier, min, u.isBoss);
            // Ganimet cesedin içine değil, ekranda sağ yana fırlayıp yere düşer (boss'ta daha uzağa)
            var cam = CameraRig.I != null ? CameraRig.I.cam.transform : null;
            var side = cam != null ? cam.right.Flat().normalized : Vector3.right;
            var back = cam != null ? -cam.forward.Flat().normalized : Vector3.back;
            float far = u.isBoss ? u.radius + 3.2f : u.radius + 1.6f;
            if (id != null) { dropsThisChapter++; LootDrop.Spawn(u.Pos, World.Resolve(u.Pos + side * far + back * 0.8f, 0.6f), id, u.isBoss); }
            if (u.isBoss && tier >= 2 && dropsThisChapter < cap && Random.value < 0.4f)   // İleri bölüm bossları bazen ikinci eşya
            {
                var id2 = Roll(tier, Rarity.Nadir, false);
                if (id2 != null && id2 != id) dropsThisChapter++;
                if (id2 != null && id2 != id) LootDrop.Spawn(u.Pos, World.Resolve(u.Pos + side * (far + 2.2f) + back * 2.2f, 0.6f), id2, true);
            }
        }

        /// <summary>Henüz sahip olunmayan, bölüme uygun bir eşya seçer (kılıç ya da ekipman). Hepsi varsa null.</summary>
        static int dropChapter = -1, dropsThisChapter;

        static string Roll(int tier, Rarity min, bool boss)
        {
            var d = SaveSystem.Data;
            var pool = new List<(string id, float w)>();
            // Efsanevi: sadece bosslardan ve sahip olunan efsanevi sayısı sınırlı (kalabalık olmasın)
            int legends = 0; foreach (var gid in d.gear) if (Gear.Get(gid)?.rarity == Rarity.Efsanevi) legends++;
            bool allowLegend = boss && legends < 2 + Mathf.Max(0, tier - 3);
            foreach (var g in Gear.All.Values)
            {
                if (tier == 0) break;   // Bölüm I: sadece silah düşer
                if (g.rarity == Rarity.Efsanevi && !allowLegend) continue;
                if (g.tier > tier || g.rarity < min || d.gear.Contains(g.id)) continue;
                pool.Add((g.id, Weight(g.rarity, boss)));
            }
            foreach (var s in Items.Swords.Values)
            {
                if (s.rarity == Rarity.Efsanevi && !allowLegend) continue;
                if (!s.droppable || s.dropTier > tier || s.rarity < min || d.swords.Contains(s.id)) continue;
                pool.Add((s.id, Weight(s.rarity, boss) * 0.8f));
            }
            if (pool.Count == 0) return null;
            float sum = 0; foreach (var p in pool) sum += p.w;
            float r = Random.value * sum;
            foreach (var p in pool) { r -= p.w; if (r <= 0) return p.id; }
            return pool[pool.Count - 1].id;
        }

        static float Weight(Rarity r, bool boss) => r switch
        {
            Rarity.Siradan => boss ? 0.2f : 1f,
            Rarity.Nadir => boss ? 1f : 0.55f,
            Rarity.Destansi => boss ? 1.2f : 0.22f,
            _ => boss ? 0.3f : 0f
        };

        public static string NameOf(string id) => Gear.Get(id)?.name ?? Items.Get(id).name;
        public static Color ColorOf(string id) => Gear.Get(id)?.RarityColor ?? Items.Get(id).RarityColor;

        public static void Give(string id)
        {
            var d = SaveSystem.Data;
            if (Gear.Get(id) != null) { if (!d.gear.Contains(id)) d.gear.Add(id); }
            else if (!d.swords.Contains(id)) d.swords.Add(id);
            SaveSystem.Save();
        }
    }

    /// <summary>
    /// Yerde duran ganimet: sadece eşyanın simgesi (kameraya dönük, nadirlik renginde hafif parıltı).
    /// Simgeye dokununca/tıklayınca eşya alınır ve hemen kuşanılır; üstünden yürününce sadece çantaya girer.
    /// </summary>
    public class LootDrop : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<LootDrop> All = new System.Collections.Generic.List<LootDrop>();
        string id;
        Transform icon;
        bool billboard;
        float t;
        bool big;

        public Vector3 IconPos => icon ? icon.position : transform.position + Vector3.up;

        public static void Spawn(Vector3 pos, string id) => Spawn(pos, pos, id, false);

        /// <summary>from: düştüğü yer (ceset), to: yere indiği yer. big: boss ganimeti (daha büyük simge, duyuru).</summary>
        public static void Spawn(Vector3 from, Vector3 to, string id, bool big)
        {
            var go = new GameObject("Ganimet_" + id);
            go.transform.position = World.Resolve(to, 0.5f);
            var ld = go.AddComponent<LootDrop>(); ld.id = id; ld.big = big;
            ld.arcFrom = from + Vector3.up * 1.5f;
            var c = Loot.ColorOf(id);
            ld.icon = KS.Node("simge", go.transform, go.transform.position + Vector3.up * 0.9f);
            // Her zaman eşya simgesi (paket simgesi ya da koddan çizilen WoW tarzı simge) + nadirlik renginde hale
            var tex = ItemIcons.Get(id);
            ld.billboard = true;
            KS.Part(ld.icon, KS.Quad, Mat.FxAdd(new Color(c.r, c.g, c.b, 0.6f), Tex.SoftDot()), new Vector3(0, 0, 0.02f), Vector3.one * 2f, shadows: false);
            KS.Part(ld.icon, KS.Quad, Mat.FxAlpha(Color.white, tex), Vector3.zero, Vector3.one * 0.95f, shadows: false);
            if (big)
            {
                FloatingText.Show(go.transform.position + Vector3.up * 3f, Loc.T(Loot.NameOf(id)), c, 1.2f);
                UI.I?.Toast(Loc.T("Loot dropped!") + " " + Loc.T(Loot.NameOf(id)) + " · " + Loc.T("tap it to equip"));
            }
            Fx.Burst(go.transform.position + Vector3.up * 0.6f, c, 16, 3f, 0.2f, 0.8f, 1.2f, true);
            AudioFX.Play("chest", 0.6f);
        }

        Vector3 arcFrom;
        const float ArcTime = 0.7f;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            t += Time.deltaTime;
            if (icon)
            {
                float s = (big ? 1.5f : 1f) * (1f + Mathf.Sin(t * 3f) * 0.05f);
                icon.localScale = Vector3.one * s;
                if (billboard && CameraRig.I) icon.rotation = CameraRig.I.transform.rotation;
                else icon.Rotate(0, 120 * Time.deltaTime, 0, Space.World);
                if (t < ArcTime)
                {
                    // Cesetten kavis çizerek yere iner
                    float k = t / ArcTime;
                    icon.position = Vector3.Lerp(arcFrom, transform.position + Vector3.up * 0.9f, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.5f;
                }
                else icon.localPosition = Vector3.up * (0.9f + Mathf.Sin(t * 2.5f) * 0.12f);
            }
            var h = Hero.I;
            if (h == null || h.unit.Dead || t < ArcTime + 0.8f) return;
            if (KS.FlatDist(h.unit.Pos, transform.position) < 1.2f) Pick(false);
        }

        /// <summary>equip: dokunarak alındıysa hemen kuşanılır.</summary>
        public void Pick(bool equip)
        {
            Loot.Give(id);
            var c = Loot.ColorOf(id);
            Fx.Burst(IconPos, c, 22, 3f, 0.25f, 0.7f, -0.3f, true);
            AudioFX.Play("levelup", 0.6f);
            if (equip)
            {
                if (Gear.Get(id) != null) Gear.Equip(id);
                else Hero.I?.Equip(id);
                UI.I?.Toast(Loc.T("Equipped:") + " " + Loc.T(Loot.NameOf(id)));
                if (!SaveSystem.Data.lootTutorialDone) { SaveSystem.Data.lootTutorialDone = true; SaveSystem.Save(); }
            }
            else if (!SaveSystem.Data.lootTutorialDone) UI.I?.LootTutorialHint();
            else UI.I?.Toast(Loc.T("New item!") + " " + Loc.T(Loot.NameOf(id)) + " · " + Loc.T("open the Bag to equip it"));
            FloatingText.Show(transform.position + Vector3.up * 2f, Loot.NameOf(id), c, 1.1f);
            Destroy(gameObject);
        }
    }
}
