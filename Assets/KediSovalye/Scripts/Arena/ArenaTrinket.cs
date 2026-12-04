using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Arena163 (kullanıcı: "PvP trinket ve DR ekle"): WoW PvP madalyonu ve azalan etki (DR).
    /// Madalyon: sersemletme, korku, kök ve körlüğü anında kaldırır (büyü kilidi / susturma kalkmaz — WoW'daki gibi);
    /// 90 sn bekleme, her tur sıfırlanır (dövüşçüler her tur yeniden doğar). Oyuncu: 9 tuşu ya da çubuktaki yuva.
    /// Yapay zekâ: tehlikedeyken (can düşük, rakip dibinde) kısa bir tepki gecikmesiyle kullanır.
    /// DR: korku ve kök kategorileri %100 → %50 → %25 → bağışık, son etki bittikten 15 sn sonra sıfırlanır
    /// (sersemletme DR'ı Unit.Stun'da).
    /// </summary>
    public partial class ArenaFighter
    {
        public const float TrinketCooldown = 90f;
        public const string TrinketName = "Medallion of the Moon Gladiator";
        public const KeyCode TrinketKey = KeyCode.Alpha9;
        public static readonly Color TrinketColor = new Color(1f, 0.86f, 0.45f);

        public float trinketCd;
        public bool TrinketReady => trinketCd <= 0f;
        /// <summary>Madalyonun kaldırabileceği bir kontrol kaybı var mı.</summary>
        public bool TrinketUseful => unit != null && (unit.stunTime > 0.05f || fearT > 0.05f || rootT > 0.05f || dustT > 0.05f);
        float aiTrinketAt = -1f;
        static int botTrinketShots;

        /// <summary>Madalyonu kullanır; kaldırılacak etki yoksa ya da beklemedeyse false.</summary>
        public bool UseTrinket()
        {
            if (unit == null || unit.Dead || match == null || !match.FightOn) return false;
            if (trinketCd > 0f) { if (isPlayer && !autopilot) Deny("Medallion is not ready yet"); return false; }
            if (!TrinketUseful) { if (isPlayer && !autopilot) Deny("You are not crowd controlled"); return false; }
            trinketCd = TrinketCooldown;
            aiTrinketAt = -1f;
            unit.stunTime = 0f; fearT = 0f; rootT = 0f; dustT = 0f;
            var p = unit.Pos;
            Fx.Shockwave(p, TrinketColor, 2.4f, 0.32f);
            Fx.Burst(p + Vector3.up * 1.1f, TrinketColor, 46, 2.8f, 0.28f, 0.8f, 0.25f, true, 0.5f);
            Fx.Burst(p + Vector3.up * 1.1f, Color.white, 18, 1.6f, 0.2f, 0.5f, 0.4f, true, 0.3f);
            Vfx("holy_light", p + Vector3.up * 1f, 0.75f, 1.2f);
            AudioFX.Play("magic", 0.75f, 0.05f);
            // Tekrarsız bildirim: oyuncu kendi karakterinin üstünde "Broke free!" görür, rakibin madalyonu yalnız duyuru olarak gelir
            if (isPlayer) FloatingText.Show(p + Vector3.up * (unit.hpBarHeight + 0.5f), "Broke free!", TrinketColor, 1.1f);
            else if (match.ui != null) match.ui.Toast(displayName + " used " + TrinketName + "!", TrinketColor);
            if (ArenaBot.Enabled) { ArenaBot.Ext($"TRINKET {champ} hp=%{unit.hp / unit.maxHp * 100f:0}"); if (botTrinketShots++ < 3) ArenaBot.RequestShot("madalyon_" + champ, 0.35f); }
            return true;
        }

        /// <summary>Her kare (kontrol kaybından ÖNCE çağrılır: sersemken de tuş okunur).</summary>
        void UpdateTrinket(float dt)
        {
            if (trinketCd > 0f) trinketCd -= dt;
            if (match == null || !match.FightOn) return;
            if (isPlayer && !autopilot)
            {
                if (Input.GetKeyDown(TrinketKey) && !ArenaGameMenu.Paused) UseTrinket();
                return;
            }
            if (brain != null) AiTrinket();
        }

        /// <summary>Yapay zekâ: profesyonel oyuncu gibi madalyonu boşa harcamaz — tehlikedeyken ya da öldürme fırsatında kullanır.</summary>
        void AiTrinket()
        {
            if (!TrinketReady || !TrinketUseful) { aiTrinketAt = -1f; return; }
            if (aiTrinketAt > 0f) { if (Time.time >= aiTrinketAt) UseTrinket(); return; }
            float hp = unit.hp / unit.maxHp;
            var f = foe;
            float d = f != null ? KS.FlatDist(unit.Pos, f.unit.Pos) : 99f;
            float foeHp = f != null ? f.unit.hp / f.unit.maxHp : 1f;
            float hard = Mathf.Max(unit.stunTime, Mathf.Max(fearT, dustT));
            bool danger = hp < 0.6f || (hp < 0.8f && d < 6f);
            bool killWindow = foeHp < 0.3f && hp > 0.3f;
            bool want = (hard > 1.4f && (danger || killWindow))
                        // kök: yalnız yakın dövüşçü, rakip uzaktayken (kaçan menzilliyi yakalamak için)
                        || (rootT > 1.6f && !ChampInfo.Ranged(champ) && d > 7f && (danger || killWindow));
            if (want) aiTrinketAt = Time.time + Random.Range(0.25f, 0.6f);   // insan tepkisi
        }

        // ---- Azalan etki (DR): korku (0) ve kök (1)
        readonly float[] drEnd = { -99f, -99f };
        readonly int[] drN = new int[2];
        public const int DrFear = 0, DrRoot = 1;

        /// <summary>Kategoriye göre süreyi kısaltır; bağışıksa 0 döner (ve "IMMUNE" yazar).</summary>
        public float Diminish(int cat, float dur)
        {
            if (Time.time - drEnd[cat] > 15f) drN[cat] = 0;
            float k = drN[cat] == 0 ? 1f : drN[cat] == 1 ? 0.5f : drN[cat] == 2 ? 0.25f : 0f;
            if (k <= 0f)
            {
                FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.3f), "IMMUNE", Color.white, 0.9f);
                return 0f;
            }
            drN[cat]++; dur *= k;
            drEnd[cat] = Mathf.Max(drEnd[cat], Time.time + dur);
            return dur;
        }
    }
}
