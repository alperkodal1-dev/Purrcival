using UnityEngine;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>
    /// DBM tarzı boss zamanlayıcısı (WoW): boss çerçevesinin altında sıradaki yeteneğin adı ve geri sayımı.
    /// Çubuk boşaldıkça dolar; son 3 saniyede kızarır ve nabız atar. Oyuncu ne geleceğini önceden bilir (acelesiz, okunaklı).
    /// </summary>
    public partial class UI
    {
        RectTransform dbmBar; Image dbmFill; Text dbmText, dbmTime;

        void BuildBossTimer()
        {
            dbmBar = UISkin.Rect("dbmZamanlayici", bossBar, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(30, -46), new Vector2(420, 30));
            UISkin.Img(dbmBar, UISkin.Square, new Color(0.03f, 0.03f, 0.05f, 0.88f)).raycastTarget = false;
            dbmFill = UISkin.Stretch("dolum", dbmBar, 3).gameObject.AddComponent<Image>();
            dbmFill.sprite = UISkin.Square; dbmFill.type = Image.Type.Filled; dbmFill.fillMethod = Image.FillMethod.Horizontal; dbmFill.raycastTarget = false;
            UISkin.Img(UISkin.Stretch("kenar", dbmBar, -2), UISkin.GoldSlot, new Color(1, 1, 1, 0.65f)).type = Image.Type.Sliced;
            dbmText = UISkin.Label(UISkin.Stretch("ad", dbmBar, 8), "", 17, Color.white, TextAnchor.MiddleLeft, false);
            dbmText.gameObject.AddComponent<Outline>().effectColor = Color.black;
            dbmTime = UISkin.Label(UISkin.Stretch("sure", dbmBar, 8), "", 17, Color.white, TextAnchor.MiddleRight, false);
            dbmTime.gameObject.AddComponent<Outline>().effectColor = Color.black;
            dbmBar.gameObject.SetActive(false);
        }

        void UpdateBossTimer()
        {
            if (bossBar == null) return;
            if (dbmBar == null) BuildBossTimer();
            bool show = bossAI != null && !bossAI.unit.Dead && !string.IsNullOrEmpty(bossAI.NextSkillName) && GameManager.CanControl;
            dbmBar.gameObject.SetActive(show);
            if (!show) return;
            float left = bossAI.NextSkillIn, total = Mathf.Max(0.1f, bossAI.NextSkillTotal);
            dbmFill.fillAmount = 1f - Mathf.Clamp01(left / total);
            bool soon = left < 3f;
            dbmFill.color = soon ? Color.Lerp(KS.Hex("c8321e"), KS.Hex("ff7a3a"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f)) : KS.Hex("4a78c8");
            dbmText.text = Loc.T("Next") + ": " + Loc.T(bossAI.NextSkillName);
            dbmTime.text = left.ToString("0.0");
        }
    }
}
