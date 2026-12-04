using System.IO;
using UnityEditor;
using UnityEngine;

namespace KediSovalye.EditorTools
{
    /// <summary>
    /// İndirilmiş Asset Store paketlerindeki seçilmiş müzik/ses/efektleri oyuna bağlar (Resources/PackLinks.asset).
    /// Editör her açıldığında kendiliğinden çalışır; menüden de: Kedi Şövalye → Paketleri Bağla.
    /// Seçimleri değiştirmek için aşağıdaki tabloları düzenle.
    /// </summary>
    [InitializeOnLoad]
    public static class PackLinker
    {
        const string Out = "Assets/KediSovalye/Resources/PackLinks.asset";
        const string FM = "Assets/Free Music 01/LOOP VERSIONS/";
        const string LP = "Assets/Leohpaz/RPG_Essentials_Free/";
        const string HV = "Assets/Hovl Studio/Magic effects pack/Prefabs/";
        const string CF = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/";

        // Tema → müzik (AudioFX.PlayMusic)
        static readonly (string key, string path)[] Music =
        {
            ("title",    FM + "02 - Intro Adventurous LOOP 142bpm.wav"),   // destansı giriş
            // Sakin (huzurlu) bölüm müzikleri
            ("calm_village",  FM + "05 - Home LOOP 70bpm.wav"),
            ("calm_temple",   FM + "20 - Secret Area LOOP 80bpm.wav"),
            ("calm_mountain", FM + "06 - Overworld LOOP 80bpm.wav"),
            ("calm_castle",   FM + "10 - Village Hall LOOP 72bpm.wav"),
            ("calm_eclipse",  FM + "01 - Intro Hopeful LOOP 74bpm.wav"),
            // Savaş
            ("fight",    FM + "14 - Underground LOOP 145bpm.wav"),   // gerilimli savaş (varsayılan)
            // Bölüme özel savaş müzikleri
            ("fight_village",  FM + "14 - Underground LOOP 145bpm.wav"),
            ("fight_temple",   FM + "03 - Intro Ominous LOOP 60bpm.wav"),
            ("fight_mountain", FM + "03 - Intro Ominous LOOP 60bpm.wav"),
            ("fight_castle",   FM + "18 - Castle Dungeon LOOP 108bpm.wav"),
            ("fight_eclipse",  FM + "18 - Castle Dungeon LOOP 108bpm.wav"),
            ("village",  FM + "07 - Village Square LOOP 105bpm.wav"),
            ("temple",   FM + "13 - Woods LOOP 120bpm.wav"),
            ("puzzle",   FM + "24 - Puzzle Enigma LOOP 85bpm.wav"),
            ("mountain", FM + "16 - Ice Cave LOOP 110bpm.wav"),
            ("castle",   FM + "18 - Castle Dungeon LOOP 108bpm.wav"),
            ("eclipse",  FM + "03 - Intro Ominous LOOP 60bpm.wav"),
            ("boss",     FM + "27 - Boss LOOP 158bpm.wav"),
            ("final",    FM + "28 - Final Boss LOOP 120bpm.wav"),
            ("ending",   FM + "29 - Good Ending LOOP 117bpm.wav"),
            ("farewell", FM + "32 - Friends Reunited LOOP 74bpm.wav"),
            ("gameover", FM + "33 - Game Over LOOP 110bpm.wav"),
        };

        // Ses kimliği → efekt (AudioFX.Play)
        static readonly (string key, string path)[] Sounds =
        {
            ("swing",   LP + "12_Player_Movement_SFX/56_Attack_03.wav"),
            ("hit",     LP + "10_Battle_SFX/77_flesh_02.wav"),          // saplama
            ("spin",    LP + "10_Battle_SFX/22_Slash_04.wav"),
            ("crit",    LP + "10_Battle_SFX/15_Impact_flesh_02.wav"),   // güçlü saplama
            ("die",     LP + "10_Battle_SFX/69_Enemy_death_01.wav"),
            ("dodge",   LP + "10_Battle_SFX/35_Miss_Evade_02.wav"),
            ("block",   LP + "10_Battle_SFX/39_Block_03.wav"),
            ("heal",    LP + "8_Buffs_Heals_SFX/02_Heal_02.wav"),
            ("levelup", LP + "8_Buffs_Heals_SFX/30_Revive_03.wav"),   // parlak, yükselen kutsal koro: seviye atlama
            ("summon",  LP + "8_Buffs_Heals_SFX/30_Revive_03.wav"),
            ("magic",   LP + "8_Atk_Magic_SFX/25_Wind_01.wav"),
            ("fire",    LP + "8_Atk_Magic_SFX/04_Fire_explosion_04_medium.wav"),
            ("slam",    LP + "8_Atk_Magic_SFX/30_Earth_02.wav"),
            ("thunder", LP + "8_Atk_Magic_SFX/18_Thunder_02.wav"),
            ("click",   LP + "10_UI_Menu_SFX/001_Hover_01.wav"),
            ("claw",    LP + "10_Battle_SFX/03_Claw_03.wav"),
            ("bite",    LP + "10_Battle_SFX/08_Bite_04.wav"),
            ("enemy_swing", LP + "10_Battle_SFX/35_Miss_Evade_02.wav"),
            ("wrong",   LP + "10_UI_Menu_SFX/033_Denied_03.wav"),
            ("correct", LP + "10_UI_Menu_SFX/051_use_item_01.wav"),
            ("coin",    LP + "10_UI_Menu_SFX/079_Buy_sell_01.wav"),
            ("equip",   LP + "10_UI_Menu_SFX/070_Equip_10.wav"),
            ("pause",   LP + "10_UI_Menu_SFX/092_Pause_04.wav"),
            ("encounter", LP + "10_Battle_SFX/55_Encounter_02.wav"),
            ("teleport", LP + "12_Player_Movement_SFX/88_Teleport_02.wav"),
            ("step_grass", LP + "12_Player_Movement_SFX/03_Step_grass_03.wav"),
            ("step_rock",  LP + "12_Player_Movement_SFX/08_Step_rock_02.wav"),
            ("step_wood",  LP + "12_Player_Movement_SFX/12_Step_wood_03.wav"),
        };

        // Efekt kimliği → prefab (PackFx.Spawn)
        static readonly (string key, string path)[] Effects =
        {
            ("ground_fire",  CF + "Fire/CFXR Fire.prefab"),            // yerde yanan alev (oyunda renge boyanır)
            ("poison_cloud", CF + "Misc/CFXR2 Poison Cloud.prefab"),
            ("heal_aura",    HV + "Character auras/Healing.prefab"),
            ("heal_circle",  HV + "Magic circles/Healing circle.prefab"),
            ("levelup",      HV + "Character auras/Buff.prefab"),
            ("summon",       HV + "Portals/Portal yellow.prefab"),
            ("summon_circle",HV + "Magic circles/Magic circle.prefab"),
            ("holy_hit",     HV + "Hits and explosions/Holy hit.prefab"),
            ("crit_hit",     CF + "Sword Trails/Plain/CFXR4 Sword Hit PLAIN (Cross).prefab"),
            ("crit_hit",     HV + "Sparks/Sparks explode white.prefab"),
            ("hit_small",    CF + "Misc/CFXR3 Hit Misc A.prefab"),
            ("spin_trail",   CF + "Sword Trails/Plain/CFXR4 Sword Trail PLAIN (360 Spiral).prefab"),
            ("fire_trail",   CF + "Sword Trails/Fire/CFXR4 Sword Trail FIRE (360 Spiral).prefab"),
            ("ground_hit",   CF + "Impacts/CFXR2 Ground Hit.prefab"),
            ("loot_glow",    CF + "Misc/CFXR2 Shiny Item (Loop).prefab"),
            ("death_elite",  CF + "Eerie/CFXR2 WW Enemy Explosion.prefab"),
            ("holy_light",   CF + "Light/CFXR3 Hit Light B (Air).prefab"),
            ("levelup_stars",CF + "Magic Misc/CFXR4 Falling Stars.prefab"),
            ("poof",         CF + "Misc/CFXR Magic Poof.prefab"),
            ("smoke_bomb",   CF + "Misc/CFXR3 Hit Misc F Smoke.prefab"),
            ("fire_nova",    HV + "AoE effects/Red energy explosion.prefab"),
            ("spin",         HV + "AoE effects/AoE slash orange.prefab"),
            ("slam",         HV + "AoE effects/Ground AOE explosion.prefab"),
            ("boss_enter",   HV + "AoE effects/Smoke AOE explosion.prefab"),
            ("dash",         HV + "Smoke effects/Dust puff.prefab"),
            ("death",        HV + "Smoke effects/Smoke puff.prefab"),
            ("loot",         HV + "Sparks/Sparks explode yellow.prefab"),
            ("shield",       HV + "Magic shields/Magic shield yellow.prefab"),
            ("teleport",     HV + "Environment/Teleport.prefab"),
            ("charge_slash", HV + "Slash effects/Charge slash blue.prefab"),
            ("torch_flame", "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/TinyFlames.prefab"),      // Unity Particle Pack: meşale
            ("campfire",    "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/MediumFlames.prefab"),    // kamp ateşi / mangal
            ("big_fire",    "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/LargeFlames.prefab"),     // volkan / yangın
            ("fireflies",   "Assets/UnityTechnologies/ParticlePack/EffectExamples/Misc Effects/Prefabs/FireFlies.prefab"),                   // gece ormanı
            ("dust_motes",  "Assets/UnityTechnologies/ParticlePack/EffectExamples/Misc Effects/Prefabs/DustMotesEffect.prefab"),             // mağara / tapınak havası
            ("ground_fog",  "Assets/UnityTechnologies/ParticlePack/EffectExamples/Smoke & Steam Effects/Prefabs/GroundFog.prefab"),
            ("steam",       "Assets/UnityTechnologies/ParticlePack/EffectExamples/Smoke & Steam Effects/Prefabs/RisingSteam.prefab"),        // lav buharı
            ("g_CFXRFireBreath", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Fire/CFXR Fire Breath.prefab"),   // galeri adayı
            ("g_CFXR2FirewallA", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Fire/CFXR2 Firewall A.prefab"),   // galeri adayı
            ("g_CFXR3FireExplosionB", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Explosions/CFXR3 Fire Explosion B.prefab"),   // galeri adayı
            ("g_CFXR3HitFireBAir", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Fire/CFXR3 Hit Fire B (Air).prefab"),   // galeri adayı
            ("g_CFXR4SwordHitFIRECross", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Sword Trails/Fire/CFXR4 Sword Hit FIRE (Cross).prefab"),   // galeri adayı
            ("g_CFXRImpactGlowingHDRBlue", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Impacts/CFXR Impact Glowing HDR (Blue).prefab"),   // galeri adayı
            ("g_CFXR3MagicAuraARunic", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Magic Misc/CFXR3 Magic Aura A (Runic).prefab"),   // galeri adayı
            ("g_CFXR2SparksRain", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Electric/CFXR2 Sparks Rain.prefab"),   // galeri adayı
            ("g_CFXR3AmbientGlows", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Misc/CFXR3 Ambient Glows.prefab"),   // galeri adayı
            ("g_CFXR3LightGlowALoop", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Light/CFXR3 LightGlow A (Loop).prefab"),   // galeri adayı
            ("g_CFXRExplosion1", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Explosions/CFXR Explosion 1.prefab"),   // galeri adayı
            ("g_CFXR2SoulsEscape", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Eerie/CFXR2 Souls Escape.prefab"),   // galeri adayı
            ("g_CFXR3HitIceBAir", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Ice/CFXR3 Hit Ice B (Air).prefab"),   // galeri adayı
            ("g_CFXRElectrified3", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Electric/CFXR Electrified 3.prefab"),   // galeri adayı
            ("g_CFXR4SwordTrailICE360Spiral", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Sword Trails/Ice/CFXR4 Sword Trail ICE (360 Spiral).prefab"),   // galeri adayı
            ("g_SwordTrailPLAIN360", "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Sword Trails/Plain/CFXR4 Sword Trail PLAIN (360 Spiral).prefab"),   // 4.12 gece: Bladestorm dönüş izi
            ("g_MeteorsAOE", HV + "AoE effects/Meteors AOE.prefab"),   // galeri adayı
            ("g_Crystalsfrontattack", HV + "AoE effects/Crystals front attack.prefab"),   // galeri adayı
            ("g_AoEslashblue", HV + "AoE effects/AoE slash blue.prefab"),   // galeri adayı
            ("g_Dustground", HV + "Smoke effects/Dust ground.prefab"),   // galeri adayı
            ("g_Smokeground", HV + "Smoke effects/Smoke ground.prefab"),   // galeri adayı
            ("g_Smokepuff", HV + "Smoke effects/Smoke puff.prefab"),     // 4.12: gizlenme / Vanish duman kıvrımı (Hovl)
            ("g_Smokevortex", HV + "Smoke effects/Smoke vortex.prefab"), // 4.12: Vanish girdabı (Hovl)
            ("g_Magicshieldblue", HV + "Magic shields/Magic shield blue.prefab"),   // galeri adayı
            ("g_Debuff", HV + "Character auras/Debuff.prefab"),   // galeri adayı
            ("g_Crystaleffectblue", HV + "Environment/Crystal effect blue.prefab"),   // galeri adayı
            ("g_Portalred", HV + "Portals/Portal red.prefab"),   // galeri adayı
            ("g_Chargeslashpurple", HV + "Slash effects/Charge slash purple.prefab"),   // galeri adayı
            ("g_Chargeslashred", HV + "Slash effects/Charge slash red.prefab"),   // galeri adayı
            ("g_Explosion", HV + "Hits and explosions/Explosion.prefab"),   // galeri adayı
            ("g_Stoneshit", HV + "Hits and explosions/Stones hit.prefab"),   // galeri adayı
            ("g_Sparksflashingyellow", HV + "Sparks/Sparks flashing yellow.prefab"),   // galeri adayı
        };

        // ---- Eşya simgeleri: simge paketlerindeki resimleri adlarındaki kelimelere göre yuvalara dağıt
        static readonly string[] IconFolders = { "Assets/CaptainCatSparrow", "Assets/RPG_inventory_icons" };
        static readonly (string slot, string[] words)[] SlotWords =
        {
            ("Helm",   new[] { "helm", "hat", "cap", "crown", "hood", "head", "mask", "circlet" }),
            ("Armor",  new[] { "armor", "armour", "chest", "vest", "mail", "plate", "cuirass", "body", "robe", "tunic", "breast" }),
            ("Ring",   new[] { "ring" }),
            ("Amulet", new[] { "neck", "amulet", "pendant", "talisman", "jewel", "medal", "charm" }),
            ("Boots",  new[] { "boot", "shoe", "greave", "sabaton", "feet" }),
            ("Sword",  new[] { "sword", "blade", "saber", "sabre", "dagger", "katana", "weapon", "cleaver" }),
        };

        const string CCS = "Assets/CaptainCatSparrow/ArmorAndJewelry/Icons/", RPG = "Assets/RPG_inventory_icons/";
        static readonly (string id, string path)[] IconPicks =
        {
            ("h_horned",     CCS + "Helmets/Helmet_10.png"),       // Berserker Wolfhelm: koyu çelik miğfer
            ("a_oath",       CCS + "BodyArmor/BodyArmor_5.png"),   // Eclipse Wyrmplate: süslü mavi-altın göğüslük
            ("b_moonstride", CCS + "Boots/Boots_5.png"),           // Shadewing Talonboots: koyu kızıl çizme
            ("am_moon",      CCS + "Necklaces/Necklace_9.png"),    // Ay Tapınağının Kalbi: açık mavi damla kolye
            ("r_swift",      CCS + "Rings/Ring_2.png"),            // Venomfang Signet: zehir yeşili taşlı yüzük
            ("r_moon",       CCS + "Rings/Ring_8.png"),            // Moonbead Ring
            ("cloak_hero",   RPG + "cloaks.PNG"),                  // kedinin pelerini (çanta yuvası)
            ("relic_" + Relics.MoonCloak, RPG + "cloaks.PNG"),     // Ay Pelerini
            ("relic_" + Relics.OathSigil, RPG + "rings.PNG"),      // Yemin Mührü (mühür yüzüğü)
            ("relic_" + Relics.Bond, RPG + "gem.png"),             // Yemin Bağı
        };

        static int LinkIcons(PackLinks links, bool log)
        {
            links.icons.Clear();
            var buckets = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Texture2D>>();
            foreach (var (slot, _) in SlotWords) buckets[slot] = new System.Collections.Generic.List<Texture2D>();
            foreach (var folder in IconFolders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    var n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                    var dir = Path.GetDirectoryName(path).ToLowerInvariant();
                    if (dir.Contains("texture") && !dir.Contains("icon")) continue;
                    foreach (var (slot, words) in SlotWords)
                    {
                        bool hit = false;
                        foreach (var w in words) if (n.Contains(w) || Path.GetFileName(dir).Contains(w)) { hit = true; break; }
                        if (!hit) continue;
                        // "ring" kelimesi "string"/"earring" gibi yerlerde de geçer: kolye önce, yüzük sonra eşleşir
                        if (slot == "Ring" && (n.Contains("earring") || n.Contains("spring"))) continue;
                        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                        if (t != null) buckets[slot].Add(t);
                        break;
                    }
                }
            }
            int found = 0;
            void Give(string id, string slot, int idx)
            {
                var b = buckets[slot];
                if (b.Count == 0) return;
                links.icons.Add(new PackLinks.IconLink { key = id, tex = b[idx % b.Count] });
                found++;
            }
            var counters = new System.Collections.Generic.Dictionary<string, int>();
            int Next(string slot) { counters.TryGetValue(slot, out var c); counters[slot] = c + 1; return c; }
            // Elle seçilmiş simgeler (eşyanın adına/rengine uygun); listede olmayanlar sıradaki simgeyi alır
            var picked = new System.Collections.Generic.HashSet<string>();
            foreach (var (id, path) in IconPicks)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (t == null) continue;
                links.icons.Add(new PackLinks.IconLink { key = id, tex = t }); picked.Add(id); found++;
            }
            foreach (var g in Gear.All.Values) if (!picked.Contains(g.id)) Give(g.id, g.SlotName, Next(g.SlotName));
            foreach (var s in Items.Swords.Values) if (!picked.Contains(s.id)) Give(s.id, "Sword", Next("Sword"));
            if (log) foreach (var kv in buckets) Debug.Log($"[Simge] {kv.Key}: {kv.Value.Count} resim");
            return found;
        }

        // ---- Doğa modelleri (Trees Package Lite): ad → anahtar; _snowy / _fall çeşitleri ayrı anahtar
        const string TP = "Assets/Trees Package Lite/Prefabs/";
        static readonly (string key, string[] names)[] PropSets =
        {
            ("tree",  new[] { "oak_tree", "tree_1", "tree_2" }),
            ("pine",  new[] { "pine_tree_1" }),
            ("bush",  new[] { "bush_01", "bush_02" }),
            ("rock",  new[] { "rock", "rock_005", "rock_006", "rock_009" }),
            ("stump", new[] { "stump_005", "stump_006", "stump_007", "stump_008" }),
            ("fence", new[] { "fence_1" }),
        };

        static int LinkProps(PackLinks links)
        {
            links.props.Clear();
            int n = 0;
            foreach (var (key, names) in PropSets)
                foreach (var nm in names)
                {
                    // Karlı ad: "rock_005" → "rock_snowy_005", "tree_1" → "tree_1_snowy", "fence_1" → "fence_snowy_1"
                    var m = System.Text.RegularExpressions.Regex.Match(nm, @"^(.*)_(\d{3})$");
                    var snowy = new[] { nm + "_snowy", m.Success ? m.Groups[1].Value + "_snowy_" + m.Groups[2].Value : null, nm.Replace("_1", "_snowy_1") };
                    var variants = new System.Collections.Generic.List<(string suffix, string file)> { ("", nm), ("_fall", nm + "_fall_001") };
                    foreach (var sn in snowy) if (sn != null && sn != nm) variants.Add(("_snowy", sn));
                    bool gotSnowy = false;
                    foreach (var (suffix, file) in variants)
                    {
                        if (suffix == "_snowy" && gotSnowy) continue;
                        var g = AssetDatabase.LoadAssetAtPath<GameObject>(TP + file + ".prefab");
                        if (g == null) continue;
                        if (suffix == "_snowy") gotSnowy = true;
                        links.props.Add(new PackLinks.FxLink { key = key + suffix, prefab = g }); n++;
                    }
                }
            return n;
        }

        // ---- Gökyüzü: projedeki (KediSovalye dışı) Skybox materyallerini adlarına göre gün/akşam/gece/karanlık diye ayır
        static readonly (string key, string[] words)[] SkyWords =
        {
            ("night", new[] { "night", "moon", "star", "midnight" }),
            ("dusk",  new[] { "sunset", "dusk", "evening", "sunrise", "dawn", "twilight", "golden" }),
            ("dark",  new[] { "storm", "dark", "overcast", "gloom", "cloudy", "rain", "hell", "red" }),
            ("day",   new[] { "day", "noon", "clear", "sky", "blue", "default", "" }),
        };

        static int LinkSkies(PackLinks links)
        {
            links.skies.Clear();
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material"))   // Assets + Packages (bazı paketler Packages'a kurulur)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Assets/KediSovalye") || path.StartsWith("Packages/com.unity.")) continue;
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null || !mat.shader.name.ToLowerInvariant().Contains("skybox")) continue;
                var nm = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                foreach (var (key, words) in SkyWords)
                {
                    bool hit = false; foreach (var w in words) if (nm.Contains(w)) { hit = true; break; }
                    if (!hit) continue;
                    if (!links.skies.Exists(s => s.key == key)) { links.skies.Add(new PackLinks.SkyLink { key = key, mat = mat }); n++; }
                    break;
                }
            }
            return n;
        }

        // ---- Hovl efekt materyalleri: URP'ye çevrilirken "saydam" işaretlenmiş ama blend değerleri opak kalmıştı
        // (Src=One, Dst=Zero, ZWrite açık) → parçacıklar kare kare opak doku olarak görünüyordu. Adına göre doğru karışım:
        // parlamalar/halkalar/izler additive, duman/kalp/kar alpha; kristal/taş/zemin modelleri opak kalır.
        [MenuItem("Kedi Şövalye/Hovl Efektlerini Onar")]
        public static int FixHovlBlend()
        {
            const string root = "Assets/Hovl Studio";
            if (!AssetDatabase.IsValidFolder(root)) return 0;
            var partUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (partUnlit == null) return 0;
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { root }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) continue;
                string nm = m.name.ToLowerInvariant();
                if (nm == "crystal1" || nm.StartsWith("stone") || nm.StartsWith("floor") || nm.Contains("concrete")) continue;   // katı modeller
                bool alpha = nm.Contains("smoke") || nm.Contains("heart") || nm.Contains("snow") || nm.Contains("crack") || nm.Contains("crater");
                if (m.shader != partUnlit) m.shader = partUnlit;
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", alpha ? 0f : 2f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)(alpha ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.One));
                if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
                if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)(alpha ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.One));
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);   // çift yüzlü (döndükçe kaybolmasın)
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.DisableKeyword("_ALPHAMODULATE_ON");
                m.DisableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                if (m.HasProperty("_BaseColor") && m.GetColor("_BaseColor").a <= 0.001f) m.SetColor("_BaseColor", Color.white);
                if (m.GetTexture("_BaseMap") == null && m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null) m.SetTexture("_BaseMap", m.GetTexture("_MainTex"));
                EditorUtility.SetDirty(m);
                n++;
            }
            if (n > 0) { AssetDatabase.SaveAssets(); Debug.Log($"[Kedi Şövalye] {n} Hovl efekt materyali saydam karışıma çevrildi."); }
            return n;
        }

        // ---- Pembe materyal onarımı: paketlerdeki eski (Built-in) materyalleri URP'ye çevir
        static int FixPinkMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var simple = Shader.Find("Universal Render Pipeline/Simple Lit");
            var partUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (lit == null) return 0;
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Assets/KediSovalye")) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) continue;
                string sh = m.shader != null ? m.shader.name : "";
                bool broken = m.shader == null || sh == "Hidden/InternalErrorShader" || !m.shader.isSupported;
                bool legacyLit = sh == "Standard" || sh == "Standard (Specular setup)" || sh.StartsWith("Legacy Shaders/") && !sh.Contains("Particles") || sh == "Mobile/Diffuse" || sh == "Diffuse";
                bool legacyParticle = sh.StartsWith("Legacy Shaders/Particles") || sh.StartsWith("Particles/") || sh.StartsWith("Mobile/Particles");
                if (!(broken || legacyLit || legacyParticle)) continue;
                // Eski özellikleri sakla
                Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : (m.HasProperty("_TintColor") ? m.GetColor("_TintColor") : Color.white);
                Texture bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
                bool cutout = m.HasProperty("_Mode") && Mathf.RoundToInt(m.GetFloat("_Mode")) == 1 || m.IsKeywordEnabled("_ALPHATEST_ON");
                if (legacyParticle && partUnlit != null)
                {
                    m.shader = partUnlit;
                    m.SetFloat("_Surface", 1);
                    if (sh.Contains("Additive")) m.SetFloat("_Blend", 2);
                }
                else
                {
                    m.shader = path.Contains("Trees Package") && simple != null ? simple : lit;
                    if (cutout) { m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.5f); }
                    if (bump != null) { m.SetTexture("_BumpMap", bump); m.EnableKeyword("_NORMALMAP"); }
                }
                if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                EditorUtility.SetDirty(m);
                n++;
            }
            if (n > 0) { AssetDatabase.SaveAssets(); Debug.Log($"[Kedi Şövalye] {n} pembe/eski materyal URP'ye çevrildi."); }
            return n;
        }

        // ---- Arayüz paketi: adında button/panel geçen görselleri bul
        static int LinkUI(PackLinks links)
        {
            links.uiPanel = null; links.uiButton = null;
            Texture2D bestPanel = null, bestButton = null;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var lp = path.ToLowerInvariant();
                if (path.StartsWith("Assets/KediSovalye") || !(lp.Contains("gui") || lp.Contains("ui kit") || lp.Contains("ui_kit") || lp.Contains("kudriavtseva"))) continue;
                var n = Path.GetFileNameWithoutExtension(lp);
                if (n.Contains("icon")) continue;
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (t == null) continue;
                bool isBtn = n.Contains("button") || n.Contains("btn");
                bool isPanel = !isBtn && (n.Contains("panel") || n.Contains("window") || n.Contains("frame") || n.Contains("popup") || n.Contains("board") || n.Contains("bg") || n.Contains("background"));
                if (isBtn && (bestButton == null || (n.Contains("normal") || n.Contains("default")) || t.width * t.height > bestButton.width * bestButton.height && !n.Contains("press") && !n.Contains("hover") && !n.Contains("disable")))
                    bestButton = t;
                if (isPanel && (bestPanel == null || t.width * t.height > bestPanel.width * bestPanel.height)) bestPanel = t;
            }
            // GUI Fantasy Kit için doğru dosyalar (listeden seçildi)
            const string GK = "Assets/kudriavtseva003/GUI Fantasy Kit/Assets/GUI_Fantasy_Kit/";
            var kp = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "pop-up-window-01.png");
            var kb = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "button-1.png");
            var ks = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "inventory-slot-medium.png");
            if (kp != null) bestPanel = kp;
            if (kb != null) bestButton = kb;
            links.uiSlot = ks;
            links.uiNamePlate = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "slot-long.png");
            links.uiDivider = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "devider.png");
            links.uiBarFrame = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "hp-bar.png");
            links.uiBarFill = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "hp-bar-fill.png");
            links.uiVineFrame = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "pop-up-window-02-frame.png");
            links.uiHpFill = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "hp-bar-fill.png");
            links.uiEnergyFill = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "stamina-bar-fill.png");
            links.uiManaFill = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "mana-bar-fill.png");
            links.uiBarFrame2 = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "hp-bar-2.png");
            links.uiSlotFrame = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "inventory-slot-big-frame.png");
            links.uiSlotBg = AssetDatabase.LoadAssetAtPath<Texture2D>(GK + "inventory-slot-small.png");
            links.iconHpPotion = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RPG_inventory_icons/hp.png");
            links.iconMpPotion = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RPG_inventory_icons/mp.png");
            links.uiPanel = bestPanel; links.uiButton = bestButton;
            if (bestPanel != null) Debug.Log("[Arayüz] pencere: " + AssetDatabase.GetAssetPath(bestPanel));
            if (bestButton != null) Debug.Log("[Arayüz] düğme: " + AssetDatabase.GetAssetPath(bestButton));
            return (bestPanel ? 1 : 0) + (bestButton ? 1 : 0);
        }

        // ---- Epik orkestral müzik paketi (ör. "Free Epic Fantasy Music Pack"): adına göre giriş/boss/final seç
        static int LinkEpicMusic(PackLinks links)
        {
            links.music.RemoveAll(m => m.key.StartsWith("epic_"));
            var clips = new System.Collections.Generic.List<(string path, AudioClip clip)>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var lp = path.ToLowerInvariant();
                if (!lp.Contains("epic") || path.StartsWith("Assets/KediSovalye")) continue;
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (c != null && c.length > 40f) clips.Add((lp, c));
            }
            if (clips.Count == 0) return 0;
            clips.Sort((a, b) => string.CompareOrdinal(a.path, b.path));
            AudioClip Pick(string[] words, int fallback)
            {
                foreach (var w in words) foreach (var c in clips) if (Path.GetFileName(c.path).Contains(w)) return c.clip;
                return clips[Mathf.Min(fallback, clips.Count - 1)].clip;
            }
            var title = Pick(new[] { "main", "theme", "title", "menu", "hero", "intro", "legend" }, 0);
            var boss = Pick(new[] { "boss", "battle", "war", "fight", "clash" }, 1);
            var fin = Pick(new[] { "final", "dragon", "epic battle", "doom", "dark" }, 2);
            links.music.Add(new PackLinks.ClipLink { key = "epic_title", clip = title });
            links.music.Add(new PackLinks.ClipLink { key = "epic_boss", clip = boss });
            links.music.Add(new PackLinks.ClipLink { key = "epic_final", clip = fin });
            Debug.Log($"[Müzik] Epik paket: giriş={title.name}, boss={boss.name}, final={fin.name}");
            return 3;
        }

        static PackLinker() { EditorApplication.delayCall += () => Build(false); }

        [MenuItem("Kedi Şövalye/Paketleri Bağla")]
        public static void BuildMenu() => Build(true);

        static void Build(bool log)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var links = AssetDatabase.LoadAssetAtPath<PackLinks>(Out);
            bool isNew = links == null;
            if (isNew) links = ScriptableObject.CreateInstance<PackLinks>();
            links.music.Clear(); links.sounds.Clear(); links.effects.Clear(); links.icons.Clear();
            int found = 0, total = 0;
            foreach (var (k, p) in Music) { total++; var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p); if (c) { found++; links.music.Add(new PackLinks.ClipLink { key = k, clip = c }); } else if (log) Debug.LogWarning("[Paket] bulunamadı: " + p); }
            foreach (var (k, p) in Sounds) { total++; var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p); if (c) { found++; links.sounds.Add(new PackLinks.ClipLink { key = k, clip = c }); } else if (log) Debug.LogWarning("[Paket] bulunamadı: " + p); }
            foreach (var (k, p) in Effects) { if (links.effects.Exists(e => e.key == k)) continue; total++; var g = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (g) { found++; links.effects.Add(new PackLinks.FxLink { key = k, prefab = g }); } else if (log) Debug.LogWarning("[Paket] bulunamadı: " + p); }
            found += LinkIcons(links, log);
            FixPinkMaterials();
            FixHovlBlend();
            found += LinkProps(links);
            found += LinkSkies(links);
            found += LinkUI(links);
            found += LinkEpicMusic(links);
            if (isNew) { if (found == 0) return; AssetDatabase.CreateAsset(links, Out); }
            else EditorUtility.SetDirty(links);
            AssetDatabase.SaveAssets();
            if (log || isNew) Debug.Log($"[Kedi Şövalye] Paketler bağlandı: {found}/{total} (müzik {links.music.Count}, ses {links.sounds.Count}, efekt {links.effects.Count}, simge {links.icons.Count}, doğa {links.props.Count}, gökyüzü {links.skies.Count})");
        }
    }
}
