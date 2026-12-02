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
            // Oyunda sadece iki tür eşya var:
            // 1) Her ırkın kralından düşen EFSANEVİ eşya (kahramanın üstünde görünür): fare kralı → miğfer, ejder kralı → zırh
            // 2) İki NADİR yüzük (ilk iki boss)
            A(new GearDef { id = "h_horned", name = "Berserker Wolfhelm", slot = GearSlot.Helm, rarity = Rarity.Efsanevi, tier = 3, hp = 120, armor = 7, crit = 0.06f, lore = "King Gnawrath's stolen war helm, forged in the shape of a snarling wolf with Nyxmaw's shed horns. Its red eyes burn in battle. Rats flee at the sight of it." });
            A(new GearDef { id = "a_oath", name = "Eclipse Wyrmplate", slot = GearSlot.Armor, rarity = Rarity.Efsanevi, tier = 4, hp = 150, armor = 11, lifesteal = 0.04f, lore = "Hammered from the scales of the Eclipse Wyrm. Aldric's oath glows on every plate." });
            A(new GearDef { id = "r_swift", name = "Venomfang Signet", slot = GearSlot.Ring, rarity = Rarity.Efsanevi, tier = 0, speedPct = 0.08f, crit = 0.05f, dmgPct = 0.06f, lore = "Captain Gnasher wore it on his claw. A drop of the King's poison still glistens in the fang." });
            A(new GearDef { id = "am_moon", name = "Heart of the Moon Temple", slot = GearSlot.Amulet, rarity = Rarity.Efsanevi, tier = 1, manaRegen = 2.5f, hp = 80, armor = 3, lore = "The temple guardian's stone heart, cleansed of corruption. It hums when the moon is out." });
            A(new GearDef { id = "b_moonstride", name = "Shadewing Talonboots", slot = GearSlot.Boots, rarity = Rarity.Efsanevi, tier = 2, speedPct = 0.12f, armor = 4, hp = 60, lore = "Forged from the talons of Shadewing. The wearer's steps fall as light as a wingbeat." });
            A(new GearDef { id = "r_moon", name = "Moonbead Ring", slot = GearSlot.Ring, rarity = Rarity.Nadir, tier = 1, manaRegen = 2f, hp = 30, lore = "An old temple trinket." });   // eski kayıtlar için, artık düşmez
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
            // Şimdilik kedi sadece hançer + pelerin kullanır; bütün ekipman Aldric'e (kullanıcı kararı)
            if (OnlyAldricWearsGear) { EquipAldric(id); return; }
            var eq = SaveSystem.Data.equippedGear;
            if (SaveSystem.Data.aldricGear.Remove(id)) RefreshAldrics();   // Aldric'ten kediye geçer
            eq.RemoveAll(x => Get(x) == null || Get(x).slot == g.slot);
            eq.Add(id);
            SaveSystem.Save();
            AudioFX.Play("equip", 0.7f);
            Hero.I?.RecalcStats();
            PortraitStudio.I?.RefreshHeroSword();
            // Efsanevi kuşanınca kahraman değişir: altın ışık sütunu + şok dalgası, oyuncu yeni görünümü fark etsin
            if (g.rarity == Rarity.Efsanevi && Hero.I != null)
            {
                var hp = Hero.I.unit.Pos; var c = Items.RarityColor(g.rarity);
                Fx.Pillar(hp, c, 6f, 0.9f, 1.4f);
                Fx.Shockwave(hp, c, 3f, 0.5f);
                Fx.Burst(hp + Vector3.up * 1.2f, c, 40, 4f, 0.2f, 1f, -0.5f, true, 0.6f);
                CameraRig.I?.Shake(0.12f, 0.25f);
                AudioFX.Play("levelup", 0.6f);
            }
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

        public const bool OnlyAldricWearsGear = true;
        /// <summary>Eski kayıt: kedide kuşanılı ekipman Aldric'e taşınır (bir kez).</summary>
        public static void MigrateToAldric()
        {
            if (!OnlyAldricWearsGear) return;
            var d = SaveSystem.Data; if (d.equippedGear.Count == 0) return;
            foreach (var id in d.equippedGear.ToArray()) { var g = Get(id); if (g == null) continue; d.aldricGear.RemoveAll(x => Get(x) == null || Get(x).slot == g.slot); d.aldricGear.Add(id); }
            d.equippedGear.Clear(); SaveSystem.Save();
            Hero.I?.RecalcStats();
        }

        // ---- Aldric'in ekipmanı (bir eşya ya kedide ya Aldric'te olur)
        public static bool IsOnAldric(string id) => SaveSystem.Data.aldricGear.Contains(id);
        public static GearDef AldricIn(GearSlot slot) { foreach (var x in SaveSystem.Data.aldricGear) { var g = Get(x); if (g != null && g.slot == slot) return g; } return null; }
        public static IEnumerable<GearDef> AldricEquipped() { foreach (var x in SaveSystem.Data.aldricGear) { var g = Get(x); if (g != null) yield return g; } }
        public static void EquipAldric(string id)
        {
            var g = Get(id); if (g == null) return;
            var d = SaveSystem.Data;
            d.equippedGear.Remove(id);
            d.aldricGear.RemoveAll(x => Get(x) == null || Get(x).slot == g.slot);
            d.aldricGear.Add(id);
            SaveSystem.Save();
            AudioFX.Play("equip", 0.7f);
            Hero.I?.RecalcStats();
            RefreshAldrics();
        }
        public static void UnequipAldric(string id) { SaveSystem.Data.aldricGear.Remove(id); SaveSystem.Save(); RefreshAldrics(); }
        /// <summary>Sahnedeki Aldric'lerin ve önizlemenin görünümünü/statlarını yeniler.</summary>
        public static void RefreshAldrics()
        {
            foreach (var a in Object.FindObjectsByType<ArslanAI>(FindObjectsSortMode.None)) { GearVisuals.Refresh(a.gameObject, true); a.ApplyGearStats(); }
            PortraitStudio.I?.RefreshHeroSword();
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
            if (u.isBoss) Chest.RevealAll();   // boss ölünce bölümün gizli sandıkları belirir
            int tier = GameManager.I != null ? Mathf.Clamp(GameManager.I.Chapter, 0, 4) : 0;
            // Ganimet sadece bossta: bölüm başına tek bir efsanevi eşya (yoksa destansı), cesedin yerinde beliren hazine sandığında
            if (GameManager.I != null && GameManager.I.Chapter != dropChapter) { dropChapter = GameManager.I.Chapter; dropsThisChapter = 0; legendThisChapter = false; }
            if (!u.isBoss || legendThisChapter) return;
            if (Hero.I.isAldric) return;   // Ara Bölüm (geçmiş, Aldric oynanır): ganimet yok; sandık hikâyeyi kilitliyordu
            // Her boss tek bir EFSANEVİ eşya bırakır (sandıktan, adı + simgesiyle). Kılıç vb. başka hiçbir şey düşmez.
            var ai = u.GetComponent<EnemyAI>();
            string id = ai is RatKingAI ? "h_horned" : ai is WyrmAI ? "a_oath" : ai is CaptainAI ? "volkan" : ai is GuardianAI ? "am_moon" : ai is ShadewingAI ? "b_moonstride" : null;
            if (id == null) return;
            if (ai is WyrmAI)
            {
                if (((BossAI)ai).skipTier) return;   // ara bölümde Aldric'in mühürlediği genç Nyxmaw
                // Final: kutlamada kahraman yeni zırhıyla görünsün diye doğrudan kuşanılır (yine de adı + simgesi gösterilir)
                Loot.Give(id); Gear.EquipAldric(id); UI.I?.ItemToast(id); UI.I?.Toast(string.Format(Loc.T("Aldric now wears {0}."), Loc.T(Loot.NameOf(id)))); return;
            }
            legendThisChapter = true; dropsThisChapter++;
            BossChest.Spawn(u.Pos, Hero.I.unit.Pos, id);
        }

        /// <summary>Henüz sahip olunmayan, bölüme uygun bir eşya seçer (kılıç ya da ekipman). Hepsi varsa null.</summary>
        static int dropChapter = -1, dropsThisChapter; static bool legendThisChapter;

        static string Roll(int tier, Rarity min, bool boss)
        {
            var d = SaveSystem.Data;
            var pool = new List<(string id, float w)>();
            // Efsanevi: sadece bosslardan ve sahip olunan efsanevi sayısı sınırlı (kalabalık olmasın)
            int legends = 0; foreach (var gid in d.gear) if (Gear.Get(gid)?.rarity == Rarity.Efsanevi) legends++;
            bool allowLegend = boss;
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
            if (GameManager.I != null && GameManager.I.current != null) go.transform.SetParent(GameManager.I.current.transform, false);   // bölüm bitince silinsin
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
                // Ad yazısı yok: yerdeki parlayan simge yeterli (WoW)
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
                if (!SaveSystem.Data.lootTutorialDone) { SaveSystem.Data.lootTutorialDone = true; SaveSystem.Save(); }
            }
            else if (!SaveSystem.Data.lootTutorialDone) UI.I?.LootTutorialHint();
            UI.I?.ItemToast(id);   // WoW: üstte parlayan simge, Çanta'ya uçar (ad yazısı yok)
            Destroy(gameObject);
        }
    }
}
