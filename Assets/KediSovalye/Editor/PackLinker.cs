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
            ("title",    FM + "04 - Main Menu LOOP 85bpm.wav"),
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
            ("hit",     LP + "10_Battle_SFX/15_Impact_flesh_02.wav"),
            ("crit",    LP + "10_Battle_SFX/22_Slash_04.wav"),
            ("die",     LP + "10_Battle_SFX/69_Enemy_death_01.wav"),
            ("dodge",   LP + "10_Battle_SFX/35_Miss_Evade_02.wav"),
            ("block",   LP + "10_Battle_SFX/39_Block_03.wav"),
            ("heal",    LP + "8_Buffs_Heals_SFX/02_Heal_02.wav"),
            ("levelup", LP + "8_Buffs_Heals_SFX/16_Atk_buff_04.wav"),
            ("summon",  LP + "8_Buffs_Heals_SFX/30_Revive_03.wav"),
            ("magic",   LP + "8_Atk_Magic_SFX/25_Wind_01.wav"),
            ("fire",    LP + "8_Atk_Magic_SFX/04_Fire_explosion_04_medium.wav"),
            ("slam",    LP + "8_Atk_Magic_SFX/30_Earth_02.wav"),
            ("thunder", LP + "8_Atk_Magic_SFX/18_Thunder_02.wav"),
            ("click",   LP + "10_UI_Menu_SFX/013_Confirm_03.wav"),
            ("wrong",   LP + "10_UI_Menu_SFX/033_Denied_03.wav"),
            ("correct", LP + "10_UI_Menu_SFX/051_use_item_01.wav"),
            ("coin",    LP + "10_UI_Menu_SFX/079_Buy_sell_01.wav"),
            ("equip",   LP + "10_UI_Menu_SFX/070_Equip_10.wav"),
            ("pause",   LP + "10_UI_Menu_SFX/092_Pause_04.wav"),
            ("encounter", LP + "10_Battle_SFX/55_Encounter_02.wav"),
            ("teleport", LP + "12_Player_Movement_SFX/88_Teleport_02.wav"),
        };

        // Efekt kimliği → prefab (PackFx.Spawn)
        static readonly (string key, string path)[] Effects =
        {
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
        };

        static PackLinker() { EditorApplication.delayCall += () => Build(false); }

        [MenuItem("Kedi Şövalye/Paketleri Bağla")]
        public static void BuildMenu() => Build(true);

        static void Build(bool log)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var links = AssetDatabase.LoadAssetAtPath<PackLinks>(Out);
            bool isNew = links == null;
            if (isNew) links = ScriptableObject.CreateInstance<PackLinks>();
            links.music.Clear(); links.sounds.Clear(); links.effects.Clear();
            int found = 0, total = 0;
            foreach (var (k, p) in Music) { total++; var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p); if (c) { found++; links.music.Add(new PackLinks.ClipLink { key = k, clip = c }); } else if (log) Debug.LogWarning("[Paket] bulunamadı: " + p); }
            foreach (var (k, p) in Sounds) { total++; var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p); if (c) { found++; links.sounds.Add(new PackLinks.ClipLink { key = k, clip = c }); } else if (log) Debug.LogWarning("[Paket] bulunamadı: " + p); }
            foreach (var (k, p) in Effects) { if (links.effects.Exists(e => e.key == k)) continue; total++; var g = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (g) { found++; links.effects.Add(new PackLinks.FxLink { key = k, prefab = g }); } else if (log) Debug.LogWarning("[Paket] bulunamadı: " + p); }
            if (isNew) { if (found == 0) return; AssetDatabase.CreateAsset(links, Out); }
            else EditorUtility.SetDirty(links);
            AssetDatabase.SaveAssets();
            if (log || isNew) Debug.Log($"[Kedi Şövalye] Paketler bağlandı: {found}/{total} (müzik {links.music.Count}, ses {links.sounds.Count}, efekt {links.effects.Count})");
        }
    }
}
