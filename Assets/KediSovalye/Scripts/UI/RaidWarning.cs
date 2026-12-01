using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>
    /// WoW raid uyarısı: ekranın üst ortasında büyük, turuncu-kırmızı, kısa süre kalan yazı
    /// ("EVRE 2", "Kalkan kırıldı!", "Gnasher öfkelendi!"). Aynı anda tek uyarı; yenisi eskisinin yerine geçer.
    /// </summary>
    public partial class UI
    {
        RectTransform raidBox; Text raidText; Coroutine raidCo;

        public void RaidWarning(string text, Color? color = null, float hold = 2.6f)
        {
            if (hud == null) return;
            if (raidBox == null)
            {
                raidBox = UISkin.Rect("RaidUyari", hud, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -255), new Vector2(1100, 70));
                raidText = UISkin.Label(raidBox, "", 44, Color.white, TextAnchor.MiddleCenter, true);
                var o = raidText.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.95f); o.effectDistance = new Vector2(3, -3);
                raidText.raycastTarget = false;
            }
            raidText.text = Loc.T(text);
            raidText.color = color ?? new Color(1f, 0.55f, 0.15f);
            if (raidCo != null) StopCoroutine(raidCo);
            raidCo = StartCoroutine(RaidCo(hold));
            AudioFX.Play("gate", 0.5f, 0);
        }

        IEnumerator RaidCo(float hold)
        {
            raidBox.gameObject.SetActive(true);
            var cg = raidBox.GetComponent<CanvasGroup>() ?? raidBox.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.25f) { cg.alpha = k; raidBox.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, k); yield return null; }
            cg.alpha = 1; raidBox.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(hold);
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.5f) { cg.alpha = 1f - k; yield return null; }
            raidBox.gameObject.SetActive(false);
        }
    }
}
