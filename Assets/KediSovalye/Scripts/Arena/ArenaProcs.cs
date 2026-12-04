using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Kullanıcı (4.12): "her karakterin gerçekten hasar vurduğu 1 favori skilli olsun; warrior kritik vurursa enrage olsun,
    /// bladestorm çok vursun, charge sersemletsin — bunun gibi şeyler türet ama karakterler eşit olsun, oyuncu yeteneğiyle öne çıksın".
    /// Her sınıfın bir imza vuruşu ve onu BECERİYLE besleyen bir tetikleyicisi var (WoW TBC):
    ///  · Warrior — imza: Lion's Tempest (Bladestorm). Enrage: kritik vuruş → 6 sn %15 hasar. Charge 4 sn sersemletir.
    ///  · Rogue   — imza: Moon Execution. Seal Fate: kritik vuruş → +10 enerji. Execution, canı %35 altındaki rakibe +%25.
    ///  · Hunter  — imza: Aimed Shot. Lock and Load: Frost Net ya da Freezing Trap rakibi yakalarsa sıradaki Aimed Shot anlık (koşarken de).
    ///  · Warlock — imza: Shadow Bolt. Nightfall: Plague Rot her tikte %15 ihtimalle sıradaki Shadow Bolt'u anlık yapar.
    /// Tetikleyiciler hasar tavanını değil temposunu artırır: iyi oynayan (kontrolü tutturan, arkadan vuran, çürümeyi açık tutan) öne çıkar.
    /// </summary>
    public partial class ArenaFighter
    {
        public const float EnrageDur = 6f, EnrageBonus = 0.15f, SealFateEnergy = 10f, NightfallChance = 0.15f, ExecuteBonus = 0.25f;
        public static readonly Color EnrageColor = new Color(1f, 0.25f, 0.15f);
        public static readonly Color ProcColor = new Color(1f, 0.85f, 0.35f);

        public float enrageT;
        public bool lockLoad, nightfall;
        float sealFateT;

        /// <summary>Bu yetenek şu an tetikleyiciyle anlık mı (çubukta parlar, hareket ederken atılabilir).</summary>
        public bool ProcReady(string id) => (id == "aimed" && lockLoad) || (id == "bolt" && nightfall);

        void UpdateProcs(float dt)
        {
            if (enrageT > 0f) enrageT -= dt;
            if (sealFateT > 0f) sealFateT -= dt;
        }

        /// <summary>Strike'tan, kritik vuruşta.</summary>
        void OnCrit(Unit t)
        {
            if (IsWarrior)
            {
                bool fresh = enrageT <= 0f;
                enrageT = EnrageDur;
                if (fresh)
                {
                    Fx.Burst(unit.Pos + Vector3.up * 1.4f, EnrageColor, 26, 2.4f, 0.25f, 0.6f, -0.2f, true, 0.4f);
                    FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.4f), "Enrage!", EnrageColor, 1.05f);
                    Voice("shout", 0.4f, 0.6f);
                }
            }
            else if (IsRogue && sealFateT <= 0f)
            {
                sealFateT = 0.4f;   // Fan of Knives / Flurry gibi çoklu vuruşlarda tek kritik dalgası bir kez sayılır
                resource = Mathf.Min(maxResource, resource + SealFateEnergy);
                if (isPlayer) FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.2f), "+" + SealFateEnergy.ToString("0") + " Energy", new Color(1f, 0.9f, 0.4f), 0.8f);
            }
        }

        /// <summary>Hunter: Frost Net / Freezing Trap rakibi yakaladı.</summary>
        public void GrantLockLoad()
        {
            if (!IsHunter || unit.Dead || lockLoad) return;
            lockLoad = true;
            ProcFx("Lock and Load!");
        }

        /// <summary>Warlock: Plague Rot tiki (kurbanın güncellemesinden).</summary>
        public void RotTicked()
        {
            if (!IsWarlock || unit.Dead || nightfall || Random.value >= NightfallChance) return;
            nightfall = true;
            ProcFx("Nightfall!");
        }

        void ProcFx(string text)
        {
            Fx.Burst(unit.Pos + Vector3.up * 1.6f, ProcColor, 20, 1.8f, 0.25f, 0.6f, -0.3f, true, 0.4f);
            FloatingText.Show(unit.Pos + Vector3.up * (unit.hpBarHeight + 0.4f), text, ProcColor, 1f);
            if (isPlayer) AudioFX.Play("magic", 0.55f, 0.1f);
            if (ArenaBot.Enabled) ArenaBot.Ext($"PROC {champ} {text}");
        }

        /// <summary>Execution infaz bonusu (rakibin canı %35 altında).</summary>
        static float ExecuteMul(Unit t) => t != null && t.hp < t.maxHp * 0.35f ? 1f + ExecuteBonus : 1f;
    }
}
