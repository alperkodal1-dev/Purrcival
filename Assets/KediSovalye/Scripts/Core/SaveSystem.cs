using System;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    [Serializable]
    public class SaveData
    {
        public int unlockedChapter = 0;
        public int currentChapter = 0;
        public int level = 1;
        public List<string> skillRanks = new List<string>();   // "id:derece" (WC3 yetenek puanı)
        public int manaPotions = 1;
        public int xp = 0;
        public int gold = 0;
        public int potions = 2;
        public string equipped = "patikoy";
        public System.Collections.Generic.List<string> aldricGear = new System.Collections.Generic.List<string>();   // Aldric'e takılan ekipman (görünür, statlarına eklenir)
        public string aldricSword;   // çantadan Aldric'e verilen efsanevi kılıç (yoksa kendi alevli kılıcı)
        public List<string> swords = new List<string> { "patikoy" };
        public List<string> openedChests = new List<string>();
        public List<string> gear = new List<string>();          // Sahip olunan ekipman (miğfer, zırh, kolye, yüzük)
        public List<string> equippedGear = new List<string>();  // Kuşanılan ekipman, yuva başına bir
        public List<string> relics = new List<string>();   // Bölüm eşyaları: aypelerini, muhur
        public bool sound = true;
        public bool music = true;
        public float musicVol = 1f, sfxVol = 1f;   // 0..1
        public bool combatMusic = true;            // Kapalıysa savaşta da huzurlu müzik çalar
        public int quality = 1; // 0 düşük, 1 orta, 2 yüksek
        public bool hasSave = false;
        public bool lootTutorialDone = false;   // İlk ganimette çanta rehberi gösterildi mi
    }

    public static class SaveSystem
    {
        // Test botu (-autoplay) kendi kaydını kullanır: oyuncunun kaydına dokunmaz, her koşu sıfırdan başlar (AutoPlay.Boot siler)
        public static readonly bool BotRun = Array.IndexOf(Environment.GetCommandLineArgs(), "-autoplay") >= 0;
        public const string BotKey = "kedi_sovalye_save_bot";
        static string Key => BotRun ? BotKey : "kedi_sovalye_save_v1";
        public static SaveData Data { get; private set; } = new SaveData();

        /// <summary>Hikâyede ilerleme var mı? (Sadece ayar değiştirmek ilerleme sayılmaz.)</summary>
        public static bool HasProgress => Data.hasSave && (Data.currentChapter > 0 || Data.level > 1 || Data.xp > 0 || Data.gold > 0 || Data.openedChests.Count > 0);

        public static void Load()
        {
            try
            {
                var json = PlayerPrefs.GetString(Key, "");
                Data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Kayıt okunamadı: " + e.Message);
                Data = new SaveData();
            }
            if (Data.swords == null || Data.swords.Count == 0) Data.swords = new List<string> { "patikoy" };
            if (Data.openedChests == null) Data.openedChests = new List<string>();
            if (Data.relics == null) Data.relics = new List<string>();
            // Eski kayıtlarda olmayan yeni alanlar (JsonUtility bunları 0/boş okur)
            if (Data.gear == null) Data.gear = new List<string>();
            if (Data.equippedGear == null) Data.equippedGear = new List<string>();
            if (Data.skillRanks == null) Data.skillRanks = new List<string>();
            var raw = PlayerPrefs.GetString(Key, "");
            if (!raw.Contains("\"musicVol\"")) Data.musicVol = 1f;
            if (!raw.Contains("\"sfxVol\"")) Data.sfxVol = 1f;
            if (!raw.Contains("\"combatMusic\"")) Data.combatMusic = true;
            // Bu güncellemeden önce kaydedilmiş 0 değerleri (ikisi birden 0 ise kullanıcı ayarı değil)
            if (Data.musicVol <= 0f && Data.sfxVol <= 0f) { Data.musicVol = 1f; Data.sfxVol = 1f; }
        }

        public static void Save()
        {
            Data.hasSave = true;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        /// <summary>Yeni oyun: ayarları koruyarak ilerlemeyi sıfırla.</summary>
        public static void NewGame()
        {
            var old = Data;
            Data = new SaveData { sound = old.sound, music = old.music, quality = old.quality };
            Save();
        }
    }
}
